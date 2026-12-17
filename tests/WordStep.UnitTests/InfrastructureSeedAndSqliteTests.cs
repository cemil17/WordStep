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
    private static readonly string[] SupportedLanguages = ["en", "es", "de", "it", "fr", "pt"];

    [Fact]
    public async Task EmbeddedSeedWords_HasHundredCuratedUniqueWordsPerLanguageAndCefrLevel()
    {
        IReadOnlyList<Word> words = await DatabaseSeeder.LoadEmbeddedSeedWordsAsync();

        int expectedTotal = SupportedLanguages.Length * 6 * 100; // 3600
        Assert.Equal(expectedTotal, words.Count);

        int uniqueCount = words
            .Select(w => (w.LanguageCode.ToLowerInvariant(), w.Text.ToUpperInvariant()))
            .Distinct()
            .Count();

        Assert.Equal(expectedTotal, uniqueCount);

        foreach (CefrLevel level in Enum.GetValues<CefrLevel>())
        {
            List<Word> levelWords = words.Where(w => w.Level == level).ToList();
            Assert.Equal(SupportedLanguages.Length * 100, levelWords.Count);

            foreach (string lang in SupportedLanguages)
            {
                int langCount = levelWords.Count(w => string.Equals(w.LanguageCode, lang, StringComparison.OrdinalIgnoreCase));
                Assert.Equal(100, langCount);
            }

            int maxGridSize = CrosswordGeneratorEngine.GetDefaultGridSize(level);
            foreach (Word word in levelWords)
            {
                string gridText = string.IsNullOrWhiteSpace(word.NormalizedGridText)
                    ? word.Text
                    : word.NormalizedGridText;

                Assert.InRange(gridText.Length, 3, maxGridSize);
                Assert.All(gridText, ch => Assert.InRange(ch, 'A', 'Z'));
                Assert.False(string.IsNullOrWhiteSpace(word.TurkishMeaning));
                Assert.False(string.IsNullOrWhiteSpace(word.Category));
                Assert.Contains("_____", word.ExampleSentence, StringComparison.Ordinal);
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

            int firstSeedCount = await seeder.SeedIfEmptyAsync();
            int secondSeedCount = await seeder.SeedIfEmptyAsync();

            int expectedTotal = SupportedLanguages.Length * 6 * 100; // 3600
            Assert.Equal(expectedTotal, firstSeedCount);
            Assert.Equal(0, secondSeedCount);
            Assert.Equal(expectedTotal, await wordRepo.GetCountAsync());

            IReadOnlyList<Word> a1Words = await wordRepo.GetByLevelAsync(CefrLevel.A1, languageCode: "en");
            Assert.Equal(100, a1Words.Count);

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
                        ClueText = a1Words[0].TurkishMeaning,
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
