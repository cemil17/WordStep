using SQLite;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;
using WordStep.Infrastructure.Persistence;
using WordStep.Infrastructure.Persistence.Entities;

namespace WordStep.Infrastructure.Repositories;

/// <summary>
/// SQLite-backed implementation of <see cref="IWordRepository"/>.
/// </summary>
public sealed class SqliteWordRepository(WordStepDbContext dbContext) : IWordRepository
{
    public async Task<IReadOnlyList<Word>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<WordRecord> records = await conn.Table<WordRecord>().ToListAsync().ConfigureAwait(false);
        return records.Select(ToDomain).ToList();
    }

    public async Task<IReadOnlyList<Word>> GetByLevelAsync(
        CefrLevel level,
        string? category = null,
        CancellationToken cancellationToken = default,
        string languageCode = "en")
    {
        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        int levelValue = (int)level;
        string normalizedLang = NormalizeLanguageCode(languageCode);

        List<WordRecord> records = await conn
            .Table<WordRecord>()
            .Where(r => r.Level == levelValue && r.LanguageCode == normalizedLang)
            .ToListAsync()
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(category))
        {
            string trimmedCategory = category.Trim();
            records = records
                .Where(r => string.Equals(r.Category, trimmedCategory, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return records.Select(ToDomain).ToList();
    }

    public async Task<Word?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        WordRecord? record = await conn.FindAsync<WordRecord>(id).ConfigureAwait(false);
        return record is null ? null : ToDomain(record);
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync(
        CefrLevel? level = null,
        CancellationToken cancellationToken = default)
    {
        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<WordRecord> records;

        if (level.HasValue)
        {
            int levelValue = (int)level.Value;
            records = await conn.Table<WordRecord>().Where(r => r.Level == levelValue).ToListAsync().ConfigureAwait(false);
        }
        else
        {
            records = await conn.Table<WordRecord>().ToListAsync().ConfigureAwait(false);
        }

        return records
            .Select(static r => r.Category)
            .Where(static c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
    {
        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await conn.Table<WordRecord>().CountAsync().ConfigureAwait(false);
    }

    public async Task UpsertRangeAsync(IEnumerable<Word> words, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(words);

        List<Word> wordList = [.. words];
        if (wordList.Count == 0)
        {
            return;
        }

        SQLiteAsyncConnection conn = await dbContext.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await conn.RunInTransactionAsync(syncConn =>
        {
            Dictionary<string, WordRecord> existingByKey = syncConn
                .Table<WordRecord>()
                .ToList()
                .ToDictionary(
                    static r => BuildCompositeKey(r.LanguageCode, r.Text),
                    StringComparer.OrdinalIgnoreCase);

            foreach (Word word in wordList)
            {
                if (string.IsNullOrWhiteSpace(word.Text))
                {
                    continue;
                }

                string normalizedLang = NormalizeLanguageCode(word.LanguageCode);
                string normalizedText = word.Text.Trim().ToUpperInvariant();
                string normalizedGridText = string.IsNullOrWhiteSpace(word.NormalizedGridText)
                    ? normalizedText
                    : word.NormalizedGridText.Trim().ToUpperInvariant();

                string compositeKey = BuildCompositeKey(normalizedLang, normalizedText);

                                if (existingByKey.TryGetValue(compositeKey, out WordRecord? existing))
                {
                    existing.LanguageCode = normalizedLang;
                    existing.NormalizedGridText = normalizedGridText;
                    existing.Meaning = word.Meaning;
                    existing.TargetClue = word.TargetClue;
                existing.BridgeClue = word.BridgeClue;
                    existing.ExampleSentence = word.ExampleSentence;
                    existing.Level = (int)word.Level;
                    existing.Category = word.Category;
                    existing.Phonetic = word.Phonetic;
                    syncConn.Update(existing);
                }
                else
                {
                    WordRecord inserted = new()
                    {
                        LanguageCode = normalizedLang,
                        Text = normalizedText,
                        NormalizedGridText = normalizedGridText,
                        Meaning = word.Meaning,
                        TargetClue = word.TargetClue,
                    BridgeClue = word.BridgeClue,
                        ExampleSentence = word.ExampleSentence,
                        Level = (int)word.Level,
                        Category = word.Category,
                        Phonetic = word.Phonetic
                    };
                    syncConn.Insert(inserted);
                    existingByKey[compositeKey] = inserted;
                }

            }
        }).ConfigureAwait(false);
    }

    private static string NormalizeLanguageCode(string? languageCode) =>
        string.IsNullOrWhiteSpace(languageCode) ? "en" : languageCode.Trim().ToLowerInvariant();

    private static string BuildCompositeKey(string languageCode, string text) =>
        $"{NormalizeLanguageCode(languageCode)}::{text.Trim().ToUpperInvariant()}";

        private static Word ToDomain(WordRecord record) => new()
    {
        Id = record.Id,
        LanguageCode = string.IsNullOrWhiteSpace(record.LanguageCode) ? "en" : record.LanguageCode,
        Text = record.Text,
        NormalizedGridText = string.IsNullOrWhiteSpace(record.NormalizedGridText) ? record.Text : record.NormalizedGridText,
        Meaning = record.Meaning,
        TargetClue = record.TargetClue,
        BridgeClue = record.BridgeClue,
        ExampleSentence = record.ExampleSentence,
        Level = (CefrLevel)record.Level,
        Category = record.Category,
        Phonetic = record.Phonetic
    };

}
