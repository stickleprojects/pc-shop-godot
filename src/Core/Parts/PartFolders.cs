using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Core.Parts;

/// <summary>Where a part is, when the game reads parts from several folders (the shipped library, and in a test another one beside it).</summary>
public static class PartFolders
{
    /// <summary>
    /// The folder of the part with <paramref name="id"/>: the one of <paramref name="roots"/> that holds it, as <c>&lt;root&gt;/&lt;id&gt;</c>; null when none does. A part
    /// found in two of them is an error that names it and both folders, so that two libraries cannot quietly shadow each other.
    /// </summary>
    /// <param name="id">The part's id.</param>
    /// <param name="roots">The folders the parts are read from.</param>
    /// <param name="holds">True when a folder (<c>&lt;root&gt;/&lt;id&gt;</c>) has a part's data.</param>
    public static ModelDataResult<string?> Find(string id, IEnumerable<string> roots, Func<string, bool> holds)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(holds);
        var found = roots.Select(root => $"{root.TrimEnd('/')}/{id}").Where(holds).Distinct().ToList();
        return found.Count > 1
            ? ModelDataResult<string?>.Fail($"{id}: the part is in more than one parts folder: {string.Join(", ", found)}")
            : ModelDataResult<string?>.Ok(found.SingleOrDefault());
    }
}
