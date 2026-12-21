namespace FitTrack.App;

/// <summary>
/// Temporary entry screen for this module until it is wired into the main
/// dashboard's navigation.
/// </summary>
internal sealed class LauncherForm : Form
{
    private readonly AppServices _services;

    public LauncherForm(AppServices services)
    {
        _services = services;
        Text = "FitTrack – AI & Turnstile";
        Theme.ApplyForm(this);
        ClientSize = new Size(520, 340);
        MinimumSize = new Size(440, 320);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 5,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(new Label { Text = "FitTrack", Font = Theme.Heading, AutoSize = true }, 0, 0);
        root.Controls.Add(new Label
        {
            Text = "AI regimen generator and turnstile check-in terminal",
            ForeColor = Theme.MutedText,
            AutoSize = true,
            Margin = new Padding(3, 0, 3, 16),
        }, 0, 1);

        var turnstile = new Button { Text = "Turnstile check-in terminal", Dock = DockStyle.Fill, Margin = new Padding(3, 6, 3, 6) };
        Theme.StylePrimary(turnstile);
        turnstile.Click += (_, _) => new TurnstileForm(_services).Show(this);
        root.Controls.Add(turnstile, 0, 2);

        var ai = new Button { Text = "AI workout regimen generator", Dock = DockStyle.Fill, Margin = new Padding(3, 6, 3, 6) };
        Theme.StylePrimary(ai);
        ai.Click += (_, _) => new AiPlanForm(_services).Show(this);
        root.Controls.Add(ai, 0, 3);

        root.Controls.Add(new Label
        {
            Text = _services.DataStatus + Environment.NewLine + _services.AiStatus,
            ForeColor = _services.DemoMode ? Theme.Warning : Theme.MutedText,
            AutoSize = true,
            Margin = new Padding(3, 12, 3, 0),
        }, 0, 4);

        Controls.Add(root);
    }
}
