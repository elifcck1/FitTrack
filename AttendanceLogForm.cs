using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using FitTrack.Data;
using FitTrack.Helpers;

namespace FitTrack
{
    /// <summary>
    /// Member Directory (editable grid) and Attendance Log (read-only explorer).
    /// Opened from MainForm > Attendance. The UI is built in code (no Designer file),
    /// like MainForm. All SQL is parameterized and goes through DatabaseHelper.
    /// Written in C# 7.3 for .NET Framework 4.8.
    /// </summary>
    public class AttendanceLogForm : Form
    {
        // Member Directory tab
        private TextBox txtMemberSearch;
        private DataGridView dgvMembers;
        private Label lblMemberStatus;
        private DataTable membersTable;
        private readonly BindingSource membersSource = new BindingSource();

        // Attendance Log tab
        private TextBox txtAttendanceSearch;
        private DataGridView dgvAttendance;
        private Label lblAttendanceStatus;
        private readonly BindingSource attendanceSource = new BindingSource();

        public AttendanceLogForm()
        {
            Text = "FitTrack - Member Directory & Attendance Log";
            UiTheme.ApplyForm(this);
            ClientSize = new Size(1000, 600);
            MinimumSize = new Size(780, 460);

            TabControl tabs = new TabControl
            {
                Name = "tabMain",
                Dock = DockStyle.Fill
            };
            tabs.TabPages.Add(BuildMembersTab());
            tabs.TabPages.Add(BuildAttendanceTab());
            Controls.Add(tabs);

            Load += AttendanceLogForm_Load;
        }

        private void AttendanceLogForm_Load(object sender, EventArgs e)
        {
            LoadMembers();
            LoadAttendance();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (dgvMembers != null)
            {
                dgvMembers.EndEdit();
                membersSource.EndEdit();
            }

            if (HasPendingMemberChanges())
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "You have unsaved changes in the Member Directory. Close without saving?",
                    "Unsaved changes",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer == DialogResult.No)
                {
                    e.Cancel = true;
                }
            }

            base.OnFormClosing(e);
        }

        // =====================================================================
        // Layout
        // =====================================================================

        private TabPage BuildMembersTab()
        {
            TabPage page = CreatePage("Member Directory");
            TableLayoutPanel layout = CreateTabLayout();

            txtMemberSearch = new TextBox
            {
                Name = "txtMemberSearch",
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0, 0, 8, 0)
            };
            txtMemberSearch.TextChanged += TxtMemberSearch_TextChanged;

            Button btnReload = new Button
            {
                Name = "btnReloadMembers",
                Text = "Reload",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 8, 4)
            };
            UiTheme.StyleSecondaryButton(btnReload);
            btnReload.Click += BtnReloadMembers_Click;

            Button btnSave = new Button
            {
                Name = "btnSaveMembers",
                Text = "Save Changes",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 4)
            };
            UiTheme.StylePrimaryButton(btnSave);
            btnSave.Click += BtnSaveMembers_Click;

            TableLayoutPanel toolbar = CreateToolbar(4);
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 98f));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));
            toolbar.Controls.Add(CreateSearchLabel("Search (name, phone, package):"), 0, 0);
            toolbar.Controls.Add(txtMemberSearch, 1, 0);
            toolbar.Controls.Add(btnReload, 2, 0);
            toolbar.Controls.Add(btnSave, 3, 0);

            dgvMembers = new DataGridView { Name = "dgvMembers", Dock = DockStyle.Fill };
            UiTheme.StyleGrid(dgvMembers);
            dgvMembers.ReadOnly = false; // StyleGrid makes grids read-only; this one is editable.
            dgvMembers.Columns.Add(CreateTextColumn("colMemberId", "MemberID", "ID", 40f, null, DataGridViewContentAlignment.MiddleCenter, true));
            dgvMembers.Columns.Add(CreateTextColumn("colFullName", "FullName", "Full Name", 120f, null, DataGridViewContentAlignment.MiddleLeft, false));
            dgvMembers.Columns.Add(CreateTextColumn("colPhone", "PhoneNumber", "Phone", 90f, null, DataGridViewContentAlignment.MiddleLeft, false));
            dgvMembers.Columns.Add(CreateTextColumn("colPackage", "PackageName", "Package", 100f, null, DataGridViewContentAlignment.MiddleLeft, true));
            dgvMembers.Columns.Add(CreateTextColumn("colStartDate", "StartDate", "Start Date", 80f, "yyyy-MM-dd", DataGridViewContentAlignment.MiddleCenter, false));
            dgvMembers.Columns.Add(CreateTextColumn("colEndDate", "EndDate", "End Date", 80f, "yyyy-MM-dd", DataGridViewContentAlignment.MiddleCenter, false));
            dgvMembers.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colActive",
                DataPropertyName = "IsActive",
                HeaderText = "Active",
                FillWeight = 45f
            });
            dgvMembers.CellFormatting += DgvMembers_CellFormatting;
            dgvMembers.DataError += DgvMembers_DataError;
            dgvMembers.DataSource = membersSource;

            lblMemberStatus = CreateStatusLabel("lblMemberStatus");

            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(dgvMembers, 0, 1);
            layout.Controls.Add(lblMemberStatus, 0, 2);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildAttendanceTab()
        {
            TabPage page = CreatePage("Attendance Log");
            TableLayoutPanel layout = CreateTabLayout();

            txtAttendanceSearch = new TextBox
            {
                Name = "txtAttendanceSearch",
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0, 0, 8, 0)
            };
            txtAttendanceSearch.TextChanged += TxtAttendanceSearch_TextChanged;

            Button btnRefresh = new Button
            {
                Name = "btnRefreshAttendance",
                Text = "Refresh",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 4)
            };
            UiTheme.StyleSecondaryButton(btnRefresh);
            btnRefresh.Click += BtnRefreshAttendance_Click;

            TableLayoutPanel toolbar = CreateToolbar(3);
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 98f));
            toolbar.Controls.Add(CreateSearchLabel("Search (name, phone, gate):"), 0, 0);
            toolbar.Controls.Add(txtAttendanceSearch, 1, 0);
            toolbar.Controls.Add(btnRefresh, 2, 0);

            dgvAttendance = new DataGridView { Name = "dgvAttendance", Dock = DockStyle.Fill };
            UiTheme.StyleGrid(dgvAttendance); // read-only grid
            dgvAttendance.Columns.Add(CreateTextColumn("colLogId", "AttendanceID", "Log ID", 45f, null, DataGridViewContentAlignment.MiddleCenter, true));
            dgvAttendance.Columns.Add(CreateTextColumn("colLogName", "FullName", "Member", 120f, null, DataGridViewContentAlignment.MiddleLeft, true));
            dgvAttendance.Columns.Add(CreateTextColumn("colLogPhone", "PhoneNumber", "Phone", 90f, null, DataGridViewContentAlignment.MiddleLeft, true));
            dgvAttendance.Columns.Add(CreateTextColumn("colLogTime", "CheckInTime", "Check-In Time", 110f, "yyyy-MM-dd HH:mm", DataGridViewContentAlignment.MiddleCenter, true));
            dgvAttendance.Columns.Add(CreateTextColumn("colLogGate", "TurnstileGate", "Gate", 120f, null, DataGridViewContentAlignment.MiddleLeft, true));
            dgvAttendance.Columns.Add(CreateTextColumn("colLogEnd", "EndDate", "Membership End", 90f, "yyyy-MM-dd", DataGridViewContentAlignment.MiddleCenter, true));
            dgvAttendance.CellFormatting += DgvAttendance_CellFormatting;
            dgvAttendance.DataSource = attendanceSource;

            lblAttendanceStatus = CreateStatusLabel("lblAttendanceStatus");

            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(dgvAttendance, 0, 1);
            layout.Controls.Add(lblAttendanceStatus, 0, 2);
            page.Controls.Add(layout);
            return page;
        }

        private static TabPage CreatePage(string title)
        {
            return new TabPage(title)
            {
                BackColor = UiTheme.Background,
                UseVisualStyleBackColor = false,
                Padding = new Padding(UiTheme.FormPadding)
            };
        }

        private static TableLayoutPanel CreateTabLayout()
        {
            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = UiTheme.Background
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));  // toolbar
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // grid
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));  // status
            return layout;
        }

        private static TableLayoutPanel CreateToolbar(int columns)
        {
            TableLayoutPanel toolbar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = columns,
                RowCount = 1,
                Margin = new Padding(0)
            };
            toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            return toolbar;
        }

        private static Label CreateSearchLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = UiTheme.FontButton,
                ForeColor = UiTheme.TextPrimary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 10, 0)
            };
        }

        private static Label CreateStatusLabel(string name)
        {
            return new Label
            {
                Name = name,
                Dock = DockStyle.Fill,
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private static DataGridViewTextBoxColumn CreateTextColumn(
            string name,
            string dataProperty,
            string headerText,
            float weight,
            string format,
            DataGridViewContentAlignment align,
            bool readOnly)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn
            {
                Name = name,
                DataPropertyName = dataProperty,
                HeaderText = headerText,
                FillWeight = weight,
                ReadOnly = readOnly
            };
            col.DefaultCellStyle.Alignment = align;
            col.HeaderCell.Style.Alignment = align;
            if (!string.IsNullOrEmpty(format))
            {
                col.DefaultCellStyle.Format = format;
                col.DefaultCellStyle.FormatProvider = CultureInfo.InvariantCulture;
            }
            return col;
        }

        // =====================================================================
        // Member Directory (two-way binding: grid <-> DataTable <-> database)
        // =====================================================================

        private void LoadMembers()
        {
            try
            {
                const string sql =
                    "SELECT m.MemberID, m.FullName, m.PhoneNumber, p.PackageName, " +
                    "       m.StartDate, m.EndDate, m.IsActive " +
                    "FROM dbo.Members m " +
                    "INNER JOIN dbo.Packages p ON p.PackageID = m.PackageID " +
                    "ORDER BY m.FullName";

                membersTable = DatabaseHelper.Instance.ExecuteQuery(sql);
                membersSource.DataSource = membersTable;
                ApplyMemberFilter();
            }
            catch (Exception ex)
            {
                lblMemberStatus.Text = "Members could not be loaded.";
                MessageBox.Show(this, "Members could not be loaded:\n" + ex.Message,
                    "Member Directory", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool HasPendingMemberChanges()
        {
            return membersTable != null && membersTable.GetChanges() != null;
        }

        private void BtnReloadMembers_Click(object sender, EventArgs e)
        {
            dgvMembers.EndEdit();
            membersSource.EndEdit();

            if (HasPendingMemberChanges())
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "Reloading will discard your unsaved changes. Continue?",
                    "Reload members",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (answer == DialogResult.No)
                {
                    return;
                }
            }

            LoadMembers();
        }

        // Real-time incremental search: runs on every keystroke. BindingSource.Filter is
        // used (not a new SQL query) so that unsaved edits in the grid are not lost.
        private void TxtMemberSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyMemberFilter();
        }

        private void ApplyMemberFilter()
        {
            string term = EscapeRowFilter(txtMemberSearch.Text.Trim());
            if (term.Length == 0)
            {
                membersSource.Filter = null;
            }
            else
            {
                membersSource.Filter =
                    "FullName LIKE '%" + term + "%' OR " +
                    "PhoneNumber LIKE '%" + term + "%' OR " +
                    "PackageName LIKE '%" + term + "%'";
            }
            lblMemberStatus.Text = membersSource.Count + " member(s) shown.";
        }

        private void BtnSaveMembers_Click(object sender, EventArgs e)
        {
            dgvMembers.EndEdit();
            membersSource.EndEdit();

            if (membersTable == null)
            {
                lblMemberStatus.Text = "Members are not loaded. Press Reload first.";
                return;
            }

            List<DataRow> modified = new List<DataRow>();
            foreach (DataRow row in membersTable.Rows)
            {
                if (row.RowState == DataRowState.Modified)
                {
                    modified.Add(row);
                }
            }

            if (modified.Count == 0)
            {
                lblMemberStatus.Text = "No changes to save.";
                return;
            }

            // Validate everything first so nothing is half-saved because of a typo.
            foreach (DataRow row in modified)
            {
                string error = ValidateMemberRow(row);
                if (error != null)
                {
                    MessageBox.Show(this, error, "Cannot save", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            int saved = 0;
            foreach (DataRow row in modified)
            {
                string name = Convert.ToString(row["FullName"]).Trim();
                string phone = Convert.ToString(row["PhoneNumber"]).Trim();
                DateTime startDate = Convert.ToDateTime(row["StartDate"]).Date;
                DateTime endDate = Convert.ToDateTime(row["EndDate"]).Date;
                bool isActive = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);
                int memberId = Convert.ToInt32(row["MemberID"]);

                try
                {
                    DatabaseHelper.Instance.ExecuteNonQuery(
                        "UPDATE dbo.Members SET FullName = @name, PhoneNumber = @phone, " +
                        "StartDate = @start, EndDate = @end, IsActive = @active " +
                        "WHERE MemberID = @id",
                        Param("@name", SqlDbType.NVarChar, name),
                        Param("@phone", SqlDbType.NVarChar, phone),
                        Param("@start", SqlDbType.Date, startDate),
                        Param("@end", SqlDbType.Date, endDate),
                        Param("@active", SqlDbType.Bit, isActive),
                        Param("@id", SqlDbType.Int, memberId));

                    row["FullName"] = name;
                    row["PhoneNumber"] = phone;
                    row.AcceptChanges();
                    saved++;
                }
                catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                {
                    MessageBox.Show(this,
                        "The phone number \"" + phone + "\" already belongs to another member (Member #" + memberId + ").",
                        "Cannot save", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    lblMemberStatus.Text = saved + " member(s) saved before the error.";
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Member #" + memberId + " could not be saved:\n" + ex.Message,
                        "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    lblMemberStatus.Text = saved + " member(s) saved before the error.";
                    return;
                }
            }

            dgvMembers.Invalidate();
            lblMemberStatus.Text = saved + " member(s) saved.";
        }

        private static string ValidateMemberRow(DataRow row)
        {
            string id = Convert.ToString(row["MemberID"]);
            string name = row["FullName"] == DBNull.Value ? "" : Convert.ToString(row["FullName"]).Trim();
            string phone = row["PhoneNumber"] == DBNull.Value ? "" : Convert.ToString(row["PhoneNumber"]).Trim();

            if (name.Length == 0 || name.Length > 100)
                return "Full name is required (max 100 characters). Member #" + id + ".";
            if (phone.Length == 0 || phone.Length > 20)
                return "Phone number is required (max 20 characters). Member #" + id + ".";
            // The turnstile finds members by the last 10 digits of their phone number.
            if (CountDigits(phone) < 10)
                return "Phone number must contain at least 10 digits. Member #" + id + ".";
            if (row["StartDate"] == DBNull.Value || row["EndDate"] == DBNull.Value)
                return "Start and end dates are required. Member #" + id + ".";
            if (Convert.ToDateTime(row["EndDate"]) < Convert.ToDateTime(row["StartDate"]))
                return "End date cannot be before the start date. Member #" + id + ".";

            return null;
        }

        private void DgvMembers_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
            MessageBox.Show(this,
                "Invalid value. Dates must look like 2026-12-31. Press Esc to cancel the edit.",
                "Invalid value", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Conditional formatting: expired memberships are shown in red.
        private void DgvMembers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0)
                return;
            ApplyExpiredStyle(dgvMembers, e.RowIndex);
        }

        // =====================================================================
        // Attendance Log (read-only; search runs as a parameterized SQL query)
        // =====================================================================

        private void LoadAttendance()
        {
            try
            {
                const string sql =
                    "SELECT a.AttendanceID, m.FullName, m.PhoneNumber, a.CheckInTime, " +
                    "       a.TurnstileGate, m.EndDate " +
                    "FROM dbo.Attendance a " +
                    "INNER JOIN dbo.Members m ON m.MemberID = a.MemberID " +
                    "WHERE m.FullName LIKE @search " +
                    "   OR m.PhoneNumber LIKE @search " +
                    "   OR a.TurnstileGate LIKE @search " +
                    "ORDER BY a.CheckInTime DESC";

                string term = EscapeSqlLike(txtAttendanceSearch.Text.Trim());
                DataTable table = DatabaseHelper.Instance.ExecuteQuery(
                    sql, new SqlParameter("@search", "%" + term + "%"));

                attendanceSource.DataSource = table;
                lblAttendanceStatus.Text = table.Rows.Count + " record(s) shown.";
            }
            catch (Exception ex)
            {
                lblAttendanceStatus.Text = "Attendance log could not be loaded.";
                MessageBox.Show(this, "Attendance log could not be loaded:\n" + ex.Message,
                    "Attendance Log", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TxtAttendanceSearch_TextChanged(object sender, EventArgs e)
        {
            LoadAttendance();
        }

        private void BtnRefreshAttendance_Click(object sender, EventArgs e)
        {
            LoadAttendance();
        }

        private void DgvAttendance_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0)
                return;
            ApplyExpiredStyle(dgvAttendance, e.RowIndex);
        }

        // =====================================================================
        // Shared helpers
        // =====================================================================

        private static void ApplyExpiredStyle(DataGridView grid, int rowIndex)
        {
            DataGridViewRow row = grid.Rows[rowIndex];
            DataRowView view = row.DataBoundItem as DataRowView;
            if (view == null)
                return;

            object value = view["EndDate"];
            bool expired = value != DBNull.Value && Convert.ToDateTime(value).Date < DateTime.Today;

            Color back = expired ? UiTheme.DangerRowBackground : Color.Empty;
            Color fore = expired ? UiTheme.Danger : Color.Empty;

            if (row.DefaultCellStyle.BackColor != back)
                row.DefaultCellStyle.BackColor = back;
            if (row.DefaultCellStyle.ForeColor != fore)
                row.DefaultCellStyle.ForeColor = fore;
        }

        private static int CountDigits(string text)
        {
            int count = 0;
            foreach (char c in text)
            {
                if (c >= '0' && c <= '9')
                    count++;
            }
            return count;
        }

        private static SqlParameter Param(string name, SqlDbType type, object value)
        {
            return new SqlParameter(name, type) { Value = value };
        }

        // Escapes text for use inside a DataView/BindingSource filter expression.
        private static string EscapeRowFilter(string text)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in text)
            {
                switch (c)
                {
                    case '\'':
                        sb.Append("''");
                        break;
                    case '[':
                    case ']':
                    case '*':
                    case '%':
                        sb.Append('[').Append(c).Append(']');
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        // Escapes the wildcard characters of SQL LIKE so user text is matched literally.
        private static string EscapeSqlLike(string text)
        {
            return text.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }
    }
}