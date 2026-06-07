using BYTeLog.Core.Database;
using BYTeLog.Core.Security;
using BYTeLog.UI.Forms;
using BYTeLog.UI.Theme;
using Serilog;

namespace BYTeLog;

internal static class Program
{
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                path: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BYTeLog", "logs", "bytelog-.txt"),
                rollingInterval: RollingInterval.Day,
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        try
        {
            Log.Information("BYTeLog application starting");

            // Initialize custom fonts
            FontLoader.Initialize();

            // Initialize MaterialSkin theme
            MaterialTheme.Initialize();

            // Set high DPI mode for modern Windows
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(true);

            // Show login form
            Application.Run(new LoginForm());

            Log.Information("BYTeLog application shutdown");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
            MessageBox.Show(
                $"A critical error occurred: {ex.Message}\n\nPlease check the application logs for details.",
                "BYTeLog - Critical Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
