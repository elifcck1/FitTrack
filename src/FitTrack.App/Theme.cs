using System.Runtime.InteropServices;

namespace FitTrack.App;

/// <summary>
/// Colors and fonts for the AI and turnstile screens, matched to the team
/// palette in Helpers/UiTheme.cs (see docs/UI_GUIDELINES.md, Zeynep). The
/// module cannot reference the root project, so the values are copied here;
/// change both files together.
/// </summary>
internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(248, 250, 252);   // #F8FAFC
    public static readonly Color Surface = Color.White;                         // #FFFFFF
    public static readonly Color Border = Color.FromArgb(226, 232, 240);       // #E2E8F0
    public static readonly Color Text = Color.FromArgb(15, 23, 42);            // #0F172A
    public static readonly Color MutedText = Color.FromArgb(100, 116, 139);    // #64748B
    public static readonly Color Primary = Color.FromArgb(13, 148, 136);       // #0D9488 teal
    public static readonly Color PrimaryHover = Color.FromArgb(15, 118, 110);  // #0F766E
    public static readonly Color OnPrimary = Color.White;

    // Turnstile result panel (large white text on these) and status text.
    public static readonly Color Idle = Color.FromArgb(30, 41, 59);            // #1E293B sidebar
    public static readonly Color Granted = Color.FromArgb(22, 163, 74);        // #16A34A success
    public static readonly Color Warning = Color.FromArgb(217, 119, 6);        // #D97706
    public static readonly Color Denied = Color.FromArgb(220, 38, 38);         // #DC2626 danger

    public static readonly Color GridHeader = Color.FromArgb(241, 245, 249);   // #F1F5F9
    public static readonly Color GridSelection = Color.FromArgb(204, 251, 241);// #CCFBF1
    public static readonly Color AlternateDay = Color.FromArgb(240, 253, 250); // #F0FDFA light teal

    // Segoe UI Regular and Bold only, as in the team guidelines.
    public static readonly Font Base = new("Segoe UI", 10f);
    public static readonly Font Bold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font Heading = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font SubHeading = new("Segoe UI", 12f, FontStyle.Bold);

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
        b.FlatAppearance.MouseOverBackColor = PrimaryHover;
        b.FlatAppearance.MouseDownBackColor = PrimaryHover;
        b.Font = Bold;
        b.Cursor = Cursors.Hand;
    }

    public static void StyleSecondary(Button b)
    {
        b.BackColor = Surface;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Border;
        b.FlatAppearance.MouseOverBackColor = GridHeader;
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
        g.GridColor = Border;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle.BackColor = GridHeader;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = GridHeader;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Text;
        g.ColumnHeadersDefaultCellStyle.Font = Bold;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        g.DefaultCellStyle.SelectionBackColor = GridSelection;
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
