using System.ComponentModel;
using System.Media;
using FitTrack.Core.Data;
using FitTrack.Core.Models;
using FitTrack.Core.Turnstile;

namespace FitTrack.App;

/// <summary>
/// Fast check-in terminal: the member types (or scans) a Member ID or phone
/// number and presses Enter. The big status panel turns green / amber / red,
/// the input is cleared and focused again for the next person, and the
/// recent check-ins grid updates through its BindingSource.
/// </summary>
public sealed class TurnstileForm : Form
{
    private const int RecentRows = 50;
    private static readonly TimeSpan ResultVisibleFor = TimeSpan.FromSeconds(4);

    private readonly ITurnstileRepository _repo;
    private readonly CheckInService _service;

    private readonly ComboBox _gate = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220, Anchor = AnchorStyles.Left };
    private readonly Label _clock = new() { AutoSize = true, Font = Theme.SubHeading, Anchor = AnchorStyles.Right };
    private readonly TextBox _input = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 22f),
        MaxLength = CheckInInputParser.MaxRawLength,
    };
    private readonly Button _checkIn = new() { Text = "Check in", Dock = DockStyle.Fill, MinimumSize = new Size(160, 0) };
    private readonly TableLayoutPanel _status = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 12, 0, 12) };
    private readonly Label _statusTitle = StatusLabel(new Font("Segoe UI", 34f, FontStyle.Bold));
    private readonly Label _statusMember = StatusLabel(new Font("Segoe UI", 20f, FontStyle.Bold));
    private readonly Label _statusDetail = StatusLabel(new Font("Segoe UI", 14f, FontStyle.Bold));
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill };
    private readonly BindingList<AttendanceRecord> _recent = new();
    private readonly BindingSource _binding = new();
    private readonly System.Windows.Forms.Timer _clockTimer = new() { Interval = 1000 };
    private readonly System.Windows.Forms.Timer _resetTimer = new();

    private bool _busy;

    public TurnstileForm(AppServices services)
    {
        Theme.SetPlaceholder(_input, "Member ID or phone number");
        _repo = services.Turnstile;
        _service = new CheckInService(services.Turnstile);

        Text = "FitTrack – Turnstile check-in";
        Theme.ApplyForm(this);
        ClientSize = new Size(900, 680);
        MinimumSize = new Size(720, 560);
        KeyPreview = true;

        BuildLayout(services);

        _gate.Items.AddRange(services.Gates.Cast<object>().ToArray());
        _gate.SelectedIndex = 0;

        _binding.DataSource = _recent;
        _grid.DataSource = _binding;

        _input.KeyPress += OnInputKeyPress;
        _checkIn.Click += async (_, _) => await CheckInAsync();
        AcceptButton = _checkIn;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { _input.Clear(); ShowIdle(); }
        };

        _clockTimer.Tick += (_, _) => _clock.Text = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");
        _resetTimer.Interval = (int)ResultVisibleFor.TotalMilliseconds;
        _resetTimer.Tick += (_, _) => { _resetTimer.Stop(); ShowIdle(); };

        ShowIdle();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _clockTimer.Start();
        _clock.Text = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");
        _input.Focus();
        try
        {
            foreach (var r in await _repo.GetRecentCheckInsAsync(RecentRows))
                _recent.Add(r);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowResult(Theme.Denied, "DATABASE ERROR", "Recent check-ins could not be loaded.", ex.Message);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _clockTimer.Dispose();
        _resetTimer.Dispose();
        base.OnFormClosed(e);
    }

    private void BuildLayout(AppServices services)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 6 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // header
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // input
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55));  // status
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // grid caption
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45));  // grid
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // footer

        // Header: title | gate selector | clock
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, 12) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.Controls.Add(new Label { Text = "Turnstile check-in", Font = Theme.Heading, AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        header.Controls.Add(new Label { Text = "Gate:", AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(12, 3, 3, 3) }, 1, 0);
        header.Controls.Add(_gate, 2, 0);
        _clock.Margin = new Padding(16, 3, 0, 3);
        header.Controls.Add(_clock, 3, 0);
        root.Controls.Add(header, 0, 0);

        // Input row: textbox | button
        var inputRow = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inputRow.Controls.Add(_input, 0, 0);
        Theme.StylePrimary(_checkIn);
        _checkIn.Font = Theme.SubHeading;
        _checkIn.Margin = new Padding(8, 3, 0, 3);
        inputRow.Controls.Add(_checkIn, 1, 0);
        root.Controls.Add(inputRow, 0, 1);

        // Status panel
        _status.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _status.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        _status.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        _status.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        _status.Controls.Add(_statusTitle, 0, 0);
        _status.Controls.Add(_statusMember, 0, 1);
        _status.Controls.Add(_statusDetail, 0, 2);
        root.Controls.Add(_status, 0, 2);

        // Recent check-ins
        root.Controls.Add(new Label { Text = "Recent check-ins", Font = Theme.SubHeading, AutoSize = true, Margin = new Padding(0, 0, 0, 6) }, 0, 3);
        Theme.StyleGrid(_grid);
        _grid.Columns.AddRange(
            Theme.Column(nameof(AttendanceRecord.CheckInTime), "Time", 70, "dd.MM.yyyy HH:mm:ss"),
            Theme.Column(nameof(AttendanceRecord.MemberId), "Member ID", 40),
            Theme.Column(nameof(AttendanceRecord.MemberName), "Member", 100),
            Theme.Column(nameof(AttendanceRecord.TurnstileGate), "Gate", 80));
        root.Controls.Add(_grid, 0, 4);

        root.Controls.Add(new Label
        {
            Text = services.DataStatus,
            AutoSize = true,
            ForeColor = services.DemoMode ? Theme.Warning : Theme.MutedText,
            Margin = new Padding(0, 6, 0, 0),
        }, 0, 5);

        Controls.Add(root);
    }

    private static Label StatusLabel(Font font) => new()
    {
        Dock = DockStyle.Fill,
        Font = font,
        ForeColor = Color.White,
        TextAlign = ContentAlignment.MiddleCenter,
        AutoEllipsis = true,
    };

    /// <summary>Blocks letters at the keyboard; the parser still validates everything (paste, scanners).</summary>
    private static void OnInputKeyPress(object? sender, KeyPressEventArgs e)
    {
        if (char.IsControl(e.KeyChar) || e.KeyChar is >= '0' and <= '9' || e.KeyChar is ' ' or '+' or '-' or '(' or ')')
            return;
        e.Handled = true;
        SystemSounds.Beep.Play();
    }

    private async Task CheckInAsync()
    {
        if (_busy)
            return;
        _busy = true;
        _checkIn.Enabled = false;
        _resetTimer.Stop();
        var raw = _input.Text;
        try
        {
            var result = await _service.CheckInAsync(raw, (string)_gate.SelectedItem!);
            ShowCheckIn(result);
            if (result.Record is not null)
            {
                _recent.Insert(0, result.Record);
                while (_recent.Count > RecentRows)
                    _recent.RemoveAt(_recent.Count - 1);
                _grid.ClearSelection();
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Database down, connection timeout, etc. The gate stays closed.
            ShowResult(Theme.Denied, "SYSTEM ERROR", "Please call a staff member.", ex.Message);
            SystemSounds.Hand.Play();
        }
        finally
        {
            _input.Clear();
            _input.Focus();
            _checkIn.Enabled = true;
            _busy = false;
            _resetTimer.Start();
        }
    }

    private void ShowCheckIn(CheckInResult r)
    {
        var who = r.Member is null
            ? ""
            : $"{r.Member.FullName}  (#{r.Member.MemberId}{(r.Member.PackageName is null ? "" : " · " + r.Member.PackageName)})";
        var validUntil = r.Member is not null && r.GateOpens ? $"  Valid until {r.Member.EndDate:dd.MM.yyyy}." : "";

        switch (r.Status)
        {
            case CheckInStatus.Granted:
                var warn = r.DaysRemaining <= CheckInService.ExpiryWarningDays;
                ShowResult(warn ? Theme.Warning : Theme.Granted, "ACCESS GRANTED", who, r.Message + validUntil);
                SystemSounds.Asterisk.Play();
                break;
            case CheckInStatus.AlreadyCheckedIn:
                ShowResult(Theme.Warning, "ALREADY CHECKED IN", who, r.Message + validUntil);
                break;
            default:
                ShowResult(Theme.Denied, "ACCESS DENIED", who, r.Message);
                SystemSounds.Hand.Play();
                break;
        }
    }

    private void ShowIdle() =>
        ShowResult(Theme.Idle, "READY", "Enter your Member ID or phone number", "and press Enter");

    private void ShowResult(Color color, string title, string member, string detail)
    {
        _status.BackColor = color;
        _statusTitle.Text = title;
        _statusMember.Text = member;
        _statusDetail.Text = detail;
    }
}
