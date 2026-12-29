namespace WordStep.Domain.Services;

using WordStep.Domain.Models;

public static class ClueResolver
{
    public static ResolvedClues Resolve(
        WordEntry entry,
        string targetLang,
        string nativeLang,
        string bridgeLang = "en")
    {
        var t = targetLang.Trim().ToLowerInvariant();
        var n = nativeLang.Trim().ToLowerInvariant();
        var b = bridgeLang.Trim().ToLowerInvariant();

        var meaning = GetFirstNonEmpty(entry.Meanings, n, b, "en") ?? entry.Text;

        var targetClue = string.IsNullOrWhiteSpace(entry.Clues.Target)
            ? null
            : entry.Clues.Target.Trim();

        var rawBridge = string.IsNullOrWhiteSpace(entry.Clues.Bridge)
            ? null
            : entry.Clues.Bridge.Trim();

        var bridgeClue = rawBridge;
        if (bridgeClue is not null && targetClue is not null &&
            string.Equals(bridgeClue, targetClue, StringComparison.OrdinalIgnoreCase))
        {
            bridgeClue = null;
        }

        // Hedef dil ile köprü dili aynıysa (ör. EN -> EN), yalnızca anlamlı bir köprü ipucu varsa göster.
        if (t == b && string.Equals(bridgeClue, meaning, StringComparison.OrdinalIgnoreCase))
        {
            bridgeClue = null;
        }

        var showNativeClue = t != n;
        var nativeClue = showNativeClue
            ? GetFirstNonEmpty(entry.Clues.Native, n, b, "en") ?? meaning ?? bridgeClue ?? targetClue
            : null;

        return new ResolvedClues(
            Meaning: meaning,
            TargetClue: targetClue,
            BridgeClue: bridgeClue,
            NativeClue: nativeClue,
            ShowBridgeTab: bridgeClue is not null,
            ShowNativeClue: showNativeClue
        );
    }

    private static string? GetFirstNonEmpty(IReadOnlyDictionary<string, string> map, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (map.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val))
                return val.Trim();
        }
        return null;
    }
}
