using System;
using Avalonia;
using Avalonia.Controls;
using UniversalValveToolbox.Model.Provider;
using UniversalValveToolbox.Utils;

namespace UniversalValveToolbox {
    static class Program {
        /// <summary>
        /// The main entry point for the application. The language is set before Avalonia starts, so the resx
        /// translations and the VGUI theme's own strings use it; Steam and the windows start in <see cref="App"/>.
        /// </summary>
        [STAThread]
        static void Main(string[] args) {
            LanguageManager.UpdateLanguage(new DataProvider().Settings.Language);

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
        }

        // Avalonia configuration, also used by the XAML previewer.
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
    }
}
