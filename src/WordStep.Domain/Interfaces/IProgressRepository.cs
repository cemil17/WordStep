using WordStep.Domain.Entities;

namespace WordStep.Domain.Interfaces;

/// <summary>
/// Persists and queries per-word user learning and SRS progress.
/// </summary>
public interface IProgressRepository
{
    Task<UserProgress?> GetByWordIdAsync(int wordId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserProgress>> GetByWordIdsAsync(
        IEnumerable<int> wordIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserProgress>> GetAllAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(UserProgress progress, CancellationToken cancellationToken = default);

    Task RecordAttemptAsync(
        int wordId,
        bool isCorrect,
        bool usedSolveHint = false,
        CancellationToken cancellationToken = default);
}
