using WordStep.Domain.Enums;

namespace WordStep.Domain.Entities;

/// <summary>
/// Represents a multi-language vocabulary entry with native meaning, target-language clue,
/// contextual sentence, and CEFR metadata.
/// </summary>
public sealed class Word
{
    public int Id { get; set; }

    /// <summary>
    /// Target language ISO code (e.g. "en", "es", "de", "fr", "it", "pt").
    /// </summary>
    public string LanguageCode
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value)
            ? "en"
            : value.Trim().ToLowerInvariant();
    } = "en";

    /// <summary>
    /// Display word text in its original spelling (e.g. "CAFÉ", "STRAßE").
    /// </summary>
    public string Text
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();
    } = string.Empty;

    /// <summary>
    /// Accent-stripped uppercase word text placed on the crossword grid (e.g. "CAFE", "STRASSE").
    /// Falls back to <see cref="Text"/> if not explicitly set.
    /// </summary>
    public string NormalizedGridText
    {
        get => string.IsNullOrEmpty(field) ? Text : field;
        set => field = string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();
    } = string.Empty;

    /// <summary>
    /// Native-language (Turkish) meaning used for A1-A2 support and on-demand lookup.
    /// </summary>
    public string Meaning { get; set; } = string.Empty;

    /// <summary>
    /// Short definition or clue in the target language (preferred for learning recall).
    /// </summary>
    public string TargetClue { get; set; } = string.Empty;

    public string BridgeClue { get; set; } = string.Empty;

    public string ExampleSentence { get; set; } = string.Empty;

    public CefrLevel Level { get; set; } = CefrLevel.A1;

    public string Category { get; set; } = string.Empty;

    public string? Phonetic { get; set; }
}
