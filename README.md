# FitTrack

Desktop-Based Fitness Center Member & Attendance Management System with AI-Assisted Regimen Generation.

BMI3144 Visual Programming term project, Bandırma Onyedi Eylül University, Computer Engineering (2026-2027 Fall).
Course instructor: Asst. Prof. Dr. Mehmet Sevi.

## Technology

- C# Windows Forms, **.NET Framework 4.8**
- SQL Server LocalDB (ADO.NET, parameterized queries)
- Google Gemini REST API (async `HttpClient`) for AI workout plans

## Getting started

1. Clone the repo and open `FitTrack.slnx` in Visual Studio.
2. Work on your own branch (`git checkout -b feature/<your-module>`). **No direct pushes to `master`**; open a pull request.
3. Connection string name: `FitTrackDB` (in `App.config`).
4. Default users (SHA256, uppercase HEX password hash):
   - `admin` / `Admin123` (Admin)
   - `staff` / `Staff123` (Staff)

## Database setup

In Visual Studio, open SQL Server Object Explorer, connect to `(localdb)\MSSQLLocalDB` and run these scripts in order:

1. `database/FitTrackDB_schema.sql`
2. `database/FitTrackDB_sample_data.sql`

Note: the sample users do not match the default users above yet.

## Auth / session

- `Session.CurrentUser`: the logged-in user
- `Session.IsAdmin`: true for the Admin role
- `Session.Logout()`: ends the session

For staff-restricted buttons use: `if (!Session.IsAdmin) button.Enabled = false;`

## Team and modules

| Member | Role | Module |
|---|---|---|
| Elif Çiçek (Team Leader) | Auth Architect | Repository, solution architecture, login and role-based access, session, module integration |
| Zeynep Özbudak | UI/UX & Layout | Main dashboard (`MainForm`), responsive layout, color palette and UI guidelines |
| Esma Arıcı | Database & Analytics | LocalDB schema (PK/FK), `DatabaseHelper`, KPI queries for dashboard cards |
| İlayda Bilgili | Core CRUD | Member registration/editing, package definitions, parameterized Insert/Update/Delete |
| Shehap Ali Al-gumaee | Data Binding & Search | Member directory, attendance log, DataGridView binding, live search, conditional formatting |
| Mert Can Asal | AI & Turnstile | Gemini API integration, regimen generation, turnstile check-in terminal |

## Status

| Module | Status |
|---|---|
| Login, session, AuthService | Done |
| Database layer and SQL scripts | Added; login connection pending |
| Turnstile and AI workout plan screens | Merged; waiting for main menu |
| MainForm integration | Waiting for Zeynep |
| Others | Each member updates their own row |
