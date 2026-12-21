using FitTrack.Core.Data;

namespace FitTrack.App;

internal static class Program
{
    /// <summary>
    /// Stand-alone launcher for the AI and turnstile module.
    /// Run with <c>--demo</c> to use in-memory sample data instead of LocalDB.
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show(e.Exception.Message, "FitTrack – unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);

        var demo = args.Any(a => string.Equals(a, "--demo", StringComparison.OrdinalIgnoreCase));
        var connectionString = AppServices.ConnectionString();

        if (!demo)
        {
            var ok = !string.IsNullOrWhiteSpace(connectionString)
                     && Task.Run(() => SqlPlanRepository.CanConnectAsync(connectionString!)).GetAwaiter().GetResult();
            if (!ok)
            {
                var answer = MessageBox.Show(
                    "FitTrackDB could not be reached on (localdb)\\MSSQLLocalDB, or its tables are missing.\n\n" +
                    "Create it with database/FitTrackDB_schema.sql and database/FitTrackDB_sample_data.sql.\n\n" +
                    "Start in demo mode with sample data instead?",
                    "FitTrack – database", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                    return;
                demo = true;
            }
        }

        Application.Run(new LauncherForm(AppServices.Create(demo, connectionString)));
    }
}
