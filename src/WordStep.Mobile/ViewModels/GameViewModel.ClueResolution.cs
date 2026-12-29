using CommunityToolkit.Mvvm.ComponentModel;
using WordStep.Application.Services;
using WordStep.Domain.Models;

namespace WordStep.Mobile.ViewModels;

public partial class GameViewModel
{
    private static readonly IWordClueProvider SharedClueProvider = new WordClueProvider();

    [ObservableProperty]
    public partial bool ShowBridgeTab { get; set; }

    [ObservableProperty]
    public partial bool ShowNativeClue { get; set; } = true;

    [ObservableProperty]
    public partial string ActiveTargetClue { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ActiveBridgeClue { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ActiveNativeClue { get; set; } = string.Empty;

    public void ApplyResolvedClues(ResolvedClues resolved, string activeTab = "native")
    {
        ShowBridgeTab = resolved.ShowBridgeTab;
        ShowNativeClue = resolved.ShowNativeClue;

        ActiveTargetClue = resolved.TargetClue ?? string.Empty;
        ActiveBridgeClue = resolved.BridgeClue ?? string.Empty;
        ActiveNativeClue = resolved.NativeClue ?? string.Empty;

        var normalizedTab = activeTab.ToLowerInvariant();
        if (normalizedTab == "bridge" && !ShowBridgeTab)
            normalizedTab = ShowNativeClue ? "native" : "target";

        if (normalizedTab == "native" && !ShowNativeClue)
            normalizedTab = ShowBridgeTab ? "bridge" : "target";

        switch (normalizedTab)
        {
            case "bridge":
                ClueModeLabel = "Bridge";
                ActiveClueMeaning = !string.IsNullOrWhiteSpace(ActiveBridgeClue) ? ActiveBridgeClue : resolved.Meaning;
                break;
            case "target":
                ClueModeLabel = "Target";
                ActiveClueMeaning = !string.IsNullOrWhiteSpace(ActiveTargetClue) ? ActiveTargetClue : resolved.Meaning;
                break;
            default:
                ClueModeLabel = "Native";
                ActiveClueMeaning = !string.IsNullOrWhiteSpace(ActiveNativeClue) ? ActiveNativeClue : resolved.Meaning;
                break;
        }
    }

    internal void SyncClueResolutionFromActiveClue(string nativeLang = "tr", string bridgeLang = "en", string activeTab = "native")
    {
        if (_clues.Count == 0 || _activeClueIndex < 0 || _activeClueIndex >= _clues.Count)
            return;

        var clue = _clues[_activeClueIndex];
        var targetLang = string.IsNullOrWhiteSpace(_languageCode) ? "en" : _languageCode;

        var meanings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var nativeClues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(clue.Meaning))
        {
            var trimmedMeaning = clue.Meaning.Trim();
            meanings[nativeLang] = trimmedMeaning;
            nativeClues[nativeLang] = trimmedMeaning;
        }

        var targetClue = !string.IsNullOrWhiteSpace(clue.TargetClue)
            ? clue.TargetClue.Trim()
            : clue.ClueText?.Trim() ?? string.Empty;

        var answer = clue.Answer ?? string.Empty;
        var entry = new WordEntry(
            Id: clue.WordId.ToString(),
            Text: answer,
            NormalizedGridText: answer,
            Level: _targetLevel.ToString(),
            Category: _category ?? string.Empty,
            Phonetic: string.Empty,
            ExampleSentence: string.Empty,
            Meanings: meanings,
            Clues: new ClueSet(
                Target: targetClue,
                Bridge: clue.BridgeClue,
                Native: nativeClues
            )
        );

        var resolved = SharedClueProvider.ResolveForEntry(entry, targetLang, nativeLang, bridgeLang);
        ApplyResolvedClues(resolved, activeTab);
    }
}
