using System.Text.Json;
using SQLite;
using WordStep.Domain.Entities;
using WordStep.Domain.Interfaces;
using WordStep.Infrastructure.Persistence;
using WordStep.Infrastructure.Persistence.Entities;
using WordStep.Infrastructure.Serialization;

namespace WordStep.Infrastructure.Repositories;

/// <summary>
/// SQLite-backed implementation of <see cref="IPuzzleStateRepository"/> using AOT-safe JSON serialization.
/// </summary>
public sealed class SqlitePuzzleStateRepository(WordStepDbContext dbContext) : IPuzzleStateRepository
{
    private const int ActivePuzzleSlotId = 1;

    public async Task<SavedPuzzleState?> GetActivePuzzleAsync(CancellationToken cancellationToken = default)
    {
        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        SavedPuzzleRecord? record = await conn.FindAsync<SavedPuzzleRecord>(ActivePuzzleSlotId).ConfigureAwait(false);
        if (record is null || string.IsNullOrWhiteSpace(record.StateJson))
        {
            return null;
        }

        return JsonSerializer.Deserialize(record.StateJson, WordStepJsonContext.Default.SavedPuzzleState);
    }

    public async Task SaveActivePuzzleAsync(SavedPuzzleState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);

        state.Id = ActivePuzzleSlotId;
        state.SavedAtUtc = DateTimeOffset.UtcNow;

        string json = JsonSerializer.Serialize(state, WordStepJsonContext.Default.SavedPuzzleState);
        SavedPuzzleRecord record = new()
        {
            Id = ActivePuzzleSlotId,
            StateJson = json,
            SavedAtUnixMs = state.SavedAtUtc.ToUnixTimeMilliseconds()
        };

        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await conn.InsertOrReplaceAsync(record).ConfigureAwait(false);
    }

    public async Task ClearActivePuzzleAsync(CancellationToken cancellationToken = default)
    {
        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await conn.DeleteAsync<SavedPuzzleRecord>(ActivePuzzleSlotId).ConfigureAwait(false);
    }
}
