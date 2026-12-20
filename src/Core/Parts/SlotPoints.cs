using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Core.Parts;

/// <summary>
/// A part's slots in its data against the slot points in its model (<c>slot.*</c>): each must be in both. Names are the Godot names the loaded
/// model has (<see cref="ModelNames"/>), because Godot allows no dots in a node name.
/// </summary>
public static class SlotPoints
{
    /// <summary>The prefix of a slot point's name in a model.</summary>
    public const string Prefix = "slot.";

    /// <summary>The first slot in <paramref name="declared"/> that the model has no point for, as an error that names the part and the slot; null when each has one.</summary>
    /// <param name="partId">The part whose slots these are, for the error.</param>
    /// <param name="declared">The slots the data gives, by their Blender names (<c>slot.bay_525_upper</c>).</param>
    /// <param name="modelPoints">The names of the nodes the loaded model has, in Godot's form.</param>
    public static string? MissingFromModel(string partId, IEnumerable<string> declared, IEnumerable<string> modelPoints)
    {
        ArgumentNullException.ThrowIfNull(partId);
        ArgumentNullException.ThrowIfNull(declared);
        ArgumentNullException.ThrowIfNull(modelPoints);
        var points = modelPoints.ToHashSet();
        var missing = declared.FirstOrDefault(slot => !points.Contains(ModelNames.ToGodotName(slot)));
        return missing is null ? null : $"{partId}: the data has the slot '{missing}' but the model has no such point";
    }

    /// <summary>The first slot point in the model that the data does not declare, as an error that names the part and the point; null when each is declared.</summary>
    /// <param name="partId">The part whose model this is, for the error.</param>
    /// <param name="declared">The slots the data gives, by their Blender names.</param>
    /// <param name="modelPoints">The names of the nodes the loaded model has, in Godot's form.</param>
    public static string? MissingFromData(string partId, IEnumerable<string> declared, IEnumerable<string> modelPoints)
    {
        ArgumentNullException.ThrowIfNull(partId);
        ArgumentNullException.ThrowIfNull(declared);
        ArgumentNullException.ThrowIfNull(modelPoints);
        var known = declared.Select(ModelNames.ToGodotName).ToHashSet();
        var prefix = ModelNames.ToGodotName(Prefix);
        var undeclared = modelPoints.FirstOrDefault(point => point.StartsWith(prefix, StringComparison.Ordinal) && !known.Contains(point));
        return undeclared is null ? null : $"{partId}: the model has the slot point '{undeclared}' but the data does not declare it";
    }
}
