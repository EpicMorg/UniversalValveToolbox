#nullable enable
using System;
using System.Reflection;
using Avalonia.Controls;
using EpicMorg.VGUI.Avalonia;
using EpicMorg.VGUI.Avalonia.Controls;
using UniversalValveToolbox.Steam;
using UniversalValveToolbox.Utils;

namespace UniversalValveToolbox.Views {
    public partial class AboutWindow : VguiWindow {
        public AboutWindow() {
            InitializeComponent();

            TitleText.Text = VersionHelper.AssemblyTitle;
            VersionText.Text = VersionHelper.AssemblyVersion.Trim();
            CopyrightText.Text = VersionHelper.AssemblyCopyright;
            CautionText.Text = VersionHelper.AssemblyTitle + Properties.translations.Forms.About_labelCaution;

            // versions of the native Steam API, the runtime and the UI libraries
            foreach (var line in new[] {
                         SteamApi.NativeLibraryVersion,
                         $".NET {Environment.Version} ({(Environment.Is64BitProcess ? "x64" : "x86")})",
                         Describe(typeof(Avalonia.Application).Assembly),
                         Describe(typeof(VguiTheme).Assembly),
                     }) {
                LibrariesPanel.Children.Add(new TextBlock { Text = line });
            }

            OkButton.Click += (_, _) => Close();
        }

        private static string Describe(Assembly assembly) {
            var name = assembly.GetName();
            return $"{name.Name}.dll {name.Version}";
        }
    }
}
