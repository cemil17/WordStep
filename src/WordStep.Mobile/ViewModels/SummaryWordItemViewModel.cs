using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WordStep.Mobile.ViewModels;

/// <summary>
/// Represents a solved vocabulary item on the post-puzzle Summary screen.
/// </summary>
public sealed class SummaryWordItemViewModel : INotifyPropertyChanged
{
    private bool _isBookmarked;

    public SummaryWordItemViewModel(
        int wordId,
        string wordText,
        string clueText,
        string meaning,
        string exampleSentence,
        string languageBadge,
        bool usedAssistance,
        bool isBookmarked = false)
    {
        WordId = wordId;
        WordText = wordText;
        ClueText = clueText;
        Meaning = meaning;
        ExampleSentence = exampleSentence;
        LanguageBadge = languageBadge;
        UsedAssistance = usedAssistance;
        _isBookmarked = isBookmarked;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int WordId { get; init; }
    public string WordText { get; init; } = string.Empty;
    public string ClueText { get; init; } = string.Empty;
    public string Meaning { get; init; } = string.Empty;
    public string ExampleSentence { get; init; } = string.Empty;
    public string LanguageBadge { get; init; } = "EN";
    public bool UsedAssistance { get; init; }

    public bool HasAssistanceBadge => UsedAssistance;
    public string AssistanceBadgeText => UsedAssistance ? "Assisted" : string.Empty;

    public bool IsBookmarked
    {
        get => _isBookmarked;
        set
        {
            if (_isBookmarked == value)
            {
                return;
            }

            _isBookmarked = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(BookmarkGlyph));
            OnPropertyChanged(nameof(BookmarkBackground));
            OnPropertyChanged(nameof(BookmarkTextColor));
        }
    }

    public string BookmarkGlyph => IsBookmarked ? "★" : "☆";
    public string BookmarkBackground => IsBookmarked ? "#FEF3C7" : "#EEF2FF";
    public string BookmarkTextColor => IsBookmarked ? "#D97706" : "#3F51B5";

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
