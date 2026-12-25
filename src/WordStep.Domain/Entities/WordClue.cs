using WordStep.Domain.Enums;

namespace WordStep.Domain.Entities;

/// <summary>
/// Represents a placed word and its clue state inside an active crossword puzzle.
/// </summary>
public sealed class WordClue
{
    public int WordId { get; set; }

    public int Number { get; set; }

    public string Answer
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();
    } = string.Empty;

    /// <summary>
    /// Primary clue text resolved for the active puzzle (typically TargetClue with Meaning fallback).
    /// </summary>
    public string ClueText { get; set; } = string.Empty;

    /// <summary>
    /// Short definition or contextual clue in the target language.
    /// </summary>
    public string? TargetClue { get; set; }

    public string BridgeClue { get; set; } = string.Empty;

    /// <summary>
    /// Native-language (Turkish) meaning kept for A1-A2 support and optional lookup.
    /// </summary>
    public string Meaning { get; set; } = string.Empty;

    public string? ExampleSentence { get; set; }

    public CefrLevel Level { get; set; }

    public string Category { get; set; } = string.Empty;

    public WordDirection Direction { get; set; }

    public int StartRow { get; set; }

    public int StartCol { get; set; }

    public int Length => Answer.Length;

    public bool IsSolved { get; set; }

    public bool HintSentenceUsed { get; set; }

    public int RevealedCellCount { get; set; }
}
