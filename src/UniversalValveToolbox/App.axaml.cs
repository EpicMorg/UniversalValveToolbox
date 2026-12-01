#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using EpicMorg.VGUI.Avalonia;
using EpicMorg.VGUI.Avalonia.Controls;
using Microsoft.Win32;
using UniversalValveToolbox.Model.Provider;
using UniversalValveToolbox.Steam;
using UniversalValveToolbox.Views;

namespace UniversalValveToolbox {
    public partial class App : Application {
        private const string Line = "---------------------------------------------------------------------------";
        private const string Title = "Universal Valve Toolbox";

        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted() {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
                desktop.Exit += (_, _) => SteamApi.Shutdown();
                _ = StartAsync(desktop);
            }
            base.OnFrameworkInitializationCompleted();
        }

        /// <summary>Steam first (the launcher is useless without it), then the main window.</summary>
        private static async Task StartAsync(IClassicDesktopStyleApplicationLifetime desktop) {
            var settings = new DataProvider().Settings;
            ApplyTheme(settings.Theme);

            if (DataProvider.SettingsError is { } settingsError)
                await VguiMessageBox.ShowAsync(null, settingsError, Title);

            if (!SteamApi.Init(settings.ToolsAppId, out var error) && !await StartSteamAsync(settings.ToolsAppId, error)) {
                desktop.Shutdown();
                return;
            }

            var main = new MainWindow();
            desktop.MainWindow = main;
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            main.Show();
        }

        /// <summary>Offers to start Steam and waits for it; false when the launcher should quit.</summary>
        private static async Task<bool> StartSteamAsync(uint appId, string error) {
            var answer = await VguiMessageBox.ShowAsync(null,
                "Some error was occurred when trying to init Steam API:" + Environment.NewLine +
                Line + Environment.NewLine + error + Environment.NewLine + Line + Environment.NewLine +
                "Try to launch Steam?",
                "Error!", VguiMessageBoxButtons.YesNo);
            if (answer != VguiMessageBoxResult.Yes) {
                await VguiMessageBox.ShowAsync(null, "Application will be terminated.", "Warning!");
                return false;
            }

            try {
                using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Valve\Steam");
                Utils.ShellUtils.Start(key!.GetValue("SteamExe")!.ToString()!);
            }
            catch (Exception ex) {
                await VguiMessageBox.ShowAsync(null,
                    "Sorry. Steam launch failed because:" + Environment.NewLine +
                    Line + Environment.NewLine + ex.Message + Environment.NewLine + Line + Environment.NewLine +
                    "Application will be terminated.",
                    "Error!");
                return false;
            }

            // Steam needs time to start and log in: retry once a second for 90 s without blocking the UI
            var wait = CreateWaitWindow();
            wait.Show();
            var started = false;
            var timeout = Stopwatch.StartNew();
            while (!(started = SteamApi.Init(appId, out error)) && timeout.Elapsed < TimeSpan.FromSeconds(90))
                await Task.Delay(TimeSpan.FromSeconds(1));
            wait.Close();

            if (!started) {
                await VguiMessageBox.ShowAsync(null,
                    "Steam did not start in time:" + Environment.NewLine +
                    Line + Environment.NewLine + error + Environment.NewLine + Line + Environment.NewLine +
                    "Application will be terminated.",
                    "Error!");
            }
            return started;
        }

        private static VguiWindow CreateWaitWindow() => new() {
            Title = Title,
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            ShowMinimizeButton = false,
            ShowMaximizeButton = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://UniversalValveToolbox/Assets/toolbox.ico"))),
            Content = new StackPanel {
                Margin = new Thickness(8, 6, 8, 8),
                Spacing = 8,
                Children = {
                    new TextBlock { Text = Properties.translations.Forms.Startup_WaitingForSteam },
                    new ProgressBar { IsIndeterminate = true, Width = 280, Height = 18, HorizontalAlignment = HorizontalAlignment.Left },
                },
            },
        };

        /// <summary>
        /// settings.json "Theme": a built-in VGUI scheme name or the path of a scheme .res file
        /// (relative to the launcher folder). Unknown values fall back to GoldSrc.
        /// </summary>
        public static void ApplyTheme(string? theme) {
            if (Current?.Styles.OfType<VguiTheme>().FirstOrDefault() is not { } vgui)
                return;

            if (string.IsNullOrWhiteSpace(theme)) {
                vgui.Scheme = VguiScheme.GoldSrc;
                return;
            }
            if (Enum.TryParse<VguiScheme>(theme, ignoreCase: true, out var scheme)) {
                vgui.Scheme = scheme;
                return;
            }

            var path = Path.IsPathRooted(theme) ? theme : Path.Combine(AppContext.BaseDirectory, theme);
            try {
                vgui.SchemeFile = path;
            }
            catch (Exception) {
                vgui.Scheme = VguiScheme.GoldSrc; // missing or broken .res
            }
        }

        /// <summary>Starts a new instance and closes this one (after language/theme changes).</summary>
        public static void Restart() {
            if (Environment.ProcessPath is { } exe)
                Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false });
            (Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
        }
    }
}
