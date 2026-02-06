using System.Windows;
using System.Windows.Threading;

namespace AsciiRender.App;

/// <summary>
/// Application entry point. Configures global unhandled exception handling
/// to present user-friendly error messages instead of crashing.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Called when the application starts. Registers the global
    /// <see cref="DispatcherUnhandledException"/> handler.
    /// </summary>
    /// <param name="e">Startup event arguments.</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
    }

    /// <summary>
    /// Handles unhandled exceptions on the WPF dispatcher thread. Shows a friendly
    /// <see cref="MessageBox"/> and marks the exception as handled to prevent the
    /// application from crashing.
    /// </summary>
    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        string message = $"An unexpected error occurred:\n\n{e.Exception.Message}\n\n" +
                         "The application will attempt to continue. If the problem persists, " +
                         "please restart the application.";

        MessageBox.Show(
            message,
            "ASCII Art Renderer - Error",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        e.Handled = true;
    }

    /// <summary>
    /// Handles unhandled exceptions on non-dispatcher threads (background tasks, finalizers).
    /// Shows an error dialog before the application terminates.
    /// </summary>
    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            string message = $"A fatal error occurred:\n\n{ex.Message}\n\n" +
                             "The application needs to close.";

            MessageBox.Show(
                message,
                "ASCII Art Renderer - Fatal Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
