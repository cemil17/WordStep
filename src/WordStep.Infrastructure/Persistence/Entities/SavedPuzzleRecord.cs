using SQLite;

namespace WordStep.Infrastructure.Persistence.Entities;

[Table("SavedPuzzles")]
internal sealed class SavedPuzzleRecord
{
    [PrimaryKey]
    public int Id { get; set; } = 1;

    public string StateJson { get; set; } = string.Empty;

    public long SavedAtUnixMs { get; set; }
}
