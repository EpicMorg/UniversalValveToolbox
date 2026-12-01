namespace kru.gui.Views;

using Avalonia.Controls;
using Avalonia.Platform.Storage;
using EpicMorg.VGUI.Avalonia.Controls;
using kru.gui.Core;

/// <summary>Runs retime_phoneme.exe for every .wav in a folder, or saves the commands as a batch file.</summary>
public partial class MainWindow : VguiWindow
{
    public MainWindow()
    {
        this.InitializeComponent();

        var (version, name, _) = ApplicationInfoProvider.GetInfo();
        this.Title = $"{name} {version} ({BitnessProvider.BitnessName})";

        this.InputBox.TextChanged += (_, _) => this.EnableButtons();
        this.OutputBox.TextChanged += (_, _) => this.EnableButtons();
        this.OutputCleanBox.TextChanged += (_, _) => this.EnableButtons();
        this.CleanCheck.IsCheckedChanged += (_, _) =>
        {
            this.OutputCleanBox.IsEnabled = this.BrowseOutputCleanButton.IsEnabled = this.CleanCheck.IsChecked == true;
            this.EnableButtons();
        };

        this.BrowseInputButton.Click += async (_, _) => await this.BrowseAsync(this.InputBox);
        this.BrowseOutputButton.Click += async (_, _) => await this.BrowseAsync(this.OutputBox);
        this.BrowseOutputCleanButton.Click += async (_, _) => await this.BrowseAsync(this.OutputCleanBox);
        this.SaveButton.Click += async (_, _) => await this.SaveBatchAsync();
        this.StartButton.Click += async (_, _) => await this.StartAsync();
        this.AboutButton.Click += async (_, _) => await new AboutWindow().ShowDialog(this);
    }

    private void EnableButtons()
    {
        var enabled = !string.IsNullOrWhiteSpace(this.InputBox.Text)
            && !string.IsNullOrWhiteSpace(this.OutputBox.Text)
            && Directory.Exists(this.InputBox.Text)
            && Directory.Exists(this.OutputBox.Text)
            && (this.CleanCheck.IsChecked != true
                || (!string.IsNullOrWhiteSpace(this.OutputCleanBox.Text) && Directory.Exists(this.OutputCleanBox.Text)));
        this.SaveButton.IsEnabled = this.StartButton.IsEnabled = enabled;
    }

    private Command[] GetCommands()
    {
        var clean = this.CleanCheck.IsChecked == true;
        var saveLog = this.SaveLogsCheck.IsChecked == true;

        return Directory
            .GetFiles(this.InputBox.Text!, "*.wav")
            .Select(inputFile => new Command(
                InputFile: inputFile,
                OutputDirectory: this.OutputBox.Text!,
                CleanDirectory: clean ? this.OutputCleanBox.Text : default,
                SaveLog: saveLog))
            .ToArray();
    }

    private async Task BrowseAsync(TextBox target)
    {
        var start = Directory.Exists(target.Text) ? await this.StorageProvider.TryGetFolderFromPathAsync(target.Text!) : null;
        var folders = await this.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            SuggestedStartLocation = start,
        });
        if (folders.Count == 1 && folders[0].TryGetLocalPath() is { } path)
        {
            target.Text = path;
        }
    }

    private async Task SaveBatchAsync()
    {
        var commands = this.GetCommands();

        var file = await this.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            DefaultExtension = "bat",
            SuggestedFileName = "retime_phoneme.bat",
            FileTypeChoices = [new FilePickerFileType("Batch file") { Patterns = ["*.bat"] }],
        });
        if (file?.TryGetLocalPath() is not { } path)
        {
            return; // cancelled
        }

        await File.WriteAllLinesAsync(path, commands.Select(a => a.GetBatchLine()));
        await VguiMessageBox.ShowAsync(this, "Done!", "Success!");
    }

    private async Task StartAsync()
    {
        this.IsEnabled = false;
        try
        {
            foreach (var command in this.GetCommands())
            {
                using var proc = command.GetProcess();
                try
                {
                    proc.Start();
                    await proc.WaitForExitAsync(); // back on the UI thread for the next command / message box
                }
                catch (Exception ex)
                {
                    await VguiMessageBox.ShowAsync(this, $"An error has occured while trying to launch command: {ex.Message}", "Error");
                    return;
                }
            }

            await VguiMessageBox.ShowAsync(this, "Done!", "Success!");
        }
        finally
        {
            this.IsEnabled = true;
        }
    }
}
