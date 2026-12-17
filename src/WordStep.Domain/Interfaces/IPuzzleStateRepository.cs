using WordStep.Domain.Entities;

namespace WordStep.Domain.Interfaces;

/// <summary>
/// Persists the active in-progress puzzle board across application lifecycle events.
/// </summary>
public interface IPuzzleStateRepository
{
    Task<SavedPuzzleState?> GetActivePuzzleAsync(CancellationToken cancellationToken = default);

    Task SaveActivePuzzleAsync(SavedPuzzleState state, CancellationToken cancellationToken = default);

    Task ClearActivePuzzleAsync(CancellationToken cancellationToken = default);
}
