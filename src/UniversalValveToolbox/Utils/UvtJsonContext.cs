using System.Text.Json;
using System.Text.Json.Serialization;
using UniversalValveToolbox.Model.Dto;

namespace UniversalValveToolbox.Utils {
    /// <summary>
    /// Source-generated System.Text.Json metadata for the catalogs (no reflection, NativeAOT friendly).
    /// Compatible with the files written by the Newtonsoft.Json versions: property names match case-insensitively
    /// (engine catalogs use "appid"/"bin", the rest PascalCase), // comments and trailing commas are allowed,
    /// enums are strings, and new files are written indented with PascalCase names as before.
    /// </summary>
    [JsonSourceGenerationOptions(
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UseStringEnumConverter = true)]
    [JsonSerializable(typeof(SettingsDtoModel))]
    [JsonSerializable(typeof(EngineDtoModel))]
    [JsonSerializable(typeof(AddonDtoModel))]
    [JsonSerializable(typeof(ProjectDtoModel))]
    internal partial class UvtJsonContext : JsonSerializerContext {
    }
}
