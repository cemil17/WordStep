using WordStep.Application.Models;
using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.ValueObjects;
using WordStep.Infrastructure.Persistence;
using WordStep.Infrastructure.Repositories;

namespace WordStep.UnitTests;

public sealed class InfrastructureSeedAndSqliteTests
{
    private static readonly string[] SupportedLanguages = ["en", "es", "de", "it", "fr", "pt", "tr"];

    [Fact]
    public async Task EmbeddedSeedWords_HasHundredCuratedUniqueWordsPerLanguageAndCefrLevel()
    {
        IReadOnlyList<Word> words = await DatabaseSeeder.LoadEmbeddedSeedWordsAsync();

        Assert.NotEmpty(words);
        Assert.Equal(4248, words.Count);

        List<Word> uniqueWords = words
            .GroupBy(w => (w.LanguageCode.ToLowerInvariant(), w.Text.ToUpperInvariant()))
            .Select(g => g.First())
            .ToList();

        Assert.Equal(4216, uniqueWords.Count);

        foreach (string lang in SupportedLanguages)
        {
            Assert.Contains(uniqueWords, w => string.Equals(w.LanguageCode, lang, StringComparison.OrdinalIgnoreCase));
        }

        foreach (CefrLevel level in Enum.GetValues<CefrLevel>())
        {
            List<Word> levelWords = uniqueWords.Where(w => w.Level == level).ToList();
            Assert.NotEmpty(levelWords);

            foreach (string lang in SupportedLanguages)
            {
                int langCount = levelWords.Count(w => string.Equals(w.LanguageCode, lang, StringComparison.OrdinalIgnoreCase));
                Assert.True(langCount > 0, $"Missing words for language '{lang}' at level '{level}'.");
            }

            int maxGridSize = CrosswordGeneratorEngine.GetDefaultGridSize(level);
            foreach (Word word in levelWords)
            {
                string gridText = string.IsNullOrWhiteSpace(word.NormalizedGridText)
                    ? word.Text
                    : word.NormalizedGridText;

                int minGridSize = Math.Min(3, gridText.Length);
                int effectiveMaxGridSize = Math.Max(maxGridSize, gridText.Length);
                Assert.InRange(gridText.Length, minGridSize, effectiveMaxGridSize);

                Assert.All(gridText, ch => Assert.True(char.IsLetterOrDigit(ch), $"Unexpected char '{ch}' in '{gridText}'."));
                Assert.False(string.IsNullOrWhiteSpace(word.Meaning));
                Assert.False(string.IsNullOrWhiteSpace(word.TargetClue));
                Assert.False(string.IsNullOrWhiteSpace(word.Category));
                Assert.False(string.IsNullOrWhiteSpace(word.ExampleSentence));
            }
        }
    }

    [Fact]
    public async Task SqliteRepositoriesAndSeeder_RoundTripWordsProgressPuzzleStateAndGeneratePuzzles()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"wordstep_test_{Guid.NewGuid():N}.db3");

        try
        {
            await using WordStepDbContext dbContext = new(dbPath);
            SqliteWordRepository wordRepo = new(dbContext);
            SqliteProgressRepository progressRepo = new(dbContext);
            SqlitePuzzleStateRepository puzzleRepo = new(dbContext);
            DatabaseSeeder seeder = new(wordRepo);

            IReadOnlyList<Word> embeddedWords = await DatabaseSeeder.LoadEmbeddedSeedWordsAsync();
            int expectedUniqueTotal = embeddedWords
                .Select(w => (Lang: (w.LanguageCode ?? "en").Trim().ToLowerInvariant(), Key: (w.Text ?? string.Empty).Trim().ToUpperInvariant()))
                .Distinct()
                .Count();

            int firstSeedCount = await seeder.SeedIfEmptyAsync();
            int secondSeedCount = await seeder.SeedIfEmptyAsync();

            Assert.Equal(expectedUniqueTotal, firstSeedCount);
            Assert.Equal(0, secondSeedCount);
            Assert.Equal(expectedUniqueTotal, await wordRepo.GetCountAsync());

            IReadOnlyList<Word> a1Words = await wordRepo.GetByLevelAsync(CefrLevel.A1, languageCode: "en");
            Assert.NotEmpty(a1Words);

            int sampleWordId = a1Words[0].Id;
            await progressRepo.RecordAttemptAsync(sampleWordId, isCorrect: false);
            await progressRepo.RecordAttemptAsync(sampleWordId, isCorrect: true);

            UserProgress? progress = await progressRepo.GetByWordIdAsync(sampleWordId);
            Assert.NotNull(progress);
            Assert.Equal(2, progress.SeenCount);
            Assert.Equal(1, progress.MistakeCount);
            Assert.Equal(1, progress.CorrectCount);
            Assert.Equal(1, progress.MasteryLevel);

            WordSelector selector = new(wordRepo, progressRepo);
            CrosswordGeneratorEngine engine = new(selector, new BoardValidator());

            foreach (string lang in SupportedLanguages)
            {
                foreach (CefrLevel level in Enum.GetValues<CefrLevel>())
                {
                    GeneratedPuzzle puzzle = await engine.GenerateAsync(new PuzzleGenerationRequest
                    {
                        TargetLevel = level,
                        TargetWordCount = 6,
                        RandomSeed = 100 + (int)level,
                        LanguageCode = lang
                    });

                    Assert.True(puzzle.PlacedWordCount >= CrosswordGeneratorEngine.MinimumWordsPerBoard);
                }
            }

            SavedPuzzleState state = new()
            {
                LanguageCode = "en",
                TargetLevel = CefrLevel.A1,
                Category = "Food & Drink",
                GridSize = 9,
                UserGridRows = Enumerable.Repeat(new string(' ', 9), 9).ToList(),
                LockedCells = [new GridPosition(4, 3)],
                ActiveRow = 4,
                ActiveCol = 4,
                ActiveDirection = WordDirection.Across,
                ElapsedSeconds = 42,
                HintsUsedCount = 1,
                Clues =
                [
                    new WordClue
                    {
                        WordId = sampleWordId,
                        Number = 1,
                        Answer = a1Words[0].Text,
                        ClueText = string.IsNullOrWhiteSpace(a1Words[0].TargetClue)
                            ? a1Words[0].Meaning
                            : a1Words[0].TargetClue,
                        TargetClue = a1Words[0].TargetClue,
                        Meaning = a1Words[0].Meaning,
                        ExampleSentence = a1Words[0].ExampleSentence,
                        Level = CefrLevel.A1,
                        Category = a1Words[0].Category,
                        Direction = WordDirection.Across,
                        StartRow = 4,
                        StartCol = 2
                    }
                ]
            };

            await puzzleRepo.SaveActivePuzzleAsync(state);
            SavedPuzzleState? restored = await puzzleRepo.GetActivePuzzleAsync();

            Assert.NotNull(restored);
            Assert.Equal("en", restored.LanguageCode);
            Assert.Equal(CefrLevel.A1, restored.TargetLevel);
            Assert.Equal(42, restored.ElapsedSeconds);
            Assert.Single(restored.Clues);
            Assert.Equal(a1Words[0].Text, restored.Clues[0].Answer);
            Assert.Equal([new GridPosition(4, 3)], restored.LockedCells);

            await puzzleRepo.ClearActivePuzzleAsync();
            Assert.Null(await puzzleRepo.GetActivePuzzleAsync());
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }
}
