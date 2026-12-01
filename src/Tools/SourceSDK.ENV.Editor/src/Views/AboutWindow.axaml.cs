using System.Diagnostics;
using System.Reflection;
using Avalonia.Controls;
using EpicMorg.VGUI.Avalonia;
using EpicMorg.VGUI.Avalonia.Controls;

namespace SourceSDK.ENV.Editor.Views
{
    public partial class AboutWindow : VguiWindow
    {
        public AboutWindow()
        {
            InitializeComponent();

            Title = $"About :: {MainWindow.ProductName} {MainWindow.ProductVersion}";
            ProductText.Text = $"{MainWindow.ProductName} ({MainWindow.ProductVersion})";
            var company = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "EpicMorg";
            CopyrightText.Text = $"Copyright {DateTime.Now.Year} © {company}";

            foreach (var line in new[]
                     {
                         $".NET {Environment.Version} ({(Environment.Is64BitProcess ? "x64" : "x86")})",
                         Describe(typeof(Avalonia.Application).Assembly),
                         Describe(typeof(VguiTheme).Assembly),
                     })
            {
                LibrariesPanel.Children.Add(new TextBlock { Text = line });
            }

            DonateButton.Click += (_, _) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://ko-fi.com/epicmorg") { UseShellExecute = true });
                }
                catch (Exception)
                {
                    // no browser
                }
            };
            OkButton.Click += (_, _) => Close();
        }

        private static string Describe(Assembly assembly)
        {
            var name = assembly.GetName();
            return $"{name.Name}.dll {name.Version}";
        }
    }
}
