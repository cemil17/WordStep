using WordStep.Mobile.ViewModels;

namespace WordStep.Mobile.Views;

public partial class GamePage : ContentPage
{
    private readonly GameViewModel _viewModel;
    private IDispatcherTimer? _timer;
    private double _lastSquareSize;

    public GamePage(GameViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;

        _viewModel.GridSizeInitialized += OnGridSizeInitialized;
        GridViewport.SizeChanged += OnGridViewportSizeChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.InitializeFromSession();
        StartTimer();
    }

   protected override async void OnDisappearing()
{
    StopTimer();
    try
    {
        await _viewModel.SaveCurrentStateAsync().ConfigureAwait(true);
    }
    catch
    {
        // Avoid crashing on teardown during navigation/lifecycle transitions.
    }

    base.OnDisappearing();
}


    public Task SaveOnSleepAsync() => _viewModel.SaveCurrentStateAsync();

    private void OnGridSizeInitialized(int gridSize)
    {
        CrosswordGrid.Children.Clear();
        CrosswordGrid.RowDefinitions.Clear();
        CrosswordGrid.ColumnDefinitions.Clear();

        for (int i = 0; i < gridSize; i++)
        {
            CrosswordGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            CrosswordGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        if (Resources["CellTemplate"] is not DataTemplate template)
        {
            return;
        }

        foreach (GridCellViewModel cell in _viewModel.Cells)
        {
            if (template.CreateContent() is View view)
            {
                view.BindingContext = cell;
                Grid.SetRow(view, cell.Row);
                Grid.SetColumn(view, cell.Col);
                CrosswordGrid.Children.Add(view);
            }
        }

        UpdateGridSquareDimensions();
    }

    private void OnGridViewportSizeChanged(object? sender, EventArgs e) => UpdateGridSquareDimensions();

    private void UpdateGridSquareDimensions()
{
    double availableWidth = GridViewport.Width - 32;
    double availableHeight = GridViewport.Height - 8;
    if (availableWidth <= 0 || availableHeight <= 0)
    {
        return;
    }

    double squareSize = Math.Floor(Math.Min(Math.Min(availableWidth, availableHeight), 380));
    if (Math.Abs(squareSize - _lastSquareSize) < 2)
    {
        return;
    }

    _lastSquareSize = squareSize;
    CrosswordGridContainer.WidthRequest = squareSize;
    CrosswordGridContainer.HeightRequest = squareSize;
}

    private void StartTimer()
    {
        StopTimer();
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    private void StopTimer()
    {
        if (_timer is null)
        {
            return;
        }

        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        _timer = null;
    }

    private void OnTimerTick(object? sender, EventArgs e) => _viewModel.TickTimer();
}
