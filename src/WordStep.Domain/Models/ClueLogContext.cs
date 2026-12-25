namespace WordStep.Domain.Models;

public sealed record ClueLogContext(
    string Language,
    string Level,
    string ClueMode,
    string SlotId,
    string WordText,
    string SelectedField,
    bool IsFallbackUsed,
    int ResolvedLength);
