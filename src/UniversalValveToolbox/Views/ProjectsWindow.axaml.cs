#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using EpicMorg.VGUI.Avalonia.Controls;
using UniversalValveToolbox.Model.Dto;
using UniversalValveToolbox.Model.Provider;
using UniversalValveToolbox.Model.ViewModel;
using UniversalValveToolbox.Steam;

namespace UniversalValveToolbox.Views {
    /// <summary>Edit Projects. Closes with true when something was saved (the main window then reloads).</summary>
    public partial class ProjectsWindow : VguiWindow {
        private readonly FormProjectViewModel model;
        private bool saved;

        public ProjectsWindow() {
            InitializeComponent();

            var dataProvider = new DataProvider();
            model = new FormProjectViewModel(dataProvider.Projects,
                dataProvider.Engines.Where(engine => SteamApi.IsAppInstalled(engine.Appid)).ToArray());
            if (model.Projects.Length == 0)
                New();
            DataContext = model;

            // the chosen engine belongs to the selected project
            EngineBox.SelectionChanged += (_, _) => {
                if (model.SelectProject != null && EngineBox.SelectedItem is EngineDtoModel engine)
                    model.SelectProject.Engine = engine.Appid;
            };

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

        private void New() {
            var list = new List<ProjectDtoModel>(model.Projects);
            list.Insert(0, new ProjectDtoModel { Name = Properties.translations.VarStrings.strNewProject });
            model.Projects = list.ToArray();
        }

        private void Remove() {
            if (model.SelectProject == null)
                return;
            var list = new List<ProjectDtoModel>(model.Projects);
            list.RemoveAt(model.SelectProjectIndex);
            model.Projects = list.ToArray();
            if (model.Projects.Length == 0)
                New();
        }

        private void Save() {
            DataProvider.SaveProjects(model.Projects.ToList());
            saved = true;
        }

        private async Task BrowseAsync() {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = false });
            if (folders.Count == 1 && folders[0].TryGetLocalPath() is { } path && model.SelectProject != null)
                model.SelectProject.Path = path;
        }
    }
}
