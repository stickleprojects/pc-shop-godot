using System;
using System.Linq;
using System.Text.Json;
using Godot;

namespace PcShop.Tests.Support;

/// <summary>One view of a part, from <c>tools/part_views.json</c>: the file number it is saved under, the turn and tilt (degrees) and zoom steps in, and why it was chosen.</summary>
public sealed record PartViewSpec(int Number, double Turn, double Tilt, int ZoomSteps, string Reason);

/// <summary>The views file the picture tools and the mark frame test read: four views for each part, chosen for the part's recognisable features (change 0030).</summary>
public static class PartViewsFile
{
    /// <summary>Where the views file is, on disk: the tools are outside the Godot projects.</summary>
    public static readonly string Path = RepoFiles.At("tools/part_views.json");

    /// <summary>The views of the part with this id, in the file's order.</summary>
    public static PartViewSpec[] For(string partId)
    {
        using var json = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path));
        if (!json.RootElement.GetProperty("parts").TryGetProperty(partId, out var views))
        {
            throw new InvalidOperationException($"{Path} has no views for part '{partId}'");
        }

        return views.EnumerateArray().Select(view => new PartViewSpec(
            view.GetProperty("number").GetInt32(),
            view.GetProperty("turn").GetDouble(),
            view.GetProperty("tilt").GetDouble(),
            view.GetProperty("zoomSteps").GetInt32(),
            view.GetProperty("reason").GetString() ?? string.Empty)).ToArray();
    }
}
