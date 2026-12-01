using System.Reflection;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using EpicMorg.VGUI.Avalonia.Controls;

namespace SourceSDK.ENV.Editor.Views
{
    /// <summary>Views and edits the Source SDK user environment variables (as the SDK's vconfig does).</summary>
    public partial class MainWindow : VguiWindow
    {
        private readonly EnvVariable[] variables =
        [
            new("VMod", "VMod (SSDK)", canBrowse: false),
            new("VProject", "VProject (SSDK)", canBrowse: true),
            new("VGame", "VGame (SFM)", canBrowse: true),
            new("VContent", "VContent (SFM)", canBrowse: true),
            new("VTools", "VTools (SFM)", canBrowse: true),
        ];

        public MainWindow()
        {
            InitializeComponent();
            Title = $"{ProductName} ({ProductVersion})";

            Variables.ItemsSource = variables;
            LoadAll();

            RefreshItem.Click += async (_, _) =>
            {
                LoadAll();
                await VguiMessageBox.ShowAsync(this, "Information updated!", "Information");
            };
            ResetAllItem.Click += async (_, _) =>
            {
                if (!await ConfirmAsync())
                    return;
                foreach (var variable in variables)
                    await variable.WriteAsync(null);
                await VguiMessageBox.ShowAsync(this, "All variables successfully cleared and Information updated!", "Information");
            };
            ExitItem.Click += (_, _) => Close();
            AboutItem.Click += async (_, _) => await new AboutWindow().ShowDialog(this);
        }

        public static string ProductName =>
            Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "SourceSDK.ENV.Editor";

        public static string ProductVersion =>
            Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";

        private void LoadAll()
        {
            foreach (var variable in variables)
                variable.Load();
        }

        private async Task<bool> ConfirmAsync() =>
            await VguiMessageBox.ShowAsync(this, "Are you sure?", "Warning", VguiMessageBoxButtons.YesNo) == VguiMessageBoxResult.Yes;

        private static EnvVariable Of(object? sender) => (EnvVariable)((Control)sender!).DataContext!;

        private async void OnApply(object? sender, RoutedEventArgs e)
        {
            var variable = Of(sender);
            if (!await ConfirmAsync())
                return;
            try
            {
                await variable.WriteAsync(variable.Value);
                await VguiMessageBox.ShowAsync(this, $"{variable.Name} successfully updated!", "Information");
            }
            catch (Exception)
            {
                await VguiMessageBox.ShowAsync(this, $"Something went wrong and {variable.Name} was not successfully updated", "Error");
            }
        }

        private async void OnReset(object? sender, RoutedEventArgs e)
        {
            var variable = Of(sender);
            if (!await ConfirmAsync())
                return;
            try
            {
                await variable.WriteAsync(null);
                await VguiMessageBox.ShowAsync(this, $"{variable.Name} successfully cleared and Information updated!", "Information");
            }
            catch (Exception)
            {
                await VguiMessageBox.ShowAsync(this, $"Something went wrong and {variable.Name} was not successfully deleted", "Error");
            }
        }

        private async void OnBrowse(object? sender, RoutedEventArgs e)
        {
            var variable = Of(sender);
            var start = await StorageProvider.TryGetFolderFromPathAsync(
                Directory.Exists(variable.Value) ? variable.Value! : Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                AllowMultiple = false,
                SuggestedStartLocation = start,
            });
            if (folders.Count == 1 && folders[0].TryGetLocalPath() is { } path)
                variable.Value = path;
        }
    }
}
