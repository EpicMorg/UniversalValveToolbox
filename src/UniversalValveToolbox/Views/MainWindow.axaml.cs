#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using EpicMorg.VGUI.Avalonia.Controls;
using UniversalValveToolbox.Model.Dto;
using UniversalValveToolbox.Model.Provider;
using UniversalValveToolbox.Model.ViewModel;
using UniversalValveToolbox.Steam;
using UniversalValveToolbox.Utils;
using Cat = UniversalValveToolbox.Properties.translations.MenuCategories;
using Itm = UniversalValveToolbox.Properties.translations.MenuItems;
using Msg = UniversalValveToolbox.Properties.translations.MessageBoxes;
using Nav = UniversalValveToolbox.Properties.translations.MenuNavbar;

namespace UniversalValveToolbox.Views {
    public partial class MainWindow : VguiWindow {
        // icons of tools/addons by exe path, extracted once per run
        private static readonly Dictionary<string, IImage?> iconCache = new(StringComparer.OrdinalIgnoreCase);

        // addon category of the tools shipped in tools\<Name>\ (shown in their own section)
        private const string BundledCategory = "catBundled";

        private readonly DataProvider dataProvider = new();

        private EngineDtoModel[] engines = [];
        private ProjectDtoModel[] projects = [];
        private ProjectDtoModel[] availableProjects = [];
        private AddonDtoModel[] addons = [];
        private SettingsDtoModel settings = new();

        // set while UpdateFormData fills the engine box, so its SelectionChanged does not rebuild everything again
        private bool suppressEngineChanged;

        private EngineDtoModel? SelectedEngine =>
            EngineBox.SelectedIndex >= 0 && EngineBox.SelectedIndex < engines.Length ? engines[EngineBox.SelectedIndex] : null;

        // by index in the list of the selected engine's projects (names may repeat across engines)
        private ProjectDtoModel? SelectedProject =>
            ProjectBox.IsEnabled && ProjectBox.SelectedIndex >= 0 && ProjectBox.SelectedIndex < availableProjects.Length
                ? availableProjects[ProjectBox.SelectedIndex]
                : null;

        public MainWindow() {
            InitializeComponent();
            Title = VersionHelper.AssemblyTitle + VersionHelper.AssemblyVersion;

            EngineBox.SelectionChanged += (_, _) => {
                if (suppressEngineChanged)
                    return;
                UpdateProjectList();
                if (settings.GenerateGameConfig)
                    GameConfigWriter.WriteIfMissing(EnginePath(SelectedEngine), SelectedEngine);
                UpdateItems();
            };
            ProjectBox.SelectionChanged += (_, _) => {
                if (!suppressEngineChanged)
                    UpdateItems(); // "Run project" depends on having a project
            };
            RefreshButton.Click += (_, _) => {
                SteamApi.ClearCache(); // games may have been moved/uninstalled
                UpdateFormData();
            };
            Items.DoubleTapped += async (_, _) => await ActivateAsync(Items.SelectedItem as LaunchEntry);
            // the list box handles Enter itself, so listen to handled key events too
            Items.AddHandler(KeyDownEvent, async (_, e) => {
                if (e.Key == Key.Enter)
                    await ActivateAsync(Items.SelectedItem as LaunchEntry);
            }, RoutingStrategies.Bubble, handledEventsToo: true);
            Closing += (_, _) => SaveLastSelectedProject();
            Opened += async (_, _) => await OfferBundleInstallAsync();

            UpdateFormData();
        }

        /// <summary>Root folder of an engine in the current mode, or null when it is not installed.</summary>
        private string? EnginePath(EngineDtoModel? engine) {
            if (engine == null)
                return null;
            if (engine.LocalPath != null)
                return Directory.Exists(engine.LocalPath) ? engine.LocalPath : null;
            return settings.ToolboxMod == ToolboxMod.bundle
                ? SteamApi.AppInstallDir(settings.BundleAppID)
                : SteamApi.AppInstallDir(engine.Appid);
        }

        /// <summary>Asks to install a Steam game that is not installed; opens steam://install on yes.</summary>
        private async Task OfferInstallAsync(EngineDtoModel engine) {
            var answer = await VguiMessageBox.ShowAsync(this,
                $"\"{engine.Name}\" {Msg.msgTextWithAppID} \"{engine.Appid}\" {Msg.msgTextNotInstalledInstall}",
                Msg.msgWarning, VguiMessageBoxButtons.YesNo);
            if (answer == VguiMessageBoxResult.Yes)
                ShellUtils.Start($"steam://install/{engine.Appid}");
            else
                await VguiMessageBox.ShowAsync(this,
                    $"{Msg.msgTextInstallationOf} \"{engine.Name}\" {Msg.msgTextWithAppID} \"{engine.Appid}\" {Msg.msgTextCancelled}",
                    Msg.msgInfo);
        }

        /// <summary>Bundle mode: the one game of this toolbox is not installed. Asked once per start.</summary>
        private async Task OfferBundleInstallAsync() {
            if (settings.ToolboxMod != ToolboxMod.bundle)
                return;
            var engine = engines.FirstOrDefault();
            if (engine != null && EnginePath(engine) == null)
                await OfferInstallAsync(engine);
        }

        private void SaveLastSelectedProject() {
            var current = dataProvider.Settings;
            current.LastSelectedProject = SelectedProject?.Name;
            dataProvider.Settings = current;
        }

        /// <summary>Reloads settings, catalog, projects and addons and rebuilds the window in one pass.</summary>
        private void UpdateFormData() {
            settings = dataProvider.Settings;
            projects = dataProvider.Projects;
            addons = dataProvider.Addons;

            suppressEngineChanged = true;
            try {
                UpdateEngineList();

                // engine of the last used project, if it is in the list
                var lastProject = projects.FirstOrDefault(project => project.Name == settings.LastSelectedProject);
                var lastEngineIndex = lastProject == null ? -1 : Array.FindIndex(engines, engine => engine.Appid == lastProject.Engine);
                if (lastEngineIndex >= 0)
                    EngineBox.SelectedIndex = lastEngineIndex;

                UpdateProjectList();
                if (lastProject != null) {
                    var lastProjectIndex = Array.IndexOf(availableProjects, lastProject);
                    if (lastProjectIndex >= 0)
                        ProjectBox.SelectedIndex = lastProjectIndex;
                }
            }
            finally {
                suppressEngineChanged = false;
            }

            // create bin\GameConfig.txt for the selected engine when it is missing (Hammer needs it)
            if (settings.GenerateGameConfig)
                GameConfigWriter.WriteIfMissing(EnginePath(SelectedEngine), SelectedEngine);

            UpdateItems();
            UpdateStatusBar();
        }

        private void UpdateEngineList() {
            engines = GetAvailableEngines();
            EngineBox.ItemsSource = engines.Select(engine => engine.Name).ToArray();
            EngineBox.IsEnabled = engines.Length != 0;
            EngineBox.SelectedIndex = engines.Length != 0 ? 0 : -1;
        }

        private EngineDtoModel[] GetAvailableEngines() {
            var catalog = dataProvider.Engines;
            if (settings.ToolboxMod == ToolboxMod.bundle)
                return catalog.Where(engine => engine.Appid == settings.BundleAppID).ToArray();

            // retail: installed Steam games, then local builds
            var locals = (settings.LocalEngines ?? []).ToList();
            if (settings.ToolboxMod == ToolboxMod.dev) // old settings: DevEngine* is one local engine
                locals.Insert(0, new LocalEngineDtoModel { Name = settings.DevEngineName, Path = settings.DevEnginePath, Template = (int)settings.BundleAppID });

            var localEngines = locals
                .Where(local => local != null && !string.IsNullOrWhiteSpace(local.Path))
                .Select(local => (local, template: catalog.FirstOrDefault(engine => engine.Appid == local.Template)))
                .Where(t => t.template != null) // the exe and tools come from the template; without one there is nothing to show
                .Select(t => new EngineDtoModel {
                    Appid = t.template!.Appid,
                    Name = $"{(string.IsNullOrWhiteSpace(t.local.Name) ? t.template.Name : t.local.Name)} [local]",
                    Bin = t.template.Bin,
                    AltBins = t.template.AltBins,
                    Tools = t.template.Tools,
                    LocalPath = Environment.ExpandEnvironmentVariables(t.local.Path)
                });

            return catalog.Where(engine => SteamApi.IsAppInstalled(engine.Appid)).Concat(localEngines).ToArray();
        }

        private void UpdateProjectList() {
            var engine = SelectedEngine;
            availableProjects = engine == null ? [] : projects.Where(project => project.Engine == engine.Appid).ToArray();
            ProjectBox.ItemsSource = availableProjects.Select(project => project.Name).ToArray();
            ProjectBox.IsEnabled = availableProjects.Length != 0;
            ProjectBox.SelectedIndex = availableProjects.Length != 0 ? 0 : -1;
        }

        /// <summary>Icon of an exe (24 px), once per path; null for a missing file or an exe without icon.</summary>
        private static IImage? IconOf(string? exePath) {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                return null;
            if (!iconCache.TryGetValue(exePath, out var icon))
                iconCache[exePath] = icon = ExeIcon.Load(exePath, 24);
            return icon;
        }

        /// <summary>Rebuilds the list: tools of the selected engine, bundled tools, addons, settings and support.</summary>
        private void UpdateItems() {
            var selected = (Items.SelectedItem as LaunchEntry)?.Name;
            var list = new List<object>();

            var tools = ToolEntries().ToList();
            if (tools.Count != 0) {
                list.Add(new ListSection(Cat.catTools));
                list.AddRange(tools);
            }

            var addonEntries = AddonEntries().ToList();
            var bundled = addonEntries.Where(entry => entry.Addon!.Category == BundledCategory).ToList();
            var others = addonEntries.Except(bundled).ToList();
            if (bundled.Count != 0) {
                list.Add(new ListSection(Cat.catBundled));
                list.AddRange(bundled);
            }
            if (others.Count != 0) {
                list.Add(new ListSection(Cat.catAddons));
                list.AddRange(others);
            }

            list.Add(new ListSection(Cat.catSettings));
            list.Add(Action(Itm.itmOpenSettings, LaunchKind.OpenSettings, "menu/settings_24.png"));
            list.Add(Action(Itm.itmEditConfigurations, LaunchKind.EditProjects, "menu/technical-support_24.png"));
            list.Add(Action(Itm.itmEditPlugins, LaunchKind.EditAddons, "menu/plug-silhouette_24.png"));

            list.Add(new ListSection(Cat.catSupport));
            list.Add(Action(Itm.itmGitHubLink, LaunchKind.GitHubLink, "menu/github-logo_24.png"));
            list.Add(Action(Itm.itmGitHubReport, LaunchKind.GitHubReport, "menu/github-logo_24.png"));
            list.Add(Action(Itm.itmAbout, LaunchKind.About, "menu/info_24.png"));

            Items.ItemsSource = list;
            Items.SelectedItem = list.OfType<LaunchEntry>().FirstOrDefault(entry => entry.Name == selected);
        }

        private static LaunchEntry Action(string name, LaunchKind kind, string asset) =>
            new() { Name = name, Kind = kind, Icon = AppImages.Get(asset) };

        private IEnumerable<LaunchEntry> ToolEntries() {
            var engine = SelectedEngine;
            var enginePath = EnginePath(engine);
            if (engine == null || enginePath == null)
                yield break; // not installed (or no folder yet): nothing to launch

            // only tools whose exe exists in this install (old and new builds of one app id differ)
            foreach (var tool in engine.Tools ?? []) {
                var path = Path.Combine(enginePath, tool.Bin);
                if (File.Exists(path))
                    yield return new LaunchEntry { Name = tool.Name, Kind = LaunchKind.Tool, Tool = tool, Icon = IconOf(path) };
            }

            if (availableProjects.Length != 0) {
                yield return new LaunchEntry {
                    Name = Itm.itmRunProject,
                    Kind = LaunchKind.RunProject,
                    Icon = IconOf(Path.Combine(enginePath, engine.ResolveBin(enginePath))),
                };
            }
        }

        private IEnumerable<LaunchEntry> AddonEntries() {
            var engine = SelectedEngine;
            if (engine == null)
                return [];

            // addons without engines are for every engine; like tools, only the ones that are installed
            return addons
                .Where(addon => addon.Engines == null || addon.Engines.Length == 0 || addon.Engines.Contains(engine.Appid))
                .Select(addon => (addon, path: ResolveAddonPath(addon.Bin)))
                .Where(a => File.Exists(a.path))
                .Select(a => new LaunchEntry { Name = a.addon.Name, Kind = LaunchKind.Addon, Addon = a.addon, Icon = IconOf(a.path) })
                .ToList();
        }

        /// <summary>
        /// Addon exe path: environment variables expanded (%ProgramFiles%), relative paths are relative to the
        /// launcher folder (bundled tools live in tools\&lt;Name&gt;\).
        /// </summary>
        private static string? ResolveAddonPath(string? bin) {
            if (string.IsNullOrWhiteSpace(bin))
                return null;
            var path = Environment.ExpandEnvironmentVariables(bin.Trim());
            return Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
        }

        private void UpdateStatusBar() {
            var steamData = SteamManager.SteamData;
            var online = steamData.SteamPid != 0;
            SteamIcon.Source = AppImages.Get(online ? "checked_16.png" : "cancel_16.png");
            SteamText.Text = Nav.menuStrSteam + (online ? Nav.menuStrOnline : Nav.menuStrOffline);
            Avalonia.Controls.ToolTip.SetTip(SteamStatus, online ? Nav.menuStrSteam + $"PID: {steamData.SteamPid}" : null);

            LoginText.Text = Nav.menuStrLogin + (steamData.UserNameSteam ?? Nav.menuStrNone);
            EnginesText.Text = Nav.menuStrEngines + engines.Length;
            AddonsText.Text = Nav.menuStrAddons + addons.Length;
        }

        /// <summary>Starts an engine program with the project's environment (process only + changed values to the user env).</summary>
        private void LaunchForProject(string exePath, string args, EngineDtoModel engine, string enginePath) {
            var env = EnvUtils.ForLaunch(SelectedProject, engine, enginePath);
            EnvUtils.ExportToUser(env);
            ShellUtils.Launch(exePath, args, env, enginePath);
        }

        private async Task ActivateAsync(LaunchEntry? entry) {
            if (entry == null)
                return;

            switch (entry.Kind) {
                case LaunchKind.RunProject:
                    RunProject();
                    break;
                case LaunchKind.Tool:
                    await RunToolAsync(entry.Tool!);
                    break;
                case LaunchKind.Addon:
                    await RunAddonAsync(entry.Addon!);
                    break;
                case LaunchKind.OpenSettings:
                    await OpenSettingsAsync();
                    break;
                case LaunchKind.EditProjects:
                    if (await new ProjectsWindow().ShowDialog<bool>(this))
                        UpdateFormData();
                    break;
                case LaunchKind.EditAddons:
                    if (await new AddonsWindow().ShowDialog<bool>(this))
                        UpdateFormData();
                    break;
                case LaunchKind.About:
                    await new AboutWindow().ShowDialog(this);
                    break;
                case LaunchKind.GitHubLink:
                    ShellUtils.Start("https://github.com/EpicMorg/UniversalValveToolbox");
                    break;
                case LaunchKind.GitHubReport:
                    ShellUtils.Start("https://github.com/EpicMorg/UniversalValveToolbox/issues/new/choose");
                    break;
            }
        }

        private void RunProject() {
            var engine = SelectedEngine;
            var enginePath = EnginePath(engine);
            var project = SelectedProject;
            if (engine == null || enginePath == null || project == null)
                return;

            // newer builds have their own exe (tf_win64.exe), older ones of the same app id still hl2.exe
            var pathEngineBin = Path.Combine(enginePath, engine.ResolveBin(enginePath));
            LaunchForProject(pathEngineBin, $"-steam -game \"{project.Path}\" {project.Args}", engine, enginePath);
        }

        private async Task RunToolAsync(ToolDtoModel tool) {
            var engine = SelectedEngine;
            if (engine == null)
                return;
            var enginePath = EnginePath(engine);
            var project = SelectedProject;

            if (enginePath == null) {
                if (engine.LocalPath != null)
                    await VguiMessageBox.ShowAsync(this, $"\"{engine.Name}\" {Msg.msgTextNotFound}\n{engine.LocalPath}", Msg.msgWarning);
                else
                    await OfferInstallAsync(engine);
                return;
            }

            var toolPath = Path.Combine(enginePath, tool.Bin);
            if (!File.Exists(toolPath)) {
                await VguiMessageBox.ShowAsync(this, $"\"{tool.Name}\" {Msg.msgTextNotFound}\n{toolPath}", Msg.msgWarning);
                return;
            }

            // -steam only for the game's own exe (engine tools like -tools/-edit); hammer, hlmv etc. don't take it
            var isGameExe = new[] { engine.Bin }.Concat(engine.AltBins ?? [])
                .Any(bin => string.Equals(bin, tool.Bin, StringComparison.OrdinalIgnoreCase));
            var toolArgs = tool.Args ?? "";
            var finalArg = isGameExe && !toolArgs.Contains("-steam") ? $"-steam {toolArgs}" : toolArgs;

            // the selected project's folder, unless the tool names its own -game; nothing without a project
            if (!finalArg.Contains("-game") && !string.IsNullOrEmpty(project?.Path))
                finalArg += $" -game \"{project.Path}\"";

            LaunchForProject(toolPath, finalArg, engine, enginePath);
        }

        private async Task RunAddonAsync(AddonDtoModel addon) {
            var addonPath = ResolveAddonPath(addon.Bin);
            if (addonPath != null && File.Exists(addonPath)) {
                var env = EnvUtils.ForLaunch(SelectedProject, SelectedEngine, EnginePath(SelectedEngine));
                ShellUtils.Launch(addonPath, addon.Args, env, Path.GetDirectoryName(addonPath));
            }
            else
                await VguiMessageBox.ShowAsync(this, $"\"{addon.Name}\" {Msg.msgTextNotFound}\n{addonPath}", Msg.msgWarning);
        }

        private async Task OpenSettingsAsync() {
            var settingsDto = dataProvider.Settings;
            var model = new SettingsViewModel(settingsDto, new LanguageProvider());

            if (await new SettingsWindow(model, settingsDto).ShowDialog<bool>(this)) {
                dataProvider.Settings = settingsDto;
                App.Restart();
            }
        }
    }
}
