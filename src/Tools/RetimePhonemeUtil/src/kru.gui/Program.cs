namespace ConverterGui;

using Avalonia;

internal static class Program
{
    // Avalonia configuration, also used by the XAML previewer.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<kru.gui.App>()
            .UsePlatformDetect()
            .LogToTrace();

    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    private static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
}
