using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace FitTrack.Core.Ai;

public interface IRegimenGenerator
{
    /// <summary>Name shown in the UI and stored with the plan, e.g. the model name.</summary>
    string Name { get; }

    Task<WorkoutPlan> GenerateAsync(RegimenRequest request, CancellationToken ct = default);
}

public sealed class GeminiOptions
{
    public string Model { get; set; } = "gemini-3.8-flash";
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    public double Temperature { get; set; } = 0.7;

    /// <summary>Wait before the single retry after a 5xx answer.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(2);
}

public enum GeminiErrorKind
{
    MissingApiKey,
    Unauthorized,
    RateLimited,
    Timeout,
    Network,
    ServerError,
    Blocked,
    BadResponse,
}

/// <summary>
/// A failed Gemini call. The message is safe to show on screen: it never
/// contains the API key.
/// </summary>
public sealed class GeminiException : Exception
{
    public GeminiException(GeminiErrorKind kind, string message, Exception? inner = null) : base(message, inner)
    {
        Kind = kind;
    }

    public GeminiErrorKind Kind { get; }
}

/// <summary>
/// Calls the Gemini <c>generateContent</c> REST endpoint with HttpClient and
/// asks for JSON that matches <see cref="WorkoutPlan"/> (structured output),
/// then parses it with System.Text.Json.
/// </summary>
/// <remarks>
/// The API key travels in the <c>x-goog-api-key</c> header, not in the URL,
/// so it does not show up in exception messages or logs that print the URL.
/// </remarks>
public sealed class GeminiRegimenGenerator : IRegimenGenerator
{
    private readonly HttpClient _http;
    private readonly IApiKeySource _keys;
    private readonly GeminiOptions _options;

    public GeminiRegimenGenerator(HttpClient http, IApiKeySource keys, GeminiOptions? options = null)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _keys = keys ?? throw new ArgumentNullException(nameof(keys));
        _options = options ?? new GeminiOptions();
    }

    public string Name => _options.Model;

    public async Task<WorkoutPlan> GenerateAsync(RegimenRequest request, CancellationToken ct = default)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
            throw new ArgumentException(string.Join(" ", errors), nameof(request));

        var key = _keys.GetApiKey();
        if (string.IsNullOrWhiteSpace(key))
            throw new GeminiException(GeminiErrorKind.MissingApiKey, "No Gemini API key is configured (FITTRACK_GEMINI_API_KEY).");

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(_options.Timeout);

        try
        {
            var body = await SendAsync(request, key, timeoutCts.Token).ConfigureAwait(false);

            var text = ExtractText(body);
            WorkoutPlan plan;
            try
            {
                plan = PlanJson.Parse(text);
            }
            catch (PlanFormatException ex)
            {
                throw new GeminiException(GeminiErrorKind.BadResponse, "Gemini returned an unusable plan: " + ex.Message, ex);
            }

            plan.Source = "gemini";
            plan.Generator = _options.Model;
            return plan;
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new GeminiException(GeminiErrorKind.Timeout,
                $"Gemini did not answer within {_options.Timeout.TotalSeconds:0} seconds.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new GeminiException(GeminiErrorKind.Network,
                "Could not reach the Gemini API. Check the internet connection.", ex);
        }
    }

    /// <summary>
    /// Sends the request and returns the response body. A 5xx answer (e.g. 503
    /// "model is experiencing high demand") is usually temporary, so it is retried
    /// once after <see cref="GeminiOptions.RetryDelay"/>, inside the same timeout.
    /// </summary>
    private async Task<string> SendAsync(RegimenRequest request, string key, CancellationToken ct)
    {
        var url = new Uri(new Uri(_options.BaseUrl), $"models/{Uri.EscapeDataString(_options.Model)}:generateContent");
        for (var attempt = 1; ; attempt++)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(BuildBody(request)),
            };
            // TryAddWithoutValidation: Headers.Add would put the value (the key) into a FormatException message.
            message.Headers.TryAddWithoutValidation("x-goog-api-key", key);

            using var response = await _http.SendAsync(message, ct).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
                return body;

            if ((int)response.StatusCode >= 500 && attempt < 2)
            {
                await Task.Delay(_options.RetryDelay, ct).ConfigureAwait(false);
                continue;
            }
            throw MapHttpError(response.StatusCode, body, key);
        }
    }

    internal object BuildBody(RegimenRequest request) => new
    {
        systemInstruction = new { parts = new[] { new { text = PromptBuilder.SystemInstruction } } },
        contents = new[]
        {
            new { role = "user", parts = new[] { new { text = PromptBuilder.BuildUserPrompt(request) } } },
        },
        generationConfig = new
        {
            temperature = _options.Temperature,
            responseMimeType = "application/json",
            responseSchema = ResponseSchema,
        },
    };

    /// <summary>OpenAPI-style schema for structured output; mirrors <see cref="WorkoutPlan"/>.</summary>
    internal static readonly JsonNode ResponseSchema = JsonNode.Parse("""
        {
          "type": "OBJECT",
          "properties": {
            "title":   { "type": "STRING" },
            "summary": { "type": "STRING" },
            "weeklySchedule": {
              "type": "ARRAY",
              "items": {
                "type": "OBJECT",
                "properties": {
                  "day":   { "type": "STRING" },
                  "focus": { "type": "STRING" },
                  "exercises": {
                    "type": "ARRAY",
                    "items": {
                      "type": "OBJECT",
                      "properties": {
                        "name":        { "type": "STRING" },
                        "sets":        { "type": "INTEGER" },
                        "reps":        { "type": "STRING" },
                        "restSeconds": { "type": "INTEGER" },
                        "notes":       { "type": "STRING" }
                      },
                      "required": ["name", "sets", "reps", "restSeconds"]
                    }
                  }
                },
                "required": ["day", "focus", "exercises"]
              }
            },
            "generalTips": { "type": "ARRAY", "items": { "type": "STRING" } }
          },
          "required": ["title", "summary", "weeklySchedule", "generalTips"]
        }
        """)!;

    /// <summary>Concatenates the text parts of the first candidate.</summary>
    internal static string ExtractText(string responseBody)
    {
        try
        {
            return ExtractTextCore(responseBody);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            // Wrong JSON types (e.g. "text": 5) end up here instead of crashing the form.
            throw new GeminiException(GeminiErrorKind.BadResponse, "Gemini returned a response in an unexpected format.", ex);
        }
    }

    private static string ExtractTextCore(string responseBody)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(responseBody);
        }
        catch (JsonException ex)
        {
            throw new GeminiException(GeminiErrorKind.BadResponse, "Gemini returned a response that is not JSON.", ex);
        }

        var blockReason = root?["promptFeedback"]?["blockReason"]?.GetValue<string>();
        if (!string.IsNullOrEmpty(blockReason))
            throw new GeminiException(GeminiErrorKind.Blocked, $"Gemini refused the request ({blockReason}).");

        var candidates = root?["candidates"] as JsonArray;
        var candidate = candidates is { Count: > 0 } ? candidates[0] : null;
        if (candidate is null)
            throw new GeminiException(GeminiErrorKind.BadResponse, "Gemini returned no answer.");

        var finish = candidate["finishReason"]?.GetValue<string>();
        if (finish is "SAFETY" or "PROHIBITED_CONTENT" or "BLOCKLIST" or "SPII")
            throw new GeminiException(GeminiErrorKind.Blocked, $"Gemini stopped the answer ({finish}).");

        var parts = candidate["content"]?["parts"] as JsonArray;
        var text = parts is null
            ? ""
            : string.Concat(parts
                .Where(p => p?["thought"]?.GetValue<bool>() != true)
                .Select(p => p?["text"]?.GetValue<string>() ?? ""));

        if (string.IsNullOrWhiteSpace(text))
        {
            var why = finish == "MAX_TOKENS" ? " (answer was cut off)" : "";
            throw new GeminiException(GeminiErrorKind.BadResponse, "Gemini returned an empty answer" + why + ".");
        }
        return text;
    }

    private static GeminiException MapHttpError(HttpStatusCode status, string body, string key)
    {
        var apiMessage = "";
        try
        {
            apiMessage = JsonNode.Parse(body)?["error"]?["message"]?.GetValue<string>() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
        }
        // Defensive: never let the key reach the screen, even if an error echoes it.
        apiMessage = ShortenForScreen(Redact(apiMessage, key));
        var detail = string.IsNullOrWhiteSpace(apiMessage) ? "" : " " + apiMessage;

        return (int)status switch
        {
            400 when apiMessage.Contains("API key", StringComparison.OrdinalIgnoreCase) =>
                new GeminiException(GeminiErrorKind.Unauthorized, "The Gemini API key is not valid." + detail),
            // 403 also covers a valid key whose project may not use the API (e.g. free tier not available).
            401 or 403 => new GeminiException(GeminiErrorKind.Unauthorized, "Gemini refused requests from this key's project." + detail),
            429 => new GeminiException(GeminiErrorKind.RateLimited, "Gemini rate limit or quota reached. Try again later." + detail),
            >= 500 => new GeminiException(GeminiErrorKind.ServerError, $"Gemini service error ({(int)status})." + detail),
            _ => new GeminiException(GeminiErrorKind.BadResponse, $"Gemini request failed ({(int)status})." + detail),
        };
    }

    /// <summary>
    /// Google's error texts end with sentences full of links; they overflow the
    /// status area. Keep the sentences without links, at most 200 characters.
    /// </summary>
    internal static string ShortenForScreen(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return "";
        var sentences = System.Text.RegularExpressions.Regex.Split(message.Trim(), @"(?<=\.)\s+")
            .Where(s => !s.Contains("://", StringComparison.Ordinal));
        var text = string.Join(" ", sentences).Trim();
        return text.Length <= 200 ? text : text[..197].TrimEnd() + "...";
    }

    internal static string Redact(string text, string? secret) =>
        string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(text)
            ? text
            : text.Replace(secret, "***", StringComparison.Ordinal);
}
