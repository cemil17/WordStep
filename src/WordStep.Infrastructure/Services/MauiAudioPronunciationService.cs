using Microsoft.Maui.Media;
using WordStep.Domain.Interfaces;

namespace WordStep.Infrastructure.Services;

/// <summary>
/// Wraps <see cref="TextToSpeech"/> for multi-language pronunciation with safe cancellation and fallback behavior.
/// </summary>
public sealed class MauiAudioPronunciationService : IAudioPronunciationService, IDisposable
{
    private readonly Lock _sync = new();
    private CancellationTokenSource? _speechCts;

    public async Task SpeakWordAsync(string text, string languageCode = "en", CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        CancellationTokenSource linkedCts;
        lock (_sync)
        {
            _speechCts?.Cancel();
            _speechCts?.Dispose();
            _speechCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            linkedCts = _speechCts;
        }

        try
        {
            string normalizedLang = string.IsNullOrWhiteSpace(languageCode)
                ? "en"
                : languageCode.Trim().ToLowerInvariant();
            string preferredTag = ResolvePreferredLocaleTag(normalizedLang);

            IEnumerable<Locale> locales = await TextToSpeech.Default.GetLocalesAsync().ConfigureAwait(false);
            Locale? selectedLocale =
                locales.FirstOrDefault(l =>
                    string.Equals($"{l.Language}-{l.Country}", preferredTag, StringComparison.OrdinalIgnoreCase)) ??
                locales.FirstOrDefault(l =>
                    string.Equals(l.Language, normalizedLang, StringComparison.OrdinalIgnoreCase) ||
                    l.Language.StartsWith($"{normalizedLang}-", StringComparison.OrdinalIgnoreCase));

            if (selectedLocale is null)
            {
                System.Diagnostics.Debug.WriteLine($"[TTS] Locale not installed for '{normalizedLang}' ({preferredTag}); falling back to system default.");
            }

            SpeechOptions options = new()
            {
                Locale = selectedLocale
            };

            await TextToSpeech.Default
                .SpeakAsync(text.Trim(), options, linkedCts.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Expected when superseded by a newer pronunciation request.
        }
        catch (NotImplementedException)
        {
            // Reference assembly in headless test hosts does not implement platform TTS.
        }
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _speechCts?.Cancel();
            _speechCts?.Dispose();
            _speechCts = null;
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _speechCts?.Cancel();
            _speechCts?.Dispose();
            _speechCts = null;
        }
    }

    private static string ResolvePreferredLocaleTag(string normalizedLanguageCode) =>
        normalizedLanguageCode switch
    {
        "en" => "en-US",
        "es" => "es-ES",
        "de" => "de-DE",
        "fr" => "fr-FR",
        "it" => "it-IT",
        "pt" => "pt-PT",
        "tr" => "tr-TR",
        _ => "en-US"
    };
}
