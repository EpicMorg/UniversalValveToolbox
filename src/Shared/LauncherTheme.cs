#nullable enable
namespace UniversalValveToolbox.Shared;

using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia;
using EpicMorg.VGUI.Avalonia;

/// <summary>
/// Bundled tools live in &lt;launcher&gt;\tools\&lt;Name&gt;\ and use the launcher's VGUI scheme
/// (json\settings.json "Theme": a built-in scheme name or a .res path relative to the launcher folder),
/// so the launcher and its tools look the same. Started on their own, they use GoldSrc.
/// Linked into the tool projects from src\Shared.
/// </summary>
internal static class LauncherTheme
{
    public static void Apply()
    {
        if (Application.Current?.Styles.OfType<VguiTheme>().FirstOrDefault() is not { } vgui)
        {
            return;
        }

        var launcherDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", ".."));
        var theme = ReadTheme(Path.Combine(launcherDir, "json", "settings.json"));
        if (string.IsNullOrWhiteSpace(theme))
        {
            return; // GoldSrc
        }

        if (Enum.TryParse<VguiScheme>(theme, ignoreCase: true, out var scheme))
        {
            vgui.Scheme = scheme;
            return;
        }

        try
        {
            vgui.SchemeFile = Path.IsPathRooted(theme) ? theme : Path.Combine(launcherDir, theme);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            vgui.Scheme = VguiScheme.GoldSrc; // missing or unreadable .res
        }
    }

    private static string? ReadTheme(string settingsPath)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(settingsPath), new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });
            return doc.RootElement.EnumerateObject()
                .Where(property => string.Equals(property.Name, "Theme", StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String)
                .Select(property => property.Value.GetString())
                .FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null; // no launcher next to the tool, or unreadable settings
        }
    }
}
