using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;

namespace WordStep.Application.Services;



/// <summary>
/// Selects candidate vocabulary words using the Simple SRS 20/80 ratio
/// (20% words with MistakeCount &gt; 0, 80% unseen or low-mastery words).
/// </summary>
public sealed class WordSelector(
    IWordRepository wordRepository,
    IProgressRepository progressRepository)
{
    public const double ReviewRatio = 0.20;
    private const int MinimumCategoryPoolSize = 8;

    public async Task<IReadOnlyList<Word>> SelectCandidateWordsAsync(
        CefrLevel targetLevel,
        string? category = null,
        int desiredPoolSize = 25,
        Random? random = null,
        CancellationToken cancellationToken = default,
        string languageCode = "en")
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(desiredPoolSize);

        string normalizedLang = string.IsNullOrWhiteSpace(languageCode)
            ? "en"
            : languageCode.Trim().ToLowerInvariant();

        IReadOnlyList<Word> levelWords = await wordRepository
            .GetByLevelAsync(targetLevel, category, cancellationToken, normalizedLang)
            .ConfigureAwait(false);

        // Fallback: Eğer kategori filtresi çok az kelime döndürdüyse (ör. B1 + Daily Life = 2 kelime),
        // aynı CEFR seviyesinin ve aynı dilin diğer kategorilerinden otomatik tamamla.
        if (!string.IsNullOrWhiteSpace(category) && levelWords.Count < Math.Min(desiredPoolSize, MinimumCategoryPoolSize))
        {
            IReadOnlyList<Word> allLevelWords = await wordRepository
                .GetByLevelAsync(targetLevel, null, cancellationToken, normalizedLang)
                .ConfigureAwait(false);

            HashSet<int> existingIds = levelWords.Select(static w => w.Id).ToHashSet();
            List<Word> combined = [.. levelWords];

            foreach (Word word in allLevelWords)
            {
                if (existingIds.Add(word.Id))
                {
                    combined.Add(word);
                }
            }

            levelWords = combined;
        }

        if (levelWords.Count == 0)
        {
            return [];
        }

        IReadOnlyList<UserProgress> progressEntries = await progressRepository
            .GetByWordIdsAsync(levelWords.Select(static w => w.Id), cancellationToken)
            .ConfigureAwait(false);

        Dictionary<int, UserProgress> progressByWordId = progressEntries
            .ToDictionary(static p => p.WordId);

        return SelectFromPool(levelWords, progressByWordId, desiredPoolSize, random);
    }

    /// <summary>
    /// Applies the 20% mistake-review / 80% unseen-or-low-mastery selection policy over an in-memory word pool.
    /// </summary>
    public IReadOnlyList<Word> SelectFromPool(
        IReadOnlyList<Word> levelWords,
        IReadOnlyDictionary<int, UserProgress> progressByWordId,
        int desiredPoolSize,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(levelWords);
        ArgumentNullException.ThrowIfNull(progressByWordId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(desiredPoolSize);

        if (levelWords.Count == 0)
        {
            return [];
        }

        Random rng = random ?? Random.Shared;
        int totalToSelect = Math.Min(desiredPoolSize, levelWords.Count);
        int targetReviewCount = (int)Math.Round(totalToSelect * ReviewRatio, MidpointRounding.AwayFromZero);

        List<(Word Word, int MistakeCount, DateTimeOffset LastReviewed)> mistakeBucket = [];
        List<(Word Word, int MasteryLevel, int SeenCount)> freshBucket = [];

        foreach (Word word in levelWords)
        {
            if (progressByWordId.TryGetValue(word.Id, out UserProgress? progress) && progress.MistakeCount > 0)
            {
                mistakeBucket.Add((
                    word,
                    progress.MistakeCount,
                    progress.LastReviewedAtUtc ?? DateTimeOffset.MinValue));
            }
            else
            {
                int mastery = progress?.MasteryLevel ?? 0;
                int seen = progress?.SeenCount ?? 0;
                freshBucket.Add((word, mastery, seen));
            }
        }

        Shuffle(mistakeBucket, rng);
        List<Word> orderedMistakes = mistakeBucket
            .OrderByDescending(static x => x.MistakeCount)
            .ThenBy(static x => x.LastReviewed)
            .Select(static x => x.Word)
            .ToList();

        Shuffle(freshBucket, rng);
        List<Word> orderedFresh = freshBucket
            .OrderBy(static x => x.MasteryLevel)
            .ThenBy(static x => x.SeenCount)
            .Select(static x => x.Word)
            .ToList();

        int actualReviewCount = Math.Min(targetReviewCount, orderedMistakes.Count);
        int remainingSlots = totalToSelect - actualReviewCount;
        int actualFreshCount = Math.Min(remainingSlots, orderedFresh.Count);

        List<Word> selected = new(totalToSelect);
        selected.AddRange(orderedMistakes.Take(actualReviewCount));
        selected.AddRange(orderedFresh.Take(actualFreshCount));

        if (selected.Count < totalToSelect && orderedMistakes.Count > actualReviewCount)
        {
            int deficit = totalToSelect - selected.Count;
            selected.AddRange(orderedMistakes.Skip(actualReviewCount).Take(deficit));
        }

        return selected;
    }

    private static void Shuffle<T>(List<T> items, Random rng)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
