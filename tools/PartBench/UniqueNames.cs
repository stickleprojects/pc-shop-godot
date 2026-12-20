using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace PcShop.Tools;

/// <summary>Names that each occur once (the report's pictures, the views file's parts), in ordinal order so that a report never depends on the order they were given in. A repeated name is a mistake and throws.</summary>
public static class UniqueNames
{
    /// <summary>The set of <paramref name="names"/>.</summary>
    /// <param name="names">The names; each once.</param>
    public static ImmutableSortedSet<string> Of(params string[] names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var set = ImmutableSortedSet.CreateBuilder<string>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            if (!set.Add(name))
            {
                throw new ArgumentException($"'{name}' is given more than once", nameof(names));
            }
        }

        return set.ToImmutable();
    }
}
