using SQLite;
using WordStep.Infrastructure.Persistence.Entities;

namespace WordStep.Infrastructure.Persistence;

/// <summary>
/// Manages the SQLite connection lifecycle and schema initialization for WordStep.
/// </summary>
public sealed class WordStepDbContext : IAsyncDisposable
{
    private static int _batteriesInitialized;
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _tablesCreated;

    public WordStepDbContext(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _databasePath = databasePath;

        if (Interlocked.Exchange(ref _batteriesInitialized, 1) == 0)
        {
            SQLitePCL.Batteries_V2.Init();
        }
    }

    public string DatabasePath => _databasePath;

    public async Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is not null && _tablesCreated)
        {
            return _connection;
        }

        await _initLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connection is null)
            {
                string? directory = Path.GetDirectoryName(_databasePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                _connection = new SQLiteAsyncConnection(_databasePath);
            }

            if (!_tablesCreated)
            {
                await _connection.CreateTableAsync<WordRecord>().ConfigureAwait(false);
                List<SQLiteConnection.ColumnInfo> columns = await _connection.GetTableInfoAsync("Words").ConfigureAwait(false);
                if (!columns.Any(static c => string.Equals(c.Name, "BridgeClue", StringComparison.OrdinalIgnoreCase)))
                {
                    await _connection.ExecuteAsync("ALTER TABLE Words ADD COLUMN BridgeClue TEXT NOT NULL DEFAULT ''").ConfigureAwait(false);
                }

                await _connection.CreateTableAsync<UserProgressRecord>().ConfigureAwait(false);
                await _connection.CreateTableAsync<SavedPuzzleRecord>().ConfigureAwait(false);
                _tablesCreated = true;
            }

            return _connection;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync().ConfigureAwait(false);
            _connection = null;
        }

        _initLock.Dispose();
    }
}
