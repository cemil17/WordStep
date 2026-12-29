using System.Reflection;
using System.Text.Json;
using WordStep.Domain.Entities;
using WordStep.Domain.Interfaces;
using WordStep.Infrastructure.Serialization;
using Microsoft.Maui.Storage;

namespace WordStep.Infrastructure.Persistence;


/// <summary>
/// Seeds the local SQLite database asynchronously from all embedded AOT-serializable seed_*.json resources.
/// </summary>
public sealed class DatabaseSeeder(IWordRepository wordRepository)
{
    public const string EmbeddedSeedResourceName = "WordStep.Infrastructure.Data.seed_words.json";
    private const string EmbeddedSeedPrefix = "WordStep.Infrastructure.Data.seed_";
    private const string EmbeddedSeedSuffix = ".json";
    private const string SeedSignaturePreferenceKey = "wordstep_seed_signature";

    private readonly SemaphoreSlim _seedLock = new(1, 1);

    public async Task<int> SeedIfEmptyAsync(CancellationToken cancellationToken = default)
    {
        await _seedLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<Word> seedWords = await LoadAllEmbeddedSeedWordsAsync(cancellationToken).ConfigureAwait(false);
            if (seedWords.Count == 0)
            {
                return 0;
            }

            List<Word> uniqueSeedWords = seedWords
                .DistinctBy(static w => (
                    Lang: (w.LanguageCode ?? "en").Trim().ToLowerInvariant(),
                    Text: (w.Text ?? string.Empty).Trim().ToUpperInvariant()))
                .ToList();

            string currentSignature = string.Join('|', uniqueSeedWords
                .GroupBy(static w => (w.LanguageCode ?? "en").Trim().ToLowerInvariant())
                .OrderBy(static g => g.Key, StringComparer.OrdinalIgnoreCase)
                .Select(static g => $"{g.Key}:{g.Count()}"));

            string lastSignature = TryGetPreference(SeedSignaturePreferenceKey);
            int existingCount = await wordRepository.GetCountAsync(cancellationToken).ConfigureAwait(false);

            if (existingCount >= uniqueSeedWords.Count &&
                string.Equals(lastSignature, currentSignature, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            await wordRepository.UpsertRangeAsync(uniqueSeedWords, cancellationToken).ConfigureAwait(false);
            TrySetPreference(SeedSignaturePreferenceKey, currentSignature);
            return Math.Max(0, uniqueSeedWords.Count - existingCount);
        }
        finally
        {
            _seedLock.Release();
        }
    }

    public static Task<IReadOnlyList<Word>> LoadEmbeddedSeedWordsAsync(CancellationToken cancellationToken = default) =>
        LoadAllEmbeddedSeedWordsAsync(cancellationToken);

    public static async Task<IReadOnlyList<Word>> LoadAllEmbeddedSeedWordsAsync(CancellationToken cancellationToken = default)
    {
        Assembly assembly = typeof(DatabaseSeeder).Assembly;
        string[] resourceNames = assembly
            .GetManifestResourceNames()
            .Where(static name =>
                name.StartsWith(EmbeddedSeedPrefix, StringComparison.OrdinalIgnoreCase) &&
                name.EndsWith(EmbeddedSeedSuffix, StringComparison.OrdinalIgnoreCase))
            .OrderBy(static name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        List<Word> allWords = [];

        foreach (string resourceName in resourceNames)
        {
            await using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                continue;
            }

            List<Word>? words = await JsonSerializer
                .DeserializeAsync(stream, WordStepJsonContext.Default.ListWord, cancellationToken)
                .ConfigureAwait(false);

            if (words is null || words.Count == 0)
            {
                continue;
            }

            string inferredLang = InferLanguageCodeFromResourceName(resourceName);
            foreach (Word word in words)
            {
                if (string.IsNullOrWhiteSpace(word.LanguageCode))
                {
                    word.LanguageCode = inferredLang;
                }
                else if (word.LanguageCode == "en" && inferredLang != "en")
                {
                    word.LanguageCode = inferredLang;
                }
            }

            allWords.AddRange(words);
        }

        return allWords;
    }

    private static string InferLanguageCodeFromResourceName(string resourceName)
    {
        string filePart = resourceName[EmbeddedSeedPrefix.Length..^EmbeddedSeedSuffix.Length];
        if (string.Equals(filePart, "words", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(filePart))
        {
            return "en";
        }

        return filePart.Trim().ToLowerInvariant();
    }

    private static string TryGetPreference(string key)
    {
        try
        {
            return Preferences.Get(key, string.Empty);
        }
        catch (NotImplementedException)
        {
            return string.Empty;
        }
    }

    private static void TrySetPreference(string key, string value)
    {
        try
        {
            Preferences.Set(key, value);
        }
        catch (NotImplementedException)
        {
            // Headless unit test host
        }
    }
}
