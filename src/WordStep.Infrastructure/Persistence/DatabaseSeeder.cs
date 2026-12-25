using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Storage;
using WordStep.Domain.Entities;
using WordStep.Domain.Interfaces;
using WordStep.Infrastructure.Serialization;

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
                .OrderBy(static w => (w.LanguageCode ?? "en").Trim(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(static w => (w.NormalizedGridText ?? w.Text ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
                .DistinctBy(static w => (
                    Lang: (w.LanguageCode ?? "en").Trim().ToLowerInvariant(),
                    Key: !string.IsNullOrWhiteSpace(w.NormalizedGridText)
                        ? w.NormalizedGridText.Trim().ToUpperInvariant()
                        : (w.Text ?? string.Empty).Trim().ToUpperInvariant()))
                .ToList();

            string currentSignature = ComputeSeedSignature(uniqueSeedWords);
            string lastSignature = TryGetPreference(SeedSignaturePreferenceKey);
            int existingCount = await wordRepository.GetCountAsync(cancellationToken).ConfigureAwait(false);

            if (existingCount > 0 &&
                string.Equals(lastSignature, currentSignature, StringComparison.Ordinal))
            {
                return 0;
            }

            await wordRepository.UpsertRangeAsync(uniqueSeedWords, cancellationToken).ConfigureAwait(false);
            TrySetPreference(SeedSignaturePreferenceKey, currentSignature);
            int afterCount = await wordRepository.GetCountAsync(cancellationToken).ConfigureAwait(false);
            return Math.Max(0, afterCount - existingCount);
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
                else if (string.Equals(word.LanguageCode, "en", StringComparison.OrdinalIgnoreCase) &&
                         !string.Equals(inferredLang, "en", StringComparison.OrdinalIgnoreCase))
                {
                    word.LanguageCode = inferredLang;
                }
            }

            allWords.AddRange(words);
        }

        return allWords;
    }

    private static string ComputeSeedSignature(IReadOnlyList<Word> words)
    {
        IEnumerable<string> lines = words
            .OrderBy(static w => (w.LanguageCode ?? "en").Trim(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(static w => (w.Text ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(static w =>
                $"{(w.LanguageCode ?? "en").Trim().ToLowerInvariant()}|" +
                $"{(w.Text ?? string.Empty).Trim().ToUpperInvariant()}|" +
                $"{(w.NormalizedGridText ?? string.Empty).Trim().ToUpperInvariant()}|" +
                $"{(w.Meaning ?? string.Empty).Trim()}|" +
                $"{(w.TargetClue ?? string.Empty).Trim()}|" +
                $"{(w.BridgeClue ?? string.Empty).Trim()}|" +
                $"{(w.Meaning ?? string.Empty).Trim()}|" +
                $"{(w.ExampleSentence ?? string.Empty).Trim()}|" +
                $"{(int)w.Level}|" +
                $"{(w.Category ?? string.Empty).Trim()}");

        byte[] bytes = Encoding.UTF8.GetBytes(string.Join('\n', lines));
        byte[] hash = SHA256.HashData(bytes);
        return $"{words.Count}:{Convert.ToHexString(hash)[..16]}";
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
