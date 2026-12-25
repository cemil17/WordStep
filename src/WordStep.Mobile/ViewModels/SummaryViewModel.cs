using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WordStep.Application.Models;
using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;
using WordStep.Mobile.Services;
using WordStep.Mobile.Views;

namespace WordStep.Mobile.ViewModels;

/// <summary>
/// Drives the post-puzzle Summary screen with TTS pronunciation, word saving, and next puzzle navigation.
/// </summary>
public sealed partial class SummaryViewModel : ObservableObject
{
    private const string SelectedLanguagePreferenceKey = "wordstep_selected_language";

    private readonly IAudioPronunciationService _audioService;
    private readonly IProgressRepository _progressRepository;
    private readonly CrosswordGeneratorEngine _generatorEngine;
    private readonly PuzzleSessionService _sessionService;

    private CefrLevel _completedLevel = CefrLevel.A1;
    private string _completedCategory = "All";
    private string _completedLanguageCode = "en";

    public SummaryViewModel(
        IAudioPronunciationService audioService,
        IProgressRepository progressRepository,
        CrosswordGeneratorEngine generatorEngine,
        PuzzleSessionService sessionService)
    {
        _audioService = audioService;
        _progressRepository = progressRepository;
        _generatorEngine = generatorEngine;
        _sessionService = sessionService;

        SubtitleText = string.Empty;
        CompletionTimeText = "00:00";
        EarnedXpText = "+0 XP";
        WordCountText = "0 words";
        NextPuzzleButtonText = "Next Puzzle";
        Words = [];
    }

    public ObservableCollection<SummaryWordItemViewModel> Words { get; }

    [ObservableProperty]
    public partial string SubtitleText { get; set; }

    [ObservableProperty]
    public partial string CompletionTimeText { get; set; }

    [ObservableProperty]
    public partial string EarnedXpText { get; set; }

    [ObservableProperty]
    public partial string WordCountText { get; set; }

    [ObservableProperty]
    public partial string NextPuzzleButtonText { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public async Task InitializeAsync()
    {
        PuzzleSummaryPayload? summary = _sessionService.CompletedSummary;
        if (summary is null)
        {
            return;
        }

        _completedLevel = summary.Level;
        _completedCategory = summary.Category;
        _completedLanguageCode = string.IsNullOrWhiteSpace(summary.LanguageCode)
            ? TryGetSavedLanguagePreference()
            : summary.LanguageCode.Trim().ToLowerInvariant();

        string langBadge = string.IsNullOrWhiteSpace(_completedLanguageCode)
            ? "EN"
            : _completedLanguageCode.Trim().ToUpperInvariant();

        SubtitleText = $"{langBadge} • {summary.Level} - {summary.Category} Crossword";
        int mins = summary.ElapsedSeconds / 60;
        int secs = summary.ElapsedSeconds % 60;
        CompletionTimeText = $"{mins:00}:{secs:00}";
        EarnedXpText = $"+{summary.EarnedXp} XP";
        WordCountText = $"{summary.SolvedClues.Count} words";
        NextPuzzleButtonText = $"Next {summary.Level} Puzzle";

        IReadOnlyList<UserProgress> progresses = await _progressRepository
            .GetByWordIdsAsync(summary.SolvedClues.Select(static c => c.WordId))
            .ConfigureAwait(true);
        Dictionary<int, UserProgress> progressById = progresses.ToDictionary(static p => p.WordId);

        Words.Clear();
        foreach (WordClue clue in summary.SolvedClues.DistinctBy(static c => c.WordId))
        {
            bool hasMistake = progressById.TryGetValue(clue.WordId, out UserProgress? p) && p.MistakeCount > 0;
            bool usedAssistance = hasMistake || clue.HintSentenceUsed || clue.RevealedCellCount > 0;
            string displayWord = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(clue.Answer.ToLowerInvariant());
            string primaryClue = !string.IsNullOrWhiteSpace(clue.TargetClue)
                ? clue.TargetClue.Trim()
                : clue.ClueText;

            Words.Add(new SummaryWordItemViewModel(
                clue.WordId,
                displayWord,
                primaryClue,
                clue.Meaning,
                clue.ExampleSentence ?? string.Empty,
                langBadge,
                usedAssistance));
        }
    }

    [RelayCommand]
    private async Task SpeakWordAsync(SummaryWordItemViewModel? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.WordText))
        {
            return;
        }

        await _audioService
            .SpeakWordAsync(item.WordText, _completedLanguageCode)
            .ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task ToggleBookmarkAsync(SummaryWordItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        item.IsBookmarked = !item.IsBookmarked;

        UserProgress progress = await _progressRepository.GetByWordIdAsync(item.WordId).ConfigureAwait(true)
            ?? new UserProgress { WordId = item.WordId };

        if (item.IsBookmarked)
        {
            progress.NextReviewAtUtc = DateTimeOffset.UtcNow;
        }

        await _progressRepository.SaveAsync(progress).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task NextPuzzleAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            string? categoryFilter = string.Equals(_completedCategory, "All", StringComparison.OrdinalIgnoreCase)
                ? null
                : _completedCategory;

            GeneratedPuzzle nextPuzzle = await _generatorEngine.GenerateAsync(new PuzzleGenerationRequest
            {
                TargetLevel = _completedLevel,
                Category = categoryFilter,
                TargetWordCount = 8,
                LanguageCode = _completedLanguageCode
            }).ConfigureAwait(true);

            _sessionService.StartNewPuzzle(nextPuzzle, _completedLanguageCode);
            await Shell.Current.GoToAsync($"//{nameof(DashboardPage)}/{nameof(GamePage)}").ConfigureAwait(true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task BackToHomeAsync()
    {
        await _audioService.StopAsync().ConfigureAwait(true);
        await Shell.Current.GoToAsync($"//{nameof(DashboardPage)}").ConfigureAwait(true);
    }

    private static string TryGetSavedLanguagePreference()
    {
        try
        {
            return Preferences.Get(SelectedLanguagePreferenceKey, "en");
        }
        catch (NotImplementedException)
        {
            return "en";
        }
    }
}
