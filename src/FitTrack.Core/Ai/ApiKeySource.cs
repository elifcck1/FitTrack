namespace FitTrack.Core.Ai;

public interface IApiKeySource
{
    /// <returns>The API key, or null if none is configured.</returns>
    string? GetApiKey();
}

/// <summary>
/// Reads the Gemini key from an environment variable (default
/// <c>FITTRACK_GEMINI_API_KEY</c>). The key is never stored in the repository or in
/// App.config. Set it once per machine with:
/// <c>setx FITTRACK_GEMINI_API_KEY "your-key"</c> and restart Visual Studio.
/// The name is deliberately not the common <c>GEMINI_API_KEY</c>: other tools
/// on the same machine read that variable first, and a machine-wide FitTrack
/// key would silently replace their own key.
/// </summary>
public sealed class EnvironmentApiKeySource : IApiKeySource
{
    public const string DefaultVariable = "FITTRACK_GEMINI_API_KEY";

    private readonly string _variable;

    public EnvironmentApiKeySource(string variable = DefaultVariable)
    {
        _variable = variable;
    }

    public string? GetApiKey()
    {
        var value = Environment.GetEnvironmentVariable(_variable)
                    ?? Environment.GetEnvironmentVariable(_variable, EnvironmentVariableTarget.User);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public bool HasKey => GetApiKey() is not null;
}
