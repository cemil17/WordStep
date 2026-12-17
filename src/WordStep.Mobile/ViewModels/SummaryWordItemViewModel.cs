using CommunityToolkit.Mvvm.ComponentModel;

namespace WordStep.Mobile.ViewModels;

/// <summary>
/// Represents a solved vocabulary item on the post-puzzle Summary screen.
/// </summary>
public sealed partial class SummaryWordItemViewModel : ObservableObject
{
    public SummaryWordItemViewModel(
        int wordId,
        string wordText,
        string turkishMeaning,
        string exampleSentence,
        bool isBookmarked)
    {
        WordId = wordId;
        WordText = wordText;
        TurkishMeaning = turkishMeaning;
        ExampleSentence = exampleSentence;
        IsBookmarked = isBookmarked;
        UpdateStarVisuals();
    }

    public int WordId { get; }

    public string WordText { get; }

    public string TurkishMeaning { get; }

    public string ExampleSentence { get; }

    [ObservableProperty]
    public partial bool IsBookmarked { get; set; }

    [ObservableProperty]
    public partial Color BookmarkBackground { get; set; }

    [ObservableProperty]
    public partial Color BookmarkTextColor { get; set; }

    [ObservableProperty]
    public partial string BookmarkGlyph { get; set; }

    partial void OnIsBookmarkedChanged(bool value) => UpdateStarVisuals();

    private void UpdateStarVisuals()
    {
        if (IsBookmarked)
        {
            BookmarkBackground = Color.FromArgb("#FFEEDA");
            BookmarkTextColor = Color.FromArgb("#FFB300");
            BookmarkGlyph = "★";
        }
        else
        {
            BookmarkBackground = Color.FromArgb("#F8F9FA");
            BookmarkTextColor = Color.FromArgb("#5C5D6B");
            BookmarkGlyph = "☆";
        }
    }
}
