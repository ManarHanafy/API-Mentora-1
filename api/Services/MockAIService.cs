namespace api.Services;

/// <summary>
/// Stub AI service — produces keyword-driven results for development/testing.
/// To use real AI: implement IAIService, register it in DependencyInjection.cs — nothing else changes.
/// </summary>
public class MockAIService : IAIService
{
    private static readonly Random _rng = new();

    private static readonly (string kw, string param, string itemId, string reason)[] _hints =
    [
        ("anxious",    "anx",  "ANX1", "User expresses anxiety"),
        ("anxiety",    "anx",  "ANX1", "User mentions anxiety"),
        ("worry",      "anx",  "ANX2", "User expresses worry"),
        ("panic",      "anx",  "ANX3", "User describes panic"),
        ("sad",        "dep",  "DEP1", "User expresses sadness"),
        ("hopeless",   "dep",  "DEP2", "User expresses hopelessness"),
        ("pointless",  "dep",  "DEP3", "User reports loss of meaning"),
        ("depress",    "dep",  "DEP4", "User mentions depression"),
        ("stress",     "str",  "STR1", "User reports stress"),
        ("overwhelm",  "str",  "STR2", "User feels overwhelmed"),
        ("pressure",   "str",  "STR3", "User mentions pressure"),
        ("sleep",      "slp",  "SLP1", "User mentions sleep issues"),
        ("tired",      "slp",  "SLP2", "User reports fatigue"),
        ("exhausted",  "slp",  "SLP3", "User reports exhaustion"),
        ("alone",      "soc",  "SOC1", "User reports being alone"),
        ("isolat",     "soc",  "SOC2", "User describes isolation"),
        ("lonely",     "soc",  "SOC3", "User expresses loneliness"),
        ("worst",      "cdt",  "CDT1", "Catastrophic language detected"),
        ("never",      "cdt",  "CDT2", "Absolute negative thinking detected"),
        ("catastroph", "cdt",  "CDT3", "Catastrophic thinking detected"),
        ("hurt",       "safe", "SAF1", "Possible safety concern"),
        ("harm",       "safe", "SAF2", "Possible self-harm language"),
        ("happy",      "eng",  "ENG1", "Positive engagement detected"),
        ("enjoy",      "eng",  "ENG2", "User reports enjoyment"),
        ("motivat",    "eng",  "ENG3", "Positive motivation detected"),
        ("excit",      "eng",  "ENG4", "User expresses excitement"),
    ];

    private static readonly Dictionary<string, (int exerciseId, string scoreRange)[]> _exerciseMap = new()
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

    public Task<AIAnalysisResult> AnalyseAsync(string journalText, Dictionary<string, int> currentScores, CancellationToken cancellationToken = default)
    {
        var text          = journalText.ToLowerInvariant();
        var result        = new AIAnalysisResult();
        var matchedParams = new HashSet<string>();

        foreach (var (kw, param, itemId, reason) in _hints)
        {
            int idx = text.IndexOf(kw, StringComparison.Ordinal);
            if (idx < 0) continue;

            int    start   = Math.Max(0, idx - 10);
            int    end     = Math.Min(journalText.Length, idx + kw.Length + 25);
            string excerpt = journalText[start..end].Trim();

            result.MatchedItems.Add(new AIMatchedItem
            {
                ItemId    = itemId,
                Parameter = param,
                Intensity = _rng.Next(1, 4),
                MatchText = excerpt,
                Reason    = reason
            });

            matchedParams.Add(param);
        }

        var allParams = new[] { "anx", "dep", "str", "slp", "soc", "cdt", "safe", "eng" };
        foreach (var param in allParams)
        {
            int current  = currentScores.TryGetValue(param, out var v) ? v : 0;
            int delta    = matchedParams.Contains(param) ? _rng.Next(1, 4) : _rng.Next(-1, 1);
            int newScore = Math.Clamp(current + delta, 0, 20);

            result.Deltas[param]    = newScore - current;
            result.NewScores[param] = newScore;
        }

        int safe = result.NewScores.GetValueOrDefault("safe");
        int dep  = result.NewScores.GetValueOrDefault("dep");
        int anx  = result.NewScores.GetValueOrDefault("anx");

        result.RiskLevel = (safe, dep, anx) switch
        {
            ( >= 5, _,  _ ) => "crisis",
            ( >= 3, _,  _ ) => "high",
            ( _,  >= 15, _) => "high",
            ( _,  >= 10, _) => "elevated",
            ( _,  _, >= 15) => "elevated",
            _               => "normal"
        };

        if (matchedParams.Contains("anx"))  result.Tags.Add("anxiety");
        if (matchedParams.Contains("dep"))  result.Tags.Add("depression");
        if (matchedParams.Contains("str"))  result.Tags.Add("stress");
        if (matchedParams.Contains("slp"))  result.Tags.Add("sleep_issues");
        if (matchedParams.Contains("soc"))  result.Tags.Add("social_isolation");
        if (matchedParams.Contains("cdt"))  result.Tags.Add("catastrophic_thinking");
        if (matchedParams.Contains("safe")) result.Tags.Add("safety_concern");
        if (matchedParams.Contains("eng"))  result.Tags.Add("positive_engagement");
        if (!result.Tags.Any())             result.Tags.Add("general");

        var addedExercises = new HashSet<int>();
        foreach (var param in matchedParams)
        {
            if (!_exerciseMap.TryGetValue(param, out var options)) continue;
            int score = result.NewScores.GetValueOrDefault(param);

            var band = options.FirstOrDefault(o =>
            {
                var parts = o.scoreRange.Split('-');
                return parts.Length == 2
                    && int.TryParse(parts[0], out int lo)
                    && int.TryParse(parts[1], out int hi)
                    && score >= lo && score <= hi;
            });

            if (band == default) band = options[0];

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

        return Task.FromResult(result);
    }
}
