using System.ComponentModel;
using FitTrack.Core.Ai;
using FitTrack.Core.Data;
using FitTrack.Core.Models;

namespace FitTrack.App;

/// <summary>
/// AI workout regimen generator. The operator loads a member, enters the
/// member's physical metrics and goal, and generates a weekly plan with
/// Gemini (or the offline templates). Plans are stored in dbo.MemberPlans
/// and can be viewed again or deleted.
/// </summary>
/// <remarks>Only the anonymous metrics are sent to Gemini – never the member's name or phone.</remarks>
public sealed class AiPlanForm : Form
{
    private readonly IPlanRepository _plans;
    private readonly RegimenService _regimens;

    // Inputs
    private readonly NumericUpDown _memberId = new() { Minimum = 1, Maximum = 999_999_999, Width = 110 };
    private readonly Button _load = new() { Text = "Load", AutoSize = true };
    private readonly Label _memberInfo = new() { Text = "No member loaded", AutoSize = true, ForeColor = Theme.MutedText, MaximumSize = new Size(300, 0) };
    private readonly ComboBox _goal = Combo();
    private readonly ComboBox _level = Combo();
    private readonly ComboBox _gender = Combo();
    private readonly NumericUpDown _age = Number(14, 90, 25);
    private readonly NumericUpDown _height = Number(120, 230, 170);
    private readonly NumericUpDown _weight = Number(30, 250, 70, decimals: 1);
    private readonly NumericUpDown _days = Number(1, 7, 3);
    private readonly NumericUpDown _minutes = Number(20, 180, 60, step: 5);
    private readonly TextBox _limitations = new()
    {
        Multiline = true,
        Height = 64,
        Dock = DockStyle.Fill,
        MaxLength = RegimenRequest.MaxLimitationsLength,
        ScrollBars = ScrollBars.Vertical,
    };
    private readonly Label _bmi = new() { AutoSize = true };
    private readonly Button _generate = new() { Text = "Generate plan", Dock = DockStyle.Fill, Height = 36 };
    private readonly Button _cancel = new() { Text = "Cancel", Dock = DockStyle.Fill, Enabled = false };
    private readonly Button _save = new() { Text = "Save to member", Dock = DockStyle.Fill, Enabled = false };
    private readonly ProgressBar _progress = new() { Style = ProgressBarStyle.Marquee, Dock = DockStyle.Fill, Height = 6, Visible = false };
    private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(300, 0) };

    // Plan view
    private readonly Label _planTitle = new() { Text = "No plan yet", Font = Theme.SubHeading, AutoSize = true };
    private readonly Label _planSource = new() { AutoSize = true, ForeColor = Theme.MutedText };
    private readonly TextBox _planSummary = ReadOnlyText(3);
    private readonly DataGridView _planGrid = new() { Dock = DockStyle.Fill };
    private readonly BindingList<PlanGridRow> _planRows = new();
    private readonly BindingSource _planBinding = new();
    private readonly TextBox _tips = ReadOnlyText(4);

    // Saved plans
    private readonly DataGridView _savedGrid = new() { Dock = DockStyle.Fill };
    private readonly BindingList<SavedPlanRow> _savedRows = new();
    private readonly BindingSource _savedBinding = new();
    private readonly Button _view = new() { Text = "Show selected", AutoSize = true, Enabled = false };
    private readonly Button _delete = new() { Text = "Delete selected", AutoSize = true, Enabled = false };

    private Member? _member;
    private WorkoutPlan? _plan;
    private FitnessGoal _planGoal;
    private CancellationTokenSource? _cts;
    private bool _busy;
    private bool _planSaved;
    private readonly Dictionary<string, int> _dayIndex = new(StringComparer.OrdinalIgnoreCase);

    public AiPlanForm(AppServices services)
    {
        _plans = services.Plans;
        _regimens = services.Regimens;

        Text = "FitTrack – AI workout regimen";
        Theme.ApplyForm(this);
        ClientSize = new Size(1180, 820);
        MinimumSize = new Size(960, 620);

        FillCombos();
        BuildLayout(services);

        _planBinding.DataSource = _planRows;
        _planGrid.DataSource = _planBinding;
        _savedBinding.DataSource = _savedRows;
        _savedGrid.DataSource = _savedBinding;

        _load.Click += async (_, _) => await LoadMemberAsync();
        _memberId.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await LoadMemberAsync();
        };
        _generate.Click += async (_, _) => await GenerateAsync();
        _cancel.Click += (_, _) => _cts?.Cancel();
        _save.Click += async (_, _) => await SaveAsync();
        _view.Click += (_, _) => ShowSelectedSavedPlan();
        _delete.Click += async (_, _) => await DeleteSelectedAsync();
        _savedGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowSelectedSavedPlan(); };
        _savedGrid.SelectionChanged += (_, _) => _view.Enabled = _delete.Enabled = _savedBinding.Current is not null;
        _planGrid.CellFormatting += OnPlanCellFormatting;
        _height.ValueChanged += (_, _) => UpdateBmi();
        _weight.ValueChanged += (_, _) => UpdateBmi();

        UpdateBmi();
        SetStatus(services.AiStatus, Theme.MutedText);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cts?.Cancel();
        base.OnFormClosing(e);
    }

    // ---------- layout ----------

    private void BuildLayout(AppServices services)
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            SplitterWidth = 6,
            BackColor = Theme.Background,
        };
        Controls.Add(split);
        // SplitterDistance needs the control to have its size first.
        Load += (_, _) => split.SplitterDistance = Math.Min(380, split.Width / 2);

        split.Panel1.Controls.Add(BuildInputPanel());
        split.Panel2.Controls.Add(BuildPlanPanel(services));
    }

    private Control BuildInputPanel()
    {
        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            AutoScroll = true,
            BackColor = Theme.Surface,
        };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, Control c)
        {
            var r = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 7, 12, 3) }, 0, r);
            if (c is not TextBox { Multiline: true })
                c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            t.Controls.Add(c, 1, r);
        }

        void Full(Control c, int topMargin = 3)
        {
            var r = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c.Margin = new Padding(0, topMargin, 0, 3);
            t.Controls.Add(c, 0, r);
            t.SetColumnSpan(c, 2);
        }

        Full(new Label { Text = "Member", Font = Theme.SubHeading, AutoSize = true });
        var memberRow = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        memberRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        memberRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _memberId.Dock = DockStyle.Fill;
        memberRow.Controls.Add(_memberId, 0, 0);
        Theme.StyleSecondary(_load);
        memberRow.Controls.Add(_load, 1, 0);
        Row("Member ID", memberRow);
        Full(_memberInfo);

        Full(new Label { Text = "Goal and metrics", Font = Theme.SubHeading, AutoSize = true }, topMargin: 14);
        Row("Fitness goal", _goal);
        Row("Experience", _level);
        Row("Gender", _gender);
        Row("Age", _age);
        Row("Height (cm)", _height);
        Row("Weight (kg)", _weight);
        Row("BMI", _bmi);
        Row("Days / week", _days);
        Row("Session (min)", _minutes);
        Row("Limitations", _limitations);
        // Multiline boxes cannot show a placeholder on .NET Framework, so the hint goes below.
        Row("", new Label { Text = "e.g. lower back pain, no running", ForeColor = Theme.MutedText, AutoSize = true });

        var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 2, Margin = new Padding(0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        Theme.StylePrimary(_generate);
        Theme.StyleSecondary(_cancel);
        Theme.StyleSecondary(_save);
        buttons.Controls.Add(_generate, 0, 0);
        buttons.Controls.Add(_cancel, 1, 0);
        buttons.Controls.Add(_save, 0, 1);
        buttons.SetColumnSpan(_save, 2);
        _save.Height = 32;
        Full(buttons, topMargin: 14);
        Full(_progress);
        Full(_status);

        // Spacer row so the rows above keep their natural height.
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        t.RowCount++;
        return t;
    }

    private Control BuildPlanPanel(AppServices services)
    {
        var inner = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 6,
            BackColor = Theme.Background,
        };
        Load += (_, _) => inner.SplitterDistance = (int)(inner.Height * 0.68);

        // Top: current plan
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 16, 16, 8), ColumnCount = 1, RowCount = 6, BackColor = Theme.Surface };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        top.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        top.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        top.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        top.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        top.Controls.Add(_planTitle, 0, 0);
        top.Controls.Add(_planSource, 0, 1);
        _planSummary.Margin = new Padding(3, 6, 3, 6);
        top.Controls.Add(_planSummary, 0, 2);
        Theme.StyleGrid(_planGrid);
        _planGrid.Columns.AddRange(
            Theme.Column(nameof(PlanGridRow.Day), "Day", 50),
            Theme.Column(nameof(PlanGridRow.Focus), "Focus", 70),
            Theme.Column(nameof(PlanGridRow.Exercise), "Exercise", 130),
            Theme.Column(nameof(PlanGridRow.Sets), "Sets", 25),
            Theme.Column(nameof(PlanGridRow.Reps), "Reps", 40),
            Theme.Column(nameof(PlanGridRow.Rest), "Rest", 30),
            Theme.Column(nameof(PlanGridRow.Notes), "Notes", 110));
        // Short columns keep a readable width; the text columns wrap instead of being cut off.
        int[] minWidths = { 110, 90, 160, 45, 72, 55, 120 };
        for (var i = 0; i < minWidths.Length; i++)
            _planGrid.Columns[i].MinimumWidth = minWidths[i];
        foreach (var i in new[] { 1, 2, 6 })
            _planGrid.Columns[i].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _planGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        top.Controls.Add(_planGrid, 0, 3);
        top.Controls.Add(new Label { Text = "Tips", Font = Theme.Bold, AutoSize = true, Margin = new Padding(3, 8, 3, 2) }, 0, 4);
        top.Controls.Add(_tips, 0, 5);
        inner.Panel1.Controls.Add(top);

        // Bottom: saved plans of the loaded member
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 8, 16, 16), ColumnCount = 1, RowCount = 3, BackColor = Theme.Surface };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        bottom.Controls.Add(new Label { Text = "Saved plans of this member", Font = Theme.SubHeading, AutoSize = true, Margin = new Padding(3, 0, 3, 6) }, 0, 0);
        Theme.StyleGrid(_savedGrid);
        _savedGrid.Columns.AddRange(
            Theme.Column(nameof(SavedPlanRow.PlanId), "Plan #", 25),
            Theme.Column(nameof(SavedPlanRow.GeneratedDate), "Generated", 50, "dd.MM.yyyy HH:mm"),
            Theme.Column(nameof(SavedPlanRow.FitnessGoal), "Goal", 45),
            Theme.Column(nameof(SavedPlanRow.Source), "Source", 40),
            Theme.Column(nameof(SavedPlanRow.Title), "Title", 140));
        bottom.Controls.Add(_savedGrid, 0, 1);
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 6, 0, 0) };
        Theme.StyleSecondary(_delete);
        Theme.StyleSecondary(_view);
        _delete.ForeColor = Theme.Denied;
        actions.Controls.Add(_delete);
        actions.Controls.Add(_view);
        actions.Controls.Add(new Label
        {
            Text = services.DemoMode ? "Demo mode: plans are kept in memory only." : "",
            AutoSize = true,
            ForeColor = Theme.Warning,
            Margin = new Padding(3, 8, 12, 3),
        });
        bottom.Controls.Add(actions, 0, 2);
        inner.Panel2.Controls.Add(bottom);

        return inner;
    }

    private static ComboBox Combo() => new() { DropDownStyle = ComboBoxStyle.DropDownList };

    private static NumericUpDown Number(int min, int max, decimal value, int decimals = 0, int step = 1) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = value,
        DecimalPlaces = decimals,
        Increment = step,
        TextAlign = HorizontalAlignment.Right,
    };

    private static TextBox ReadOnlyText(int lines) => new()
    {
        Multiline = true,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.None,
        BackColor = Theme.Surface,
        ScrollBars = ScrollBars.Vertical,
        Height = lines * 20,
        TabStop = false,
    };

    private sealed record Option<T>(T Value, string Text)
    {
        public override string ToString() => Text;
    }

    private void FillCombos()
    {
        _goal.Items.AddRange(Enum.GetValues(typeof(FitnessGoal)).Cast<FitnessGoal>().Select(g => (object)new Option<FitnessGoal>(g, RegimenRequest.GoalDisplayName(g))).ToArray());
        _level.Items.AddRange(Enum.GetValues(typeof(ExperienceLevel)).Cast<ExperienceLevel>().Select(l => (object)new Option<ExperienceLevel>(l, l.ToString())).ToArray());
        _gender.Items.AddRange(new object[]
        {
            new Option<Gender>(Gender.Female, "Female"),
            new Option<Gender>(Gender.Male, "Male"),
            new Option<Gender>(Gender.Unspecified, "Prefer not to say"),
        });
        _goal.SelectedIndex = (int)FitnessGoal.GeneralFitness;
        _level.SelectedIndex = 0;
        _gender.SelectedIndex = 2;
    }

    // ---------- member ----------

    private async Task LoadMemberAsync()
    {
        var id = (int)_memberId.Value;
        _load.Enabled = false;
        try
        {
            var member = await _plans.FindMemberByIdAsync(id);
            if (member is null)
            {
                _member = null;
                _memberInfo.Text = $"No member with ID {id}.";
                _memberInfo.ForeColor = Theme.Denied;
                _savedRows.Clear();
            }
            else
            {
                _member = member;
                var expired = member.EndDate.Date < DateTime.Today;
                _memberInfo.Text = $"{member.FullName}" +
                                   $"{(member.PackageName is null ? "" : " · " + member.PackageName)}" +
                                   $"{(member.IsActive ? "" : " · INACTIVE")}{(expired ? " · EXPIRED" : "")}";
                _memberInfo.ForeColor = member.IsActive && !expired ? Theme.Granted : Theme.Warning;
                await RefreshSavedPlansAsync();
            }
            UpdateSaveButton();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus("Could not load the member: " + ex.Message, Theme.Denied);
        }
        finally
        {
            _load.Enabled = true;
        }
    }

    private async Task RefreshSavedPlansAsync()
    {
        _savedRows.Clear();
        if (_member is null)
            return;
        foreach (var p in await _plans.GetPlansForMemberAsync(_member.MemberId))
            _savedRows.Add(SavedPlanRow.From(p));
        _savedGrid.ClearSelection();
    }

    // ---------- generate ----------

    private RegimenRequest ReadRequest() => new(
        Age: (int)_age.Value,
        Gender: ((Option<Gender>)_gender.SelectedItem!).Value,
        HeightCm: _height.Value,
        WeightKg: _weight.Value,
        Goal: ((Option<FitnessGoal>)_goal.SelectedItem!).Value,
        Level: ((Option<ExperienceLevel>)_level.SelectedItem!).Value,
        DaysPerWeek: (int)_days.Value,
        SessionMinutes: (int)_minutes.Value,
        Limitations: string.IsNullOrWhiteSpace(_limitations.Text) ? null : _limitations.Text.Trim());

    private async Task GenerateAsync()
    {
        var request = ReadRequest();
        var errors = request.Validate();
        if (errors.Count > 0)
        {
            SetStatus(string.Join(Environment.NewLine, errors), Theme.Denied);
            return;
        }

        _cts = new CancellationTokenSource();
        SetBusy(true);
        SetStatus(_regimens.AiAvailable ? "Asking Gemini for a plan…" : "Building a plan from the offline templates…", Theme.MutedText);
        try
        {
            var result = await _regimens.GenerateAsync(request, _cts.Token);
            _planGoal = request.Goal;
            ShowPlan(result.Plan);
            if (result.FromAi)
                SetStatus("Plan generated with Gemini. Check it, then save it to the member.", Theme.Granted);
            else
                SetStatus("Gemini was not used, so an offline template was generated instead." +
                          Environment.NewLine + "Reason: " + result.FallbackReason, Theme.Warning);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Cancelled.", Theme.MutedText);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus("Could not generate a plan: " + ex.Message, Theme.Denied);
        }
        finally
        {
            SetBusy(false);
            _cts.Dispose();
            _cts = null;
        }
    }

    private void ShowPlan(WorkoutPlan plan, bool alreadySaved = false)
    {
        _plan = plan;
        _planSaved = alreadySaved;
        _planTitle.Text = string.IsNullOrWhiteSpace(plan.Title) ? "Workout plan" : plan.Title;
        _planSource.Text = plan.Source == "gemini" ? $"Generated by Google Gemini ({plan.Generator})" : "Offline template (no AI)";
        _planSource.ForeColor = plan.Source == "gemini" ? Theme.Granted : Theme.Warning;
        _planSummary.Text = plan.Summary;
        _tips.Text = string.Join(Environment.NewLine, plan.GeneralTips.Select(t => "• " + t));

        _dayIndex.Clear();
        foreach (var d in plan.WeeklySchedule)
        {
            if (!_dayIndex.ContainsKey(d.Day))
                _dayIndex.Add(d.Day, _dayIndex.Count);
        }

        _planRows.RaiseListChangedEvents = false;
        _planRows.Clear();
        foreach (var row in PlanGridRow.From(plan))
            _planRows.Add(row);
        _planRows.RaiseListChangedEvents = true;
        _planRows.ResetBindings();
        _planGrid.ClearSelection();
        UpdateSaveButton();
    }

    /// <summary>Conditional formatting: alternate background per training day, day name only on its first row.</summary>
    private void OnPlanCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _planRows.Count)
            return;
        var row = _planRows[e.RowIndex];
        if (_dayIndex.TryGetValue(row.Day, out var idx) && idx % 2 == 1)
            e.CellStyle!.BackColor = Theme.AlternateDay;

        var isFirstOfDay = e.RowIndex == 0 || _planRows[e.RowIndex - 1].Day != row.Day;
        var col = _planGrid.Columns[e.ColumnIndex].DataPropertyName;
        if (col == nameof(PlanGridRow.Day))
            e.CellStyle!.Font = Theme.Bold;
        if (!isFirstOfDay && col is nameof(PlanGridRow.Day) or nameof(PlanGridRow.Focus))
        {
            e.Value = "";
            e.FormattingApplied = true;
        }
    }

    // ---------- save / view / delete ----------

    private async Task SaveAsync()
    {
        if (_plan is null || _member is null)
            return;
        _save.Enabled = false;
        try
        {
            var id = await _plans.SavePlanAsync(_member.MemberId, RegimenRequest.GoalDisplayName(_planGoal),
                PlanJson.Serialize(_plan), DateTime.Now);
            _planSaved = true;
            await RefreshSavedPlansAsync();
            SetStatus($"Saved as plan #{id} for {_member.FullName}.", Theme.Granted);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus("Could not save the plan: " + ex.Message, Theme.Denied);
        }
        finally
        {
            UpdateSaveButton();
        }
    }

    private void ShowSelectedSavedPlan()
    {
        if (_savedBinding.Current is not SavedPlanRow row)
            return;
        try
        {
            ShowPlan(PlanJson.Parse(row.Details), alreadySaved: true);
            SetStatus($"Showing saved plan #{row.PlanId} from {row.GeneratedDate:dd.MM.yyyy HH:mm}.", Theme.MutedText);
        }
        catch (PlanFormatException)
        {
            ShowTextPlan(row);
        }
    }

    /// <summary>
    /// Plans entered by other modules or by hand are plain text, not plan JSON.
    /// Show them as text instead of reporting an error.
    /// </summary>
    private void ShowTextPlan(SavedPlanRow row)
    {
        _plan = null;
        _planSaved = true;
        _planTitle.Text = row.FitnessGoal;
        _planSource.Text = "Text plan (not generated by FitTrack AI)";
        _planSource.ForeColor = Theme.MutedText;
        _planSummary.Text = row.Details;
        _tips.Text = "";
        _dayIndex.Clear();
        _planRows.Clear();
        UpdateSaveButton();
        SetStatus($"Showing saved plan #{row.PlanId} from {row.GeneratedDate:dd.MM.yyyy HH:mm}.", Theme.MutedText);
    }

    private async Task DeleteSelectedAsync()
    {
        if (_savedBinding.Current is not SavedPlanRow row)
            return;
        var confirm = MessageBox.Show(this, $"Delete plan #{row.PlanId} ({row.FitnessGoal}, {row.GeneratedDate:dd.MM.yyyy})?",
            "Delete plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (confirm != DialogResult.Yes)
            return;
        try
        {
            var deleted = await _plans.DeletePlanAsync(row.PlanId);
            await RefreshSavedPlansAsync();
            SetStatus(deleted ? $"Plan #{row.PlanId} deleted." : $"Plan #{row.PlanId} was already gone.", Theme.MutedText);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus("Could not delete the plan: " + ex.Message, Theme.Denied);
        }
    }

    // ---------- helpers ----------

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _generate.Enabled = !busy;
        _cancel.Enabled = busy;
        _progress.Visible = busy;
        UseWaitCursor = busy;
        UpdateSaveButton();
    }

    private void UpdateSaveButton()
    {
        _save.Enabled = _plan is not null && _member is not null && !_busy && !_planSaved;
        _save.Text = _member is null ? "Save to member (load a member first)" : $"Save to {_member.FullName}";
    }

    private void UpdateBmi()
    {
        var bmi = new RegimenRequest(25, Gender.Unspecified, _height.Value, _weight.Value, FitnessGoal.GeneralFitness,
            ExperienceLevel.Beginner, 3, 60).Bmi;
        var category = bmi switch
        {
            < 18.5m => "underweight",
            < 25m => "normal",
            < 30m => "overweight",
            _ => "obese",
        };
        _bmi.Text = $"{bmi:0.0} ({category})";
    }

    private void SetStatus(string text, Color color)
    {
        _status.Text = text;
        _status.ForeColor = color;
    }

    /// <summary>Row of the saved-plans grid.</summary>
    private sealed record SavedPlanRow(int PlanId, DateTime GeneratedDate, string FitnessGoal, string Source, string Title, string Details)
    {
        public static SavedPlanRow From(MemberPlan p)
        {
            string source = "?", title = "";
            try
            {
                var plan = PlanJson.Parse(p.PlanDetails);
                source = plan.Source == "gemini" ? "Gemini" : "Offline";
                title = plan.Title;
            }
            catch (PlanFormatException)
            {
                // Plain-text plan (e.g. sample data or entered by hand).
                source = "Text";
                var text = string.Join(" ", p.PlanDetails.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None)).Trim();
                title = text.Length <= 80 ? text : text.Substring(0, 77) + "...";
            }
            return new SavedPlanRow(p.PlanId, p.GeneratedDate, p.FitnessGoal, source, title, p.PlanDetails);
        }
    }
}
