using System;
using System.Data;
using System.Windows.Forms;
using FitTrack.DataAccess;

namespace FitTrack.Forms
{
    internal sealed class PackageForm : CrudForm
    {
        private readonly MemberPackageStore store = new MemberPackageStore();
        private readonly TextBox name = new TextBox { MaxLength = 100 };
        private readonly NumericUpDown days = new NumericUpDown { Minimum = 1, Maximum = 36500, Value = 30 };
        private readonly NumericUpDown price = new NumericUpDown
        {
            Minimum = 0, Maximum = 99999999.99M, DecimalPlaces = 2, ThousandsSeparator = true
        };

        public PackageForm() : base("Membership packages")
        {
            AddField("Package name", name, 0, 0);
            AddField("Duration (days)", days, 0, 1);
            AddField("Price", price, 1, 0);
        }

        protected override string DeletePrompt
        {
            get { return "Delete this package? Packages assigned to members cannot be deleted."; }
        }

        protected override void Reload()
        {
            Bind(store.GetPackages(), "PackageID");
            if (Grid.Columns.Contains("PackageName")) Grid.Columns["PackageName"].HeaderText = "Package name";
            if (Grid.Columns.Contains("DurationDays")) Grid.Columns["DurationDays"].HeaderText = "Duration (days)";
            if (Grid.Columns.Contains("Price")) Grid.Columns["Price"].DefaultCellStyle.Format = "N2";
        }

        protected override void ReadEntry(DataRowView row)
        {
            SelectedId = (int)row["PackageID"];
            name.Text = (string)row["PackageName"];
            days.Value = (int)row["DurationDays"];
            price.Value = (decimal)row["Price"];
        }

        protected override void ClearEntry()
        {
            name.Clear();
            days.Value = 30;
            price.Value = 0;
        }

        protected override void SaveEntry()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { Warn("Enter a package name."); return; }
            store.SavePackage(SelectedId, name.Text.Trim(), (int)days.Value, price.Value);
            Reload();
        }

        protected override void DeleteEntry()
        {
            if (!SelectedId.HasValue) return;
            store.DeletePackage(SelectedId.Value);
            Reload();
        }
    }
}
