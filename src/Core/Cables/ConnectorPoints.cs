using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;

namespace PcShop.Core.Cables;

/// <summary>
/// A part's connectors in its data against the connector points in its model (<c>connector.*</c>): each must be in both, as with a part's slots (<see cref="SlotPoints"/>).
/// Names are the Godot names the loaded model has (<see cref="ModelNames"/>).
/// </summary>
public static class ConnectorPoints
{
    /// <summary>The first connector in <paramref name="declared"/> that the model has no point for, as an error naming the part and the connector; null when each has one.</summary>
    /// <param name="partId">The part whose connectors these are, for the error.</param>
    /// <param name="declared">The connectors' points as the data gives them, by their Blender names (<c>connector.p8</c>).</param>
    /// <param name="modelPoints">The names of the nodes the loaded model has, in Godot's form.</param>
    public static string? MissingFromModel(string partId, IEnumerable<string> declared, IEnumerable<string> modelPoints)
    {
        ArgumentNullException.ThrowIfNull(partId);
        ArgumentNullException.ThrowIfNull(declared);
        ArgumentNullException.ThrowIfNull(modelPoints);
        var points = modelPoints.ToHashSet();
        var missing = declared.FirstOrDefault(point => !points.Contains(ModelNames.ToGodotName(point)));
        return missing is null ? null : $"{partId}: the data has the connector point '{missing}' but the model has no such point";
    }

    /// <summary>The first connector point in the model that the data does not declare, as an error naming the part and the point; null when each is declared.</summary>
    /// <param name="partId">The part whose model this is, for the error.</param>
    /// <param name="declared">The connectors' points as the data gives them, by their Blender names.</param>
    /// <param name="modelPoints">The names of the nodes the loaded model has, in Godot's form.</param>
    public static string? MissingFromData(string partId, IEnumerable<string> declared, IEnumerable<string> modelPoints)
    {
        ArgumentNullException.ThrowIfNull(partId);
        ArgumentNullException.ThrowIfNull(declared);
        ArgumentNullException.ThrowIfNull(modelPoints);
        var known = declared.Select(ModelNames.ToGodotName).ToHashSet();
        var prefix = ModelNames.ToGodotName(ConnectorSpec.PointPrefix);
        var undeclared = modelPoints.FirstOrDefault(point => point.StartsWith(prefix, StringComparison.Ordinal) && !known.Contains(point));
        return undeclared is null ? null : $"{partId}: the model has the connector point '{undeclared}' but the data does not declare it";
    }
}
