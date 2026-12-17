namespace WordStep.Domain.Interfaces;

/// <summary>
/// Abstracts platform text-to-speech pronunciation for English vocabulary words.
/// </summary>
public interface IAudioPronunciationService
{
    Task SpeakWordAsync(string text, string languageCode = "en", CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}
