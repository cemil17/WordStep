using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;
using Xunit;

namespace WordStep.UnitTests;

public sealed class ClueHydrationAllLanguagesTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    [InlineData("de")]
    [InlineData("fr")]
    [InlineData("it")]
    [InlineData("pt")]
    [InlineData("tr")]
    public async Task HydrateAsync_FillsEmptyClueFields_PreservesExisting_ForAllLanguages(string lang)
    {
        Word word = new()
        {
            Id = 1,
            LanguageCode = lang,
            Level = CefrLevel.A1,
            Text = "TEST",
            NormalizedGridText = "TEST",
            Meaning = $"meaning-{lang}",
            BridgeClue = $"bridge-{lang}",
            TargetClue = $"target-{lang}",
            ExampleSentence = $"example-{lang}"
        };

        StubWordRepository repo = new([word]);
        SavedPuzzleState state = new()
        {
            LanguageCode = lang,
            TargetLevel = CefrLevel.A1,
            Clues =
            [
                new WordClue
                {
                    Answer = "TEST",
                    Meaning = string.Empty,
                    BridgeClue = "existing-bridge",
                    TargetClue = null
                }
            ]
        };

        await SavedPuzzleHydrator.HydrateAsync(state, repo);

        Assert.Equal($"meaning-{lang}", state.Clues[0].Meaning);
        Assert.Equal("existing-bridge", state.Clues[0].BridgeClue);
        Assert.Equal($"target-{lang}", state.Clues[0].TargetClue);
        Assert.Equal($"example-{lang}", state.Clues[0].ExampleSentence);
    }

    private sealed class StubWordRepository(IReadOnlyList<Word> words) : IWordRepository
    {
        public Task<IReadOnlyList<Word>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult(words);
        public Task<IReadOnlyList<Word>> GetByLevelAsync(CefrLevel level, string? category = null, CancellationToken cancellationToken = default, string languageCode = "en") => Task.FromResult(words);
        public Task<Word?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(words.FirstOrDefault(w => w.Id == id));
        public Task<int> GetCountAsync(CancellationToken cancellationToken = default) => Task.FromResult(words.Count);
        public Task<IReadOnlyList<string>> GetCategoriesAsync(CefrLevel? level = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>([]);
        public Task UpsertRangeAsync(IEnumerable<Word> items, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
