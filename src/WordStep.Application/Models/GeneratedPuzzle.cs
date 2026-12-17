using WordStep.Domain.Entities;
using WordStep.Domain.Enums;

namespace WordStep.Application.Models;

/// <summary>
/// Represents a generated crossword puzzle board with numbered clues and scoring metrics.
/// </summary>
public sealed class GeneratedPuzzle
{
    private readonly char[] _solutionCells;

    public GeneratedPuzzle(
        int gridSize,
        CefrLevel targetLevel,
        string category,
        char[] solutionCells,
        IReadOnlyList<WordClue> clues,
        int intersectionCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gridSize);
        ArgumentNullException.ThrowIfNull(solutionCells);
        ArgumentNullException.ThrowIfNull(clues);

        if (solutionCells.Length != gridSize * gridSize)
        {
            throw new ArgumentException(
                $"Solution buffer length ({solutionCells.Length}) must equal {gridSize * gridSize}.",
                nameof(solutionCells));
        }

        GridSize = gridSize;
        TargetLevel = targetLevel;
        Category = category;
        _solutionCells = solutionCells;
        Clues = clues;
        IntersectionCount = intersectionCount;
    }

    public int GridSize { get; }

    public CefrLevel TargetLevel { get; }

    public string Category { get; }

    public IReadOnlyList<WordClue> Clues { get; }

    public int IntersectionCount { get; }

    public int PlacedWordCount => Clues.Count;

    public int Score => (IntersectionCount * 10) + PlacedWordCount;

    public char GetSolutionChar(int row, int col)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfNegative(col);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, GridSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(col, GridSize);

        return _solutionCells[(row * GridSize) + col];
    }

    public IReadOnlyList<string> ToSolutionRows()
    {
        var rows = new string[GridSize];
        for (int r = 0; r < GridSize; r++)
        {
            rows[r] = new string(_solutionCells, r * GridSize, GridSize);
        }

        return rows;
    }
}
