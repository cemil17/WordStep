using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WordStep.Application.Models;
using WordStep.Application.Services;
using WordStep.Domain.Entities;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;
using WordStep.Domain.ValueObjects;
using WordStep.Mobile.Services;
using WordStep.Mobile.Views;

namespace WordStep.Mobile.ViewModels;

/// <summary>
/// Manages crossword gameplay, custom QWERTY input, Auto-Check validation, 3-stage hints, and lifecycle persistence.
/// </summary>
public sealed partial class GameViewModel : ObservableObject
{
    private const string SelectedLanguagePreferenceKey = "wordstep_selected_language";

    private readonly BoardValidator _boardValidator;
    private readonly IProgressRepository _progressRepository;
    private readonly IPuzzleStateRepository _puzzleStateRepository;
    private readonly IHapticService _hapticService;
    private readonly PuzzleSessionService _sessionService;
    private readonly IWordRepository? _wordRepository;

    private List<WordClue> _clues = [];
    private int _activeClueIndex;
    private int _activeRow;
    private int _activeCol;
    private int _elapsedSeconds;
    private int _hintsUsedCount;
    private CefrLevel _targetLevel = CefrLevel.A1;
    private string _category = "All";
    private string _languageCode = "en";
    private bool _isCompleting;
    private string? _hydratedSessionKey;
    private bool _isHydratingClues;

    public GameViewModel(
        BoardValidator boardValidator,
        IProgressRepository progressRepository,
        IPuzzleStateRepository puzzleStateRepository,
        IHapticService hapticService,
        PuzzleSessionService sessionService,
        IWordRepository? wordRepository = null)
    {
        _boardValidator = boardValidator;
        _progressRepository = progressRepository;
        _puzzleStateRepository = puzzleStateRepository;
        _hapticService = hapticService;
        _sessionService = sessionService;
        _wordRepository = wordRepository;

        GridSize = CrosswordGeneratorEngine.DefaultGridSize;
        LevelBadgeText = "EN • A1 • All";
        FormattedTimer = "00:00";
        ActiveClueHeader = string.Empty;
        ActiveClueMeaning = string.Empty;
        ActiveHintSentence = string.Empty;
        HintButtonText = "Hint";
        ProgressText = "0/0";
        Cells = [];
    }

    public event Action<int>? GridSizeInitialized;

    public ObservableCollection<GridCellViewModel> Cells { get; }

    [ObservableProperty]
    public partial int GridSize { get; set; }

    [ObservableProperty]
    public partial string LevelBadgeText { get; set; }

    [ObservableProperty]
    public partial string FormattedTimer { get; set; }

    [ObservableProperty]
    public partial string ActiveClueHeader { get; set; }

    [ObservableProperty]
    public partial string ActiveClueMeaning { get; set; }

    [ObservableProperty]
    public partial string ActiveHintSentence { get; set; }

    [ObservableProperty]
    public partial bool HasActiveHintSentence { get; set; }

    [ObservableProperty]
    public partial string HintButtonText { get; set; }

    [ObservableProperty]
    public partial string ProgressText { get; set; }

    [ObservableProperty]
    public partial string ClueModeLabel { get; set; } = "Native";

    public void InitializeFromSession()
    {
        _isCompleting = false;
        _hydratedSessionKey = null;

        if (_sessionService.PendingSavedState is SavedPuzzleState saved)
        {
            LoadFromSavedState(saved);
        }
        else if (_sessionService.PendingPuzzle is GeneratedPuzzle puzzle)
        {
            LoadFromGeneratedPuzzle(puzzle);
            _ = SaveCurrentStateAsync();
        }

        _hydratedSessionKey = BuildCurrentSessionKey();
        _ = HydrateActiveCluesAsync();
    }

    public void TickTimer()
    {
        if (_isCompleting || _clues.Count == 0)
        {
            return;
        }

        _elapsedSeconds++;
        UpdateFormattedTimer();
    }

    [RelayCommand]
    private async Task GoBackAsync()
    {
        await SaveCurrentStateAsync().ConfigureAwait(true);
        await Shell.Current.GoToAsync("..").ConfigureAwait(true);
    }

    [RelayCommand]
    private void SelectCell(GridCellViewModel? cell)
    {
        if (cell is null || cell.IsBlocked)
        {
            return;
        }

        List<int> matchingClueIndices = FindClueIndicesContainingCell(cell.Row, cell.Col);
        if (matchingClueIndices.Count == 0)
        {
            return;
        }

        if (cell.Row == _activeRow && cell.Col == _activeCol && matchingClueIndices.Count > 1)
        {
            // Tapping the same intersection cell toggles Across <-> Down.
            int nextIdx = matchingClueIndices.FirstOrDefault(i => i != _activeClueIndex);
            _activeClueIndex = nextIdx;
        }
        else if (!matchingClueIndices.Contains(_activeClueIndex))
        {
            int preferred = matchingClueIndices.FirstOrDefault(i => !_clues[i].IsSolved);
            _activeClueIndex = _clues.ElementAtOrDefault(preferred) is not null && matchingClueIndices.Contains(preferred)
                ? preferred
                : matchingClueIndices[0];
        }

        _activeRow = cell.Row;
        _activeCol = cell.Col;
        RefreshBoardPresentation();

        string sessionKey = BuildCurrentSessionKey();
        if (!string.IsNullOrEmpty(sessionKey) && _hydratedSessionKey != sessionKey)
        {
            _hydratedSessionKey = sessionKey;
            _ = HydrateActiveCluesAsync();
        }
    }

    [RelayCommand]
    private async Task PressKeyAsync(string? key)
    {
        if (_isCompleting || string.IsNullOrWhiteSpace(key) || _clues.Count == 0)
        {
            return;
        }

        GridCellViewModel? cell = GetCell(_activeRow, _activeCol);
        if (cell is null || cell.IsBlocked || cell.IsLocked)
        {
            AdvanceToNextEditableCellInActiveClue(fromCurrent: true);
            cell = GetCell(_activeRow, _activeCol);
            if (cell is null || cell.IsBlocked || cell.IsLocked)
            {
                return;
            }
        }

        char upperChar = char.ToUpperInvariant(key.Trim()[0]);
        if (upperChar is < 'A' or > 'Z')
        {
            return;
        }

        cell.Letter = upperChar.ToString();
        cell.IsError = false;
        _hapticService.Trigger(HapticFeedbackKind.Light);

        bool movedToNextWord = await EvaluateAffectedCluesAsync(cell.Row, cell.Col).ConfigureAwait(true);

        if (_isCompleting)
        {
            return;
        }

        // Yeni kelimeye gecildiyse ActivateClue'nun belirledigi hucrede kal.
        if (!movedToNextWord && !_clues[_activeClueIndex].IsSolved)
        {
            AdvanceToNextEditableCellInActiveClue(fromCurrent: true);
        }

        RefreshBoardPresentation();
        await SaveCurrentStateAsync().ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task BackspaceAsync()
    {
        if (_isCompleting || _clues.Count == 0)
        {
            return;
        }

        GridCellViewModel? current = GetCell(_activeRow, _activeCol);
        if (current is not null && !current.IsLocked && !string.IsNullOrEmpty(current.Letter))
        {
            current.Letter = string.Empty;
            current.IsError = false;
        }
        else
        {
            MoveToPreviousUnlockedCellInActiveClue();
            GridCellViewModel? prev = GetCell(_activeRow, _activeCol);
            if (prev is not null && !prev.IsLocked)
            {
                prev.Letter = string.Empty;
                prev.IsError = false;
            }
        }

        RefreshBoardPresentation();
        await SaveCurrentStateAsync().ConfigureAwait(true);
    }

    [RelayCommand]
    private void NextWord()
    {
        if (_clues.Count == 0)
        {
            return;
        }

        for (int offset = 1; offset <= _clues.Count; offset++)
        {
            int candidateIdx = (_activeClueIndex + offset) % _clues.Count;
            if (!_clues[candidateIdx].IsSolved)
            {
                ActivateClue(candidateIdx);
                return;
            }
        }
    }

    [RelayCommand]
    private void NextClue()
    {
        if (_clues.Count == 0)
        {
            return;
        }

        ActivateClue((_activeClueIndex + 1) % _clues.Count);
    }

    [RelayCommand]
    private void PreviousClue()
    {
        if (_clues.Count == 0)
        {
            return;
        }

        ActivateClue((_activeClueIndex - 1 + _clues.Count) % _clues.Count);
    }

       [RelayCommand]
    private void CycleClueMode(string? requestedMode = null)
    {
        List<string> availableModes = ["Target"];
        if (ShowNativeClue)
            availableModes.Add("Native");
        if (ShowBridgeTab)
            availableModes.Add("Bridge");

        string nextMode;
        if (!string.IsNullOrWhiteSpace(requestedMode))
        {
            string? matched = availableModes.FirstOrDefault(
                m => string.Equals(m, requestedMode, StringComparison.OrdinalIgnoreCase));
            nextMode = matched ?? availableModes[0];
        }
        else
        {
            int currentIndex = availableModes.FindIndex(
                m => string.Equals(m, ClueModeLabel, StringComparison.OrdinalIgnoreCase));
            int nextIndex = currentIndex >= 0 ? (currentIndex + 1) % availableModes.Count : 0;
            nextMode = availableModes[nextIndex];
        }

        ClueModeLabel = nextMode;
        SyncClueResolutionFromActiveClue(activeTab: nextMode.ToLowerInvariant());
        RefreshBoardPresentation();
    }


    [RelayCommand]
    private async Task UseHintAsync()
    {
        if (_isCompleting || _clues.Count == 0)
        {
            return;
        }

        WordClue clue = _clues[_activeClueIndex];
        if (clue.IsSolved)
        {
            NextWord();
            return;
        }

            // Stage 1: Reveal a single cell immediately on first Hint click.
        GridCellViewModel? revealCell = GetTargetRevealCell(clue);
        if (revealCell is not null)
        {
            int offset = clue.Direction == WordDirection.Across
                ? revealCell.Col - clue.StartCol
                : revealCell.Row - clue.StartRow;

            revealCell.Letter = clue.Answer[offset].ToString();
            revealCell.IsLocked = true;
            revealCell.IsError = false;
            clue.RevealedCellCount++;
            _hintsUsedCount++;
            _hapticService.Trigger(HapticFeedbackKind.Light);

            await EvaluateAffectedCluesAsync(revealCell.Row, revealCell.Col).ConfigureAwait(true);
            if (!_isCompleting)
            {
                if (!clue.IsSolved)
                {
                    AdvanceToNextEditableCellInActiveClue(fromCurrent: true);
                }

                RefreshBoardPresentation();
                await SaveCurrentStateAsync().ConfigureAwait(true);
            }

            return;
        }


        // Stage 2: Reveal a single cell (active cell if empty/unlocked, otherwise first unlocked cell).
        if (clue.RevealedCellCount == 0)
        {
            GridCellViewModel? targetCell = GetTargetRevealCell(clue);
            if (targetCell is not null)
            {
                int offset = clue.Direction == WordDirection.Across
                    ? targetCell.Col - clue.StartCol
                    : targetCell.Row - clue.StartRow;

                targetCell.Letter = clue.Answer[offset].ToString();
                targetCell.IsLocked = true;
                targetCell.IsError = false;
                clue.RevealedCellCount++;
                _hintsUsedCount++;
                _hapticService.Trigger(HapticFeedbackKind.Light);

                await EvaluateAffectedCluesAsync(targetCell.Row, targetCell.Col).ConfigureAwait(true);
                if (!_isCompleting)
                {
                    if (!clue.IsSolved)
                    {
                        AdvanceToNextEditableCellInActiveClue(fromCurrent: true);
                    }

                    RefreshBoardPresentation();
                    await SaveCurrentStateAsync().ConfigureAwait(true);
                }

                return;
            }
        }

        // Stage 3: Solve entire active word and record MistakeCount++ in UserProgress.
        _hintsUsedCount++;
        LockAndSolveClue(clue);
        _hapticService.Trigger(HapticFeedbackKind.Error);
        await _progressRepository.RecordAttemptAsync(clue.WordId, isCorrect: false, usedSolveHint: true).ConfigureAwait(true);

        await EvaluateAllUnsolvedCluesAsync().ConfigureAwait(true);
        if (_isCompleting)
        {
            return;
        }

        NextWord();
        RefreshBoardPresentation();
        await SaveCurrentStateAsync().ConfigureAwait(true);
    }

    public async Task SaveCurrentStateAsync()
    {
        if (_isCompleting || _clues.Count == 0 || Cells.Count != GridSize * GridSize)
        {
            return;
        }

        List<string> userRows = new(GridSize);
        List<GridPosition> lockedCells = [];

        for (int r = 0; r < GridSize; r++)
        {
            char[] rowChars = new char[GridSize];
            for (int c = 0; c < GridSize; c++)
            {
                GridCellViewModel cell = Cells[(r * GridSize) + c];
                rowChars[c] = !cell.IsBlocked && !string.IsNullOrEmpty(cell.Letter)
                    ? char.ToUpperInvariant(cell.Letter[0])
                    : ' ';

                if (cell.IsLocked)
                {
                    lockedCells.Add(new GridPosition(r, c));
                }
            }

            userRows.Add(new string(rowChars));
        }

        SavedPuzzleState state = new()
        {
            LanguageCode = _languageCode,
            TargetLevel = _targetLevel,
            Category = _category,
            GridSize = GridSize,
            Clues = _clues,
            UserGridRows = userRows,
            LockedCells = lockedCells,
            ActiveRow = _activeRow,
            ActiveCol = _activeCol,
            ActiveDirection = _clues[_activeClueIndex].Direction,
            ElapsedSeconds = _elapsedSeconds,
            HintsUsedCount = _hintsUsedCount
        };

        await _puzzleStateRepository.SaveActivePuzzleAsync(state).ConfigureAwait(true);
    }

    private string BuildCurrentSessionKey()
    {
        if (_clues.Count == 0)
        {
            return string.Empty;
        }

        string signature = string.Join("|", _clues.Select(static c => $"{c.Number}:{c.Direction}:{c.Answer}"));
        return $"{_languageCode}:{_targetLevel}:{_category}:{GridSize}:{signature}";
    }

    private async Task HydrateActiveCluesAsync()
    {
        if (_wordRepository is null || _clues.Count == 0 || _isHydratingClues)
        {
            return;
        }

        bool hasMissingClues = _clues.Any(static c =>
            string.IsNullOrWhiteSpace(c.ClueText) &&
            string.IsNullOrWhiteSpace(c.Meaning) &&
            string.IsNullOrWhiteSpace(c.BridgeClue) &&
            string.IsNullOrWhiteSpace(c.TargetClue));

        if (!hasMissingClues)
        {
            return;
        }

        _isHydratingClues = true;
        try
        {
            SavedPuzzleState tempState = new()
            {
                LanguageCode = _languageCode,
                TargetLevel = _targetLevel,
                Category = _category,
                GridSize = GridSize,
                Clues = _clues,
                ActiveRow = _activeRow,
                ActiveCol = _activeCol,
                ActiveDirection = _clues[_activeClueIndex].Direction,
                ElapsedSeconds = _elapsedSeconds,
                HintsUsedCount = _hintsUsedCount
            };

            await SavedPuzzleHydrator.HydrateAsync(tempState, _wordRepository).ConfigureAwait(true);
            RefreshBoardPresentation();
        }
        finally
        {
            _isHydratingClues = false;
        }
    }

    private void LoadFromGeneratedPuzzle(GeneratedPuzzle puzzle)
    {
        _targetLevel = puzzle.TargetLevel;
        _category = puzzle.Category;
        _languageCode = Preferences.Get(SelectedLanguagePreferenceKey, "en");
        _clues = puzzle.Clues.Select(CloneClue).ToList();
        _elapsedSeconds = 0;
        _hintsUsedCount = 0;

        BuildGridCells(
            puzzle.GridSize,
            (r, c) => BoardValidator.IsEmptyCell(puzzle.GetSolutionChar(r, c)),
            (_, _) => string.Empty,
            []);

        ActivateClue(0);
        UpdateFormattedTimer();
    }

    private void LoadFromSavedState(SavedPuzzleState saved)
    {
        _targetLevel = saved.TargetLevel;
        _category = saved.Category;
        _languageCode = string.IsNullOrWhiteSpace(saved.LanguageCode) ? "en" : saved.LanguageCode;
        _clues = saved.Clues.Select(CloneClue).ToList();
        _elapsedSeconds = saved.ElapsedSeconds;
        _hintsUsedCount = saved.HintsUsedCount;

        HashSet<GridPosition> playablePositions = [];
        foreach (WordClue clue in _clues)
        {
            int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
            int dCol = clue.Direction == WordDirection.Across ? 1 : 0;
            for (int i = 0; i < clue.Length; i++)
            {
                playablePositions.Add(new GridPosition(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i)));
            }
        }

        HashSet<GridPosition> lockedSet = [.. saved.LockedCells];

        BuildGridCells(
            saved.GridSize,
            (r, c) => !playablePositions.Contains(new GridPosition(r, c)),
            (r, c) =>
            {
                if (r < saved.UserGridRows.Count && c < saved.UserGridRows[r].Length)
                {
                    char ch = saved.UserGridRows[r][c];
                    return BoardValidator.IsEmptyCell(ch) ? string.Empty : ch.ToString();
                }

                return string.Empty;
            },
            lockedSet);

        int restoredIndex = _clues.FindIndex(c =>
            c.Direction == saved.ActiveDirection && ClueContainsCell(c, saved.ActiveRow, saved.ActiveCol));
        if (restoredIndex < 0)
        {
            restoredIndex = Math.Max(0, _clues.FindIndex(static c => !c.IsSolved));
        }

        _activeClueIndex = restoredIndex;
        _activeRow = saved.ActiveRow;
        _activeCol = saved.ActiveCol;

        RefreshBoardPresentation();
        UpdateFormattedTimer();
    }

    private void BuildGridCells(
        int gridSize,
        Func<int, int, bool> isBlockedPredicate,
        Func<int, int, string> initialLetterSelector,
        HashSet<GridPosition> lockedPositions)
    {
        GridSize = gridSize;
        string langBadge = string.IsNullOrWhiteSpace(_languageCode)
            ? "EN"
            : _languageCode.Trim().ToUpperInvariant();
        LevelBadgeText = $"{langBadge} • {_targetLevel} • {_category}";
        Cells.Clear();

        Dictionary<(int Row, int Col), int> startNumbers = [];
        foreach (WordClue clue in _clues)
        {
            startNumbers.TryAdd((clue.StartRow, clue.StartCol), clue.Number);
        }

        for (int r = 0; r < gridSize; r++)
        {
            for (int c = 0; c < gridSize; c++)
            {
                bool blocked = isBlockedPredicate(r, c);
                GridCellViewModel vm = new(r, c, blocked);
                if (!blocked)
                {
                    if (startNumbers.TryGetValue((r, c), out int num))
                    {
                        vm.ClueNumberText = num.ToString();
                    }

                    vm.Letter = initialLetterSelector(r, c);
                    vm.IsLocked = lockedPositions.Contains(new GridPosition(r, c));
                }

                Cells.Add(vm);
            }
        }

        foreach (WordClue clue in _clues.Where(static c => c.IsSolved))
        {
            LockAndSolveClue(clue);
        }

        GridSizeInitialized?.Invoke(gridSize);
    }

    private async Task<bool> EvaluateAffectedCluesAsync(int row, int col)
    {
        char[] userGrid = ExtractUserGridChars();
        bool anySolvedNow = false;

        foreach (int clueIdx in FindClueIndicesContainingCell(row, col))
        {
            WordClue clue = _clues[clueIdx];
            if (clue.IsSolved)
            {
                continue;
            }

            WordValidationResult result = _boardValidator.ValidateClueInput(clue, userGrid, GridSize);
            if (!result.IsComplete)
            {
                continue;
            }

            if (result.IsCorrect)
            {
                anySolvedNow = true;
                LockAndSolveClue(clue);
                _hapticService.Trigger(HapticFeedbackKind.Success);
                await _progressRepository
                    .RecordAttemptAsync(clue.WordId, isCorrect: true, usedSolveHint: false)
                    .ConfigureAwait(true);
            }
            else
            {
                foreach (GridPosition pos in result.IncorrectPositions)
                {
                    GridCellViewModel? wrongCell = GetCell(pos.Row, pos.Col);
                    if (wrongCell is not null && !wrongCell.IsLocked)
                    {
                        wrongCell.IsError = true;
                    }
                }

                _hapticService.Trigger(HapticFeedbackKind.Error);
            }
        }

        if (anySolvedNow)
        {
            if (_clues.All(static c => c.IsSolved))
            {
                await CompletePuzzleAsync().ConfigureAwait(true);
                return false;
            }

            if (_clues[_activeClueIndex].IsSolved)
            {
                NextWord();
                return true;
            }
        }

        return false;
    }

    private async Task EvaluateAllUnsolvedCluesAsync()
    {
        char[] userGrid = ExtractUserGridChars();
        foreach (WordClue clue in _clues.Where(static c => !c.IsSolved))
        {
            WordValidationResult result = _boardValidator.ValidateClueInput(clue, userGrid, GridSize);
            if (result.IsComplete && result.IsCorrect)
            {
                LockAndSolveClue(clue);
                await _progressRepository
                    .RecordAttemptAsync(clue.WordId, isCorrect: true, usedSolveHint: false)
                    .ConfigureAwait(true);
            }
        }

        if (_clues.All(static c => c.IsSolved))
        {
            await CompletePuzzleAsync().ConfigureAwait(true);
        }
    }

    private async Task CompletePuzzleAsync()
    {
        _isCompleting = true;
        RefreshBoardPresentation();
        await _puzzleStateRepository.ClearActivePuzzleAsync().ConfigureAwait(true);

        int xp = Math.Max(5, (_clues.Count * 5) - (_hintsUsedCount * 2));
        _sessionService.SetCompletedSummary(new PuzzleSummaryPayload(
            _languageCode,
            _targetLevel,
            _category,
            _elapsedSeconds,
            _hintsUsedCount,
            xp,
            _clues));

        await Shell.Current.GoToAsync(nameof(SummaryPage)).ConfigureAwait(true);
    }

    private void LockAndSolveClue(WordClue clue)
    {
        clue.IsSolved = true;
        int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
        int dCol = clue.Direction == WordDirection.Across ? 1 : 0;

        for (int i = 0; i < clue.Length; i++)
        {
            GridCellViewModel? cell = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (cell is not null)
            {
                cell.Letter = clue.Answer[i].ToString();
                cell.IsLocked = true;
                cell.IsError = false;
            }
        }
    }

    private void ActivateClue(int clueIndex)
    {
        _activeClueIndex = clueIndex;
        WordClue clue = _clues[clueIndex];
        int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
        int dCol = clue.Direction == WordDirection.Across ? 1 : 0;

        _activeRow = clue.StartRow;
        _activeCol = clue.StartCol;

        GridCellViewModel? firstCell = GetCell(clue.StartRow, clue.StartCol);
        if (firstCell is not null && !firstCell.IsLocked && string.IsNullOrEmpty(firstCell.Letter))
        {
            RefreshBoardPresentation();
            return;
        }

        for (int i = 1; i < clue.Length; i++)
        {
            GridCellViewModel? cell = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (cell is not null && !cell.IsLocked && string.IsNullOrEmpty(cell.Letter))
            {
                _activeRow = cell.Row;
                _activeCol = cell.Col;
                break;
            }
        }

        RefreshBoardPresentation();
    }

    private void AdvanceToNextEditableCellInActiveClue(bool fromCurrent)
    {
        WordClue clue = _clues[_activeClueIndex];
        int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
        int dCol = clue.Direction == WordDirection.Across ? 1 : 0;

        int currentOffset = clue.Direction == WordDirection.Across
            ? _activeCol - clue.StartCol
            : _activeRow - clue.StartRow;

        int startOffset = fromCurrent ? currentOffset + 1 : 0;

        for (int i = Math.Max(0, startOffset); i < clue.Length; i++)
        {
            GridCellViewModel? candidate = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (candidate is not null && !candidate.IsLocked && string.IsNullOrEmpty(candidate.Letter))
            {
                _activeRow = candidate.Row;
                _activeCol = candidate.Col;
                return;
            }
        }

        for (int i = 0; i < Math.Min(clue.Length, Math.Max(0, currentOffset)); i++)
        {
            GridCellViewModel? candidate = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (candidate is not null && !candidate.IsLocked && string.IsNullOrEmpty(candidate.Letter))
            {
                _activeRow = candidate.Row;
                _activeCol = candidate.Col;
                return;
            }
        }

        for (int i = Math.Max(0, startOffset); i < clue.Length; i++)
        {
            GridCellViewModel? candidate = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (candidate is not null && !candidate.IsLocked)
            {
                _activeRow = candidate.Row;
                _activeCol = candidate.Col;
                return;
            }
        }
    }

    private void MoveToPreviousUnlockedCellInActiveClue()
    {
        WordClue clue = _clues[_activeClueIndex];
        int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
        int dCol = clue.Direction == WordDirection.Across ? 1 : 0;

        int currentOffset = clue.Direction == WordDirection.Across
            ? _activeCol - clue.StartCol
            : _activeRow - clue.StartRow;

        for (int i = currentOffset - 1; i >= 0; i--)
        {
            GridCellViewModel? candidate = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (candidate is not null && !candidate.IsLocked)
            {
                _activeRow = candidate.Row;
                _activeCol = candidate.Col;
                return;
            }
        }
    }

    private GridCellViewModel? GetTargetRevealCell(WordClue clue)
    {
        GridCellViewModel? active = GetCell(_activeRow, _activeCol);
        if (active is not null && !active.IsLocked && string.IsNullOrEmpty(active.Letter) && ClueContainsCell(clue, active.Row, active.Col))
        {
            return active;
        }

        int dRow = clue.Direction == WordDirection.Down ? 1 : 0;
        int dCol = clue.Direction == WordDirection.Across ? 1 : 0;
        for (int i = 0; i < clue.Length; i++)
        {
            GridCellViewModel? candidate = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (candidate is not null && !candidate.IsLocked && string.IsNullOrEmpty(candidate.Letter))
            {
                return candidate;
            }
        }

        for (int i = 0; i < clue.Length; i++)
        {
            GridCellViewModel? candidate = GetCell(clue.StartRow + (dRow * i), clue.StartCol + (dCol * i));
            if (candidate is not null && !candidate.IsLocked)
            {
                return candidate;
            }
        }

        return null;
    }

    private static string ResolveClueForMode(WordClue clue, string? mode)
    {
        static string? FirstNonEmpty(params string?[] values)
            => values.FirstOrDefault(static v => !string.IsNullOrWhiteSpace(v))?.Trim();

        return mode?.Trim().ToLowerInvariant() switch
        {
            "bridge" => FirstNonEmpty(clue.BridgeClue, clue.Meaning, clue.TargetClue, clue.ClueText, clue.ExampleSentence) ?? string.Empty,
            "target" => FirstNonEmpty(clue.TargetClue, clue.ClueText, clue.Meaning, clue.BridgeClue, clue.ExampleSentence) ?? string.Empty,
            _ => FirstNonEmpty(clue.Meaning, clue.BridgeClue, clue.TargetClue, clue.ClueText, clue.ExampleSentence) ?? string.Empty
        };
    }

    private void RefreshBoardPresentation()
    {
        if (_clues.Count == 0)
        {
            return;
        }

        WordClue activeClue = _clues[_activeClueIndex];
        string dirLabel = activeClue.Direction == WordDirection.Across ? "ACROSS" : "DOWN";
        ActiveClueHeader = $"{activeClue.Number} {dirLabel}:";

        SyncClueResolutionFromActiveClue(activeTab: ClueModeLabel.ToLowerInvariant());

        HasActiveHintSentence = activeClue.HintSentenceUsed && !string.IsNullOrWhiteSpace(activeClue.ExampleSentence);
        string modeClue = !string.IsNullOrWhiteSpace(ActiveClueMeaning)
            ? ActiveClueMeaning
            : ResolveClueForMode(activeClue, ClueModeLabel);

        ActiveClueMeaning = HasActiveHintSentence
            ? $"{modeClue}  •  {activeClue.ExampleSentence}"
            : modeClue;
        ActiveHintSentence = HasActiveHintSentence ? activeClue.ExampleSentence! : string.Empty;

              HintButtonText = "Hint";


        int solved = _clues.Count(static c => c.IsSolved);
        ProgressText = $"{solved}/{_clues.Count}";

        foreach (GridCellViewModel cell in Cells)
        {
            cell.IsSelected = !cell.IsBlocked && cell.Row == _activeRow && cell.Col == _activeCol;
            cell.IsInActiveWord = !cell.IsBlocked && ClueContainsCell(activeClue, cell.Row, cell.Col);
            cell.RefreshColors();
        }
    }

    private char[] ExtractUserGridChars()
    {
        char[] buffer = new char[GridSize * GridSize];
        for (int i = 0; i < Cells.Count; i++)
        {
            string letter = Cells[i].Letter;
            buffer[i] = !Cells[i].IsBlocked && !string.IsNullOrEmpty(letter)
                ? char.ToUpperInvariant(letter[0])
                : ' ';
        }

        return buffer;
    }

    private GridCellViewModel? GetCell(int row, int col) =>
        row >= 0 && col >= 0 && row < GridSize && col < GridSize
            ? Cells[(row * GridSize) + col]
            : null;

    private List<int> FindClueIndicesContainingCell(int row, int col)
    {
        List<int> indices = [];
        for (int i = 0; i < _clues.Count; i++)
        {
            if (ClueContainsCell(_clues[i], row, col))
            {
                indices.Add(i);
            }
        }

        return indices;
    }

    private static bool ClueContainsCell(WordClue clue, int row, int col)
    {
        if (clue.Direction == WordDirection.Across)
        {
            return row == clue.StartRow && col >= clue.StartCol && col < clue.StartCol + clue.Length;
        }

        return col == clue.StartCol && row >= clue.StartRow && row < clue.StartRow + clue.Length;
    }

    private static WordClue CloneClue(WordClue source) => new()
    {
        WordId = source.WordId,
        Number = source.Number,
        Answer = source.Answer,
        ClueText = source.ClueText,
        TargetClue = source.TargetClue,
        BridgeClue = source.BridgeClue,
        Meaning = source.Meaning,
        ExampleSentence = source.ExampleSentence,
        Level = source.Level,
        Category = source.Category,
        Direction = source.Direction,
        StartRow = source.StartRow,
        StartCol = source.StartCol,
        IsSolved = source.IsSolved,
        HintSentenceUsed = source.HintSentenceUsed,
        RevealedCellCount = source.RevealedCellCount
    };

    private void UpdateFormattedTimer()
    {
        int mins = _elapsedSeconds / 60;
        int secs = _elapsedSeconds % 60;
        FormattedTimer = $"{mins:00}:{secs:00}";
    }
}
