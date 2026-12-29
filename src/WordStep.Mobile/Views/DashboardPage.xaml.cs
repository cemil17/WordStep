using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Maui.Devices;
using WordStep.Mobile.ViewModels;

namespace WordStep.Mobile.Views;

public partial class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _viewModel;
    private bool _isLoading;

    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;

#if !DEBUG
        if (this.FindByName<Border>("DiagnosticsLogsCard") is { } diagnosticsCard)
        {
            diagnosticsCard.IsVisible = false;
        }
#endif

        HookImageDiagnostics();
        ApplyFlagSources();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        ApplyFlagSources();

        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        try
        {
            await _viewModel.InitializeAsync().ConfigureAwait(true);
            ApplyFlagSources();
        }
        catch
        {
            // Keep dashboard resilient when returning from navigation or backgrounding.
        }
        finally
        {
            _isLoading = false;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
    }

    private void HookImageDiagnostics()
    {
        Image?[] images =
        [
            LogoImage,
            SelectedLanguageFlagImage,
            FlagGbImage,
            FlagEsImage,
            FlagDeImage,
            FlagItImage,
            FlagFrImage,
            FlagPtImage,
            FlagTrImage,
        ];

        foreach (Image? image in images)
        {
            if (image is null)
            {
                continue;
            }

            image.Loaded -= OnImageLoaded;
            image.Loaded += OnImageLoaded;
        }
    }

    private void OnImageLoaded(object? sender, EventArgs e)
    {
        if (sender is Image img && img.Source is FileImageSource fileSource)
        {
            Debug.WriteLine($"[WordStep.Image] Loaded {img.StyleId ?? img.GetType().Name}: {fileSource.File}");
        }
    }

    private void ApplyFlagSources()
    {
        string baseDir = AppContext.BaseDirectory;
        int[] scaleCandidates = BuildScaleCandidates(DeviceDisplay.Current.MainDisplayInfo.Density);

        (Image? control, string baseName)[] targets =
        [
            (LogoImage, "wordstep_logo"),
            (FlagGbImage, "flag_gb"),
            (FlagEsImage, "flag_es"),
            (FlagDeImage, "flag_de"),
            (FlagItImage, "flag_it"),
            (FlagFrImage, "flag_fr"),
            (FlagPtImage, "flag_pt"),
            (FlagTrImage, "flag_tr"),
        ];

        foreach ((Image? control, string baseName) in targets)
        {
            if (control is null)
            {
                continue;
            }

            ImageSource source = ResolvePlatformImageSource(baseDir, baseName, scaleCandidates);
            ApplySourceIfChanged(control, source);
        }

        UpdateSelectedLanguageFlag(baseDir, scaleCandidates);
    }

    private void UpdateSelectedLanguageFlag(string baseDir, int[] scaleCandidates)
    {
        if (SelectedLanguageFlagImage is null)
        {
            return;
        }

        string code = (_viewModel.SelectedLanguageCode ?? string.Empty).Trim().ToLowerInvariant();
        string baseName = code switch
        {
            "en" or "gb" => "flag_gb",
            "es" => "flag_es",
            "de" => "flag_de",
            "it" => "flag_it",
            "fr" => "flag_fr",
            "pt" => "flag_pt",
            "tr" => "flag_tr",
            _ => string.Empty,
        };

        if (string.IsNullOrEmpty(baseName))
        {
            SelectedLanguageFlagImage.Source = null;
            return;
        }

        ImageSource source = ResolvePlatformImageSource(baseDir, baseName, scaleCandidates);
        ApplySourceIfChanged(SelectedLanguageFlagImage, source);
    }

    private static ImageSource ResolvePlatformImageSource(string baseDir, string baseName, int[] scaleCandidates)
    {
        string? unpackagedPath = ResolveRasterizedImagePath(baseDir, baseName, scaleCandidates);
        if (!string.IsNullOrWhiteSpace(unpackagedPath))
        {
            return ImageSource.FromFile(unpackagedPath);
        }

        return ImageSource.FromFile($"{baseName}.png");
    }

    private static void ApplySourceIfChanged(Image control, ImageSource nextSource)
    {
        if (control.Source is FileImageSource existing &&
            nextSource is FileImageSource incoming &&
            string.Equals(existing.File, incoming.File, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        control.Source = nextSource;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DashboardViewModel.SelectedLanguageCode)
            or nameof(DashboardViewModel.HasSelectedLanguage)
            or nameof(DashboardViewModel.IsLanguageHubVisible))
        {
            MainThread.BeginInvokeOnMainThread(ApplyFlagSources);
        }
    }

    private static int[] BuildScaleCandidates(double density)
    {
        int preferred = density switch
        {
            >= 3.5 => 400,
            >= 1.85 => 200,
            >= 1.38 => 150,
            >= 1.15 => 125,
            _ => 100
        };

        return preferred switch
        {
            400 => [400, 200, 150, 125, 100],
            200 => [200, 150, 125, 100, 400],
            150 => [150, 125, 200, 100, 400],
            125 => [125, 100, 150, 200, 400],
            _ => [100, 125, 150, 200, 400],
        };
    }

    private static string? ResolveRasterizedImagePath(string baseDir, string baseName, int[] scaleCandidates)
    {
        foreach (int scale in scaleCandidates)
        {
            string candidate = Path.Combine(baseDir, $"{baseName}.scale-{scale}.png");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        string plainPng = Path.Combine(baseDir, $"{baseName}.png");
        return File.Exists(plainPng) ? plainPng : null;
    }
}
