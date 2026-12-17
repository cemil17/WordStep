using WordStep.Domain.ValueObjects;

namespace WordStep.Application.Models;

/// <summary>
/// Result of validating a user's current grid letters against a <see cref="Domain.Entities.WordClue"/>.
/// </summary>
public sealed record WordValidationResult(
    bool IsComplete,
    bool IsCorrect,
    IReadOnlyList<GridPosition> IncorrectPositions);
