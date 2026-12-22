using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FitTrack.Helpers;
using FitTrack.Services;
using System.Threading.Tasks;
using FitTrack.Data;

namespace FitTrack
{
    public partial class MainForm : Form
    {
        // Sidebar & session controls
        private Panel pnlSidebar;
        private Label lblUserName;
        private Label lblUserRole;
        private Button btnNavDashboard;
        private Button btnNavMembers;
        private Button btnNavPackages;
        private Button btnNavAttendance;
        private Button btnNavTurnstile;
        private Button btnNavAiPlan;
        private Button btnLogout;

        // Header & quick actions
        private Label lblPreviewBadge;
        private Label lblDateBadge;
        private Button btnRefresh;
        private Button btnQuickTurnstile;
        private Button btnQuickAiPlan;
        private Button btnQuickAddMember;

        // KPI labels (matching DashboardAnalytics naming exactly)
        private Label lblActiveMembers;
        private Label lblExpiringSoon;
        private Label lblTodayCheckIns;
        private Label lblLiveCapacity;
        private Label lblExpiredMembers;
        private Label lblActiveRevenue;

        // Workspace grids & status
        private SplitContainer splitWorkspace;
        private DataGridView dgvExpiringMembers;
        private DataGridView dgvPackageDistribution;
        private Label lblStatusMessage;
        private Label lblSessionInfo;

        public MainForm()
        {
            InitializeComponent();
            UiTheme.ApplyForm(this);
            BuildLayout();
            ApplySessionState();

            Shown += MainForm_Shown;
            Load += MainForm_Load;
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            await LoadDashboardDataAsync();
        }

        private async Task LoadDashboardDataAsync()
        {
            if (btnRefresh != null) btnRefresh.Enabled = false;
            lblStatusMessage.Text = "Connecting to FitTrackDB (LocalDB)...";

            try
            {
                bool isConnected = await DatabaseHelper.Instance.TestConnectionAsync();
                if (!isConnected)
                {
                    SetBadgeState("Database Offline", UiTheme.Danger, UiTheme.WarningRowBackground);
                    lblStatusMessage.Text = "Could not connect to FitTrackDB (LocalDB). Check App.config and SQL Server LocalDB.";
                    MessageBox.Show(
                        "Could not connect to FitTrackDB (LocalDB). Please verify that LocalDB is running and FitTrackDB has been created.",
                        "Database Connection Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                var analytics = new DashboardAnalytics();
                var kpi = await analytics.GetDashboardKpisAsync(7);
                var expiringTable = await analytics.GetExpiringMembersListAsync(7);
                var packagesTable = await analytics.GetPackageDistributionAsync();

                UpdateKpis(
                    kpi.TotalActiveMembers,
                    kpi.ExpiringSoonMembers,
                    kpi.TodayCheckIns,
                    kpi.ActiveFacilityEstimate,
                    kpi.ExpiredMembers,
                    kpi.ActiveSubscriptionsRevenue);

                dgvExpiringMembers.AutoGenerateColumns = false;
                dgvExpiringMembers.DataSource = expiringTable;
                dgvExpiringMembers.ClearSelection();
                dgvExpiringMembers.CurrentCell = null;

                dgvPackageDistribution.AutoGenerateColumns = false;
                dgvPackageDistribution.DataSource = packagesTable;
                dgvPackageDistribution.ClearSelection();
                dgvPackageDistribution.CurrentCell = null;

                SetBadgeState("Live Database", UiTheme.Success, Color.FromArgb(220, 252, 231));
                string staffSuffix = (Session.CurrentUser != null && !Session.IsAdmin)
                    ? " | Staff mode (Packages disabled)"
                    : string.Empty;
                lblStatusMessage.Text =
                    $"Live data loaded from FitTrackDB — Updated {DateTime.Now:HH:mm:ss}{staffSuffix}";
            }
            catch (Exception ex)
            {
                SetBadgeState("Database Error", UiTheme.Danger, UiTheme.WarningRowBackground);
                lblStatusMessage.Text = "Failed to load dashboard data from FitTrackDB.";
                MessageBox.Show(
                    $"Failed to load dashboard data:\n{ex.Message}",
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                if (btnRefresh != null) btnRefresh.Enabled = true;
            }
        }

        private void SetBadgeState(string text, Color foreColor, Color backColor)
        {
            if (lblPreviewBadge == null) return;
            lblPreviewBadge.Text = text;
            lblPreviewBadge.ForeColor = foreColor;
            lblPreviewBadge.BackColor = backColor;
        }


        private void MainForm_Shown(object sender, EventArgs e)
        {
            ApplySafeSplitRatio();
            if (dgvExpiringMembers != null) { dgvExpiringMembers.ClearSelection(); dgvExpiringMembers.CurrentCell = null; }
            if (dgvPackageDistribution != null) { dgvPackageDistribution.ClearSelection(); dgvPackageDistribution.CurrentCell = null; }
        }

        private void BuildLayout()
        {
            // Root workspace panel fills right side; sidebar docks to left.
            // WinForms docks in reverse order of Controls.Add, so add Fill first.
            TableLayoutPanel tlpContentRoot = BuildContentArea();
            pnlSidebar = BuildSidebar();

            Controls.Add(tlpContentRoot);
            Controls.Add(pnlSidebar);
        }

        private Panel BuildSidebar()
        {
            Panel sidebar = new Panel
            {
                Name = "pnlSidebar",
                Dock = DockStyle.Left,
                Width = 225,
                BackColor = UiTheme.SidebarBackground,
                Padding = new Padding(12, 16, 12, 14)
            };

            // Brand header
            Panel pnlBrand = new Panel
            {
                Name = "pnlBrand",
                Dock = DockStyle.Top,
                Height = 68,
                Padding = new Padding(4, 2, 0, 12)
            };

            Panel pnlBrandAccent = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = UiTheme.Primary,
                Margin = new Padding(0, 0, 10, 0)
            };

            Panel pnlBrandText = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 0, 0, 0)
            };

            Label lblBrandSub = new Label
            {
                Name = "lblBrandSub",
                Text = "Gym Management System",
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.SidebarMutedText,
                Dock = DockStyle.Top,
                Height = 18
            };

            Label lblBrand = new Label
            {
                Name = "lblBrand",
                Text = "FitTrack",
                Font = UiTheme.FontBrand,
                ForeColor = UiTheme.OnPrimary,
                Dock = DockStyle.Top,
                Height = 30
            };

            pnlBrandText.Controls.Add(lblBrandSub);
            pnlBrandText.Controls.Add(lblBrand);
            pnlBrand.Controls.Add(pnlBrandText);
            pnlBrand.Controls.Add(pnlBrandAccent);

            // Navigation button table
            TableLayoutPanel tlpNav = new TableLayoutPanel
            {
                Name = "tlpNav",
                Dock = DockStyle.Top,
                ColumnCount = 1,
                RowCount = 6,
                Height = 290,
                Padding = new Padding(0, 12, 0, 0)
            };
            tlpNav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < 6; i++)
            {
                tlpNav.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
            }

            btnNavDashboard = CreateNavButton("btnNavDashboard", "Dashboard", true, "dashboard");
            btnNavMembers = CreateNavButton("btnNavMembers", "Members", false, "members");
            btnNavPackages = CreateNavButton("btnNavPackages", "Packages", false, "packages");
            btnNavAttendance = CreateNavButton("btnNavAttendance", "Attendance", false, "attendance");
            btnNavTurnstile = CreateNavButton("btnNavTurnstile", "Turnstile", false, "turnstile");
            btnNavAiPlan = CreateNavButton("btnNavAiPlan", "AI Workout Plan", false, "ai-plan");

            tlpNav.Controls.Add(btnNavDashboard, 0, 0);
            tlpNav.Controls.Add(btnNavMembers, 0, 1);
            tlpNav.Controls.Add(btnNavPackages, 0, 2);
            tlpNav.Controls.Add(btnNavAttendance, 0, 3);
            tlpNav.Controls.Add(btnNavTurnstile, 0, 4);
            tlpNav.Controls.Add(btnNavAiPlan, 0, 5);

            // User session footer pinned to bottom
            Panel pnlFooter = new Panel
            {
                Name = "pnlUserFooter",
                Dock = DockStyle.Bottom,
                Height = 104,
                Padding = new Padding(0, 8, 0, 0)
            };

            Panel pnlDivider = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = UiTheme.SidebarDivider
            };

            Panel pnlUserText = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                Padding = new Padding(4, 8, 4, 0)
            };

            lblUserRole = new Label
            {
                Name = "lblUserRole",
                Text = "Admin Account",
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.SidebarMutedText,
                Dock = DockStyle.Top,
                Height = 16
            };

            lblUserName = new Label
            {
                Name = "lblUserName",
                Text = "admin",
                Font = UiTheme.FontButton,
                ForeColor = UiTheme.OnPrimary,
                Dock = DockStyle.Top,
                Height = 20
            };

            pnlUserText.Controls.Add(lblUserRole);
            pnlUserText.Controls.Add(lblUserName);

            btnLogout = new Button
            {
                Name = "btnLogout",
                Text = "Log Out",
                Dock = DockStyle.Bottom,
                Height = UiTheme.StandardButtonHeight,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = UiTheme.SidebarText,
                Font = UiTheme.FontButton,
                Cursor = Cursors.Hand
            };
            btnLogout.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            btnLogout.FlatAppearance.BorderSize = 1;
            btnLogout.FlatAppearance.MouseOverBackColor = UiTheme.Danger;
            btnLogout.Click += BtnLogout_Click;

            pnlFooter.Controls.Add(btnLogout);
            pnlFooter.Controls.Add(pnlUserText);
            pnlFooter.Controls.Add(pnlDivider);

            // Reverse docking order: Bottom, then lower Top, then upper Top
            sidebar.Controls.Add(pnlFooter);
            sidebar.Controls.Add(tlpNav);
            sidebar.Controls.Add(pnlBrand);

            return sidebar;
        }

        private Button CreateNavButton(string name, string text, bool isActive, string moduleKey)
        {
            Button button = new Button
            {
                Name = name,
                Text = text,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 0, 2),
                Tag = moduleKey
            };
            UiTheme.StyleNavButton(button, isActive);
            button.Click += BtnNav_Click;
            return button;
        }

        private TableLayoutPanel BuildContentArea()
        {
            TableLayoutPanel root = new TableLayoutPanel
            {
                Name = "tlpContentRoot",
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Background,
                Padding = new Padding(UiTheme.FormPadding, 14, UiTheme.FormPadding, 10),
                ColumnCount = 1,
                RowCount = 5
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));  // Header
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 122f)); // KPI cards
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));  // Quick actions
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Split tables
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));  // Status bar

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildKpiRow(), 0, 1);
            root.Controls.Add(BuildQuickActionsBar(), 0, 2);
            root.Controls.Add(BuildWorkspaceSplit(), 0, 3);
            root.Controls.Add(BuildStatusBar(), 0, 4);

            return root;
        }

        private TableLayoutPanel BuildHeader()
        {
            TableLayoutPanel header = new TableLayoutPanel
            {
                Name = "tlpHeader",
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 4)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            Panel pnlTitles = new Panel { Dock = DockStyle.Fill };
            Label lblSubtitle = new Label
            {
                Name = "lblPageSubtitle",
                Text = "Daily facility summary, expiring alerts, and quick module access",
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 18
            };
            Label lblTitle = new Label
            {
                Name = "lblPageTitle",
                Text = "Dashboard Overview",
                Font = UiTheme.FontPageTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 32
            };
            pnlTitles.Controls.Add(lblSubtitle);
            pnlTitles.Controls.Add(lblTitle);

            FlowLayoutPanel flpRight = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 6, 0, 0)
            };

            lblDateBadge = new Label
            {
                Name = "lblDateBadge",
                Text = DateTime.Now.ToString("ddd, dd MMM yyyy", CultureInfo.InvariantCulture),
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 9, 10, 0)
            };

            btnRefresh = new Button
            {
                Name = "btnRefresh",
                Text = "Refresh",
                Size = new Size(88, 32),
                Margin = new Padding(0, 2, 0, 0)
            };
            UiTheme.StyleSecondaryButton(btnRefresh);
            btnRefresh.Click += BtnRefresh_Click;

            flpRight.Controls.Add(lblDateBadge);
            flpRight.Controls.Add(btnRefresh);

            header.Controls.Add(pnlTitles, 0, 0);
            header.Controls.Add(flpRight, 1, 0);

            return header;
        }

        private TableLayoutPanel BuildKpiRow()
        {
            TableLayoutPanel kpis = new TableLayoutPanel
            {
                Name = "tlpKpiCards",
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 2, 0, 6)
            };
            for (int i = 0; i < 4; i++)
            {
                kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            }
            kpis.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            Panel cardActive = CreateKpiCard(
                "pnlCardActive", "Active Members", "Valid subscriptions",
                "lblActiveMembers", UiTheme.Success, out lblActiveMembers);

            Panel cardExpiring = CreateKpiCard(
                "pnlCardExpiring", "Expiring Soon", "Within next 7 days",
                "lblExpiringSoon", UiTheme.Warning, out lblExpiringSoon);

            Panel cardCheckIns = CreateKpiCard(
                "pnlCardCheckIns", "Today's Check-Ins", "Turnstile entries today",
                "lblTodayCheckIns", UiTheme.Info, out lblTodayCheckIns);

            Panel cardCapacity = CreateKpiCard(
                "pnlCardCapacity", "Live Facility", "Unique in last 2 hours",
                "lblLiveCapacity", UiTheme.Primary, out lblLiveCapacity);

            cardActive.Margin = new Padding(0, 2, 8, 2);
            cardExpiring.Margin = new Padding(4, 2, 6, 2);
            cardCheckIns.Margin = new Padding(6, 2, 4, 2);
            cardCapacity.Margin = new Padding(8, 2, 0, 2);

            kpis.Controls.Add(cardActive, 0, 0);
            kpis.Controls.Add(cardExpiring, 1, 0);
            kpis.Controls.Add(cardCheckIns, 2, 0);
            kpis.Controls.Add(cardCapacity, 3, 0);

            return kpis;
        }

        private Panel CreateKpiCard(
            string panelName,
            string title,
            string subtitle,
            string valueLabelName,
            Color accentColor,
            out Label valueLabel)
        {
            Panel card = UiTheme.CreateCardPanel();
            card.Name = panelName;
            card.Dock = DockStyle.Fill;

            Panel pnlAccent = new Panel
            {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = accentColor
            };

            Panel pnlInner = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(UiTheme.CardPadding, 10, UiTheme.CardPadding, 10)
            };

            valueLabel = new Label
            {
                Name = valueLabelName,
                Text = "0",
                Font = UiTheme.FontKpiValue,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblSub = new Label
            {
                Text = subtitle,
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.TextSecondary,
                Dock = DockStyle.Bottom,
                Height = 18
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = UiTheme.FontButton,
                ForeColor = UiTheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 20
            };

            // Add Fill first, then Bottom, then Top
            pnlInner.Controls.Add(valueLabel);
            pnlInner.Controls.Add(lblSub);
            pnlInner.Controls.Add(lblTitle);

            card.Controls.Add(pnlInner);
            card.Controls.Add(pnlAccent);

            return card;
        }

        private Panel BuildQuickActionsBar()
        {
            Panel card = UiTheme.CreateCardPanel();
            card.Name = "pnlQuickActions";
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 2, 0, 8);

            TableLayoutPanel bar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(12, 6, 12, 6)
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            FlowLayoutPanel flpActions = new FlowLayoutPanel
            {
                Name = "flpQuickActions",
                Dock = DockStyle.Fill,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight
            };

            Label lblQuick = new Label
            {
                Text = "Quick Actions:",
                Font = UiTheme.FontButton,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Margin = new Padding(0, 9, 10, 0)
            };

            btnQuickTurnstile = new Button
            {
                Name = "btnQuickTurnstile",
                Text = "Open Turnstile",
                Size = new Size(122, 34),
                Margin = new Padding(0, 1, 8, 0),
                Tag = "turnstile"
            };
            UiTheme.StylePrimaryButton(btnQuickTurnstile);
            btnQuickTurnstile.Click += BtnNav_Click;

            btnQuickAiPlan = new Button
            {
                Name = "btnQuickAiPlan",
                Text = "AI Workout Plan",
                Size = new Size(130, 34),
                Margin = new Padding(0, 1, 8, 0),
                Tag = "ai-plan"
            };
            UiTheme.StyleSecondaryButton(btnQuickAiPlan);
            btnQuickAiPlan.Click += BtnNav_Click;

            btnQuickAddMember = new Button
            {
                Name = "btnQuickAddMember",
                Text = "Members",
                Size = new Size(96, 34),
                Margin = new Padding(0, 1, 0, 0),
                Tag = "members"
            };
            UiTheme.StyleSecondaryButton(btnQuickAddMember);
            btnQuickAddMember.Click += BtnNav_Click;

            flpActions.Controls.Add(lblQuick);
            flpActions.Controls.Add(btnQuickTurnstile);
            flpActions.Controls.Add(btnQuickAiPlan);
            flpActions.Controls.Add(btnQuickAddMember);

            lblPreviewBadge = new Label
            {
                Name = "lblPreviewBadge",
                Text = "Sample Preview Data",
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.PrimaryHover,
                BackColor = UiTheme.GridSelectionBackground,
                AutoSize = true,
                Padding = new Padding(8, 4, 8, 4),
                Anchor = AnchorStyles.Right,
                Margin = new Padding(8, 0, 0, 0)
            };

            bar.Controls.Add(flpActions, 0, 0);
            bar.Controls.Add(lblPreviewBadge, 1, 0);
            card.Controls.Add(bar);

            return card;
        }

        private SplitContainer BuildWorkspaceSplit()
        {
            splitWorkspace = new SplitContainer
            {
                Name = "splitWorkspace",
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 10,
                BackColor = UiTheme.Background,
                Margin = new Padding(0, 0, 0, 4)
            };

            // Left Card: Expiring Memberships (matches DashboardAnalytics.GetExpiringMembersListAsync)
            Panel cardExpiring = UiTheme.CreateCardPanel();
            cardExpiring.Name = "pnlExpiringCard";
            cardExpiring.Dock = DockStyle.Fill;
            cardExpiring.Padding = new Padding(12, 8, 12, 12);

            Panel pnlExpiringHeader = BuildCardHeader(
                "Expiring Memberships (Next 7 Days)", "Action Needed", UiTheme.Warning, UiTheme.WarningRowBackground);

            dgvExpiringMembers = new DataGridView
            {
                Name = "dgvExpiringMembers",
                Dock = DockStyle.Fill
            };
            UiTheme.StyleGrid(dgvExpiringMembers);
            dgvExpiringMembers.Columns.Add(CreateColumn("colMemberId", "MemberID", "ID", 46f, null, DataGridViewContentAlignment.MiddleCenter));
            dgvExpiringMembers.Columns.Add(CreateColumn("colFullName", "FullName", "Full Name", 97f, null, DataGridViewContentAlignment.MiddleLeft));
            dgvExpiringMembers.Columns.Add(CreateColumn("colPhone", "PhoneNumber", "Phone", 115f, null, DataGridViewContentAlignment.MiddleLeft));
            dgvExpiringMembers.Columns.Add(CreateColumn("colPackage", "PackageName", "Package", 125f, null, DataGridViewContentAlignment.MiddleLeft));
            dgvExpiringMembers.Columns.Add(CreateColumn("colEndDate", "EndDate", "End Date", 102f, "dd MMM yyyy", DataGridViewContentAlignment.MiddleCenter));
            dgvExpiringMembers.Columns.Add(CreateColumn("colDaysRemaining", "DaysRemaining", "Days Left", 74f, null, DataGridViewContentAlignment.MiddleCenter));
            dgvExpiringMembers.Columns["colDaysRemaining"].MinimumWidth = 68;
            dgvExpiringMembers.Columns["colMemberId"].MinimumWidth = 48;
            dgvExpiringMembers.Columns["colPhone"].MinimumWidth = 115;
            dgvExpiringMembers.Columns["colPackage"].MinimumWidth = 125;
            dgvExpiringMembers.Columns["colEndDate"].MinimumWidth = 98;

            dgvExpiringMembers.CellFormatting += DgvExpiringMembers_CellFormatting;

            cardExpiring.Controls.Add(dgvExpiringMembers);
            cardExpiring.Controls.Add(pnlExpiringHeader);

            // Right Card: Package Distribution (matches DashboardAnalytics.GetPackageDistributionAsync)
            Panel cardPackages = UiTheme.CreateCardPanel();
            cardPackages.Name = "pnlPackagesCard";
            cardPackages.Dock = DockStyle.Fill;
            cardPackages.Padding = new Padding(12, 8, 12, 12);

            Panel pnlPackagesHeader = BuildCardHeader(
                "Package Distribution", "Active", UiTheme.PrimaryHover, UiTheme.GridSelectionBackground);

            dgvPackageDistribution = new DataGridView
            {
                Name = "dgvPackageDistribution",
                Dock = DockStyle.Fill
            };
            UiTheme.StyleGrid(dgvPackageDistribution);
            dgvPackageDistribution.Columns.Add(CreateColumn("colDistPackage", "PackageName", "Package", 115f, null, DataGridViewContentAlignment.MiddleLeft));
            dgvPackageDistribution.Columns.Add(CreateColumn("colDistCount", "ActiveMemberCount", "Active", 52f, null, DataGridViewContentAlignment.MiddleCenter));
            dgvPackageDistribution.Columns.Add(CreateColumn("colDistValue", "TotalValue", "Value (TRY)", 85f, "N0", DataGridViewContentAlignment.MiddleRight));

            // Secondary metrics footer (Expired & Active Subscriptions Value)
            Panel pnlSummaryFooter = new Panel
            {
                Name = "pnlSummaryFooter",
                Dock = DockStyle.Bottom,
                Height = 56,
                Padding = new Padding(6, 8, 6, 2),
                BackColor = UiTheme.Background
            };

            lblActiveRevenue = new Label
            {
                Name = "lblActiveRevenue",
                Text = "Active Subscriptions Value: 0 TRY",
                Font = UiTheme.FontButton,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 20
            };

            lblExpiredMembers = new Label
            {
                Name = "lblExpiredMembers",
                Text = "Expired Active Accounts: 0",
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.Danger,
                Dock = DockStyle.Top,
                Height = 18
            };

            pnlSummaryFooter.Controls.Add(lblExpiredMembers);
            pnlSummaryFooter.Controls.Add(lblActiveRevenue);

            cardPackages.Controls.Add(dgvPackageDistribution);
            cardPackages.Controls.Add(pnlSummaryFooter);
            cardPackages.Controls.Add(pnlPackagesHeader);

            splitWorkspace.Panel1.Controls.Add(cardExpiring);
            splitWorkspace.Panel2.Controls.Add(cardPackages);

            return splitWorkspace;
        }

        private Panel BuildCardHeader(string title, string badgeText, Color badgeFore, Color badgeBack)
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                Padding = new Padding(0, 2, 0, 8)
            };

            Label lblBadge = new Label
            {
                Text = badgeText,
                Font = UiTheme.FontCaption,
                ForeColor = badgeFore,
                BackColor = badgeBack,
                AutoSize = true,
                Padding = new Padding(7, 3, 7, 3),
                Dock = DockStyle.Right,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = UiTheme.FontSectionTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblBadge);

            return header;
        }

        private DataGridViewTextBoxColumn CreateColumn(
            string name,
            string dataProperty,
            string headerText,
            float weight,
            string format,
            DataGridViewContentAlignment align)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn
            {
                Name = name,
                DataPropertyName = dataProperty,
                HeaderText = headerText,
                FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable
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

        private Panel BuildStatusBar()
        {
            Panel status = new Panel
            {
                Name = "pnlStatusBar",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 0)
            };

            Panel topLine = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = UiTheme.Border
            };

            lblSessionInfo = new Label
            {
                Name = "lblSessionInfo",
                Text = "FitTrack v1.0",
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Dock = DockStyle.Right,
                Padding = new Padding(0, 6, 0, 0)
            };

            lblStatusMessage = new Label
            {
                Name = "lblStatusMessage",
                Text = "Ready — Displaying sample preview data until database integration is completed.",
                Font = UiTheme.FontCaption,
                ForeColor = UiTheme.TextSecondary,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 6, 0, 0)
            };

            status.Controls.Add(lblStatusMessage);
            status.Controls.Add(lblSessionInfo);
            status.Controls.Add(topLine);

            return status;
        }

        private void ApplySafeSplitRatio()
        {
            if (splitWorkspace == null || splitWorkspace.Width < 500)
                return;

            try
            {
                splitWorkspace.Panel1MinSize = 240;
                splitWorkspace.Panel2MinSize = 190;
                int desired = (int)(splitWorkspace.Width * 0.63);
                int max = splitWorkspace.Width - splitWorkspace.Panel2MinSize - splitWorkspace.SplitterWidth;
                if (desired < splitWorkspace.Panel1MinSize) desired = splitWorkspace.Panel1MinSize;
                if (desired > max) desired = max;
                splitWorkspace.SplitterDistance = desired;
            }
            catch (InvalidOperationException)
            {
                // Ignore transient layout sizing states during resize/minimize.
            }
        }

        private void ApplySessionState()
        {
            if (Session.CurrentUser != null)
            {
                lblUserName.Text = Session.CurrentUser.Username;
                lblUserRole.Text = Session.CurrentUser.Role + " Account";
                lblSessionInfo.Text = "Signed in: " + Session.CurrentUser.Username + " (" + Session.CurrentUser.Role + ")";

                // Role-based access example per README:
                if (!Session.IsAdmin)
                {
                    btnNavPackages.Enabled = false;
                    lblStatusMessage.Text = "Signed in as Staff — Package management requires Admin privileges.";
                }
            }
            else
            {
                lblUserName.Text = "preview";
                lblUserRole.Text = "Preview Session";
                lblSessionInfo.Text = "Preview session";
            }
        }

        public void UpdateKpis(
            int activeMembers,
            int expiringSoon,
            int todayCheckIns,
            int liveCapacity,
            int expiredMembers,
            decimal activeRevenue)
        {
            lblActiveMembers.Text = activeMembers.ToString("N0", CultureInfo.InvariantCulture);
            lblExpiringSoon.Text = expiringSoon.ToString("N0", CultureInfo.InvariantCulture);
            lblTodayCheckIns.Text = todayCheckIns.ToString("N0", CultureInfo.InvariantCulture);
            lblLiveCapacity.Text = liveCapacity.ToString("N0", CultureInfo.InvariantCulture);
            lblExpiredMembers.Text = "Expired Active Accounts: " + expiredMembers.ToString("N0", CultureInfo.InvariantCulture);
            lblActiveRevenue.Text = "Active Subscriptions Value: " + activeRevenue.ToString("N0", CultureInfo.InvariantCulture) + " TRY";
        }

        private void LoadPreviewData()
        {
            UpdateKpis(142, 6, 64, 23, 5, 198400m);

            DataTable expiring = new DataTable();
            expiring.Columns.Add("MemberID", typeof(int));
            expiring.Columns.Add("FullName", typeof(string));
            expiring.Columns.Add("PhoneNumber", typeof(string));
            expiring.Columns.Add("PackageName", typeof(string));
            expiring.Columns.Add("EndDate", typeof(DateTime));
            expiring.Columns.Add("DaysRemaining", typeof(int));

            DateTime today = DateTime.Today;
            expiring.Rows.Add(104, "Deniz Kaya", "0532 555 0104", "Monthly Standard", today.AddDays(1), 1);
            expiring.Rows.Add(118, "Emre Yilmaz", "0533 555 0118", "Quarterly Plus", today.AddDays(2), 2);
            expiring.Rows.Add(125, "Selin Demir", "0542 555 0125", "Student Monthly", today.AddDays(3), 3);
            expiring.Rows.Add(131, "Burak Aydin", "0555 555 0131", "Monthly Standard", today.AddDays(5), 5);
            expiring.Rows.Add(139, "Melis Arslan", "0530 555 0139", "Quarterly Plus", today.AddDays(6), 6);
            expiring.Rows.Add(147, "Can Ozturk", "0544 555 0147", "Annual VIP", today.AddDays(7), 7);

            dgvExpiringMembers.DataSource = expiring;

            DataTable packages = new DataTable();
            packages.Columns.Add("PackageName", typeof(string));
            packages.Columns.Add("ActiveMemberCount", typeof(int));
            packages.Columns.Add("TotalValue", typeof(decimal));

            packages.Rows.Add("Monthly Standard", 58, 69600m);
            packages.Rows.Add("Quarterly Plus", 41, 61500m);
            packages.Rows.Add("Student Monthly", 29, 25300m);
            packages.Rows.Add("Annual VIP", 14, 42000m);

            dgvPackageDistribution.DataSource = packages;
        }

        private void DgvExpiringMembers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            DataGridViewRow row = dgvExpiringMembers.Rows[e.RowIndex];
            object val = row.Cells["colDaysRemaining"].Value;
            int days;
            if (val == null || !int.TryParse(val.ToString(), out days))
                return;

            if (days <= 2)
            {
                e.CellStyle.BackColor = UiTheme.DangerRowBackground;
                e.CellStyle.ForeColor = UiTheme.Danger;
            }
            else if (days <= 5)
            {
                e.CellStyle.BackColor = UiTheme.WarningRowBackground;
                e.CellStyle.ForeColor = UiTheme.Warning;
            }
        }

        private void BtnNav_Click(object sender, EventArgs e)
        {
            Control source = sender as Control;
            string key = source != null && source.Tag != null ? source.Tag.ToString() : "dashboard";

            if (key == "dashboard")
            {
                lblStatusMessage.Text = "Dashboard overview is active.";
                return;
            }

            string title;
            string details;

            // INTEGRATION HOOKS (for team members during merge):
            switch (key)
            {
                case "members":
                    using (var form = new FitTrack.Forms.MemberForm())
                        form.ShowDialog(this);
                    return;
                case "packages":
                    if (!Session.IsAdmin) return;
                    using (var form = new FitTrack.Forms.PackageForm())
                        form.ShowDialog(this);
                    return;
                case "attendance":
                    OpenAttendanceLog();
                    return;
                case "turnstile":
                    OpenModuleWindow("Turnstile Check-In", s => new FitTrack.App.TurnstileForm(s));
                    return;
                case "ai-plan":
                    OpenModuleWindow("AI Workout Plan", s => new FitTrack.App.AiPlanForm(s));
                    return;
                default:
                    title = "Module";
                    details = "This module is pending integration.";
                    break;
            }

            lblStatusMessage.Text = title + " selected — awaiting module integration.";
            MessageBox.Show(this, details, title + " (Pending Integration)", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Mert Can's AI & turnstile module (src/FitTrack.App). One AppServices
        // is shared by both windows; it reads the "FitTrackDB" connection string
        // and FITTRACK_GEMINI_API_KEY (if not set, plans use offline templates).
        private FitTrack.App.AppServices moduleServices;

        /// <summary>
        /// Opens a module window owned by MainForm (so it closes on log out).
        /// If that window is already open, it is brought to the front instead.
        /// </summary>
        private void OpenModuleWindow<T>(string title, Func<FitTrack.App.AppServices, T> create) where T : Form
        {
            foreach (Form open in OwnedForms)
            {
                if (open is T && !open.IsDisposed)
                {
                    if (open.WindowState == FormWindowState.Minimized)
                        open.WindowState = FormWindowState.Normal;
                    open.Activate();
                    lblStatusMessage.Text = title + " window is already open.";
                    return;
                }
            }

            try
            {
                if (moduleServices == null)
                    moduleServices = FitTrack.App.AppServices.Create(false, FitTrack.App.AppServices.ConnectionString());

                create(moduleServices).Show(this);
                lblStatusMessage.Text = title + " opened. " + moduleServices.DataStatus + ".";
            }
            catch (Exception ex)
            {
                lblStatusMessage.Text = title + " could not be opened.";
                MessageBox.Show(this, title + " could not be opened:\n" + ex.Message, title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            lblDateBadge.Text = DateTime.Now.ToString("ddd, dd MMM yyyy", CultureInfo.InvariantCulture);

            await LoadDashboardDataAsync();

        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            DialogResult answer = MessageBox.Show(
                this,
                "Are you sure you want to log out?",
                "Confirm Log Out",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer == DialogResult.Yes)
            {
                // Close first: an open window (e.g. Attendance Log with unsaved
                // changes) may cancel the close. End the session only if MainForm
                // really closed, so the user is never left on a form with no session.
                Close();
                if (IsDisposed || !Visible)
                    Session.Logout();
            }
        }
        private void OpenAttendanceLog()
        {
            foreach (Form open in OwnedForms)
            {
                if (open is AttendanceLogForm && !open.IsDisposed)
                {
                    if (open.WindowState == FormWindowState.Minimized)
                        open.WindowState = FormWindowState.Normal;
                    open.Activate();
                    lblStatusMessage.Text = "Attendance Log window is already open.";
                    return;
                }
            }

            new AttendanceLogForm().Show(this);
            lblStatusMessage.Text = "Attendance Log opened.";
        }
    }
}


