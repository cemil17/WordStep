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
            levelWords = string.IsNullOrWhiteSpace(state.LanguageCode)
                ? allWords
                : allWords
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
            string rawKey = string.IsNullOrWhiteSpace(word.NormalizedGridText)
                ? word.Text
                : word.NormalizedGridText;
            string key = NormalizeKey(rawKey);
            if (!string.IsNullOrEmpty(key))
            {
                byGridText.TryAdd(key, word);
            }
        }

        foreach (WordClue clue in state.Clues)
        {
            string key = NormalizeKey(clue.Answer);
            if (string.IsNullOrEmpty(key) || !byGridText.TryGetValue(key, out Word? match))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(clue.Meaning) && !string.IsNullOrWhiteSpace(match.Meaning))
            {
                clue.Meaning = match.Meaning.Trim();
            }

            if (string.IsNullOrWhiteSpace(clue.BridgeClue) && !string.IsNullOrWhiteSpace(match.BridgeClue))
            {
                clue.BridgeClue = match.BridgeClue.Trim();
            }

            if (string.IsNullOrWhiteSpace(clue.TargetClue) && !string.IsNullOrWhiteSpace(match.TargetClue))
            {
                clue.TargetClue = match.TargetClue.Trim();
            }

            if (string.IsNullOrWhiteSpace(clue.ExampleSentence) && !string.IsNullOrWhiteSpace(match.ExampleSentence))
            {
                clue.ExampleSentence = match.ExampleSentence.Trim();
            }
        }
    }

    private static string NormalizeKey(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
}
