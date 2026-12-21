namespace FitTrack.Core.Ai;

public interface IApiKeySource
{
    /// <returns>The API key, or null if none is configured.</returns>
    string? GetApiKey();
}

/// <summary>
/// Reads the Gemini key from an environment variable (default
/// <c>GEMINI_API_KEY</c>). The key is never stored in the repository or in
/// App.config. Set it once per machine with:
/// <c>setx GEMINI_API_KEY "your-key"</c> and restart Visual Studio.
/// </summary>
public sealed class EnvironmentApiKeySource : IApiKeySource
{
    public const string DefaultVariable = "GEMINI_API_KEY";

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
