#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using EpicMorg.VGUI.Avalonia;
using EpicMorg.VGUI.Avalonia.Controls;
using UniversalValveToolbox.Model.Dto;
using UniversalValveToolbox.Model.ViewModel;

namespace UniversalValveToolbox.Views {
    /// <summary>Language and VGUI scheme. Closes with true on OK; the caller saves and restarts the launcher.</summary>
    public partial class SettingsWindow : VguiWindow {
        // design-time / XAML loader constructor
        public SettingsWindow() : this(null!, new SettingsDtoModel()) {
        }

        public SettingsWindow(SettingsViewModel model, SettingsDtoModel settings) {
            InitializeComponent();
            DataContext = model;

            AuthorText.Text = Properties.translations.VarStrings.strLangAuthor;

            // built-in schemes, plus a custom .res path from settings.json if one is set
            var themes = new List<string>(Enum.GetNames<VguiScheme>());
            if (!string.IsNullOrWhiteSpace(settings.Theme) && !themes.Contains(settings.Theme, StringComparer.OrdinalIgnoreCase))
                themes.Add(settings.Theme);
            ThemeBox.ItemsSource = themes;
            ThemeBox.SelectedItem = themes.FirstOrDefault(name => string.Equals(name, settings.Theme, StringComparison.OrdinalIgnoreCase))
                ?? nameof(VguiScheme.GoldSrc);

            OkButton.Click += (_, _) => {
                settings.Theme = ThemeBox.SelectedItem as string;
                Close(true);
            };
            CancelButton.Click += (_, _) => Close(false);
        }
    }
}
