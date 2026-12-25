using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;

namespace WordStep.Mobile.ViewModels;

public sealed partial class SavedWordItemViewModel(
    int wordId,
    string wordText,
    string phonetic,
    string meaning,
    string targetClue,
    string exampleSentence,
    string languageCode,
    CefrLevel level) : ObservableObject
{
    public int WordId { get; } = wordId;
    public string WordText { get; } = wordText;
    public string Phonetic { get; } = phonetic;
    public string Meaning { get; } = meaning;
    public string TargetClue { get; } = targetClue;
    public string ExampleSentence { get; } = exampleSentence;
    public string LanguageCode { get; } = languageCode.ToUpperInvariant();
    public CefrLevel Level { get; } = level;
    public string BadgeText => $"{LanguageCode} • {Level}";
    public bool HasPhonetic => !string.IsNullOrWhiteSpace(Phonetic);
    public bool HasTargetClue => !string.IsNullOrWhiteSpace(TargetClue);
    public bool HasExampleSentence => !string.IsNullOrWhiteSpace(ExampleSentence);
}

[QueryProperty(nameof(InitialLanguage), "lang")]
public sealed partial class SavedWordsViewModel : ObservableObject
{
    private const int PageSize = 40;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IProgressRepository _progressRepository;
    private readonly IAudioPronunciationService _audioService;
    private List<SavedWordItemViewModel> _filteredAll = [];
    private int _loadedCount;
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private bool _isInitialized;

    public SavedWordsViewModel(
        IServiceScopeFactory scopeFactory,
        IProgressRepository progressRepository,
        IAudioPronunciationService audioService)
    {
        _scopeFactory = scopeFactory;
        _progressRepository = progressRepository;
        _audioService = audioService;
        VisibleItems = [];
        LanguageOptions = (string[])["All", "EN", "ES", "DE", "IT", "FR", "PT", "TR"];
        LevelOptions = (string[])["All", "A1", "A2", "B1", "B2", "C1", "C2"];
        SelectedLanguage = "All";
        SelectedLevel = "All";
    }

    public ObservableCollection<SavedWordItemViewModel> VisibleItems { get; }
    public IReadOnlyList<string> LanguageOptions { get; }
    public IReadOnlyList<string> LevelOptions { get; }

    [ObservableProperty]
    public partial string SelectedLanguage { get; set; }

    [ObservableProperty]
    public partial string? InitialLanguage { get; set; }

    partial void OnInitialLanguageChanged(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        string upper = value.Trim().ToUpperInvariant();
        if (LanguageOptions.Contains(upper, StringComparer.OrdinalIgnoreCase) &&
            !string.Equals(SelectedLanguage, upper, StringComparison.OrdinalIgnoreCase))
        {
            SelectedLanguage = upper;
        }
    }

    [ObservableProperty]
    public partial string SelectedLevel { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = "0 saved words";

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    partial void OnSelectedLanguageChanged(string value)
    {
        if (_isInitialized) _ = LoadAsync();
    }

    partial void OnSelectedLevelChanged(string value)
    {
        if (_isInitialized) _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        await _loadLock.WaitAsync().ConfigureAwait(true);
        try
        {
            if (!_isInitialized && !string.IsNullOrWhiteSpace(InitialLanguage))
            {
                string upper = InitialLanguage.Trim().ToUpperInvariant();
                if (LanguageOptions.Contains(upper, StringComparer.OrdinalIgnoreCase))
                {
                    SelectedLanguage = upper;
                }
            }

            _isInitialized = true;
            using IServiceScope scope = _scopeFactory.CreateScope();
            IProgressRepository progressRepo = scope.ServiceProvider.GetRequiredService<IProgressRepository>();
            IWordRepository wordRepo = scope.ServiceProvider.GetRequiredService<IWordRepository>();

            IReadOnlyList<UserProgress> allProgress = await progressRepo.GetAllAsync().ConfigureAwait(false);
            HashSet<int> bookmarkedIds = allProgress
                .Where(static p => p.NextReviewAtUtc is not null)
                .Select(static p => p.WordId)
                .ToHashSet();

            IReadOnlyList<Word> allWords = await wordRepo.GetAllAsync().ConfigureAwait(false);
            IEnumerable<Word> query = allWords.Where(w => bookmarkedIds.Contains(w.Id));

            if (!string.Equals(SelectedLanguage, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(w => string.Equals(w.LanguageCode, SelectedLanguage, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.Equals(SelectedLevel, "All", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<CefrLevel>(SelectedLevel, ignoreCase: true, out CefrLevel levelFilter))
            {
                query = query.Where(w => w.Level == levelFilter);
            }

            List<SavedWordItemViewModel> items = query
                .OrderBy(static w => w.LanguageCode, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static w => w.Level)
                .ThenBy(static w => w.Text, StringComparer.OrdinalIgnoreCase)
                .Select(static w => new SavedWordItemViewModel(
                    w.Id,
                    w.Text,
                    w.Phonetic ?? string.Empty,
                    w.Meaning,
                    w.TargetClue ?? string.Empty,
                    w.ExampleSentence ?? string.Empty,
                    w.LanguageCode,
                    w.Level))
                .ToList();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                _filteredAll = items;
                VisibleItems.Clear();
                _loadedCount = 0;
                AppendNextBatch();
            }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SavedWordsViewModel.LoadAsync] {ex}");
            StatusText = $"Load error: {ex.Message}";
            IsEmpty = true;
        }
        finally
        {
            _loadLock.Release();
        }
    }

    [RelayCommand]
    private Task GoBackAsync() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private void LoadMore()
    {
        if (_loadedCount >= _filteredAll.Count)
        {
            return;
        }

        AppendNextBatch();
    }

    private void AppendNextBatch()
    {
        int nextEnd = Math.Min(_filteredAll.Count, _loadedCount + PageSize);
        for (int i = _loadedCount; i < nextEnd; i++)
        {
            VisibleItems.Add(_filteredAll[i]);
        }

        _loadedCount = nextEnd;
        IsEmpty = _filteredAll.Count == 0;
        StatusText = $"{_filteredAll.Count} saved • showing {VisibleItems.Count}";
    }

    [RelayCommand]
    private async Task SpeakWordAsync(SavedWordItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        await _audioService
            .SpeakWordAsync(item.WordText, item.LanguageCode.ToLowerInvariant())
            .ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task RemoveBookmarkAsync(SavedWordItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        UserProgress? progress = await _progressRepository.GetByWordIdAsync(item.WordId).ConfigureAwait(true);
        if (progress is not null)
        {
            progress.NextReviewAtUtc = null;
            await _progressRepository.SaveAsync(progress).ConfigureAwait(true);
        }

        _filteredAll.Remove(item);
        VisibleItems.Remove(item);
        _loadedCount = VisibleItems.Count;
        IsEmpty = _filteredAll.Count == 0;
        StatusText = $"{_filteredAll.Count} saved • showing {VisibleItems.Count}";
    }
}
