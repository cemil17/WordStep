using CommunityToolkit.Mvvm.ComponentModel;

namespace WordStep.Mobile.ViewModels;

/// <summary>
/// Represents a single interactive tile or blocked cell in the dynamic crossword matrix.
/// </summary>
public sealed partial class GridCellViewModel : ObservableObject
{
    private static readonly Color BlockedBg = Color.FromArgb("#3F51B5");
    private static readonly Color SelectedBg = Color.FromArgb("#FFB300");
    private static readonly Color SelectedText = Color.FromArgb("#191B26");
    private static readonly Color CompletedBg = Color.FromArgb("#E8F5E9");
    private static readonly Color CompletedBorder = Color.FromArgb("#4CAF50");
    private static readonly Color CompletedText = Color.FromArgb("#1B5E20");
    private static readonly Color ErrorBg = Color.FromArgb("#FFEBEE");
    private static readonly Color ErrorBorder = Color.FromArgb("#E53935");
    private static readonly Color ErrorText = Color.FromArgb("#B71C1C");
    private static readonly Color ActiveRowBg = Color.FromArgb("#E8EAF6");
    private static readonly Color ActiveRowBorder = Color.FromArgb("#3F51B5");
    private static readonly Color DefaultBg = Colors.White;
    private static readonly Color DefaultBorder = Color.FromArgb("#D8DCEB");
    private static readonly Color DefaultText = Color.FromArgb("#191B26");

    public GridCellViewModel(int row, int col, bool isBlocked)
    {
        Row = row;
        Col = col;
        IsBlocked = isBlocked;
        Letter = string.Empty;
        ClueNumberText = string.Empty;
        TileBackgroundColor = isBlocked ? BlockedBg : DefaultBg;
        TileBorderColor = isBlocked ? BlockedBg : DefaultBorder;
        TileTextColor = DefaultText;
        ClueNumberColor = Color.FromArgb("#5C5D6B");
    }

    public int Row { get; }

    public int Col { get; }

    public bool IsBlocked { get; }

    public bool IsPlayable => !IsBlocked;

    [ObservableProperty]
    public partial string Letter { get; set; }

    [ObservableProperty]
    public partial string ClueNumberText { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial bool IsInActiveWord { get; set; }

    [ObservableProperty]
    public partial bool IsLocked { get; set; }

    [ObservableProperty]
    public partial bool IsError { get; set; }

    [ObservableProperty]
    public partial Color TileBackgroundColor { get; set; }

    [ObservableProperty]
    public partial Color TileBorderColor { get; set; }

    [ObservableProperty]
    public partial Color TileTextColor { get; set; }

    [ObservableProperty]
    public partial Color ClueNumberColor { get; set; }

    public void RefreshColors()
    {
        if (IsBlocked)
        {
            TileBackgroundColor = BlockedBg;
            TileBorderColor = BlockedBg;
            TileTextColor = Colors.White;
            ClueNumberColor = Colors.White;
            return;
        }

        if (IsSelected)
        {
            TileBackgroundColor = SelectedBg;
            TileBorderColor = SelectedBg;
            TileTextColor = SelectedText;
            ClueNumberColor = SelectedText;
            return;
        }

        if (IsError)
        {
            TileBackgroundColor = ErrorBg;
            TileBorderColor = ErrorBorder;
            TileTextColor = ErrorText;
            ClueNumberColor = ErrorText;
            return;
        }

        if (IsLocked)
        {
            TileBackgroundColor = CompletedBg;
            TileBorderColor = CompletedBorder;
            TileTextColor = CompletedText;
            ClueNumberColor = CompletedText;
            return;
        }

        if (IsInActiveWord)
        {
            TileBackgroundColor = ActiveRowBg;
            TileBorderColor = ActiveRowBorder;
            TileTextColor = DefaultText;
            ClueNumberColor = BlockedBg;
            return;
        }

        TileBackgroundColor = DefaultBg;
        TileBorderColor = DefaultBorder;
        TileTextColor = DefaultText;
        ClueNumberColor = Color.FromArgb("#5C5D6B");
    }
}
