using WordStep.Mobile.Views;

namespace WordStep.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(nameof(GamePage), typeof(GamePage));
        Routing.RegisterRoute(nameof(SummaryPage), typeof(SummaryPage));
        Routing.RegisterRoute(nameof(SavedWordsPage), typeof(SavedWordsPage));
    }
}
