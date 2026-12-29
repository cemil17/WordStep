using WordStep.Application.Models;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;

namespace WordStep.Mobile.Services;

/// <summary>
/// Holds transient navigation payloads between Dashboard, Game, and Summary screens without reflection.
/// </summary>
public sealed class PuzzleSessionService
{
    public GeneratedPuzzle? PendingPuzzle { get; private set; }

    public SavedPuzzleState? PendingSavedState { get; private set; }

    public PuzzleSummaryPayload? CompletedSummary { get; private set; }

    public string PendingLanguageCode { get; private set; } = "en";

    public void StartNewPuzzle(GeneratedPuzzle puzzle, string? languageCode = null)
    {
        ArgumentNullException.ThrowIfNull(puzzle);
        PendingPuzzle = puzzle;
        PendingSavedState = null;
        CompletedSummary = null;
        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            PendingLanguageCode = languageCode.Trim().ToLowerInvariant();
        }
    }

    public void ResumePuzzle(SavedPuzzleState savedState)
    {
        ArgumentNullException.ThrowIfNull(savedState);
        PendingSavedState = savedState;
        PendingPuzzle = null;
        CompletedSummary = null;
        if (!string.IsNullOrWhiteSpace(savedState.LanguageCode))
        {
            PendingLanguageCode = savedState.LanguageCode.Trim().ToLowerInvariant();
        }
    }

    public void SetCompletedSummary(PuzzleSummaryPayload summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        CompletedSummary = summary;
        PendingPuzzle = null;
        PendingSavedState = null;
    }

public void SetPendingLanguage(string languageCode)
{
    if (!string.IsNullOrWhiteSpace(languageCode))
    {
        PendingLanguageCode = languageCode.Trim().ToLowerInvariant();
    }
}


    public void ClearActive()
    {
        PendingPuzzle = null;
        PendingSavedState = null;
    }
}

public sealed record PuzzleSummaryPayload(
    string LanguageCode,
    CefrLevel Level,
    string Category,
    int ElapsedSeconds,
    int HintsUsedCount,
    int EarnedXp,
    IReadOnlyList<WordClue> SolvedClues);