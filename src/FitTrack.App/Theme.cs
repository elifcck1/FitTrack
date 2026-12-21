using System.Runtime.InteropServices;

namespace FitTrack.App;

/// <summary>
/// Colors and fonts for the AI and turnstile screens. Kept in one place so
/// they can be switched to the team's master palette in a single edit.
/// </summary>
internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(243, 245, 248);
    public static readonly Color Surface = Color.White;
    public static readonly Color Text = Color.FromArgb(17, 24, 39);
    public static readonly Color MutedText = Color.FromArgb(100, 108, 120);
    public static readonly Color Primary = Color.FromArgb(37, 99, 235);
    public static readonly Color OnPrimary = Color.White;

    public static readonly Color Idle = Color.FromArgb(55, 65, 81);
    public static readonly Color Granted = Color.FromArgb(21, 128, 61);
    public static readonly Color Warning = Color.FromArgb(180, 83, 9);
    public static readonly Color Denied = Color.FromArgb(185, 28, 28);
    public static readonly Color AlternateDay = Color.FromArgb(239, 246, 255);

    public static readonly Font Base = new("Segoe UI", 10f);
    public static readonly Font Bold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font Heading = new("Segoe UI Semibold", 16f);
    public static readonly Font SubHeading = new("Segoe UI Semibold", 12f);

    public static void ApplyForm(Form form)
    {
        form.Font = Base;
        form.BackColor = Background;
        form.ForeColor = Text;
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.StartPosition = FormStartPosition.CenterScreen;
    }

    public static void StylePrimary(Button b)
    {
        b.BackColor = Primary;
        b.ForeColor = OnPrimary;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.Font = Bold;
        b.Cursor = Cursors.Hand;
    }

    public static void StyleSecondary(Button b)
    {
        b.BackColor = Surface;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        b.Cursor = Cursors.Hand;
    }

    public static void StyleGrid(DataGridView g)
    {
        g.AutoGenerateColumns = false;
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.RowHeadersVisible = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.MultiSelect = false;
        g.BackgroundColor = Surface;
        g.BorderStyle = BorderStyle.None;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(226, 232, 240);
        g.ColumnHeadersDefaultCellStyle.Font = Bold;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
        g.DefaultCellStyle.SelectionForeColor = Text;
    }

    /// <summary>
    /// Grey hint text shown while a single-line TextBox is empty. .NET Framework
    /// has no TextBox.PlaceholderText, so this asks the Windows edit control
    /// directly (EM_SETCUEBANNER; needs Application.EnableVisualStyles()).
    /// </summary>
    public static void SetPlaceholder(TextBox box, string text)
    {
        void Apply() => SendMessage(box.Handle, EmSetCueBanner, (IntPtr)1, text);
        if (box.IsHandleCreated)
            Apply();
        box.HandleCreated += (_, _) => Apply();
    }

    private const int EmSetCueBanner = 0x1501;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    public static DataGridViewTextBoxColumn Column(string property, string header, float weight = 100, string? format = null) => new()
    {
        DataPropertyName = property,
        HeaderText = header,
        FillWeight = weight,
        DefaultCellStyle = { Format = format ?? "" },
        SortMode = DataGridViewColumnSortMode.NotSortable,
    };
}
