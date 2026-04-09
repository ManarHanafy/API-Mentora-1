using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace api.Services;

/// <summary>
/// HTTP implementation of <see cref="IAIService"/> that calls the Mentora AI API.
/// Endpoint: POST https://mentorrra.pythonanywhere.com/analyze
/// </summary>
public class RealAIService(HttpClient httpClient, ILogger<RealAIService> logger) : IAIService
{
    private static readonly string[] AllParams = ["anx", "dep", "str", "slp", "soc", "cdt", "safe", "eng"];

    // Local exercise mapping (parameter → score bands → exerciseId) — mirrors MockAIService
    private static readonly Dictionary<string, (int exerciseId, string scoreRange)[]> ExerciseMap = new()
    {
        { "anx",  [(2, "1-9"),  (1, "10-15"), (2, "16-20")] },
        { "dep",  [(4, "1-9"),  (1, "10-15"), (4, "16-20")] },
        { "str",  [(2, "1-9"),  (5, "10-15"), (2, "16-20")] },
        { "slp",  [(3, "1-7"),  (3, "8-20")]                },
        { "soc",  [(6, "1-9"),  (6, "10-20")]               },
        { "cdt",  [(1, "1-9"),  (1, "10-20")]               },
        { "safe", [(7, "1-3"),  (7, "4-20")]                },
        { "eng",  [(4, "0-7"),  (8, "0-4")]                 },
    };

    public async Task<AIAnalysisResult> AnalyseAsync(
        string journalText,
        Dictionary<string, int> currentScores,
        CancellationToken cancellationToken = default)
    {
        // Normalise keys to uppercase for the external API
        var upperScores = currentScores.ToDictionary(
            kv => kv.Key.ToUpperInvariant(),
            kv => kv.Value);

        // Ensure all 8 parameters are present; default to 0 for new users
        foreach (var p in AllParams)
        {
            var upper = p.ToUpperInvariant();
            upperScores.TryAdd(upper, 0);
        }

        var payload = new MentoraRequest
        {
            JournalText   = journalText,
            CurrentScores = upperScores
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync("/analyze", payload, cancellationToken);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<MentoraResponse>(cancellationToken: cancellationToken);
            if (body is null)
                throw new InvalidOperationException("Mentora API returned an empty response.");

            return Map(body);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Mentora AI API call failed: {Message}", ex.Message);
            throw new InvalidOperationException("AI analysis service is currently unavailable.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Mentora AI API call timed out.");
            throw new InvalidOperationException("AI analysis service timed out.", ex);
        }
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static AIAnalysisResult Map(MentoraResponse body)
    {
        var result = new AIAnalysisResult
        {
            RiskLevel = body.RiskLevel ?? "normal",
            Tags      = body.Tags ?? new List<string>(),
            Deltas    = NormaliseKeys(body.Deltas),
            NewScores = NormaliseKeys(body.NewScores)
        };

        // Map matched items
        if (body.MatchedItems is not null)
        {
            foreach (var group in body.MatchedItems)
            {
                var param = group.Parameter?.ToLowerInvariant() ?? string.Empty;
                foreach (var item in group.Items ?? Enumerable.Empty<MentoraMatchedItemDetail>())
                {
                    result.MatchedItems.Add(new AIMatchedItem
                    {
                        ItemId    = item.Id ?? string.Empty,
                        Parameter = param,
                        Intensity = item.Intensity,
                        MatchText = item.MatchText ?? string.Empty,
                        Reason    = group.Reason ?? string.Empty
                    });
                }
            }
        }

        // Map suggested exercises — translate Mentora exercise codes to local DB IDs
        if (body.SuggestedExercises is not null)
        {
            var addedExercises = new HashSet<int>();
            foreach (var suggestion in body.SuggestedExercises)
            {
                var param = suggestion.Parameter?.ToLowerInvariant() ?? string.Empty;
                if (!ExerciseMap.TryGetValue(param, out var options)) continue;

                int score  = result.NewScores.TryGetValue(param, out var s) ? s : 0;
                var band   = PickBand(options, score);
                if (addedExercises.Add(band.exerciseId))
                {
                    result.SuggestedExercises.Add(new AIExerciseSuggestion
                    {
                        ExerciseId = band.exerciseId,
                        Parameter  = param,
                        ScoreRange = band.scoreRange
                    });
                }
            }
        }

        return result;
    }

    private static (int exerciseId, string scoreRange) PickBand(
        (int exerciseId, string scoreRange)[] options,
        int score)
    {
        foreach (var opt in options)
        {
            var parts = opt.scoreRange.Split('-');
            if (parts.Length == 2
                && int.TryParse(parts[0], out int lo)
                && int.TryParse(parts[1], out int hi)
                && score >= lo && score <= hi)
                return opt;
        }
        return options[0];
    }

    private static Dictionary<string, int> NormaliseKeys(Dictionary<string, int>? source)
    {
        if (source is null) return new();
        return source.ToDictionary(kv => kv.Key.ToLowerInvariant(), kv => kv.Value);
    }
}

// ── Mentora API DTOs ──────────────────────────────────────────────────────────

internal sealed class MentoraRequest
{
    [JsonPropertyName("journal_text")]
    public string JournalText { get; set; } = string.Empty;

    [JsonPropertyName("current_scores")]
    public Dictionary<string, int> CurrentScores { get; set; } = new();
}

internal sealed class MentoraResponse
{
    [JsonPropertyName("matched_items")]
    public List<MentoraMatchedItemGroup>? MatchedItems { get; set; }

    [JsonPropertyName("deltas")]
    public Dictionary<string, int>? Deltas { get; set; }

    [JsonPropertyName("new_scores")]
    public Dictionary<string, int>? NewScores { get; set; }

    [JsonPropertyName("tags")]
    public List<string>? Tags { get; set; }

    [JsonPropertyName("risk_level")]
    public string? RiskLevel { get; set; }

    [JsonPropertyName("suggested_exercises")]
    public List<MentoraSuggestedExercise>? SuggestedExercises { get; set; }
}

internal sealed class MentoraMatchedItemGroup
{
    [JsonPropertyName("parameter")]
    public string? Parameter { get; set; }

    [JsonPropertyName("items")]
    public List<MentoraMatchedItemDetail>? Items { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

internal sealed class MentoraMatchedItemDetail
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("intensity_0_3")]
    public int Intensity { get; set; }

    [JsonPropertyName("match_text")]
    public string? MatchText { get; set; }
}

internal sealed class MentoraSuggestedExercise
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("parameter")]
    public string? Parameter { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("score_range")]
    public string? ScoreRange { get; set; }
}
