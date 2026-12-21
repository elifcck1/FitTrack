# AI & turnstile module

Owner: Mert Can Asal (AI & Hardware Turnstile Dev.)

This module covers two parts of FitTrack:

- **Turnstile check-in terminal:** a member types a Member ID or phone number. The app checks the membership right away and writes a timestamped row to `Attendance`, or shows why entry is refused.
- **AI regimen generator:** the app sends the member's physical metrics and goal to the Google Gemini REST API and gets back a structured weekly workout plan. The plan is saved to `MemberPlans`. If Gemini can't be used, the offline template library makes the plan instead.

## Projects

| Path | What it is |
|---|---|
| `src/FitTrack.Core` | Class library (.NET Framework 4.8). Turnstile rules, Gemini client, offline templates and the ADO.NET repositories. Contains no UI code. |
| `src/FitTrack.App` | WinForms (.NET Framework 4.8). `TurnstileForm`, `AiPlanForm` and `AppServices` (public, for the main app), plus a small `LauncherForm` for running the module on its own. |
| `tests/FitTrack.Core.Tests` | xUnit tests: unit tests that need no database, network or API key, plus LocalDB integration tests. |
| `src/FitTrack.Data` | Esma's database layer (`DatabaseHelper`, `DashboardAnalytics`, entity models), added unchanged. .NET Framework 4.8, C# 7.3. |
| `database/FitTrackDB_schema.sql` | Script copy of the team schema in Esma's `FitTrackDB.mdf` (same tables, columns, keys and indexes). Creates `FitTrackDB` with empty tables. |
| `database/FitTrackDB_sample_data.sql` | Esma's sample data, exported from her `FitTrackDB.mdf`. Dates are relative to the day the script runs, so the turnstile cases stay the same. |

Open `FitTrack.slnx` (Elif's solution; it now also lists these projects). All projects target .NET Framework 4.8, like `FitTrack.csproj`. Needs a Visual Studio version that opens `.slnx` files (Visual Studio 2026, or a recent Visual Studio 2022) with the ".NET desktop development" workload.

The projects use no NuGet packages: everything comes with .NET Framework (`System.Data.SqlClient`, `System.Net.Http`, `JavaScriptSerializer` for JSON). This matters because an old-style project such as `FitTrack.csproj` does not copy a referenced library's NuGet DLLs, which would fail at run time. FitTrack.Core and FitTrack.App use C# 12 (`<LangVersion>12.0</LangVersion>`; `Polyfills.cs` makes records compile for .NET Framework). The rest of the team's code stays at the C# 7.3 default.

## Running it

1. **Database.** Run `database/FitTrackDB_schema.sql`, then `database/FitTrackDB_sample_data.sql`, against `(localdb)\MSSQLLocalDB`. In Visual Studio, use SQL Server Object Explorer, then New Query. From a terminal:
   `sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i database\FitTrackDB_schema.sql,database\FitTrackDB_sample_data.sql`
   The connection string is in `src/FitTrack.App/App.config` under the name `FitTrackDB`.
2. **Gemini key (optional).** Create a key at https://aistudio.google.com/apikey. Use a project without billing so the app stays on the free tier. Run `setx FITTRACK_GEMINI_API_KEY "<key>"`, then restart Visual Studio. The key is read only from this environment variable. It is never stored in the repository or in App.config. Without a key, the AI form uses the offline templates and says so on screen. The variable is not called `GEMINI_API_KEY` on purpose: other tools read that name, and a machine-wide FitTrack key would replace their key.
3. Set `FitTrack.App` as the startup project to run the module on its own. Add `--demo` (Project properties, then Debug, then Command line arguments) to use in-memory sample data without LocalDB. If the database can't be reached, the app offers demo mode itself.

Esma's sample members (from `FitTrackDB_sample_data.sql`):

| ID | Phone | Result |
|---|---|---|
| 1 | 0500 111 22 33 | Granted |
| 2 | 0500 222 33 44 | Granted, ends in 5 days (amber) |
| 3 | 0500 333 44 55 | Granted, ends in 3 days (amber) |
| 4 | 0500 444 55 66 | Granted |
| 5 | 0500 555 66 77 | Denied: expired |
| 6 | 0500 666 77 88 | Denied: inactive |

Demo mode (`--demo`) uses its own in-memory members instead, including a "not started yet" member and two members sharing one phone number.

## Turnstile rules (`CheckInService`)

- **Input** (`CheckInInputParser`): 1 to 9 digits is a Member ID. A Turkish mobile number in the form `5XX…`, `05XX…`, `905XX…` or `+90 5XX…` is a phone number. Spaces, `-` and `()` are allowed. Anything else is refused before the database is queried.
- **Entry:** the member must exist, must be the only match for the phone number (the schema keeps phone numbers unique, but two different spellings of one number would still match twice), must have `IsActive = 1`, and today must fall between `StartDate` and `EndDate` (inclusive).
- **Double scan:** a second scan within 5 minutes opens the gate but writes no duplicate `Attendance` row.
- **Expiry warning:** a member whose membership ends within 7 days is let in on an amber screen with a warning.
- **Errors:** a database error keeps the gate closed and shows "call staff".

## AI regimen (`RegimenService`)

- `GeminiRegimenGenerator` sends `POST models/{model}:generateContent` with `HttpClient`, using async/await. It asks for `responseMimeType: application/json` with a `responseSchema`, so the answer parses straight into `WorkoutPlan` with `System.Text.Json`.
- **Privacy:** only age, gender, height, weight, goal, level, days per week, session length and limitations are sent. The member's name, phone number and ID are never sent.
- **Key handling:** the key goes in the `x-goog-api-key` header, not in the URL. Error messages are checked so that they never contain the key.
- **Failure handling:** a server error (5xx, e.g. 503 "high demand") is retried once after 2 s. A timeout (30 s, set in App.config), rate limit (429), refused key or project, network error, blocked answer or malformed plan all fall back to `OfflineTemplateLibrary`. The UI shows the reason.
- **Storage:** `MemberPlans.PlanDetails` holds the plan as JSON (`PlanJson`). `FitnessGoal` holds the goal's display name. Plans saved as plain text by other modules (as in the team's sample data) are listed with source "Text" and shown as text.
- **Model:** set in App.config (`GeminiModel`, default `gemini-3.1-flash-lite`). Chosen on 2026-12-21: `gemini-3.8-flash` was overloaded that day (503 "high demand" or no answer within 30 s), while `gemini-3.1-flash-lite` returned a valid plan in about 5 s. It is also cheaper. For more detailed plans, set `GeminiModel` to `gemini-3.8-flash` when it is not overloaded.

## Integration notes for the team

- **Main navigation (Elif):** three steps, all in `FitTrack.csproj` (tested on 2026-12-21 with a copy of `FitTrack.csproj` and Visual Studio's MSBuild):
  1. Solution Explorer > FitTrack > Add > Project Reference > tick `FitTrack.App` and `FitTrack.Core`.
  2. Add the connection string to FitTrack's `App.config`, inside `<configuration>`:
     ```xml
     <connectionStrings>
       <add name="FitTrackDB" connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=FitTrackDB;Integrated Security=True" providerName="System.Data.SqlClient" />
     </connectionStrings>
     ```
     Optional `appSettings` keys: `GeminiModel`, `GeminiTimeoutSeconds`, `TurnstileGates` (see `src/FitTrack.App/App.config`).
  3. Open the forms from the dashboard (C# 7.3 is fine):
     ```csharp
     using FitTrack.App;

     // once, e.g. after login:
     var services = AppServices.Create(false, AppServices.ConnectionString());
     // menu buttons:
     new TurnstileForm(services).Show(this);
     new AiPlanForm(services).Show(this);
     ```
  `LauncherForm` and `FitTrack.App/Program.cs` are only for running the module on its own.
- **Database (Esma):** checked on 2026-12-21 against a copy of Esma's `FitTrackDB.mdf` and her sample data. All table and column names match, and turnstile and AI screens work on her data. The app also connects with her exact connection string (`AttachDbFilename=|DataDirectory|\FitTrackDB.mdf`). Gate names are limited to 30 characters because `Attendance.TurnstileGate` is `NVARCHAR(30)`. The SQL lives behind `ITurnstileRepository` and `IPlanRepository` in `FitTrack.Core/Data`, so the two `Sql*Repository` classes can be switched to her `DatabaseHelper` without changing the forms. Both her helper and this module use `System.Data.SqlClient` from .NET Framework.
- **Phone format (İlayda):** any format the registration form saves works, because the turnstile compares the last 10 digits.
- **Colours (Zeynep):** all colours and fonts are in `src/FitTrack.App/Theme.cs`.

## Tests

```
dotnet test tests/FitTrack.Core.Tests/FitTrack.Core.Tests.csproj
```
or Test > Run All Tests in Visual Studio. The tests run on .NET Framework 4.8.

The tests call Gemini through a fake `HttpMessageHandler` with a fake key, so they never read `FITTRACK_GEMINI_API_KEY` and never use the network.

`SqlRepositoryIntegrationTests` checks the real ADO.NET code against LocalDB. Each run creates a temporary `FitTrackDB_Test_…` database from `FitTrackDB_schema.sql` and drops it afterwards, so `FitTrackDB` itself is never touched. On a machine without LocalDB these tests are skipped, not failed.

`SampleDataScriptTests` loads `FitTrackDB_sample_data.sql` into such a temporary database and checks the turnstile results in the table above.
