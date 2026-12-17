using WordStep.Domain.Enums;
using WordStep.Domain.ValueObjects;

namespace WordStep.Domain.Entities;

/// <summary>
/// Serializable snapshot of an in-progress puzzle board for lifecycle persistence.
/// </summary>
public sealed class SavedPuzzleState
{
    public int Id { get; set; } = 1;

    public string LanguageCode { get; set; } = "en";

    public CefrLevel TargetLevel { get; set; }

    public string Category { get; set; } = string.Empty;

    public int GridSize { get; set; }

    public List<WordClue> Clues { get; set; } = [];

    /// <summary>
    /// Row-major strings of length <see cref="GridSize"/> using space (' ') for blank cells.
    /// </summary>
    public List<string> UserGridRows { get; set; } = [];

    public List<GridPosition> LockedCells { get; set; } = [];

    public int ActiveRow { get; set; }

    public int ActiveCol { get; set; }

    public WordDirection ActiveDirection { get; set; }

    public int ElapsedSeconds { get; set; }

    public int HintsUsedCount { get; set; }

    public DateTimeOffset SavedAtUtc { get; set; }
}
