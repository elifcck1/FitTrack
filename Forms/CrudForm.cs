using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using FitTrack.Helpers;

namespace FitTrack.Forms
{
    internal abstract class CrudForm : Form
    {
        protected readonly DataGridView Grid = new DataGridView();
        protected readonly TableLayoutPanel Fields = new TableLayoutPanel();
        protected int? SelectedId;
        private readonly Button save = new Button();
        private readonly Button delete = new Button();
        private readonly Button add = new Button();

        protected CrudForm(string title)
        {
            Text = title;
            Size = new Size(960, 660);
            MinimumSize = new Size(760, 540);
            StartPosition = FormStartPosition.CenterParent;
            UiTheme.ApplyForm(this);
            StartPosition = FormStartPosition.CenterParent;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 4
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);
            root.Controls.Add(new Label { Text = title, Font = UiTheme.FontPageTitle, AutoSize = true, Margin = new Padding(0, 0, 0, 12) }, 0, 0);
            Grid.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(Grid);
            Grid.AutoGenerateColumns = true;
            Grid.CellClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0) SelectRow(e.RowIndex);
            };
            Grid.KeyUp += delegate(object sender, KeyEventArgs e)
            {
                if ((e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) && Grid.CurrentRow != null)
                    SelectRow(Grid.CurrentRow.Index);
            };
            root.Controls.Add(Grid, 0, 1);
            Fields.Dock = DockStyle.Fill;
            Fields.AutoSize = true;
            Fields.ColumnCount = 4;
            Fields.Padding = new Padding(0, 10, 0, 4);
            Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            root.Controls.Add(Fields, 0, 2);
            var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            add.Text = "New";
            save.Text = "Save";
            delete.Text = "Delete";
            var refresh = new Button { Text = "Refresh" };
            foreach (Button button in new[] { add, save, delete, refresh })
            {
                button.Size = new Size(90, UiTheme.StandardButtonHeight);
                UiTheme.StyleSecondaryButton(button);
                actions.Controls.Add(button);
            }
            UiTheme.StylePrimaryButton(save);
            add.Click += delegate { NewEntry(); };
            save.Click += delegate { Run(SaveEntry); };
            delete.Click += delegate
            {
                if (SelectedId.HasValue && MessageBox.Show(this, DeletePrompt, "Confirm", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) == DialogResult.Yes) Run(DeleteEntry);
            };
            refresh.Click += delegate { Run(Reload); };
            actions.Controls.Add(new Label { AutoSize = true, Text = "" });
            root.Controls.Add(actions, 0, 3);
            Load += delegate { Run(Reload); };
        }

        protected virtual string DeletePrompt { get { return "Delete the selected record?"; } }

        protected void AddField(string label, Control control, int row, int pair)
        {
            Fields.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, pair * 2, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(3, 5, 12, 5);
            Fields.Controls.Add(control, pair * 2 + 1, row);
        }

        protected void Bind(DataTable table, string idColumn)
        {
            Grid.DataSource = table;
            if (Grid.Columns.Contains(idColumn)) Grid.Columns[idColumn].Visible = false;
            NewEntry();
        }

        private void SelectRow(int index)
        {
            if (index < 0 || index >= Grid.Rows.Count) return;
            var row = Grid.Rows[index].DataBoundItem as DataRowView;
            if (row == null) return;
            ReadEntry(row);
            delete.Enabled = SelectedId.HasValue;
        }

        protected void NewEntry()
        {
            SelectedId = null;
            Grid.ClearSelection();
            Grid.CurrentCell = null;
            ClearEntry();
            delete.Enabled = false;
        }

        protected void Run(Action action)
        {
            try { action(); }
            catch (SqlException ex)
            {
                string message = ex.Number == 547
                    ? "This record is referenced by another record and cannot be deleted."
                    : ex.Number == 2601 || ex.Number == 2627
                        ? "A record with this value already exists. Check the phone number."
                        : "Check the database connection and try again.";
                MessageBox.Show(this, message, "Operation failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception)
            {
                MessageBox.Show(this, "The operation could not be completed.", "Operation failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected void Warn(string message)
        {
            MessageBox.Show(this, message, "Check input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        protected abstract void Reload();
        protected abstract void ReadEntry(DataRowView row);
        protected abstract void ClearEntry();
        protected abstract void SaveEntry();
        protected abstract void DeleteEntry();
    }
}
