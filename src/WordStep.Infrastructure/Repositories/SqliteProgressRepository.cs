using SQLite;
using WordStep.Domain.Entities;
using WordStep.Domain.Interfaces;
using WordStep.Infrastructure.Persistence;
using WordStep.Infrastructure.Persistence.Entities;

namespace WordStep.Infrastructure.Repositories;

/// <summary>
/// SQLite-backed implementation of <see cref="IProgressRepository"/>.
/// </summary>
public sealed class SqliteProgressRepository(WordStepDbContext dbContext) : IProgressRepository
{
    public async Task<UserProgress?> GetByWordIdAsync(int wordId, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(wordId);

        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        UserProgressRecord? record = await conn
            .Table<UserProgressRecord>()
            .Where(r => r.WordId == wordId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);

        return record is null ? null : ToDomain(record);
    }

    public async Task<IReadOnlyList<UserProgress>> GetByWordIdsAsync(
        IEnumerable<int> wordIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wordIds);

        HashSet<int> idSet = [.. wordIds];
        if (idSet.Count == 0)
        {
            return [];
        }

        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<UserProgressRecord> all = await conn.Table<UserProgressRecord>().ToListAsync().ConfigureAwait(false);
        return all.Where(r => idSet.Contains(r.WordId)).Select(ToDomain).ToList();
    }

    public async Task<IReadOnlyList<UserProgress>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<UserProgressRecord> all = await conn.Table<UserProgressRecord>().ToListAsync().ConfigureAwait(false);
        return all.Select(ToDomain).ToList();
    }

    public async Task SaveAsync(UserProgress progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(progress.WordId);

        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        UserProgressRecord? existing = await conn
            .Table<UserProgressRecord>()
            .Where(r => r.WordId == progress.WordId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);

        UserProgressRecord record = ToRecord(progress);
        if (existing is not null)
        {
            record.Id = existing.Id;
            await conn.UpdateAsync(record).ConfigureAwait(false);
            progress.Id = existing.Id;
        }
        else
        {
            await conn.InsertAsync(record).ConfigureAwait(false);
            progress.Id = record.Id;
        }
    }

    public async Task RecordAttemptAsync(
        int wordId,
        bool isCorrect,
        bool usedSolveHint = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(wordId);

        UserProgress progress = await GetByWordIdAsync(wordId, cancellationToken).ConfigureAwait(false)
            ?? new UserProgress { WordId = wordId };

        DateTimeOffset now = DateTimeOffset.UtcNow;
        progress.SeenCount++;
        progress.LastReviewedAtUtc = now;

        if (isCorrect && !usedSolveHint)
        {
            progress.CorrectCount++;
            progress.MasteryLevel = Math.Min(5, progress.MasteryLevel + 1);
            int intervalDays = progress.MasteryLevel switch
            {
                1 => 1,
                2 => 3,
                3 => 7,
                4 => 14,
                _ => 30
            };
            progress.NextReviewAtUtc = now.AddDays(intervalDays);
        }
        else
        {
            progress.MistakeCount++;
            progress.MasteryLevel = Math.Max(0, progress.MasteryLevel - 1);
            progress.NextReviewAtUtc = now.AddHours(4);
        }

        await SaveAsync(progress, cancellationToken).ConfigureAwait(false);
    }

    private static UserProgress ToDomain(UserProgressRecord record) => new()
    {
        Id = record.Id,
        WordId = record.WordId,
        SeenCount = record.SeenCount,
        CorrectCount = record.CorrectCount,
        MistakeCount = record.MistakeCount,
        MasteryLevel = record.MasteryLevel,
        LastReviewedAtUtc = record.LastReviewedAtUnixMs.HasValue
            ? DateTimeOffset.FromUnixTimeMilliseconds(record.LastReviewedAtUnixMs.Value)
            : null,
        NextReviewAtUtc = record.NextReviewAtUnixMs.HasValue
            ? DateTimeOffset.FromUnixTimeMilliseconds(record.NextReviewAtUnixMs.Value)
            : null
    };

    private static UserProgressRecord ToRecord(UserProgress progress) => new()
    {
        Id = progress.Id,
        WordId = progress.WordId,
        SeenCount = progress.SeenCount,
        CorrectCount = progress.CorrectCount,
        MistakeCount = progress.MistakeCount,
        MasteryLevel = progress.MasteryLevel,
        LastReviewedAtUnixMs = progress.LastReviewedAtUtc?.ToUnixTimeMilliseconds(),
        NextReviewAtUnixMs = progress.NextReviewAtUtc?.ToUnixTimeMilliseconds()
    };
}
