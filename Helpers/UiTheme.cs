using System;
using System.Drawing;
using System.Windows.Forms;

namespace FitTrack.Helpers
{
    /// <summary>
    /// Master UI color palette, typography, spacing, and helper styles for FitTrack.
    /// Written in strict C# 7.3 for .NET Framework 4.8 compatibility.
    /// </summary>
    public static class UiTheme
    {
        // Sidebar & Navigation
        public static readonly Color SidebarBackground = Color.FromArgb(30, 41, 59);     // #1E293B
        public static readonly Color SidebarHover = Color.FromArgb(51, 65, 85);          // #334155
        public static readonly Color SidebarDivider = Color.FromArgb(51, 65, 85);        // #334155
        public static readonly Color SidebarText = Color.FromArgb(226, 232, 240);        // #E2E8F0
        public static readonly Color SidebarMutedText = Color.FromArgb(148, 163, 184);   // #94A3B8

        // Brand & Surface Colors
        public static readonly Color Primary = Color.FromArgb(13, 148, 136);             // #0D9488
        public static readonly Color PrimaryHover = Color.FromArgb(15, 118, 110);        // #0F766E
        public static readonly Color OnPrimary = Color.White;                            // #FFFFFF
        public static readonly Color Background = Color.FromArgb(248, 250, 252);         // #F8FAFC
        public static readonly Color Surface = Color.White;                              // #FFFFFF
        public static readonly Color Border = Color.FromArgb(226, 232, 240);             // #E2E8F0

        // Typography Colors
        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);           // #0F172A
        public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);      // #64748B

        // Semantic Status Colors
        public static readonly Color Success = Color.FromArgb(22, 163, 74);              // #16A34A
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);              // #D97706
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);               // #DC2626
        public static readonly Color Info = Color.FromArgb(37, 99, 235);                 // #2563EB

        // Grid & Highlight Tints
        public static readonly Color GridHeaderBackground = Color.FromArgb(241, 245, 249);    // #F1F5F9
        public static readonly Color GridSelectionBackground = Color.FromArgb(204, 251, 241); // #CCFBF1
        public static readonly Color WarningRowBackground = Color.FromArgb(254, 243, 199);    // #FEF3C7
        public static readonly Color DangerRowBackground = Color.FromArgb(254, 226, 226);     // #FEE2E2

        // Typography (Segoe UI Regular & Bold only for cross-system safety)
        public static readonly Font FontBrand = new Font("Segoe UI", 15f, FontStyle.Bold);
        public static readonly Font FontPageTitle = new Font("Segoe UI", 16f, FontStyle.Bold);
        public static readonly Font FontKpiValue = new Font("Segoe UI", 22f, FontStyle.Bold);
        public static readonly Font FontSectionTitle = new Font("Segoe UI", 10f, FontStyle.Bold);
        public static readonly Font FontButton = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font FontBody = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font FontCaption = new Font("Segoe UI", 8.5f, FontStyle.Regular);

        // Layout Metrics
        public const int FormPadding = 16;
        public const int CardPadding = 14;
        public const int StandardButtonHeight = 36;
        public const int NavButtonHeight = 42;

        public static void ApplyForm(Form form)
        {
            form.Font = FontBody;
            form.BackColor = Background;
            form.ForeColor = TextPrimary;
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.StartPosition = FormStartPosition.CenterScreen;
        }

        public static Panel CreateCardPanel()
        {
            Panel panel = new Panel
            {
                BackColor = Surface,
                BorderStyle = BorderStyle.None
            };
            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                ControlPaint.DrawBorder(
                    e.Graphics,
                    new Rectangle(0, 0, panel.Width, panel.Height),
                    Border,
                    ButtonBorderStyle.Solid);
            };
            panel.Resize += delegate(object sender, EventArgs e)
            {
                panel.Invalidate();
            };
            return panel;
        }

        public static void StylePrimaryButton(Button button)
        {
            button.BackColor = Primary;
            button.ForeColor = OnPrimary;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = PrimaryHover;
            button.Font = FontButton;
            button.Cursor = Cursors.Hand;
        }

        public static void StyleSecondaryButton(Button button)
        {
            button.BackColor = Surface;
            button.ForeColor = TextPrimary;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = GridHeaderBackground;
            button.Font = FontButton;
            button.Cursor = Cursors.Hand;
        }

        public static void StyleNavButton(Button button, bool isActive)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = isActive ? PrimaryHover : SidebarHover;
            button.BackColor = isActive ? Primary : SidebarBackground;
            button.ForeColor = isActive ? OnPrimary : SidebarText;
            button.Font = FontButton;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(12, 0, 8, 0);
            button.Cursor = Cursors.Hand;
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.AutoGenerateColumns = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.GridColor = Border;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = GridHeaderBackground;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextPrimary;
            grid.ColumnHeadersDefaultCellStyle.Font = FontButton;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = GridHeaderBackground;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 34;
            grid.DefaultCellStyle.Font = FontBody;
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.SelectionBackColor = GridSelectionBackground;
            grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Background;
            grid.RowTemplate.Height = 30;
        }
    }
}

