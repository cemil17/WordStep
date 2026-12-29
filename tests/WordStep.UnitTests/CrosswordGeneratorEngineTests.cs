using WordStep.Application.Models;
using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;

namespace WordStep.UnitTests;

public sealed class CrosswordGeneratorEngineTests
{
    private readonly BoardValidator _validator = new();

    [Theory]
    [InlineData(CefrLevel.A1, 9)]
    [InlineData(CefrLevel.A2, 9)]
    [InlineData(CefrLevel.B1, 9)]
    [InlineData(CefrLevel.B2, 9)]
    [InlineData(CefrLevel.C1, 10)]
    [InlineData(CefrLevel.C2, 10)]
    public void GetDefaultGridSize_ScalesBoardForC1AndC2(CefrLevel level, int expectedSize)
    {
        Assert.Equal(expectedSize, CrosswordGeneratorEngine.GetDefaultGridSize(level));
    }

    [Fact]
    public void GenerateFromCandidates_CreatesConnectedValidBoardWithExpectedScoring()
    {
        List<Word> words = BuildSamplePool(CefrLevel.A1,
            "APPLE", "WATER", "TRAIN", "CHAIR", "BREAD", "HOUSE",
            "PLANT", "SMILE", "TABLE", "LIGHT", "HEART", "STONE");

        CrosswordGeneratorEngine engine = CreateEngine(words);
        PuzzleGenerationRequest request = new()
        {
            TargetLevel = CefrLevel.A1,
            Category = "Everyday",
            TargetWordCount = 8,
            RandomSeed = 12345
        };

        GeneratedPuzzle puzzle = engine.GenerateFromCandidates(words, request);

        Assert.Equal(9, puzzle.GridSize);
        Assert.True(puzzle.PlacedWordCount >= CrosswordGeneratorEngine.MinimumWordsPerBoard);
        Assert.True(puzzle.IntersectionCount >= puzzle.PlacedWordCount - 1);
        Assert.Equal((puzzle.IntersectionCount * 10) + puzzle.PlacedWordCount, puzzle.Score);

        VerifyBoardInvariants(puzzle);
    }

    [Fact]
    public void GenerateFromCandidates_SkipsUnplaceableWordsGracefully()
    {
        List<Word> words = BuildSamplePool(CefrLevel.B1,
            "ZZZZZ", "QQQQQ", "WATER", "TRAIN", "CHAIR", "HEART", "STONE", "LIGHT");

        CrosswordGeneratorEngine engine = CreateEngine(words);
        PuzzleGenerationRequest request = new()
        {
            TargetLevel = CefrLevel.B1,
            TargetWordCount = 8,
            RandomSeed = 99
        };

        GeneratedPuzzle puzzle = engine.GenerateFromCandidates(words, request);

        Assert.True(puzzle.PlacedWordCount >= CrosswordGeneratorEngine.MinimumWordsPerBoard);
        Assert.DoesNotContain(puzzle.Clues, c => c.Answer is "ZZZZZ" or "QQQQQ");
        VerifyBoardInvariants(puzzle);
    }

    [Fact]
    public void GenerateFromCandidates_SameRandomSeed_ProducesIdenticalPuzzle()
    {
        List<Word> words = BuildSamplePool(CefrLevel.C1,
            "STRATEGY", "EVIDENCE", "RESOURCE", "ANALYZE", "CRITERIA",
            "INSIGHT", "CONTEXT", "OUTCOME", "PATTERN", "BALANCE");

        CrosswordGeneratorEngine engine = CreateEngine(words);
        PuzzleGenerationRequest request = new()
        {
            TargetLevel = CefrLevel.C1,
            TargetWordCount = 7,
            RandomSeed = 2026
        };

        GeneratedPuzzle first = engine.GenerateFromCandidates(words, request);
        GeneratedPuzzle second = engine.GenerateFromCandidates(words, request);

        Assert.Equal(10, first.GridSize);
        Assert.Equal(first.ToSolutionRows(), second.ToSolutionRows());
        Assert.Equal(first.Score, second.Score);
    }

    [Fact]
    public void GenerateFromCandidates_ThrowsWhenNoUsableWordsExist()
    {
        List<Word> words = [new() { Id = 1, Text = "A", Level = CefrLevel.A1 }];
        CrosswordGeneratorEngine engine = CreateEngine(words);

        Assert.Throws<InvalidOperationException>(() =>
            engine.GenerateFromCandidates(words, new PuzzleGenerationRequest { TargetLevel = CefrLevel.A1 }));
    }

    private CrosswordGeneratorEngine CreateEngine(IReadOnlyList<Word> words)
    {
        WordSelector selector = new(new DummyWordRepo(words), new DummyProgressRepo());
        return new CrosswordGeneratorEngine(selector, _validator);
    }

        private static List<Word> BuildSamplePool(CefrLevel level, params string[] texts) =>
        texts.Select((text, index) => new Word
        {
            Id = index + 1,
            Text = text,
            Meaning = $"Anlam {index + 1}",
            TargetClue = $"Target clue for item {index + 1}",
            ExampleSentence = $"This is _____ {index + 1}.",
            Level = level,
            Category = "General"
        }).ToList();


    private void VerifyBoardInvariants(GeneratedPuzzle puzzle)
    {
        int size = puzzle.GridSize;
        char[] grid = new char[size * size];
        Array.Fill(grid, ' ');

        // Replay placements through BoardValidator in clue order? Not necessarily clue order for intersection check,
        // so first verify every cell matches solution grid and head/tail caps are empty.
        foreach (WordClue clue in puzzle.Clues)
        {
            int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
            int dCol = clue.Direction == WordDirection.Across ? 1 : 0;

            for (int i = 0; i < clue.Length; i++)
            {
                int r = clue.StartRow + (dRow * i);
                int c = clue.StartCol + (dCol * i);
                Assert.Equal(clue.Answer[i], puzzle.GetSolutionChar(r, c));
                grid[(r * size) + c] = clue.Answer[i];
            }

            // Head and tail boundary caps must be out-of-bounds or blank.
            int headR = clue.StartRow - dRow;
            int headC = clue.StartCol - dCol;
            if (headR >= 0 && headC >= 0)
            {
                Assert.Equal(' ', puzzle.GetSolutionChar(headR, headC));
            }

            int tailR = clue.StartRow + (dRow * clue.Length);
            int tailC = clue.StartCol + (dCol * clue.Length);
            if (tailR < size && tailC < size)
            {
                Assert.Equal(' ', puzzle.GetSolutionChar(tailR, tailC));
            }
        }

        // Verify clue numbering is monotonic in row-major order and shared starts share clue number.
        int previousCell = -1;
        int previousNumber = 0;
        foreach (WordClue clue in puzzle.Clues)
        {
            int cell = (clue.StartRow * size) + clue.StartCol;
            if (cell == previousCell)
            {
                Assert.Equal(previousNumber, clue.Number);
            }
            else
            {
                Assert.True(cell > previousCell);
                Assert.True(clue.Number > previousNumber);
            }

            previousCell = cell;
            previousNumber = clue.Number;
        }
    }

    private sealed class DummyWordRepo(IReadOnlyList<Word> words) : IWordRepository
    {
        public Task<IReadOnlyList<Word>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult(words);
        public Task<IReadOnlyList<Word>> GetByLevelAsync(CefrLevel level, string? category = null, CancellationToken cancellationToken = default, string languageCode = "en") => Task.FromResult(words);
        public Task<Word?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Word?>(null);
        public Task<IReadOnlyList<string>> GetCategoriesAsync(CefrLevel? level = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>([]);
        public Task<int> GetCountAsync(CancellationToken cancellationToken = default) => Task.FromResult(words.Count);
        public Task UpsertRangeAsync(IEnumerable<Word> items, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class DummyProgressRepo : IProgressRepository
    {
        public Task<UserProgress?> GetByWordIdAsync(int wordId, CancellationToken cancellationToken = default) => Task.FromResult<UserProgress?>(null);
        public Task<IReadOnlyList<UserProgress>> GetByWordIdsAsync(IEnumerable<int> wordIds, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<UserProgress>>([]);
        public Task<IReadOnlyList<UserProgress>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<UserProgress>>([]);
        public Task SaveAsync(UserProgress progress, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordAttemptAsync(int wordId, bool isCorrect, bool usedSolveHint = false, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
