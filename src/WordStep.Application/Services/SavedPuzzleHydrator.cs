using WordStep.Domain.Entities;
using WordStep.Domain.Interfaces;

namespace WordStep.Application.Services;

public static class SavedPuzzleHydrator
{
    public static async Task HydrateAsync(
        SavedPuzzleState? state,
        IWordRepository wordRepository,
        CancellationToken cancellationToken = default)
    {
        if (state is null || state.Clues.Count == 0)
        {
            return;
        }

        bool needsHydration = state.Clues.Any(static c =>
            string.IsNullOrWhiteSpace(c.Meaning) ||
            string.IsNullOrWhiteSpace(c.BridgeClue) ||
            string.IsNullOrWhiteSpace(c.TargetClue));

        if (!needsHydration)
        {
            return;
        }

        IReadOnlyList<Word> levelWords = await wordRepository
            .GetByLevelAsync(state.TargetLevel, null, cancellationToken, state.LanguageCode)
            .ConfigureAwait(false);

        if (levelWords.Count == 0)
        {
            IReadOnlyList<Word> allWords = await wordRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            levelWords = allWords
                .Where(w => string.Equals(w.LanguageCode, state.LanguageCode, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (levelWords.Count == 0)
            {
                levelWords = allWords;
            }
        }

        Dictionary<string, Word> byGridText = new(StringComparer.OrdinalIgnoreCase);
        foreach (Word word in levelWords)
        {
            string key = string.IsNullOrWhiteSpace(word.NormalizedGridText)
                ? word.Text.Trim().ToUpperInvariant()
                : word.NormalizedGridText.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(key))
            {
                byGridText.TryAdd(key, word);
            }
        }

        foreach (WordClue clue in state.Clues)
        {
            if (!byGridText.TryGetValue(clue.Answer, out Word? match))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(clue.Meaning))
            {
                clue.Meaning = match.Meaning;
            }

            if (string.IsNullOrWhiteSpace(clue.BridgeClue))
            {
                clue.BridgeClue = match.BridgeClue;
            }

            if (string.IsNullOrWhiteSpace(clue.TargetClue))
            {
                clue.TargetClue = match.TargetClue;
            }

            if (string.IsNullOrWhiteSpace(clue.ExampleSentence))
            {
                clue.ExampleSentence = match.ExampleSentence;
            }
        }
    }
}
