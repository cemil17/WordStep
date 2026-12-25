using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace WordStep.Mobile.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
	/// <summary>
	/// Initializes the singleton application object.  This is the first line of authored code
	/// executed, and as such is the logical equivalent of main() or WinMain().
	/// </summary>
	public App()
	{
		this.InitializeComponent();
		this.UnhandledException += (_, e) =>
		{
			LogCrash("WinUI.UnhandledException", e.Exception);
			e.Handled = true;
		};
		AppDomain.CurrentDomain.UnhandledException += (_, e) =>
			LogCrash("AppDomain.UnhandledException", e.ExceptionObject as Exception);
		TaskScheduler.UnobservedTaskException += (_, e) =>
		{
			LogCrash("TaskScheduler.UnobservedTaskException", e.Exception);
			e.SetObserved();
		};
	}

	private static void LogCrash(string source, Exception? ex)
	{
		if (ex is null) return;
		string line = $"[{DateTimeOffset.Now:O}] {source}: {ex}{Environment.NewLine}";
		System.Diagnostics.Debug.WriteLine(line);
		try
		{
			File.AppendAllText(Path.Combine(Path.GetTempPath(), "wordstep_crash.log"), line);
		}
		catch { }
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

