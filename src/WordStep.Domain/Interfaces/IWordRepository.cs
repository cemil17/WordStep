using WordStep.Domain.Entities;
using WordStep.Domain.Enums;

namespace WordStep.Domain.Interfaces;

/// <summary>
/// Provides read and seed access to vocabulary words stored in the local database.
/// </summary>
public interface IWordRepository
{
     Task<IReadOnlyList<Word>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Word>> GetByLevelAsync(
        CefrLevel level,
        string? category = null,
        CancellationToken cancellationToken = default,
        string languageCode = "en");

    Task<Word?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetCategoriesAsync(
        CefrLevel? level = null,
        CancellationToken cancellationToken = default);

    Task<int> GetCountAsync(CancellationToken cancellationToken = default);

    Task UpsertRangeAsync(IEnumerable<Word> words, CancellationToken cancellationToken = default);


}
