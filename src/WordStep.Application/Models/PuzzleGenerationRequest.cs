using WordStep.Domain.Enums;

namespace WordStep.Application.Models;

/// <summary>
/// Parameters controlling crossword puzzle generation.
/// </summary>
public sealed record PuzzleGenerationRequest
{
    public required CefrLevel TargetLevel { get; init; }

    public string? Category { get; init; }

    public int? GridSize { get; init; }

    public int TargetWordCount { get; init; } = 8;

    public int? RandomSeed { get; init; }

    public string LanguageCode { get; init; } = "en";
}
