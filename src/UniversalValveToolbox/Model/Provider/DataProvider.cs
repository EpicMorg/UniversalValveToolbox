using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UniversalValveToolbox.Model.Dto;
using UniversalValveToolbox.Utils;

namespace UniversalValveToolbox.Model.Provider {
    class DataProvider {

        public static readonly string JsonRootPath = Path.Combine(AppContext.BaseDirectory, "json");
        public static readonly string SettingsPath = Path.Combine(JsonRootPath, "settings.json");
        public static readonly string EnginesPath = Path.Combine(JsonRootPath, "engines");
        public static readonly string ProjectsPath = Path.Combine(JsonRootPath, "projects");
        public static readonly string AddonsPath = Path.Combine(JsonRootPath, "addons");

        // settings.json exists but is broken: run with defaults, never write over the user's file
        private static bool settingsBroken;

        /// <summary>
        /// Why settings.json could not be read (it is then left untouched and defaults are used), or null.
        /// The UI shows it once at start-up.
        /// </summary>
        public static string SettingsError { get; private set; }

        public SettingsDtoModel Settings {
            get {
                validateJsonFolder();

                // a fresh default object each time: callers modify what they get
                var result = JsonFileUtil.ReadValue(SettingsPath, GenerateDefaultSettings(), UvtJsonContext.Default.SettingsDtoModel, out var error);
                settingsBroken = error != null;
                if (settingsBroken)
                    SettingsError = $"{SettingsPath} cannot be read, default settings are used until it is fixed." +
                        $"{Environment.NewLine}The launcher does not change the file.{Environment.NewLine}{Environment.NewLine}{error}";
                return result;
            }

            set {
                validateJsonFolder();

                if (settingsBroken)
                    return;
                JsonFileUtil.WriteValue(SettingsPath, value, UvtJsonContext.Default.SettingsDtoModel);
            }
        }

        public EngineDtoModel[] Engines {
            get {
                validateJsonFolder();
                return JsonFileUtil.ReadValues(EnginesPath, UvtJsonContext.Default.EngineDtoModel);
            }
        }

        public AddonDtoModel[] Addons {
            get {
                validateJsonFolder();
                return JsonFileUtil.ReadValues(AddonsPath, UvtJsonContext.Default.AddonDtoModel);
            }
        }

        public ProjectDtoModel[] Projects {
            get {
                validateJsonFolder();
                return JsonFileUtil.ReadValues(ProjectsPath, UvtJsonContext.Default.ProjectDtoModel);
            }
        }

        public static void SaveProjects(List<ProjectDtoModel> projects) =>
            JsonFileUtil.SaveValues(ProjectsPath, "json", projects, UvtJsonContext.Default.ProjectDtoModel);

        public static void SaveAddons(List<AddonDtoModel> addons) =>
            JsonFileUtil.SaveValues(AddonsPath, "json", addons, UvtJsonContext.Default.AddonDtoModel);

        private void validateJsonFolder() {
            if (!Directory.Exists(JsonRootPath)) {
                Directory.CreateDirectory(JsonRootPath);
            }
        }

        private static SettingsDtoModel GenerateDefaultSettings() {
            var result = new SettingsDtoModel();
            result.Language = "en-US"; //may be fix in future

            var listLang = new List<string>();
            var resourceSet = Properties.translations.LangDict.ResourceManager.GetResourceSet(new CultureInfo("en-US"), true, true);
            foreach (DictionaryEntry entry in resourceSet) {
                listLang.Add(entry.Key.ToString());
            }

            result.AvailableLanguages = listLang.ToArray();

            return result;
        }
    }
}
