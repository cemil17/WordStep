namespace WordStep.Domain.Models;

public sealed record WordEntry(
    string Id,
    string Text,
    string NormalizedGridText,
    string Level,
    string Category,
    string Phonetic,
    string ExampleSentence,
    IReadOnlyDictionary<string, string> Meanings,
    ClueSet Clues
);

public sealed record ClueSet(
    string Target,
    string? Bridge,
    IReadOnlyDictionary<string, string> Native
);

public sealed record ResolvedClues(
    string Meaning,
    string? TargetClue,
    string? BridgeClue,
    string? NativeClue,
    bool ShowBridgeTab,
    bool ShowNativeClue
);