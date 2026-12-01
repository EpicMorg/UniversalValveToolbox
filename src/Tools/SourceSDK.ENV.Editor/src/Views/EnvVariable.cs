using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SourceSDK.ENV.Editor.Views
{
    /// <summary>One Source SDK user environment variable (VMod, VProject, VGame, VContent, VTools).</summary>
    public sealed class EnvVariable : INotifyPropertyChanged
    {
        private static readonly Dictionary<string, Bitmap> images = new();

        private string? value;
        private bool busy;

        public EnvVariable(string name, string caption, bool canBrowse)
        {
            Name = name;
            Caption = caption;
            CanBrowse = canBrowse;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name { get; }

        public string Caption { get; }

        public bool CanBrowse { get; }

        public string? Value
        {
            get => value;
            set => Set(ref this.value, value);
        }

        /// <summary>Whether the variable exists in the user environment (green / red indicator).</summary>
        public bool IsSet { get; private set; }

        /// <summary>Indicator: wait while writing, done when set, cancel when missing.</summary>
        public IImage StatusIcon => Image(busy ? "wait.png" : IsSet ? "done.png" : "cancel.png");

        /// <summary>Reads the current value from the user environment.</summary>
        public void Load()
        {
            var current = Environment.GetEnvironmentVariable(Name, EnvironmentVariableTarget.User);
            Value = current;
            IsSet = current != null;
            OnPropertyChanged(nameof(IsSet));
            OnPropertyChanged(nameof(StatusIcon));
        }

        /// <summary>Writes <paramref name="newValue"/> (null deletes the variable) and reloads it.</summary>
        public async Task WriteAsync(string? newValue)
        {
            busy = true;
            OnPropertyChanged(nameof(StatusIcon));
            try
            {
                // user-level writes broadcast WM_SETTINGCHANGE to every window and can take a while
                await Task.Run(() => Environment.SetEnvironmentVariable(Name, newValue, EnvironmentVariableTarget.User));
            }
            finally
            {
                busy = false;
                Load();
            }
        }

        public static Bitmap Image(string file)
        {
            if (!images.TryGetValue(file, out var bitmap))
            {
                using var stream = AssetLoader.Open(new Uri($"avares://SourceSDK.ENV.Editor/Assets/{file}"));
                images[file] = bitmap = new Bitmap(stream);
            }
            return bitmap;
        }

        private void Set<T>(ref T field, T newValue, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, newValue))
                return;
            field = newValue;
            OnPropertyChanged(name);
        }

        private void OnPropertyChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
