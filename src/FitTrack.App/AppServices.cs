using System.Configuration;
using System.Globalization;
using FitTrack.Core.Ai;
using FitTrack.Core.Data;

namespace FitTrack.App;

/// <summary>
/// Wires the module together: repositories (LocalDB or demo data), the
/// Gemini generator (only if a key is set) and settings from App.config.
/// The team's main form creates one instance and passes it to
/// <see cref="TurnstileForm"/> and <see cref="AiPlanForm"/>:
/// <code>
/// var services = AppServices.Create(demoMode: false, AppServices.ConnectionString());
/// new TurnstileForm(services).Show();
/// </code>
/// Settings are read from the running program's App.config (connection string
/// "FitTrackDB"; optional GeminiModel, GeminiTimeoutSeconds, TurnstileGates).
/// </summary>
public sealed class AppServices
{
    // One HttpClient for the whole app; timeouts are handled per request.
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    private AppServices(ITurnstileRepository turnstile, IPlanRepository plans, RegimenService regimens,
        bool demoMode, IReadOnlyList<string> gates)
    {
        Turnstile = turnstile;
        Plans = plans;
        Regimens = regimens;
        DemoMode = demoMode;
        Gates = gates;
    }

    public ITurnstileRepository Turnstile { get; }
    public IPlanRepository Plans { get; }
    public RegimenService Regimens { get; }
    public bool DemoMode { get; }
    public IReadOnlyList<string> Gates { get; }

    public string AiStatus => Regimens.AiAvailable
        ? $"AI: Google Gemini ({Regimens.AiName})"
        : "AI: offline templates only (FITTRACK_GEMINI_API_KEY is not set)";

    public string DataStatus => DemoMode
        ? "DEMO MODE – sample data in memory, nothing is saved to the database"
        : "Connected to FitTrackDB (LocalDB)";

    public static AppServices Create(bool demoMode, string? connectionString)
    {
        ITurnstileRepository turnstile;
        IPlanRepository plans;
        if (demoMode || string.IsNullOrWhiteSpace(connectionString))
        {
            var store = InMemoryFitTrackStore.WithSampleData(DateTime.Today);
            turnstile = store;
            plans = store;
            demoMode = true;
        }
        else
        {
            turnstile = new SqlTurnstileRepository(connectionString!);
            plans = new SqlPlanRepository(connectionString!);
        }

        var keySource = new EnvironmentApiKeySource();
        IRegimenGenerator? ai = keySource.HasKey
            ? new GeminiRegimenGenerator(Http, keySource, new GeminiOptions
            {
                Model = Setting("GeminiModel") ?? new GeminiOptions().Model,
                Timeout = TimeSpan.FromSeconds(int.TryParse(Setting("GeminiTimeoutSeconds"), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out var s) && s is >= 5 and <= 120 ? s : 30),
            })
            : null;

        var gates = (Setting("TurnstileGates") ?? "Main Gate - Turnstile 1")
            .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(g => g.Trim())
            .Where(g => g.Length > 0 && g.Length <= FitTrack.Core.Turnstile.CheckInService.MaxGateLength)
            .DefaultIfEmpty("Main Gate - Turnstile 1")
            .ToList();

        return new AppServices(turnstile, plans, new RegimenService(ai), demoMode, gates);
    }

    public static string? ConnectionString() =>
        ConfigurationManager.ConnectionStrings["FitTrackDB"]?.ConnectionString;

    private static string? Setting(string key) => ConfigurationManager.AppSettings[key];
}
