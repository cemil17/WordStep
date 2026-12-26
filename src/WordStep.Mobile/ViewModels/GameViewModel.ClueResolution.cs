using CommunityToolkit.Mvvm.ComponentModel;
using WordStep.Application.Services;
using WordStep.Domain.Models;

namespace WordStep.Mobile.ViewModels;

public partial class GameViewModel
{
    private static readonly IWordClueProvider SharedClueProvider = new WordClueProvider();

    [ObservableProperty]
    private bool _showBridgeTab;

    [ObservableProperty]
    private bool _showNativeClue = true;

    [ObservableProperty]
    private string _activeTargetClue = string.Empty;

    [ObservableProperty]
    private string _activeBridgeClue = string.Empty;

    [ObservableProperty]
    private string _activeNativeClue = string.Empty;

    public void ApplyResolvedClues(ResolvedClues resolved, string activeTab = "native")
    {
        ShowBridgeTab = resolved.ShowBridgeTab;
        ShowNativeClue = resolved.ShowNativeClue;

        ActiveTargetClue = resolved.TargetClue ?? string.Empty;
        ActiveBridgeClue = resolved.BridgeClue ?? string.Empty;
        ActiveNativeClue = resolved.NativeClue ?? string.Empty;
        ActiveClueMeaning = resolved.Meaning;

        var normalizedTab = activeTab.ToLowerInvariant();
        if (normalizedTab == "bridge" && !ShowBridgeTab)
            normalizedTab = ShowNativeClue ? "native" : "target";

        if (normalizedTab == "native" && !ShowNativeClue)
            normalizedTab = "target";

        switch (normalizedTab)
        {
            case "bridge":
                ClueModeLabel = "Bridge";
                ActiveClueHeader = ActiveBridgeClue;
                break;
            case "target":
                ClueModeLabel = "Target";
                ActiveClueHeader = ActiveTargetClue;
                break;
            default:
                ClueModeLabel = "Native";
                ActiveClueHeader = ActiveNativeClue;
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
            meanings[nativeLang] = clue.Meaning;
        if (!string.IsNullOrWhiteSpace(clue.ClueText))
            nativeClues[nativeLang] = clue.ClueText;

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
                Target: clue.TargetClue ?? string.Empty,
                Bridge: clue.BridgeClue,
                Native: nativeClues
            )
        );

        var resolved = SharedClueProvider.ResolveForEntry(entry, targetLang, nativeLang, bridgeLang);
        ApplyResolvedClues(resolved, activeTab);
    }
}