using Microsoft.Maui.Storage;
using WordStep.Domain.Enums;

namespace WordStep.Mobile.Services;

public static class SeenPoolHelper
{
    private const string SeenKeyPrefix = "wordstep_seen_";
    private const string CycleKeyPrefix = "wordstep_cycle_";
    private const string SeedSigKey = "wordstep_seen_seed_sig";

    public static HashSet<int> GetSeenIds(string languageCode, CefrLevel level)
    {
        string key = GetSeenKey(languageCode, level);
        string raw = TryGet(key);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        HashSet<int> ids = [];
        foreach (string part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out int id))
            {
                ids.Add(id);
            }
        }
        return ids;
    }

    public static int GetCycleCount(string languageCode, CefrLevel level)
    {
        string raw = TryGet(GetCycleKey(languageCode, level));
        return int.TryParse(raw, out int cycle) ? cycle : 0;
    }

    public static void MarkSeen(string languageCode, CefrLevel level, IEnumerable<int> wordIds, int totalWordsInLevel)
    {
        HashSet<int> seen = GetSeenIds(languageCode, level);
        foreach (int id in wordIds)
        {
            if (id > 0)
            {
                seen.Add(id);
            }
        }

        if (totalWordsInLevel > 0 && seen.Count >= totalWordsInLevel)
        {
            int nextCycle = GetCycleCount(languageCode, level) + 1;
            TrySet(GetCycleKey(languageCode, level), nextCycle.ToString());
            TrySet(GetSeenKey(languageCode, level), string.Empty);
            return;
        }

        TrySet(GetSeenKey(languageCode, level), string.Join(',', seen));
    }

    public static void EnsureSeedSignature(string currentSignature)
    {
        if (string.IsNullOrWhiteSpace(currentSignature))
        {
            return;
        }

        string previous = TryGet(SeedSigKey);
        if (!string.IsNullOrEmpty(previous) && !string.Equals(previous, currentSignature, StringComparison.Ordinal))
        {
            foreach (string lang in new[] { "en", "es", "de", "it", "fr", "pt", "tr" })
            {
                foreach (CefrLevel level in Enum.GetValues<CefrLevel>())
                {
                    TrySet(GetSeenKey(lang, level), string.Empty);
                }
            }
        }

        TrySet(SeedSigKey, currentSignature);
    }

    private static string GetSeenKey(string languageCode, CefrLevel level) =>
        $"{SeenKeyPrefix}{languageCode.Trim().ToLowerInvariant()}_{level}";

    private static string GetCycleKey(string languageCode, CefrLevel level) =>
        $"{CycleKeyPrefix}{languageCode.Trim().ToLowerInvariant()}_{level}";

    private static string TryGet(string key)
    {
        try
        {
            return Preferences.Get(key, string.Empty);
        }
        catch (NotImplementedException)
        {
            return string.Empty;
        }
    }

    private static void TrySet(string key, string value)
    {
        try
        {
            Preferences.Set(key, value);
        }
        catch (NotImplementedException)
        {
        }
    }
}
