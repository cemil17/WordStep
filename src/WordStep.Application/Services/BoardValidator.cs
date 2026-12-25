using WordStep.Application.Models;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.ValueObjects;

namespace WordStep.Application.Services;

/// <summary>
/// Validates crossword placement constraints (intersections, adjacency boundaries, and Turkish-locale-safe character checks).
/// </summary>
public sealed class BoardValidator
{
    public static bool IsEmptyCell(char ch) => ch is '\0' or ' ';

    /// <summary>
    /// Normalizes an English word into uppercase ASCII letters without heap allocation.
    /// </summary>
    public static bool TryNormalizeWord(ReadOnlySpan<char> input, Span<char> destination, out int written)
    {
        ReadOnlySpan<char> trimmed = input.Trim();
        written = 0;

        if (trimmed.Length < 2 || trimmed.Length > destination.Length)
        {
            return false;
        }

        for (int i = 0; i < trimmed.Length; i++)
        {
            char upper = char.ToUpperInvariant(trimmed[i]);
            if (upper is < 'A' or > 'Z')
            {
                written = 0;
                return false;
            }

            destination[i] = upper;
        }

        written = trimmed.Length;
        return true;
    }

    /// <summary>
    /// Checks whether <paramref name="word"/> can be placed at (<paramref name="startRow"/>, <paramref name="startCol"/>)
    /// without violating board bounds, head/tail boundary caps, parallel adjacency rules, or overlap constraints.
    /// </summary>
    public bool CanPlaceWord(
        ReadOnlySpan<char> grid,
        int gridSize,
        ReadOnlySpan<char> word,
        int startRow,
        int startCol,
        WordDirection direction,
        bool requireIntersection,
        out int intersectionCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gridSize);
        if (grid.Length < gridSize * gridSize)
        {
            throw new ArgumentException($"Grid buffer length must be at least {gridSize * gridSize}.", nameof(grid));
        }

        intersectionCount = 0;

        if (word.Length < 2 || word.Length > gridSize)
        {
            return false;
        }

        if (startRow < 0 || startCol < 0)
        {
            return false;
        }

        int dRow = direction == WordDirection.Down ? 1 : 0;
        int dCol = direction == WordDirection.Across ? 1 : 0;
        int perpDRow = direction == WordDirection.Across ? 1 : 0;
        int perpDCol = direction == WordDirection.Down ? 1 : 0;

        int endRow = startRow + (dRow * (word.Length - 1));
        int endCol = startCol + (dCol * (word.Length - 1));
        if (endRow >= gridSize || endCol >= gridSize)
        {
            return false;
        }

              // Head and tail boundary caps: cell immediately before start and after end must be empty.
        int headRow = startRow - dRow;
        int headCol = startCol - dCol;
        if (headRow >= 0 && headCol >= 0 && headRow < gridSize && headCol < gridSize &&
            !IsEmptyCell(grid[(headRow * gridSize) + headCol]))
        {
            return false;
        }

        int tailRow = startRow + (dRow * word.Length);
        int tailCol = startCol + (dCol * word.Length);
        if (tailRow >= 0 && tailCol >= 0 && tailRow < gridSize && tailCol < gridSize &&
            !IsEmptyCell(grid[(tailRow * gridSize) + tailCol]))
        {
            return false;
        }


        int newCellCount = 0;
        bool prevOccupied = false;

        for (int i = 0; i < word.Length; i++)
        {
            char ch = char.ToUpperInvariant(word[i]);
            if (ch is < 'A' or > 'Z')
            {
                return false;
            }

            int r = startRow + (dRow * i);
            int c = startCol + (dCol * i);
            char existing = grid[(r * gridSize) + c];
            bool currOccupied = !IsEmptyCell(existing);

            if (currOccupied)
            {
                if (char.ToUpperInvariant(existing) != ch)
                {
                    return false;
                }

                // Two consecutive occupied cells along the placement axis indicates same-direction overlap.
                if (prevOccupied)
                {
                    return false;
                }

                intersectionCount++;
            }
            else
            {
                newCellCount++;

                int sideARow = r - perpDRow;
                int sideACol = c - perpDCol;
                if (sideARow >= 0 && sideACol >= 0 && !IsEmptyCell(grid[(sideARow * gridSize) + sideACol]))
                {
                    return false;
                }

                int sideBRow = r + perpDRow;
                int sideBCol = c + perpDCol;
                if (sideBRow < gridSize && sideBCol < gridSize && !IsEmptyCell(grid[(sideBRow * gridSize) + sideBCol]))
                {
                    return false;
                }
            }

            prevOccupied = currOccupied;
        }

        if (newCellCount == 0)
        {
            return false;
        }

        if (requireIntersection && intersectionCount == 0)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Validates the user's current grid letters for a placed <see cref="WordClue"/> using Turkish-safe invariant comparison.
    /// </summary>
    public WordValidationResult ValidateClueInput(
        WordClue clue,
        ReadOnlySpan<char> userGrid,
        int gridSize)
    {
        ArgumentNullException.ThrowIfNull(clue);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gridSize);

        if (userGrid.Length < gridSize * gridSize)
        {
            throw new ArgumentException($"User grid length must be at least {gridSize * gridSize}.", nameof(userGrid));
        }

        int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
        int dCol = clue.Direction == WordDirection.Across ? 1 : 0;
        ReadOnlySpan<char> answer = clue.Answer.AsSpan();

        bool isComplete = true;
        List<GridPosition> incorrectPositions = [];

        for (int i = 0; i < answer.Length; i++)
        {
            int r = clue.StartRow + (dRow * i);
            int c = clue.StartCol + (dCol * i);
            if (r < 0 || c < 0 || r >= gridSize || c >= gridSize)
            {
                isComplete = false;
                continue;
            }

            char userChar = userGrid[(r * gridSize) + c];
            if (IsEmptyCell(userChar))
            {
                isComplete = false;
                continue;
            }

            char expectedUpper = char.ToUpperInvariant(answer[i]);
            char actualUpper = char.ToUpperInvariant(userChar);
            if (expectedUpper != actualUpper)
            {
                incorrectPositions.Add(new GridPosition(r, c));
            }
        }

        bool isCorrect = isComplete && incorrectPositions.Count == 0;
        return new WordValidationResult(isComplete, isCorrect, incorrectPositions);
    }
}
