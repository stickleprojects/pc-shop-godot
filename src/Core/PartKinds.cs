using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>
/// The kinds of part the game knows and the facts each requires, besides the common ones (<c>name</c> and <c>fits</c>). A kind the game does
/// not know has the common facts only, so a part of a new kind can be added with no code.
/// </summary>
public static class PartKinds
{
    /// <summary>A hard disk's fact: how much it holds, in megabytes.</summary>
    public const string Megabytes = "megabytes";

    /// <summary>A fan's fact: how loud it is with the case's cover off, in decibels relative to the fan's sound file as it is.</summary>
    public const string VolumeDb = "volumeDb";

    /// <summary>Reads the facts <paramref name="kind"/> requires from the part's data; each is checked and named in its error.</summary>
    internal static IReadOnlyDictionary<string, double> ReadFacts(string kind, ShopJson json)
    {
        var facts = new Dictionary<string, double>();
        if (kind == HardDisk.KindId)
        {
            facts[Megabytes] = json.PositiveWholeNumber(Megabytes);
        }
        else if (kind == FanModel.KindId)
        {
            facts[VolumeDb] = json.NonNegativeNumber(VolumeDb);
        }

        return facts;
    }
}
