
using System.Text.Json.Serialization;
using UniversalValveToolbox.Base;

namespace UniversalValveToolbox.Model.Dto {
    public class SettingsDtoModel : DtoModel {
        private string lastSelectedProject;
        private string[] availableLanguages;
        private string language;
        private string theme;
        private string devenginepath = "C://";
        private string devenginename = "My Future Game (engine)";
        private ToolboxMod toolboxmod = ToolboxMod.retail;
        private uint toolsappid = 480;
        private uint bundleappsid = 480;
        private bool generategameconfig = true;
        private LocalEngineDtoModel[] localEngines = new LocalEngineDtoModel[0];


        public string LastSelectedProject {
            get => lastSelectedProject;
            set => UpdateField(value, ref lastSelectedProject);
        }

        public string[] AvailableLanguages {
            get => availableLanguages;
            set => UpdateField(value, ref availableLanguages);
        }

        public string Language {
            get => language;
            set => UpdateField(value, ref language);
        }

        /// <summary>
        /// VGUI color scheme: a built-in scheme name (GoldSrc, Steam, Bloodlines, CsmTheme, CsmBlack) or the path
        /// of a VGUI scheme .res file (relative paths are relative to the launcher folder). Null/empty: GoldSrc.
        /// </summary>
        public string Theme {
            get => theme;
            set => UpdateField(value, ref theme);
        }

        [JsonConverter(typeof(JsonStringEnumConverter<ToolboxMod>))]
        public ToolboxMod ToolboxMod
        {
            get => toolboxmod;
            set => UpdateField(value, ref toolboxmod);
        }
        public uint ToolsAppId
        {
            get => toolsappid;
            set => UpdateField(value, ref toolsappid);
        }
        public uint BundleAppID
        {
            get => bundleappsid;
            set => UpdateField(value, ref bundleappsid);
        }

        /// <summary>
        /// Create bin\GameConfig.txt (full paths) for the selected engine when it is missing, so Hammer and the
        /// other SDK tools find the game. True by default.
        /// </summary>
        public bool GenerateGameConfig
        {
            get => generategameconfig;
            set => UpdateField(value, ref generategameconfig);
        }
        public string DevEnginePath
        {
            get => devenginepath;
            set => UpdateField(value, ref devenginepath);
        }
        public string DevEngineName
        {
            get => devenginename;
            set => UpdateField(value, ref devenginename);
        }

        /// <summary>Local game builds shown in retail mode next to the Steam games.</summary>
        public LocalEngineDtoModel[] LocalEngines
        {
            get => localEngines;
            set => UpdateField(value, ref localEngines);
        }
    }
    public enum ToolboxMod {
        retail,
        bundle,
        /// <summary>Old mode: same as retail plus one local engine from DevEnginePath/DevEngineName/BundleAppID.</summary>
        dev
    }
}
