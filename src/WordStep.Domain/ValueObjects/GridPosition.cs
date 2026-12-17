namespace WordStep.Domain.ValueObjects;

/// <summary>
/// Immutable zero-based coordinate inside a crossword matrix.
/// </summary>
/// <param name="Row">Zero-based row index.</param>
/// <param name="Col">Zero-based column index.</param>
public readonly record struct GridPosition(int Row, int Col);
