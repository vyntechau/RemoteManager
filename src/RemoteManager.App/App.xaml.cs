using System.Windows;
using RemoteManager.Core.Logging;

namespace RemoteManager.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    internal const double MinimumSupportedWidth = 1366;
    internal const double MinimumSupportedHeight = 768;

    internal static bool IsScreenResolutionSupported(double screenWidth, double screenHeight)
    {
        return screenWidth >= MinimumSupportedWidth && screenHeight >= MinimumSupportedHeight;
    }

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        // Enable Windows Forms interop to ensure keyboard accelerators (Ctrl+C, Ctrl+V, Tab, shortcuts)
        // are properly routed to embedded Win32/ActiveX controls (RdpAxClient)
        System.Windows.Forms.Integration.WindowsFormsHost.EnableWindowsFormsInterop();

        var logger = LogEngine.Instance;
        logger.Info("App", $"=== RemoteManager starting at {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");
        logger.Info("App", $"OS: {Environment.OSVersion}, 64-bit: {Environment.Is64BitOperatingSystem}, .NET: {Environment.Version}");
        logger.Info("App", $"Logs directory: {logger.LogsDirectory}");

        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                logger.Fatal("App", "Unhandled AppDomain exception occurred", ex);
            }
            else
            {
                logger.Fatal("App", $"Unhandled AppDomain exception object: {args.ExceptionObject}");
            }
        };

        DispatcherUnhandledException += (s, args) =>
        {
            logger.Error("App", "Unhandled UI Dispatcher exception", args.Exception);
        };

        TaskScheduler.UnobservedTaskException += (s, args) =>
        {
            logger.Error("App", "Unobserved background task exception", args.Exception);
            args.SetObserved();
        };

        try
        {
            logger.Debug("App", "Applying system theme...");
            Wpf.Ui.Appearance.ApplicationThemeManager.ApplySystemTheme();
            logger.Info("App", "System theme applied successfully.");
        }
        catch (Exception ex)
        {
            logger.Warn("App", "Failed to apply system theme", ex);
        }

        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;
        if (!IsScreenResolutionSupported(screenWidth, screenHeight))
        {
            var msg = $"RemoteManager requires a minimum screen resolution of {MinimumSupportedWidth:0} x {MinimumSupportedHeight:0}.\n\n" +
                      $"Detected resolution: {screenWidth:0} x {screenHeight:0}.\n\n" +
                      "Please increase your display resolution or lower Windows display scaling, then try again.";
            logger.Error("App", $"Startup blocked due to unsupported screen resolution: {screenWidth:0}x{screenHeight:0} (minimum {MinimumSupportedWidth:0}x{MinimumSupportedHeight:0}).");
            MessageBox.Show(msg, "Unsupported Screen Resolution", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        try
        {
            logger.Debug("App", "Creating MainWindow instance...");
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
            logger.Info("App", "MainWindow displayed successfully.");
        }
        catch (Exception ex)
        {
            logger.Fatal("App", "Fatal error initializing MainWindow", ex);
            throw;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogEngine.Instance.Info("App", $"RemoteManager exiting with code {e.ApplicationExitCode}.");
        LogEngine.Instance.Dispose();
        base.OnExit(e);
    }
}
