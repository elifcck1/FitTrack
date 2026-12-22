using System;
using System.Data;
using System.Windows.Forms;
using FitTrack.DataAccess;

namespace FitTrack.Forms
{
    internal sealed class MemberForm : CrudForm
    {
        private readonly MemberPackageStore store = new MemberPackageStore();
        private readonly TextBox name = new TextBox { MaxLength = 100 };
        private readonly TextBox phone = new TextBox { MaxLength = 20 };
        private readonly ComboBox package = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DateTimePicker start = new DateTimePicker { Format = DateTimePickerFormat.Short };
        private readonly DateTimePicker end = new DateTimePicker { Format = DateTimePickerFormat.Short };
        private readonly CheckBox active = new CheckBox { Text = "Active", Checked = true };

        public MemberForm() : base("Members")
        {
            AddField("Full name", name, 0, 0);
            AddField("Phone number", phone, 0, 1);
            AddField("Package", package, 1, 0);
            AddField("Start date", start, 1, 1);
            AddField("End date", end, 2, 0);
            AddField("Status", active, 2, 1);
        }

        protected override string DeletePrompt
        {
            get { return "Deactivate this member? Attendance and training history will be retained."; }
        }

        protected override void Reload()
        {
            DataTable packages = store.GetPackages();
            package.DisplayMember = "PackageName";
            package.ValueMember = "PackageID";
            package.DataSource = packages;
            Bind(store.GetMembers(), "MemberID");
            if (Grid.Columns.Contains("PackageID")) Grid.Columns["PackageID"].Visible = false;
            if (Grid.Columns.Contains("FullName")) Grid.Columns["FullName"].HeaderText = "Full name";
            if (Grid.Columns.Contains("PhoneNumber")) Grid.Columns["PhoneNumber"].HeaderText = "Phone number";
            if (Grid.Columns.Contains("PackageName")) Grid.Columns["PackageName"].HeaderText = "Package";
            if (Grid.Columns.Contains("StartDate")) Grid.Columns["StartDate"].HeaderText = "Start date";
            if (Grid.Columns.Contains("EndDate")) Grid.Columns["EndDate"].HeaderText = "End date";
            if (Grid.Columns.Contains("IsActive")) Grid.Columns["IsActive"].HeaderText = "Active";
        }

        protected override void ReadEntry(DataRowView row)
        {
            SelectedId = (int)row["MemberID"];
            name.Text = (string)row["FullName"];
            phone.Text = (string)row["PhoneNumber"];
            package.SelectedValue = row["PackageID"];
            start.Value = (DateTime)row["StartDate"];
            end.Value = (DateTime)row["EndDate"];
            active.Checked = (bool)row["IsActive"];
        }

        protected override void ClearEntry()
        {
            name.Clear();
            phone.Clear();
            if (package.Items.Count > 0) package.SelectedIndex = 0;
            start.Value = DateTime.Today;
            end.Value = DateTime.Today.AddDays(30);
            active.Checked = true;
        }

        protected override void SaveEntry()
        {
            string fullName = name.Text.Trim();
            string number = phone.Text.Trim();
            if (fullName.Length == 0) { Warn("Enter a full name."); return; }
            string normalizedPhone;
            if (!MemberInput.TryNormalizePhone(number, out normalizedPhone))
            {
                Warn("Enter a Turkish mobile number, such as 0532 123 45 67.");
                return;
            }
            if (package.SelectedValue == null || package.Items.Count == 0) { Warn("Select a package first."); return; }
            if (end.Value.Date < start.Value.Date) { Warn("End date must be on or after the start date."); return; }
            if (store.HasOtherMemberWithPhone(normalizedPhone, SelectedId))
            {
                Warn("Another member already uses this phone number.");
                return;
            }
            store.SaveMember(SelectedId, fullName, normalizedPhone, Convert.ToInt32(package.SelectedValue),
                start.Value, end.Value, active.Checked);
            Reload();
        }

        protected override void DeleteEntry()
        {
            if (!SelectedId.HasValue) return;
            store.DeleteMember(SelectedId.Value);
            Reload();
        }
    }
}
