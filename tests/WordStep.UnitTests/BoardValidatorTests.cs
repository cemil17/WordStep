using System.Globalization;
using WordStep.Application.Models;
using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.ValueObjects;

namespace WordStep.UnitTests;

public sealed class BoardValidatorTests
{
    private readonly BoardValidator _validator = new();

    [Fact]
    public void TurkishCulture_NormalizationAndPlacement_DoesNotProduceDottedCapitalI()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
            CultureInfo.CurrentCulture = tr;
            CultureInfo.CurrentUICulture = tr;

            Word word = new() { Text = "island" };
            Assert.Equal("ISLAND", word.Text);
            Assert.DoesNotContain('İ', word.Text);

            Span<char> normalized = stackalloc char[16];
            bool ok = BoardValidator.TryNormalizeWord("  time ", normalized, out int written);
            Assert.True(ok);
            Assert.Equal("TIME", new string(normalized[..written]));

            char[] grid = CreateEmptyGrid(9);
            WriteWord(grid, 9, "TIME", 4, 2, WordDirection.Across);

            // 'i' in "ice" must match 'I' in "TIME" at (4,3) even under tr-TR culture.
            bool canPlace = _validator.CanPlaceWord(
                grid,
                9,
                "ice".AsSpan(),
                startRow: 4,
                startCol: 3,
                WordDirection.Down,
                requireIntersection: true,
                out int intersections);

            Assert.True(canPlace);
            Assert.Equal(1, intersections);

            WordClue clue = new()
            {
                Answer = "time",
                Direction = WordDirection.Across,
                StartRow = 4,
                StartCol = 2
            };

            char[] userGrid = CreateEmptyGrid(9);
            WriteWord(userGrid, 9, "time", 4, 2, WordDirection.Across);
            WordValidationResult validation = _validator.ValidateClueInput(clue, userGrid, 9);

            Assert.True(validation.IsComplete);
            Assert.True(validation.IsCorrect);
            Assert.Empty(validation.IncorrectPositions);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void CanPlaceWord_ParallelAdjacentWords_ReturnsFalse()
    {
        char[] grid = CreateEmptyGrid(9);
        WriteWord(grid, 9, "CAT", 4, 3, WordDirection.Across);

        // Directly below CAT at row 5 would create unintended 2-letter vertical pairs (CD, AO, TG).
        bool canPlaceBelow = _validator.CanPlaceWord(
            grid, 9, "DOG".AsSpan(), 5, 3, WordDirection.Across, requireIntersection: false, out _);
        Assert.False(canPlaceBelow);

        // Directly above CAT at row 3 is also invalid.
        bool canPlaceAbove = _validator.CanPlaceWord(
            grid, 9, "SUN".AsSpan(), 3, 3, WordDirection.Across, requireIntersection: false, out _);
        Assert.False(canPlaceAbove);
    }

    [Fact]
    public void CanPlaceWord_HeadAndTailBoundaryCaps_ReturnsFalse()
    {
        char[] grid = CreateEmptyGrid(9);
        WriteWord(grid, 9, "CAT", 4, 3, WordDirection.Across);

        // Adjacent right after CAT's tail (4, 6) without empty separator.
        bool touchesHead = _validator.CanPlaceWord(
            grid, 9, "DOG".AsSpan(), 4, 6, WordDirection.Across, requireIntersection: false, out _);
        Assert.False(touchesHead);

        // Adjacent right before CAT's head (4, 0..2).
        bool touchesTail = _validator.CanPlaceWord(
            grid, 9, "DOG".AsSpan(), 4, 0, WordDirection.Across, requireIntersection: false, out _);
        Assert.False(touchesTail);
    }

    [Fact]
    public void CanPlaceWord_SameDirectionOverlapOrExtension_ReturnsFalse()
    {
        char[] grid = CreateEmptyGrid(9);
        WriteWord(grid, 9, "CAT", 4, 3, WordDirection.Across);

        bool extendsWord = _validator.CanPlaceWord(
            grid, 9, "CATS".AsSpan(), 4, 3, WordDirection.Across, requireIntersection: true, out _);
        Assert.False(extendsWord);
    }

    [Fact]
    public void CanPlaceWord_RequiresIntersectionWhenFlagSet()
    {
        char[] grid = CreateEmptyGrid(9);
        WriteWord(grid, 9, "CAT", 4, 3, WordDirection.Across);

        bool withoutIntersection = _validator.CanPlaceWord(
            grid, 9, "DOG".AsSpan(), 0, 0, WordDirection.Across, requireIntersection: true, out int intersections);

        Assert.False(withoutIntersection);
        Assert.Equal(0, intersections);
    }

    [Fact]
    public void ValidateClueInput_ReturnsIncorrectPositions_WhenCompletedWithWrongLetters()
    {
        WordClue clue = new()
        {
            Answer = "APPLE",
            Direction = WordDirection.Across,
            StartRow = 2,
            StartCol = 1
        };

        char[] userGrid = CreateEmptyGrid(9);
        WriteWord(userGrid, 9, "APXLY", 2, 1, WordDirection.Across);

        WordValidationResult result = _validator.ValidateClueInput(clue, userGrid, 9);

        Assert.True(result.IsComplete);
        Assert.False(result.IsCorrect);
        Assert.Equal(
            [new GridPosition(2, 3), new GridPosition(2, 5)],
            result.IncorrectPositions);
    }

    private static char[] CreateEmptyGrid(int size)
    {
        char[] grid = new char[size * size];
        Array.Fill(grid, ' ');
        return grid;
    }

    private static void WriteWord(char[] grid, int size, string word, int startRow, int startCol, WordDirection dir)
    {
        for (int i = 0; i < word.Length; i++)
        {
            int r = startRow + (dir == WordDirection.Down ? i : 0);
            int c = startCol + (dir == WordDirection.Across ? i : 0);
            grid[(r * size) + c] = char.ToUpperInvariant(word[i]);
        }
    }
}
