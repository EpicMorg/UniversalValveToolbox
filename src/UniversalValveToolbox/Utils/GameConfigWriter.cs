using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UniversalValveToolbox.Model.Dto;

namespace UniversalValveToolbox.Utils {
    /// <summary>
    /// Writes bin\GameConfig.txt for an engine when it is missing, so Hammer and the other SDK tools find the game
    /// (they complain when the config is absent). Paths are absolute. The layout follows the Half-Life 2 Update
    /// config: Configs &gt; Games &gt; &lt;name&gt; &gt; GameDir + Hammer &gt; {…}, SDKVersion.
    /// </summary>
    internal static class GameConfigWriter {
        /// <summary>
        /// Creates &lt;enginePath&gt;\bin\GameConfig.txt if it does not exist. Returns the written path, or null when
        /// the file was already there or the engine has no game folder.
        /// </summary>
        public static string WriteIfMissing(string enginePath, EngineDtoModel engine) {
            if (string.IsNullOrEmpty(enginePath) || engine?.GameDir == null || engine.GameDir.Length == 0)
                return null;

            var binDir = Path.Combine(enginePath, "bin");
            var path = Path.Combine(binDir, "GameConfig.txt");
            if (File.Exists(path))
                return null;

            var gameDir = Path.Combine(enginePath, engine.GameDir);
            var gameExe = Path.Combine(enginePath, engine.ResolveBin(enginePath));
            var fgds = FindFgds(binDir);

            var sb = new StringBuilder();
            sb.AppendLine("\"Configs\"");
            sb.AppendLine("{");
            sb.AppendLine("\t\"Games\"");
            sb.AppendLine("\t{");
            sb.AppendLine($"\t\t\"{engine.Name}\"");
            sb.AppendLine("\t\t{");
            sb.AppendLine($"\t\t\t\"GameDir\"\t\t\"{gameDir}\"");
            sb.AppendLine("\t\t\t\"Hammer\"");
            sb.AppendLine("\t\t\t{");
            for (var i = 0; i < fgds.Length; i++)
                sb.AppendLine($"\t\t\t\t\"GameData{i}\"\t\t\"{Path.Combine(binDir, fgds[i])}\"");
            sb.AppendLine("\t\t\t\t\"TextureFormat\"\t\t\"5\"");
            sb.AppendLine("\t\t\t\t\"MapFormat\"\t\t\"4\"");
            sb.AppendLine("\t\t\t\t\"DefaultTextureScale\"\t\t\"0.250000\"");
            sb.AppendLine("\t\t\t\t\"DefaultLightmapScale\"\t\t\"16\"");
            sb.AppendLine($"\t\t\t\t\"GameExe\"\t\t\"{gameExe}\"");
            sb.AppendLine("\t\t\t\t\"DefaultSolidEntity\"\t\t\"func_detail\"");
            sb.AppendLine("\t\t\t\t\"DefaultPointEntity\"\t\t\"info_player_start\"");
            sb.AppendLine($"\t\t\t\t\"BSP\"\t\t\"{Path.Combine(binDir, "vbsp.exe")}\"");
            sb.AppendLine($"\t\t\t\t\"Vis\"\t\t\"{Path.Combine(binDir, "vvis.exe")}\"");
            sb.AppendLine($"\t\t\t\t\"Light\"\t\t\"{Path.Combine(binDir, "vrad.exe")}\"");
            sb.AppendLine($"\t\t\t\t\"GameExeDir\"\t\t\"{enginePath}\"");
            sb.AppendLine($"\t\t\t\t\"MapDir\"\t\t\"{Path.Combine(gameDir, "mapsrc")}\"");
            sb.AppendLine($"\t\t\t\t\"BSPDir\"\t\t\"{Path.Combine(gameDir, "maps")}\"");
            sb.AppendLine("\t\t\t\t\"CordonTexture\"\t\t\"tools\\toolsskybox\"");
            sb.AppendLine("\t\t\t\t\"MaterialExcludeCount\"\t\t\"0\"");
            sb.AppendLine("\t\t\t}");
            sb.AppendLine("\t\t}");
            sb.AppendLine("\t}");
            sb.AppendLine("\t\"SDKVersion\"\t\t\"5\"");
            sb.AppendLine("}");

            Directory.CreateDirectory(binDir);
            File.WriteAllText(path, sb.ToString());
            return path;
        }

        /// <summary>
        /// All .fgd files in the bin folder and in bin\level_editor\fgd, as GameData0, GameData1, … (sorted by name).
        /// </summary>
        private static string[] FindFgds(string binDir) {
            var names = new List<string>();
            foreach (var dir in new[] { binDir, Path.Combine(binDir, "level_editor", "fgd") }) {
                if (!Directory.Exists(dir))
                    continue;
                foreach (var file in Directory.GetFiles(dir, "*.fgd"))
                    names.Add(Path.GetFileName(file));
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names.ToArray();
        }
    }
}
