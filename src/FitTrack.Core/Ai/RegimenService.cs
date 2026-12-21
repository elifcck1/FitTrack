namespace FitTrack.Core.Ai;

public sealed record RegimenResult(WorkoutPlan Plan, bool FromAi, string? FallbackReason);

/// <summary>
/// Tries Gemini first; on any Gemini failure falls back to the offline
/// template library and reports why. Cancellation by the user is not a
/// failure and is passed through.
/// </summary>
public sealed class RegimenService
{
    private readonly IRegimenGenerator? _ai;
    private readonly OfflineTemplateLibrary _offline;

    /// <param name="ai">The AI generator, or null to use templates only.</param>
    public RegimenService(IRegimenGenerator? ai, OfflineTemplateLibrary? offline = null)
    {
        _ai = ai;
        _offline = offline ?? new OfflineTemplateLibrary();
    }

    public bool AiAvailable => _ai is not null;

    public string? AiName => _ai?.Name;

    public async Task<RegimenResult> GenerateAsync(RegimenRequest request, CancellationToken ct = default)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
            throw new ArgumentException(string.Join(" ", errors), nameof(request));

        if (_ai is null)
            return new RegimenResult(_offline.Build(request), false, "AI is not configured (no FITTRACK_GEMINI_API_KEY).");

        try
        {
            var plan = await _ai.GenerateAsync(request, ct).ConfigureAwait(false);
            return new RegimenResult(plan, true, null);
        }
        catch (GeminiException ex)
        {
            return new RegimenResult(_offline.Build(request), false, ex.Message);
        }
    }
}
