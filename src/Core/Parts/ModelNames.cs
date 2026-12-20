using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Core.Parts;

/// <summary>
/// Maps the dotted names used in Blender (<c>screw.M3.01</c>) to the underscore names Godot gives
/// the same nodes (<c>screw_M3_01</c>), because Godot allows no dots in node names.
/// </summary>
public static class ModelNames
{
    /// <summary>The name Godot gives a node that Blender calls <paramref name="blenderName"/>.</summary>
    public static string ToGodotName(string blenderName)
    {
        ArgumentNullException.ThrowIfNull(blenderName);
        return blenderName.Replace('.', '_');
    }

    /// <summary>
    /// Finds the Blender name behind a Godot node name among the names the model is known to have.
    /// Returns null when none, or more than one, of them maps to that name.
    /// </summary>
    public static string? ToBlenderName(string godotName, IEnumerable<string> knownBlenderNames)
    {
        ArgumentNullException.ThrowIfNull(godotName);
        ArgumentNullException.ThrowIfNull(knownBlenderNames);
        var matches = knownBlenderNames.Where(n => ToGodotName(n) == godotName).Distinct().ToList();
        return matches.Count == 1 ? matches[0] : null;
    }
}
