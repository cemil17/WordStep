using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;

namespace WordStep.UnitTests;

public sealed class WordSelectorTests
{
    [Fact]
    public void SelectFromPool_EnforcesTwentyPercentMistakesAndEightyPercentFreshRatio()
    {
        List<Word> words = Enumerable.Range(1, 30)
            .Select(i => new Word
            {
                Id = i,
                Text = $"WORD{(char)('A' + (i % 26))}",
                Level = CefrLevel.A1,
                Category = "Daily"
            })
            .ToList();

        Dictionary<int, UserProgress> progress = new();
        // Words 1..8 have mistakes (more than 20% of 25 = 5).
        for (int i = 1; i <= 8; i++)
        {
            progress[i] = new UserProgress
            {
                WordId = i,
                SeenCount = 3,
                MistakeCount = i,
                MasteryLevel = 1
            };
        }

        // Words 9..15 have some mastery without mistakes.
        for (int i = 9; i <= 15; i++)
        {
            progress[i] = new UserProgress
            {
                WordId = i,
                SeenCount = 2,
                MistakeCount = 0,
                MasteryLevel = 2
            };
        }

        // Words 16..30 are unseen (no progress entry).
        WordSelector selector = new(new StubWordRepository(words), new StubProgressRepository(progress.Values));
        IReadOnlyList<Word> selected = selector.SelectFromPool(words, progress, desiredPoolSize: 25, random: new Random(42));

        Assert.Equal(25, selected.Count);

        int mistakeSelected = selected.Count(w => progress.TryGetValue(w.Id, out UserProgress? p) && p.MistakeCount > 0);
        int freshSelected = selected.Count - mistakeSelected;

        Assert.Equal(5, mistakeSelected);
        Assert.Equal(20, freshSelected);
        // Unseen words (mastery 0, seen 0) should all be prioritized before mastery 2 words.
        Assert.Equal(15, selected.Count(w => !progress.ContainsKey(w.Id)));
    }

    [Fact]
    public void SelectFromPool_BackfillsWithFreshWords_WhenNoMistakesExist()
    {
        List<Word> words = Enumerable.Range(1, 12)
            .Select(i => new Word { Id = i, Text = $"TERM{(char)('A' + i)}", Level = CefrLevel.A2 })
            .ToList();

        Dictionary<int, UserProgress> emptyProgress = [];
        WordSelector selector = new(new StubWordRepository(words), new StubProgressRepository([]));

        IReadOnlyList<Word> selected = selector.SelectFromPool(words, emptyProgress, desiredPoolSize: 10, random: new Random(7));

        Assert.Equal(10, selected.Count);
        Assert.Equal(10, selected.Select(w => w.Id).Distinct().Count());
    }

    [Fact]
    public async Task SelectCandidateWordsAsync_FiltersByLevelAndCategory()
    {
        List<Word> words =
        [
                    new() { Id = 1, Text = "APPLE", LanguageCode = "en", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 2, Text = "BREAD", LanguageCode = "en", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 3, Text = "MANZANA", LanguageCode = "es", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 4, Text = "PAN", LanguageCode = "es", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 5, Text = "APFEL", LanguageCode = "de", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 6, Text = "BROT", LanguageCode = "de", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 7, Text = "MELA", LanguageCode = "it", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 8, Text = "PANE", LanguageCode = "it", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 9, Text = "POMME", LanguageCode = "fr", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 10, Text = "PAIN", LanguageCode = "fr", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 11, Text = "MACA", LanguageCode = "pt", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 12, Text = "PAO", LanguageCode = "pt", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" }

        ];

        WordSelector selector = new(
            new StubWordRepository(words),
            new StubProgressRepository([new UserProgress { WordId = 1, MistakeCount = 2 }]));

        IReadOnlyList<Word> result = await selector.SelectCandidateWordsAsync(CefrLevel.A1, "Food", desiredPoolSize: 10);

        Assert.Equal(2, result.Count);
        Assert.All(result, w =>
        {
            Assert.Equal(CefrLevel.A1, w.Level);
            Assert.Contains(result, w => w.Category == "Food");
        });
    }

   [Fact]
public async Task SelectCandidateWordsAsync_FiltersStrictlyByLanguageCode()
{
    // Arrange
    List<Word> words =
    [
        new() { Id = 1, Text = "APPLE", LanguageCode = "en", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 2, Text = "BREAD", LanguageCode = "en", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 3, Text = "MANZANA", LanguageCode = "es", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 4, Text = "PAN", LanguageCode = "es", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 5, Text = "APFEL", LanguageCode = "de", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 6, Text = "BROT", LanguageCode = "de", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 7, Text = "MELA", LanguageCode = "it", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 8, Text = "PANE", LanguageCode = "it", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 9, Text = "POMME", LanguageCode = "fr", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 10, Text = "PAIN", LanguageCode = "fr", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" },
        new() { Id = 11, Text = "MACA", LanguageCode = "pt", Level = CefrLevel.A1, Category = "Food", Meaning = "elma" },
        new() { Id = 12, Text = "PAO", LanguageCode = "pt", Level = CefrLevel.A1, Category = "Food", Meaning = "ekmek" }
          ];

    WordSelector selector = new(new StubWordRepository(words), new StubProgressRepository([]));
    string[] langs = ["en", "es", "de", "it", "fr", "pt"];

    // Act & Assert
    foreach (string lang in langs)
    {
        IReadOnlyList<Word> result = await selector.SelectCandidateWordsAsync(
            CefrLevel.A1, category: "Food", desiredPoolSize: 10, random: new Random(42), languageCode: lang);

        Assert.Equal(2, result.Count);
        Assert.All(result, w => Assert.Equal(lang, w.LanguageCode));
    }
}


    [Fact]
    public async Task SelectCandidateWordsAsync_CategoryFallback_DoesNotLeakOtherLanguage()
    {
        // Arrange: ES + Travel kategorisinde sadece 1 kelime var (fallback tetiklenecek)
        List<Word> words =
        [
                  new() { Id = 1, Text = "TREN", LanguageCode = "es", Level = CefrLevel.A1, Category = "Travel", Meaning = "tren" },
        new() { Id = 2, Text = "CASA", LanguageCode = "es", Level = CefrLevel.A1, Category = "Home", Meaning = "ev" },
        new() { Id = 3, Text = "AGUA", LanguageCode = "es", Level = CefrLevel.A1, Category = "Food", Meaning = "su" },
        new() { Id = 4, Text = "TRAIN", LanguageCode = "en", Level = CefrLevel.A1, Category = "Travel", Meaning = "tren" },
        new() { Id = 5, Text = "HOUSE", LanguageCode = "en", Level = CefrLevel.A1, Category = "Home", Meaning = "ev" },
        new() { Id = 6, Text = "ZUG", LanguageCode = "de", Level = CefrLevel.A1, Category = "Travel", Meaning = "tren" }
     ];

        WordSelector selector = new(new StubWordRepository(words), new StubProgressRepository([]));

        // Act
        IReadOnlyList<Word> result = await selector.SelectCandidateWordsAsync(
            CefrLevel.A1,
            category: "Travel",
            desiredPoolSize: 10,
            random: new Random(42),
            languageCode: "es");

        // Assert: Fallback çalışıp diğer ES kategorilerini eklemeli, EN/DE kelimelerini almamalı
        Assert.Equal(3, result.Count);
        Assert.All(result, w => Assert.Equal("es", w.LanguageCode));
    }

    private sealed class StubWordRepository(IReadOnlyList<Word> words) : IWordRepository
    {
        public Task<IReadOnlyList<Word>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(words);

        public Task<IReadOnlyList<Word>> GetByLevelAsync(
            CefrLevel level,
            string? category = null,
            CancellationToken cancellationToken = default,
            string languageCode = "en")
        {
            IReadOnlyList<Word> filtered = words
                .Where(w => w.Level == level &&
                            string.Equals(w.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase) &&
                            (string.IsNullOrWhiteSpace(category) ||
                             string.Equals(w.Category, category, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            return Task.FromResult(filtered);
        }

        public Task<Word?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(words.FirstOrDefault(w => w.Id == id));

        public Task<IReadOnlyList<string>> GetCategoriesAsync(CefrLevel? level = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(words.Select(w => w.Category).Distinct().ToList());

        public Task<int> GetCountAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(words.Count);

        public Task UpsertRangeAsync(IEnumerable<Word> items, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubProgressRepository(IEnumerable<UserProgress> entries) : IProgressRepository
    {
        private readonly List<UserProgress> _entries = [.. entries];

        public Task<UserProgress?> GetByWordIdAsync(int wordId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_entries.FirstOrDefault(e => e.WordId == wordId));

        public Task<IReadOnlyList<UserProgress>> GetByWordIdsAsync(IEnumerable<int> wordIds, CancellationToken cancellationToken = default)
        {
            HashSet<int> set = [.. wordIds];
            IReadOnlyList<UserProgress> result = _entries.Where(e => set.Contains(e.WordId)).ToList();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<UserProgress>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UserProgress>>(_entries);

        public Task SaveAsync(UserProgress progress, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task RecordAttemptAsync(int wordId, bool isCorrect, bool usedSolveHint = false, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
