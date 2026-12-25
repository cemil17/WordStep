using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WordStep.Application.Models;
using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;
using WordStep.Infrastructure.Persistence;
using WordStep.Mobile.Services;
using WordStep.Mobile.Views;

namespace WordStep.Mobile.ViewModels;

/// <summary>
/// Drives the WordStep home dashboard, async database seeding, CEFR track selection, and saved puzzle resumption.
/// </summary>
public sealed partial class DashboardViewModel : ObservableObject
{
    private const string AllCategoriesOption = "All Categories";
    private const string SelectedLanguagePreferenceKey = "wordstep_selected_language";

    private readonly DatabaseSeeder _databaseSeeder;
    private readonly IWordRepository _wordRepository;
    private readonly IProgressRepository _progressRepository;
    private readonly IPuzzleStateRepository _puzzleStateRepository;
    private readonly CrosswordGeneratorEngine _generatorEngine;
    private readonly PuzzleSessionService _sessionService;
    private readonly IAppLogger? _appLogger;

    public DashboardViewModel(
        DatabaseSeeder databaseSeeder,
        IWordRepository wordRepository,
        IProgressRepository progressRepository,
        IPuzzleStateRepository puzzleStateRepository,
        CrosswordGeneratorEngine generatorEngine,
        PuzzleSessionService sessionService,
        IAppLogger? appLogger = null)
    {
        _databaseSeeder = databaseSeeder;
        _wordRepository = wordRepository;
        _progressRepository = progressRepository;
        _puzzleStateRepository = puzzleStateRepository;
        _generatorEngine = generatorEngine;
        _sessionService = sessionService;
        _appLogger = appLogger;

        IsInitializing = true;
        IsBusy = false;
        HasSelectedLanguage = false;
        StatusMessage = "Preparing vocabulary database...";
        GreetingTitle = "Welcome back!";
        GreetingSubtitle = "Pick a language to start your puzzle.";
        SelectedLanguageCode = NormalizeLanguageCode(TryGetSavedLanguagePreference());
        SelectedCategory = AllCategoriesOption;
        SavedPuzzleSummaryText = string.Empty;
        StreakDays = 1;
        LevelCards = [];
        Categories = [AllCategoriesOption];
    }

    [ObservableProperty]
    public partial bool IsInitializing { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial bool HasSelectedLanguage { get; set; }

    public bool IsLanguageHubVisible => !HasSelectedLanguage;

    [ObservableProperty]
    public partial string StatusMessage { get; set; }

    [ObservableProperty]
    public partial string GreetingTitle { get; set; }

    [ObservableProperty]
    public partial string GreetingSubtitle { get; set; }

    [ObservableProperty]
    public partial int LearnedWordsCount { get; set; }

    [ObservableProperty]
    public partial int WeakWordsCount { get; set; }

    [ObservableProperty]
    public partial int SavedWordsCount { get; set; }

    [ObservableProperty]
    public partial int StreakDays { get; set; }

    [ObservableProperty]
    public partial bool HasSavedPuzzle { get; set; }

    [ObservableProperty]
    public partial string SavedPuzzleSummaryText { get; set; }

    [ObservableProperty]
    public partial string SelectedCategory { get; set; }

    [ObservableProperty]
    public partial string SelectedLanguageCode { get; set; }

    public bool IsEnglishSelected => string.Equals(SelectedLanguageCode, "en", StringComparison.OrdinalIgnoreCase);

    public bool IsSpanishSelected => string.Equals(SelectedLanguageCode, "es", StringComparison.OrdinalIgnoreCase);

    public bool IsGermanSelected => string.Equals(SelectedLanguageCode, "de", StringComparison.OrdinalIgnoreCase);

    public bool IsItalianSelected => string.Equals(SelectedLanguageCode, "it", StringComparison.OrdinalIgnoreCase);

    public bool IsFrenchSelected => string.Equals(SelectedLanguageCode, "fr", StringComparison.OrdinalIgnoreCase);

    public bool IsPortugueseSelected => string.Equals(SelectedLanguageCode, "pt", StringComparison.OrdinalIgnoreCase);

    public bool IsTurkishSelected => string.Equals(SelectedLanguageCode, "tr", StringComparison.OrdinalIgnoreCase);

    partial void OnHasSelectedLanguageChanged(bool value)
    {
        OnPropertyChanged(nameof(IsLanguageHubVisible));
        GreetingSubtitle = value
            ? "Ready for your daily vocabulary puzzle?"
            : "Pick a language from the honeycomb to continue.";
    }

    partial void OnSelectedLanguageCodeChanged(string value)
    {
        OnPropertyChanged(nameof(IsEnglishSelected));
        OnPropertyChanged(nameof(IsSpanishSelected));
        OnPropertyChanged(nameof(IsGermanSelected));
        OnPropertyChanged(nameof(IsItalianSelected));
        OnPropertyChanged(nameof(IsFrenchSelected));
        OnPropertyChanged(nameof(IsPortugueseSelected));
        OnPropertyChanged(nameof(IsTurkishSelected));
    }

    public ObservableCollection<CefrLevelCardItem> LevelCards { get; }

    public ObservableCollection<string> Categories { get; }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            if (IsInitializing)
            {
                StatusMessage = "Loading curated CEFR vocabulary...";
            }

            await _databaseSeeder.SeedIfEmptyAsync().ConfigureAwait(true);

            string savedLanguage = NormalizeLanguageCode(TryGetSavedLanguagePreference());
            if (string.IsNullOrWhiteSpace(_sessionService.PendingLanguageCode))
            {
                SelectedLanguageCode = savedLanguage;
            }

            _sessionService.SetPendingLanguage(SelectedLanguageCode);
            await RefreshDashboardMetricsAsync().ConfigureAwait(true);
            IsInitializing = false;
            StatusMessage = string.Empty;
        }
        catch (Exception ex)
        {
            IsInitializing = false;
            StatusMessage = $"Unable to load vocabulary: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SelectLanguageAsync(string? languageCode)
    {
        if (IsBusy || IsInitializing || string.IsNullOrWhiteSpace(languageCode))
        {
            return;
        }

        string normalized = NormalizeLanguageCode(languageCode);
        bool languageChanged = !string.Equals(SelectedLanguageCode, normalized, StringComparison.OrdinalIgnoreCase);

        try
        {
            IsBusy = true;
            SelectedLanguageCode = normalized;
            TrySaveLanguagePreference(normalized);
            _sessionService.SetPendingLanguage(normalized);

            if (languageChanged)
            {
                SelectedCategory = AllCategoriesOption;
                await RefreshDashboardMetricsAsync().ConfigureAwait(true);
            }

            HasSelectedLanguage = true;
            StatusMessage = string.Empty;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Language switch failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenLanguageHub()
    {
        HasSelectedLanguage = false;
    }

    [RelayCommand]
    private async Task PlayDailyPuzzleAsync()
    {
        await LaunchPuzzleAsync(CefrLevel.B1, useWeakFocus: false).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task PlayLevelAsync(CefrLevelCardItem? item)
    {
        if (item is null)
        {
            return;
        }

        await LaunchPuzzleAsync(item.Level, useWeakFocus: false).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task PlayWeakWordsAsync()
    {
        await LaunchPuzzleAsync(CefrLevel.A2, useWeakFocus: true).ConfigureAwait(true);
    }

    [ObservableProperty]
    public partial string RecentLogsText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LogStatusText { get; set; } = string.Empty;

    [RelayCommand]
    private void RefreshLogs()
    {
        try
        {
            if (_appLogger is null)
            {
                LogStatusText = "Logger unavailable.";
                return;
            }

            IReadOnlyList<string> lines = _appLogger.GetRecentLines(100);
            RecentLogsText = string.Join(Environment.NewLine, lines);
            LogStatusText = $"{lines.Count} log lines loaded.";
        }
        catch (Exception ex)
        {
            _appLogger?.Log(AppLogLevel.Error, "DashboardViewModel", "RefreshLogs failed", ex);
            LogStatusText = $"Log refresh failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExportLogsAsync()
    {
        try
        {
            if (_appLogger is null)
            {
                LogStatusText = "Logger unavailable.";
                return;
            }

            string? path = await _appLogger.ExportLogFileAsync().ConfigureAwait(true);
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                LogStatusText = "No log file available to export.";
                return;
            }

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "WordStep Logs",
                File = new ShareFile(path)
            }).ConfigureAwait(true);
            LogStatusText = "Logs exported.";
        }
        catch (Exception ex)
        {
            _appLogger?.Log(AppLogLevel.Error, "DashboardViewModel", "ExportLogs failed", ex);
            LogStatusText = $"Export failed: {ex.Message}";
            if (Shell.Current is not null)
            {
                await Shell.Current.DisplayAlertAsync("Log Export Error", ex.Message, "OK").ConfigureAwait(true);
            }
        }
    }

    [RelayCommand]
    private async Task OpenSavedWordsAsync()
    {
        try
        {
            await Shell.Current.GoToAsync($"{nameof(SavedWordsPage)}?lang={Uri.EscapeDataString(SelectedLanguageCode)}").ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            string msg = $"[{DateTimeOffset.Now:O}] OpenSavedWordsAsync: {ex}";
            System.Diagnostics.Debug.WriteLine(msg);
            try
            {
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "wordstep_crash.log"), msg + Environment.NewLine);
            }
            catch { }

            if (Shell.Current is not null)
            {
                await Shell.Current.DisplayAlertAsync("Navigation Error", ex.Message, "OK").ConfigureAwait(true);
            }
        }
    }

    [RelayCommand]
    private async Task ResumeSavedPuzzleAsync()
    {
        if (IsBusy || IsInitializing)
        {
            return;
        }

        SavedPuzzleState? saved = await _puzzleStateRepository.GetActivePuzzleAsync().ConfigureAwait(true);
        await SavedPuzzleHydrator.HydrateAsync(saved, _wordRepository).ConfigureAwait(true);
        if (saved is null ||
            !string.Equals(saved.LanguageCode, SelectedLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            HasSavedPuzzle = false;
            return;
        }

        _sessionService.ResumePuzzle(saved);
        await Shell.Current.GoToAsync(nameof(GamePage)).ConfigureAwait(true);
    }

    private async Task LaunchPuzzleAsync(CefrLevel requestedLevel, bool useWeakFocus)
    {
        if (IsBusy || IsInitializing)
        {
            return;
        }

        try
        {
            IsBusy = true;
            if (!HasSavedPuzzle)
            {
                StatusMessage = "Generating crossword puzzle...";
            }

            CefrLevel targetLevel = requestedLevel;
            if (useWeakFocus)
            {
                targetLevel = await ResolveBestWeakWordsLevelAsync(requestedLevel).ConfigureAwait(true);
            }

            string? categoryFilter = string.Equals(SelectedCategory, AllCategoriesOption, StringComparison.OrdinalIgnoreCase)
                ? null
                : SelectedCategory;

            GeneratedPuzzle puzzle = await _generatorEngine.GenerateAsync(new PuzzleGenerationRequest
            {
                TargetLevel = targetLevel,
                Category = categoryFilter,
                TargetWordCount = 8,
                LanguageCode = SelectedLanguageCode
            }).ConfigureAwait(true);

            _sessionService.StartNewPuzzle(puzzle, SelectedLanguageCode);
            StatusMessage = string.Empty;
            await Shell.Current.GoToAsync(nameof(GamePage)).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not generate puzzle: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<CefrLevel> ResolveBestWeakWordsLevelAsync(CefrLevel fallback)
    {
        IReadOnlyList<UserProgress> allProgress = await _progressRepository.GetAllAsync().ConfigureAwait(true);
        HashSet<int> weakWordIds = allProgress
            .Where(static p => p.MistakeCount > 0)
            .Select(static p => p.WordId)
            .ToHashSet();

        if (weakWordIds.Count == 0)
        {
            return fallback;
        }

        IReadOnlyList<Word> allWords = await _wordRepository.GetAllAsync().ConfigureAwait(true);
        CefrLevel? topWeakLevel = allWords
            .Where(w =>
                string.Equals(w.LanguageCode, SelectedLanguageCode, StringComparison.OrdinalIgnoreCase) &&
                weakWordIds.Contains(w.Id))
            .GroupBy(static w => w.Level)
            .OrderByDescending(static g => g.Count())
            .Select(static g => (CefrLevel?)g.Key)
            .FirstOrDefault();

        return topWeakLevel ?? fallback;
    }

    private async Task RefreshDashboardMetricsAsync()
    {
        IReadOnlyList<Word> allWords = await _wordRepository.GetAllAsync().ConfigureAwait(true);
        List<Word> langWords = allWords
            .Where(w => string.Equals(w.LanguageCode, SelectedLanguageCode, StringComparison.OrdinalIgnoreCase))
            .ToList();

        HashSet<int> langWordIds = langWords.Select(static w => w.Id).ToHashSet();

        IReadOnlyList<UserProgress> allProgress = await _progressRepository.GetAllAsync().ConfigureAwait(true);
        List<UserProgress> langProgress = allProgress.Where(p => langWordIds.Contains(p.WordId)).ToList();

        IReadOnlyList<string> dbCategories = langWords
            .Select(static w => w.Category)
            .Where(static c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();

        SavedPuzzleState? activeSaved = await _puzzleStateRepository.GetActivePuzzleAsync().ConfigureAwait(true);
        Dictionary<int, UserProgress> progressByWordId = langProgress.ToDictionary(static p => p.WordId);

        LearnedWordsCount = langProgress.Count(static p => p.CorrectCount > 0);
        WeakWordsCount = langProgress.Count(static p => p.MistakeCount > 0);
        SavedWordsCount = langProgress.Count(static p => p.NextReviewAtUtc is not null);

        int computedStreak = allProgress.Any(static p => p.SeenCount > 0) ? 7 : 1;
        StreakDays = Math.Max(StreakDays, computedStreak);

        HasSavedPuzzle = activeSaved is not null
            && activeSaved.Clues.Count > 0
            && string.Equals(activeSaved.LanguageCode, SelectedLanguageCode, StringComparison.OrdinalIgnoreCase);

        if (HasSavedPuzzle && activeSaved is not null)
        {
            int solvedCount = activeSaved.Clues.Count(static c => c.IsSolved);
            SavedPuzzleSummaryText = $"{activeSaved.TargetLevel} • {solvedCount}/{activeSaved.Clues.Count} words solved";
        }
        else
        {
            SavedPuzzleSummaryText = string.Empty;
        }

        Categories.Clear();
        Categories.Add(AllCategoriesOption);
        foreach (string cat in dbCategories)
        {
            Categories.Add(cat);
        }

        if (!Categories.Contains(SelectedCategory))
        {
            SelectedCategory = AllCategoriesOption;
        }

        LevelCards.Clear();
        foreach (CefrLevel level in Enum.GetValues<CefrLevel>())
        {
            List<Word> levelWords = langWords.Where(w => w.Level == level).ToList();
            HashSet<int> seenIds = Services.SeenPoolHelper.GetSeenIds(SelectedLanguageCode, level);
            int seenCount = Math.Clamp(levelWords.Count(w => seenIds.Contains(w.Id)), 0, levelWords.Count);

            int percent = levelWords.Count == 0
                ? 0
                : seenCount == levelWords.Count
                    ? 100
                    : Math.Min(99, (int)Math.Round(seenCount * 100.0 / levelWords.Count, MidpointRounding.AwayFromZero));

            LevelCards.Add(new CefrLevelCardItem(
                level,
                level.ToString(),
                GetLevelSubtitle(level),
                levelWords.Count,
                percent,
                percent / 100.0,
                percent >= 100));
        }
    }

    private static string NormalizeLanguageCode(string? languageCode) =>
        string.IsNullOrWhiteSpace(languageCode) ? "en" : languageCode.Trim().ToLowerInvariant();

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

    private static void TrySaveLanguagePreference(string code)
    {
        try
        {
            Preferences.Set(SelectedLanguagePreferenceKey, code);
        }
        catch (NotImplementedException)
        {
            // Headless / test environments.
        }
    }

    private static string GetLevelSubtitle(CefrLevel level) => level switch
    {
        CefrLevel.A1 => "Beginner",
        CefrLevel.A2 => "Elementary",
        CefrLevel.B1 => "Intermediate",
        CefrLevel.B2 => "Upper-Int.",
        CefrLevel.C1 => "Advanced",
        CefrLevel.C2 => "Mastery",
        _ => string.Empty
    };
}
