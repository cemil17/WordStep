using WordStep.Mobile.Drawables;
using WordStep.Mobile.Services;

namespace WordStep.Mobile.Views;

public partial class LanguageHubPage : ContentPage
{
    private const string SelectedLanguagePreferenceKey = "wordstep_selected_language";
    private readonly HexLanguageSelectorDrawable _drawable = new();
    private readonly PuzzleSessionService? _sessionService;

    public LanguageHubPage()
        : this(null)
    {
    }

    public LanguageHubPage(PuzzleSessionService? sessionService)
    {
        InitializeComponent();
        _sessionService = sessionService;

        string initialLang = TryGetSavedLanguage();
        _drawable.SelectedCode = initialLang;
        _drawable.LanguageSelected += OnLanguageSelected;
        HexCanvas.Drawable = _drawable;

        UpdateSelectionUi(initialLang);
    }

    private void OnHexCanvasStartInteraction(object? sender, TouchEventArgs e)
    {
        PointF? touch = e.Touches.FirstOrDefault();
        if (touch is null)
        {
            return;
        }

        if (_drawable.TrySelect(touch.Value))
        {
            HexCanvas.Invalidate();
        }
    }

    private void OnLanguageSelected(string code)
    {
        try
        {
            Preferences.Set(SelectedLanguagePreferenceKey, code);
        }
        catch (NotImplementedException)
        {
            // Headless / test environments.
        }

        _sessionService?.SetPendingLanguage(code);
        UpdateSelectionUi(code);
    }

    private void UpdateSelectionUi(string code)
    {
        HexLanguageItem item = HexLanguageSelectorDrawable.DefaultLanguages.FirstOrDefault(x =>
            string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase))
            ?? HexLanguageSelectorDrawable.DefaultLanguages[0];

        SelectedLanguageLabel.Text = $"Selected: {item.Code} • {item.NativeName}";
        ContinueButton.Text = $"Continue with {item.Code}";
    }

    private static string TryGetSavedLanguage()
    {
        try
        {
            string value = Preferences.Get(SelectedLanguagePreferenceKey, "en").Trim().ToLowerInvariant();
            return string.IsNullOrWhiteSpace(value) ? "en" : value;
        }
        catch (NotImplementedException)
        {
            return "en";
        }
    }

    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        string code = _drawable.SelectedCode.Trim().ToLowerInvariant();
        try
        {
            Preferences.Set(SelectedLanguagePreferenceKey, code);
        }
        catch (NotImplementedException)
        {
            // Headless / test environments.
        }

        _sessionService?.SetPendingLanguage(code);
        await Shell.Current.GoToAsync($"//{nameof(DashboardPage)}").ConfigureAwait(true);
    }
}
