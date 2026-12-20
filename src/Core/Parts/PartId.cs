using System;
using System.Linq;

namespace PcShop.Core.Parts;

/// <summary>
/// A part's id, <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c> (<c>base/hard-disk/hd40</c>): the library it comes from, what kind of part it is and its model.
/// The library is in the id so that two libraries cannot clash. Each of the three is lower-case letters and digits, with single hyphens between.
/// </summary>
public static class PartId
{
    /// <summary>The separator between the three names, and the folder separator under <c>assets/parts</c> too.</summary>
    public const char Separator = '/';

    private const int NameCount = 3;
    private const int KindIndex = 1;

    /// <summary>Why <paramref name="id"/> is not a part id; null when it is one.</summary>
    public static string? Problem(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        var names = id.Split(Separator);
        if (names.Length != NameCount || !names.All(IsName))
        {
            return $"'{id}' is not a part id: it must be <library>/<kind>/<model>, each of lower-case letters and digits with single hyphens between";
        }

        return null;
    }

    /// <summary>The kind in a part id (<c>hard-disk</c> in <c>base/hard-disk/hd40</c>); the id must be valid.</summary>
    public static string KindOf(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Problem(id) is { } problem ? throw new ArgumentException(problem, nameof(id)) : id.Split(Separator)[KindIndex];
    }

    private static bool IsName(string name) =>
        name.Length > 0
        && !name.StartsWith('-')
        && !name.EndsWith('-')
        && !name.Contains("--", StringComparison.Ordinal)
        && name.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');
}
