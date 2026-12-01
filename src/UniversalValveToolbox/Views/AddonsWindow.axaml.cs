#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using EpicMorg.VGUI.Avalonia.Controls;
using UniversalValveToolbox.Model.Dto;
using UniversalValveToolbox.Model.Provider;
using UniversalValveToolbox.Model.ViewModel;
using UniversalValveToolbox.Steam;

namespace UniversalValveToolbox.Views {
    /// <summary>Edit Addons. Closes with true when something was saved (the main window then reloads).</summary>
    public partial class AddonsWindow : VguiWindow {
        private readonly FormAddonViewModel model;
        private bool saved;
        private bool updatingChecks;

        public AddonsWindow() {
            InitializeComponent();

            var categories = Properties.translations.MenuCategories.ResourceManager
                .GetResourceSet(CultureInfo.CurrentUICulture, true, true)!
                .Cast<DictionaryEntry>()
                .OrderBy(entry => entry.Key.ToString())
                .ToArray();

            var dataProvider = new DataProvider();
            model = new FormAddonViewModel(dataProvider.Addons,
                dataProvider.Engines.Where(engine => SteamApi.IsAppInstalled(engine.Appid)).ToArray(), categories);
            if (model.Addons.Length == 0)
                New();
            DataContext = model;

            CategoryBox.ItemsSource = categories.Select(entry => entry.Value?.ToString()).ToArray();
            CategoryBox.SelectionChanged += (_, _) => {
                if (CategoryBox.SelectedIndex >= 0)
                    model.SelectCategoryIndex = CategoryBox.SelectedIndex; // also stores it in the selected addon
            };

            model.PropertyChanged += (_, e) => {
                if (e.PropertyName == nameof(model.SelectAddon))
                    ShowSelectedAddon();
            };
            ShowSelectedAddon();

            NewButton.Click += (_, _) => New();
            RemoveButton.Click += (_, _) => Remove();
            BrowseButton.Click += async (_, _) => await BrowseAsync();
            OkButton.Click += (_, _) => {
                Save();
                Close(true);
            };
            ApplyButton.Click += (_, _) => Save();
            CancelButton.Click += (_, _) => Close(saved);
        }

        /// <summary>Category and engine check boxes of the selected addon.</summary>
        private void ShowSelectedAddon() {
            var addon = model.SelectAddon;
            CategoryBox.SelectedIndex = addon == null
                ? -1
                : Array.FindIndex(model.Categories, entry => entry.Key.ToString() == addon.Category);

            updatingChecks = true;
            EngineChecks.Children.Clear();
            foreach (var engine in model.Engines) {
                var check = new CheckBox {
                    Content = engine.Name,
                    IsChecked = addon?.Engines?.Contains(engine.Appid) == true,
                    IsEnabled = addon != null,
                    Tag = engine,
                };
                check.IsCheckedChanged += (_, _) => StoreCheckedEngines();
                EngineChecks.Children.Add(check);
            }
            updatingChecks = false;
        }

        private void StoreCheckedEngines() {
            if (updatingChecks || model.SelectAddon == null)
                return;
            model.SelectAddon.Engines = EngineChecks.Children.OfType<CheckBox>()
                .Where(check => check.IsChecked == true)
                .Select(check => ((EngineDtoModel)check.Tag!).Appid)
                .ToArray();
        }

        private void New() {
            var list = new List<AddonDtoModel>(model.Addons);
            list.Insert(0, new AddonDtoModel { Name = Properties.translations.VarStrings.strNewAddon });
            model.Addons = list.ToArray();
        }

        private void Remove() {
            if (model.SelectAddon == null)
                return;
            var list = new List<AddonDtoModel>(model.Addons);
            list.RemoveAt(model.SelectAddonIndex);
            model.Addons = list.ToArray();
            if (model.Addons.Length == 0)
                New();
        }

        private void Save() {
            DataProvider.SaveAddons(model.Addons.ToList());
            saved = true;
        }

        private async Task BrowseAsync() {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("Exe file (*.exe)") { Patterns = ["*.exe"] }],
            });
            if (files.Count == 1 && files[0].TryGetLocalPath() is { } path && model.SelectAddon != null)
                model.SelectAddon.Bin = path;
        }
    }
}
