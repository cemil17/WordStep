using SQLite;

namespace WordStep.Infrastructure.Persistence.Entities;

[Table("Words")]
internal sealed class WordRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Name = "IX_Words_Lang_Text", Order = 2, Unique = true)]
    public string Text { get; set; } = string.Empty;

    public string Meaning { get; set; } = string.Empty;

    public string TargetClue { get; set; } = string.Empty;

    public string BridgeClue { get; set; } = string.Empty;

    public string ExampleSentence { get; set; } = string.Empty;

    [Indexed]
    public int Level { get; set; }

    [Indexed]
    public string Category { get; set; } = string.Empty;

    public string? Phonetic { get; set; }

    [Indexed(Name = "IX_Words_Lang_Text", Order = 1, Unique = true)]
    public string LanguageCode { get; set; } = "en";

    public string NormalizedGridText { get; set; } = string.Empty;
}
