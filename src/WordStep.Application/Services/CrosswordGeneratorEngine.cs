using WordStep.Application.Models;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;

namespace WordStep.Application.Services;

/// <summary>
/// Generates scored crossword boards (up to 50 candidates) with strict intersection and adjacency constraints.
/// </summary>
public sealed class CrosswordGeneratorEngine(
    WordSelector wordSelector,
    BoardValidator boardValidator)
{
    public const int DefaultGridSize = 9;
    public const int AdvancedGridSize = 10;
    public const int MaxCandidateBoards = 50;
    public const int MinimumWordsPerBoard = 4;

    public static int GetDefaultGridSize(CefrLevel level) =>
        level is CefrLevel.C1 or CefrLevel.C2 ? AdvancedGridSize : DefaultGridSize;

    public async Task<GeneratedPuzzle> GenerateAsync(
        PuzzleGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.TargetWordCount);

        Random rng = request.RandomSeed.HasValue
            ? new Random(request.RandomSeed.Value)
            : Random.Shared;

        int poolSize = Math.Max(request.TargetWordCount * 3, 25);
        IReadOnlyList<Word> candidates = await wordSelector
            .SelectCandidateWordsAsync(
                request.TargetLevel,
                request.Category,
                poolSize,
                rng,
                cancellationToken,
                request.LanguageCode)
            .ConfigureAwait(false);

        return await Task
            .Run(() => GenerateFromCandidates(candidates, request), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Generates up to 50 candidate crossword boards from the supplied word list and returns the highest-scoring board.
    /// </summary>
    public GeneratedPuzzle GenerateFromCandidates(
        IReadOnlyList<Word> candidateWords,
        PuzzleGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidateWords);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.TargetWordCount);

        int gridSize = request.GridSize ?? GetDefaultGridSize(request.TargetLevel);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gridSize);

        List<Word> usableWords = FilterUsableWords(candidateWords, gridSize);
        if (usableWords.Count == 0)
        {
            throw new InvalidOperationException(
                $"No valid words fit within a {gridSize}x{gridSize} crossword board.");
        }

        Random rng = request.RandomSeed.HasValue
            ? new Random(request.RandomSeed.Value)
            : Random.Shared;

        int cellCount = gridSize * gridSize;
        char[] workingGrid = new char[cellCount];
        char[] bestGrid = new char[cellCount];
        List<PlacedWordRecord>? bestPlacements = null;
        int bestIntersections = 0;
        int bestScore = int.MinValue;
        bool foundMinimumWordBoard = false;

        int maxAttempts = Math.Min(MaxCandidateBoards, Math.Max(usableWords.Count * 4, MaxCandidateBoards));
        int targetWordCount = Math.Min(request.TargetWordCount, usableWords.Count);

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Array.Fill(workingGrid, ' ');
            List<PlacedWordRecord> placed = new(targetWordCount);
            int totalIntersections = 0;

            Word seedWord = usableWords[attempt % usableWords.Count];
            WordDirection seedDirection = (attempt & 1) == 0 ? WordDirection.Across : WordDirection.Down;

            if (!TryPlaceSeedWord(workingGrid, gridSize, seedWord, seedDirection, placed))
            {
                continue;
            }

            List<Word> remaining = BuildAttemptOrder(usableWords, seedWord, rng);
            int maxIterations = remaining.Count * 2;
            int iterations = 0;

            // Multiple passes allow words skipped early to intersect newly placed words.
            bool placedAnyInPass = true;
            while (placedAnyInPass && placed.Count < targetWordCount && iterations < maxIterations)
            {
                placedAnyInPass = false;
                for (int i = remaining.Count - 1; i >= 0 && placed.Count < targetWordCount; i--)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    iterations++;

                    Word candidate = remaining[i];
                    if (TryFindBestIntersectionPlacement(
                            workingGrid,
                            gridSize,
                            candidate,
                            out int row,
                            out int col,
                            out WordDirection direction,
                            out int intersections))
                    {
                        WriteWordToGrid(workingGrid, gridSize, GetGridText(candidate).AsSpan(), row, col, direction);
                        placed.Add(new PlacedWordRecord(candidate, row, col, direction));
                        totalIntersections += intersections;
                        remaining.RemoveAt(i);
                        placedAnyInPass = true;
                    }
                }
            }

            bool meetsMinimum = placed.Count >= MinimumWordsPerBoard;
            if (foundMinimumWordBoard && !meetsMinimum)
            {
                continue;
            }

            int score = (totalIntersections * 10) + placed.Count;
            if ((!foundMinimumWordBoard && meetsMinimum) || score > bestScore)
            {
                foundMinimumWordBoard = foundMinimumWordBoard || meetsMinimum;
                bestScore = score;
                bestIntersections = totalIntersections;
                Array.Copy(workingGrid, bestGrid, cellCount);
                bestPlacements = placed;
            }
        }

        if (bestPlacements is null || bestPlacements.Count == 0)
        {
            throw new InvalidOperationException("Failed to generate a crossword puzzle from the candidate words.");
        }

        List<WordClue> numberedClues = BuildNumberedClues(bestPlacements, gridSize);
        string categoryLabel = string.IsNullOrWhiteSpace(request.Category) ? "All" : request.Category;

        return new GeneratedPuzzle(
            gridSize,
            request.TargetLevel,
            categoryLabel,
            bestGrid,
            numberedClues,
            bestIntersections);
    }

    private static string GetGridText(Word word) =>
        string.IsNullOrWhiteSpace(word.NormalizedGridText) ? word.Text : word.NormalizedGridText;

    private List<Word> FilterUsableWords(IReadOnlyList<Word> candidateWords, int gridSize)
    {
        Span<char> buffer = stackalloc char[gridSize];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        List<Word> usable = [];

        foreach (Word word in candidateWords)
        {
            if (word is null)
            {
                continue;
            }

            string gridText = GetGridText(word);
            if (string.IsNullOrWhiteSpace(gridText) || gridText.Trim().Length > gridSize)
            {
                continue;
            }

            if (!BoardValidator.TryNormalizeWord(gridText.AsSpan(), buffer, out int written))
            {
                continue;
            }

            string normalized = new(buffer[..written]);
            if (seen.Add(normalized))
            {
                usable.Add(word);
            }
        }

        return usable;
    }

    private bool TryPlaceSeedWord(
        Span<char> grid,
        int gridSize,
        Word seedWord,
        WordDirection direction,
        List<PlacedWordRecord> placed)
    {
        ReadOnlySpan<char> text = GetGridText(seedWord).AsSpan();
        int center = gridSize / 2;
        int startRow = direction == WordDirection.Across ? center : (gridSize - text.Length) / 2;
        int startCol = direction == WordDirection.Across ? (gridSize - text.Length) / 2 : center;

        if (!boardValidator.CanPlaceWord(
                grid,
                gridSize,
                text,
                startRow,
                startCol,
                direction,
                requireIntersection: false,
                out _))
        {
            return false;
        }

        WriteWordToGrid(grid, gridSize, text, startRow, startCol, direction);
        placed.Add(new PlacedWordRecord(seedWord, startRow, startCol, direction));
        return true;
    }

    private static List<Word> BuildAttemptOrder(List<Word> usableWords, Word seedWord, Random rng)
    {
        string seedText = GetGridText(seedWord);
        List<Word> remaining = new(usableWords.Count - 1);
        foreach (Word word in usableWords)
        {
            if (!string.Equals(GetGridText(word), seedText, StringComparison.OrdinalIgnoreCase))
            {
                remaining.Add(word);
            }
        }

        for (int i = remaining.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (remaining[i], remaining[j]) = (remaining[j], remaining[i]);
        }

        return remaining;
    }

    private bool TryFindBestIntersectionPlacement(
        ReadOnlySpan<char> grid,
        int gridSize,
        Word candidate,
        out int bestRow,
        out int bestCol,
        out WordDirection bestDirection,
        out int bestIntersections)
    {
        bestRow = -1;
        bestCol = -1;
        bestDirection = WordDirection.Across;
        bestIntersections = 0;

        ReadOnlySpan<char> wordSpan = GetGridText(candidate).AsSpan();
        int bestCandidateScore = int.MinValue;
        int center = gridSize / 2;

        for (int r = 0; r < gridSize; r++)
        {
            for (int c = 0; c < gridSize; c++)
            {
                char cell = grid[(r * gridSize) + c];
                if (BoardValidator.IsEmptyCell(cell))
                {
                    continue;
                }

                char cellUpper = char.ToUpperInvariant(cell);
                for (int k = 0; k < wordSpan.Length; k++)
                {
                    if (char.ToUpperInvariant(wordSpan[k]) != cellUpper)
                    {
                        continue;
                    }

                    // Try Across alignment anchored at (r, c)
                    EvaluateCandidate(
                        grid,
                        gridSize,
                        wordSpan,
                        r,
                        c - k,
                        WordDirection.Across,
                        center,
                        ref bestRow,
                        ref bestCol,
                        ref bestDirection,
                        ref bestIntersections,
                        ref bestCandidateScore);

                    // Try Down alignment anchored at (r, c)
                    EvaluateCandidate(
                        grid,
                        gridSize,
                        wordSpan,
                        r - k,
                        c,
                        WordDirection.Down,
                        center,
                        ref bestRow,
                        ref bestCol,
                        ref bestDirection,
                        ref bestIntersections,
                        ref bestCandidateScore);
                }
            }
        }

        return bestIntersections > 0;
    }

    private void EvaluateCandidate(
        ReadOnlySpan<char> grid,
        int gridSize,
        ReadOnlySpan<char> wordSpan,
        int startRow,
        int startCol,
        WordDirection direction,
        int center,
        ref int bestRow,
        ref int bestCol,
        ref WordDirection bestDirection,
        ref int bestIntersections,
        ref int bestCandidateScore)
    {
        if (!boardValidator.CanPlaceWord(
                grid,
                gridSize,
                wordSpan,
                startRow,
                startCol,
                direction,
                requireIntersection: true,
                out int intersections))
        {
            return;
        }

        int midRow = startRow + (direction == WordDirection.Down ? wordSpan.Length / 2 : 0);
        int midCol = startCol + (direction == WordDirection.Across ? wordSpan.Length / 2 : 0);
        int centerPenalty = Math.Abs(midRow - center) + Math.Abs(midCol - center);
        int candidateScore = (intersections * 100) - centerPenalty;

        if (candidateScore > bestCandidateScore)
        {
            bestCandidateScore = candidateScore;
            bestRow = startRow;
            bestCol = startCol;
            bestDirection = direction;
            bestIntersections = intersections;
        }
    }

    private static void WriteWordToGrid(
        Span<char> grid,
        int gridSize,
        ReadOnlySpan<char> word,
        int startRow,
        int startCol,
        WordDirection direction)
    {
        int dRow = direction == WordDirection.Down ? 1 : 0;
        int dCol = direction == WordDirection.Across ? 1 : 0;

        for (int i = 0; i < word.Length; i++)
        {
            int r = startRow + (dRow * i);
            int c = startCol + (dCol * i);
            grid[(r * gridSize) + c] = char.ToUpperInvariant(word[i]);
        }
    }

        private static List<WordClue> BuildNumberedClues(List<PlacedWordRecord> placed, int gridSize)
    {
        List<PlacedWordRecord> ordered = placed
            .OrderBy(static p => p.Row)
            .ThenBy(static p => p.Col)
            .ThenBy(static p => p.Direction)
            .ToList();

        Dictionary<int, int> numberByCell = [];
        int nextNumber = 1;
        List<WordClue> clues = new(ordered.Count);

        foreach (PlacedWordRecord item in ordered)
        {
            int cellKey = (item.Row * gridSize) + item.Col;
            if (!numberByCell.TryGetValue(cellKey, out int clueNumber))
            {
                clueNumber = nextNumber++;
                numberByCell[cellKey] = clueNumber;
            }

         string targetClue = !string.IsNullOrWhiteSpace(item.Word.TargetClue)
    ? item.Word.TargetClue.Trim()
    : string.Empty;

string meaning = item.Word.Meaning?.Trim() ?? string.Empty;
string primaryClue = !string.IsNullOrWhiteSpace(targetClue)
    ? targetClue
    : !string.IsNullOrWhiteSpace(meaning)
        ? meaning
        : item.Word.ExampleSentence;

            clues.Add(new WordClue
            {
                WordId = item.Word.Id,
                Number = clueNumber,
                Answer = GetGridText(item.Word),
                ClueText = primaryClue,
                TargetClue = string.IsNullOrWhiteSpace(targetClue) ? null : targetClue,
                BridgeClue = item.Word.BridgeClue?.Trim() ?? string.Empty,
                Meaning = meaning,
                ExampleSentence = item.Word.ExampleSentence,
                Level = item.Word.Level,
                Category = item.Word.Category,
                Direction = item.Direction,
                StartRow = item.Row,
                StartCol = item.Col
            });
        }

        return clues;
    }


    private readonly record struct PlacedWordRecord(
        Word Word,
        int Row,
        int Col,
        WordDirection Direction);
}
