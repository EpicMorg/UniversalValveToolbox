#nullable enable
using System;
using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using UniversalValveToolbox.Model.Dto;

namespace UniversalValveToolbox.Views {
    public enum LaunchKind {
        Tool,
        RunProject,
        Addon,
        OpenSettings,
        EditProjects,
        EditAddons,
        About,
        GitHubLink,
        GitHubReport,
    }

    /// <summary>One row of the launcher list (a tool, an addon or a built-in action).</summary>
    public sealed class LaunchEntry {
        public required string Name { get; init; }
        public IImage? Icon { get; init; }
        public required LaunchKind Kind { get; init; }
        public ToolDtoModel? Tool { get; init; }
        public AddonDtoModel? Addon { get; init; }
    }

    /// <summary>Images shipped in Assets\ (avares://UniversalValveToolbox/Assets/...), loaded once.</summary>
    internal static class AppImages {
        private static readonly Dictionary<string, Bitmap> cache = new(StringComparer.OrdinalIgnoreCase);

        public static Bitmap Get(string assetPath) {
            if (!cache.TryGetValue(assetPath, out var bitmap)) {
                using var stream = AssetLoader.Open(new Uri($"avares://UniversalValveToolbox/Assets/{assetPath}"));
                cache[assetPath] = bitmap = new Bitmap(stream);
            }
            return bitmap;
        }
    }
}
