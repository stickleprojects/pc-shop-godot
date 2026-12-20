using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;

using PcShop.Core.Parts;

namespace PcShop.Tools;

/// <summary>
/// The pictures of a part in place in the first job's machine, as the bench links them (change 0028): which node of the machine is the part (the name
/// <c>tools/part_pictures.sh</c> takes), the files that script writes, and the words of the report's section when there are none.
/// The node's name is read from the part's own model and the keys of <c>tools/part_views.json</c>, so there is no second table of names to drift.
/// </summary>
public static class InPlacePictures
{
    /// <summary>The folder beside the report that holds the in-place pictures.</summary>
    public const string Folder = "in_place";

    /// <summary>The key of the views file under which each part's views are listed.</summary>
    public const string PartsKey = "parts";

    /// <summary>The pictures <c>tools/part_pictures.sh</c> writes, in the folder it is given, one for each of its four views; the report shows those it finds.</summary>
    public static readonly ImmutableSortedSet<string> Files = UniqueNames.Of("view_1.png", "view_2.png", "view_3.png", "view_4.png");

    /// <summary>The report's line when the part has no in-place pictures because the first job's machine does not hold it.</summary>
    public const string NotInTheJob = "No in-place pictures: the part is not in the first job's machine.";

    /// <summary>The report's line when the first job holds the part but no view of it is listed in the views file.</summary>
    public const string NoViews = "No in-place pictures: the part has no views in tools/part_views.json.";

    /// <summary>The names of the parts the views file has views for.</summary>
    /// <param name="viewsJson">The text of <c>tools/part_views.json</c>.</param>
    public static ImmutableSortedSet<string> ViewNames(string viewsJson)
    {
        ArgumentNullException.ThrowIfNull(viewsJson);
        using var document = JsonDocument.Parse(viewsJson);
        return UniqueNames.Of(document.RootElement.GetProperty(PartsKey).EnumerateObject().Select(entry => entry.Name).ToArray());
    }

    /// <summary>True when the part with the id <paramref name="partId"/> is somewhere in the tree of fitted parts of the job's machine.</summary>
    /// <param name="build">The root of the machine's tree (the case).</param>
    /// <param name="partId">The part's id.</param>
    public static bool IsFitted(FittedPart build, string partId)
    {
        ArgumentNullException.ThrowIfNull(build);
        return build.Part.Id == partId || build.Parts.Any(child => IsFitted(child, partId));
    }

    /// <summary>
    /// The node name <c>tools/part_pictures.sh</c> takes for the part: the one name of <paramref name="viewNames"/> that is a node of the part's model; null when the part is
    /// not fitted in the machine, has no model or none of its nodes has views. The first in ordinal order when the model has several, so the answer never depends on the file's order.
    /// </summary>
    /// <param name="build">The root of the machine's tree.</param>
    /// <param name="partId">The part's id.</param>
    /// <param name="model">The part's model, null when it has none.</param>
    /// <param name="viewNames">The names the views file lists.</param>
    public static string? NodeName(FittedPart build, string partId, GlbBounds? model, IEnumerable<string> viewNames)
    {
        ArgumentNullException.ThrowIfNull(viewNames);
        if (model is null || !IsFitted(build, partId))
        {
            return null;
        }

        return viewNames.Where(model.HasNode).OrderBy(name => name, StringComparer.Ordinal).FirstOrDefault();
    }
}
