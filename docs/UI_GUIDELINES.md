# FitTrack — Master UI/UX Guidelines

This guide defines the shared visual system for all Windows Forms screens in **FitTrack** (BMI3144 Visual Programming). All visible UI text, labels, buttons, headers, and messages must be in **English**.

## 1. Color Palette (Hex & RGB)

| Token | Hex | RGB | Usage |
| :--- | :--- | :--- | :--- |
| `SidebarBackground` | `#1E293B` | `30, 41, 59` | Left navigation sidebar background |
| `SidebarHover` | `#334155` | `51, 65, 85` | Inactive navigation button hover & divider |
| `SidebarText` | `#E2E8F0` | `226, 232, 240` | Inactive navigation button text |
| `SidebarMutedText` | `#94A3B8` | `148, 163, 184` | Brand subtitle & account role label |
| `Primary` | `#0D9488` | `13, 148, 136` | Primary action buttons, active nav item, brand accent |
| `PrimaryHover` | `#0F766E` | `15, 118, 110` | Primary button hover & active highlight |
| `OnPrimary` | `#FFFFFF` | `255, 255, 255` | Text on primary/dark surfaces |
| `Background` | `#F8FAFC` | `248, 250, 252` | Main form background canvas |
| `Surface` | `#FFFFFF` | `255, 255, 255` | Cards, grids, input panels |
| `Border` | `#E2E8F0` | `226, 232, 240` | Card borders & horizontal grid dividers |
| `TextPrimary` | `#0F172A` | `15, 23, 42` | Titles, KPI values, body copy |
| `TextSecondary` | `#64748B` | `100, 116, 139` | Subtitles, column hints, status bar |
| `Success` | `#16A34A` | `22, 163, 74` | Active members, turnstile granted |
| `Warning` | `#D97706` | `217, 119, 6` | Expiring soon (3–7 days) |
| `Danger` | `#DC2626` | `220, 38, 38` | Expired / urgent (<= 2 days), denied, logout hover |
| `Info` | `#2563EB` | `37, 99, 235` | Daily check-ins, neutral informational tags |
| `GridHeaderBackground` | `#F1F5F9` | `241, 245, 249` | `DataGridView` column headers |
| `GridSelectionBackground` | `#CCFBF1` | `204, 251, 241` | Selected row highlight & subtle badge fill |
| `WarningRowBackground` | `#FEF3C7` | `254, 243, 199` | Row tint for expiring memberships (3–5 days) |
| `DangerRowBackground` | `#FEE2E2` | `254, 226, 226` | Row tint for urgent memberships (<= 2 days) |

> **Note for `src/FitTrack.App/Theme.cs`:** To avoid cross-branch conflicts, `Helpers/UiTheme.cs` lives in the main `FitTrack` project (strict C# 7.3). Values above can be copied directly into `src/FitTrack.App/Theme.cs` (`Primary`, `Background`, `Surface`, `Text`, `MutedText`, `Granted`, `Warning`, `Denied`).

## 2. Typography (`Segoe UI`)

Only `FontStyle.Regular` and `FontStyle.Bold` are used so fonts render consistently across Windows machines:

| Style | Size | Weight | Usage |
| :--- | :---: | :---: | :--- |
| Brand | 15pt | Bold | Sidebar app title (`FitTrack`) |
| Page Title | 16pt | Bold | Form headers |
| KPI Value | 22pt | Bold | Dashboard metric figures |
| Section Title | 10pt | Bold | Card titles |
| Button / Nav | 9.5pt | Bold | Buttons, grid headers, nav items |
| Body / Grid | 9.5pt | Regular | Labels, text boxes, table rows |
| Caption / Hint | 8.5pt | Regular | Subtitles, badges, status bar |

## 3. Spacing, Sizing & Layout Rules

* **Form padding:** `16px` horizontal (`14px` top, `10px` bottom)
* **Card padding:** `14px` | **Button height:** `36px` standard (`32–34px` compact bars), `42–46px` sidebar nav rows
* **Minimum dashboard size:** `920 × 600` (default `1200 × 720`, `AutoScaleMode.Dpi`)
* **Responsive container hierarchy (`MainForm`):**
  1. Left docked sidebar (`pnlSidebar`, `225px` fixed width) with `TableLayoutPanel` (`tlpNav`) and bottom-docked user footer (`pnlUserFooter`).
  2. Right filled `TableLayoutPanel` (`tlpContentRoot`) with 5 rows: Header (`58px`), KPI cards (`122px`), Quick Actions (`58px`), Workspace (`100%`), Status Bar (`28px`).
  3. KPI row (`tlpKpiCards`): 4 equal `25%` columns (`lblActiveMembers`, `lblExpiringSoon`, `lblTodayCheckIns`, `lblLiveCapacity`).
  4. Workspace (`splitWorkspace`): vertical `SplitContainer` (~61% / 39%) holding `dgvExpiringMembers` and `dgvPackageDistribution`.

## 4. Control Naming Conventions

| Prefix | Control Type | Example |
| :--- | :--- | :--- |
| `...Form` | Form | `MainForm`, `LoginForm` |
| `pnl` | Panel | `pnlSidebar`, `pnlQuickActions` |
| `tlp` | TableLayoutPanel | `tlpContentRoot`, `tlpKpiCards` |
| `flp` | FlowLayoutPanel | `flpQuickActions` |
| `split` | SplitContainer | `splitWorkspace` |
| `btn` | Button | `btnNavTurnstile`, `btnNavAiPlan` |
| `lbl` | Label | `lblActiveMembers`, `lblLiveCapacity` |
| `dgv` | DataGridView | `dgvExpiringMembers` |
| `txt` | TextBox | `txtUsername`, `txtPassword` |

## 5. Module Integration Hooks

* **Auth & RBAC:** `MainForm` displays `Session.CurrentUser.Username` and `Role`, calls `Session.Logout()` on `Log Out`, and enforces `if (!Session.IsAdmin) btnNavPackages.Enabled = false;`.
* **Analytics (`DashboardAnalytics.cs`):** Bind `UpdateKpis(...)` and assign `DataSource` on `dgvExpiringMembers` and `dgvPackageDistribution`.
* **Turnstile & AI Workout Plan:** Sidebar buttons `btnNavTurnstile` and `btnNavAiPlan` (plus Quick Action buttons) contain ready integration hooks for `TurnstileForm` and `AiPlanForm`.
