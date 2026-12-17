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

    public void StartNewPuzzle(GeneratedPuzzle puzzle)
    {
        ArgumentNullException.ThrowIfNull(puzzle);
        PendingPuzzle = puzzle;
        PendingSavedState = null;
        CompletedSummary = null;
    }

    public void ResumePuzzle(SavedPuzzleState savedState)
    {
        ArgumentNullException.ThrowIfNull(savedState);
        PendingSavedState = savedState;
        PendingPuzzle = null;
        CompletedSummary = null;
    }

    public void SetCompletedSummary(PuzzleSummaryPayload summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        CompletedSummary = summary;
        PendingPuzzle = null;
        PendingSavedState = null;
    }

    public void ClearActive()
    {
        PendingPuzzle = null;
        PendingSavedState = null;
    }
}

public sealed record PuzzleSummaryPayload(
    CefrLevel Level,
    string Category,
    int ElapsedSeconds,
    int HintsUsedCount,
    int EarnedXp,
    IReadOnlyList<WordClue> SolvedClues);
