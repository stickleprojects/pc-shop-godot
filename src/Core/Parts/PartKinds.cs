using System.Collections.Generic;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;

namespace PcShop.Core.Parts;

/// <summary>
/// The kinds of part the game knows and the facts each requires, besides the common ones (<c>name</c> and <c>fits</c>). A kind the game does
/// not know has the common facts only, so a part of a new kind can be added with no code.
/// </summary>
public static class PartKinds
{
    /// <summary>A hard disk's fact: how much it holds, in megabytes.</summary>
    public const string Megabytes = "megabytes";

    /// <summary>A memory module's or a floppy drive's fact: how much it holds, in kilobytes. The machine's memory is the sum over its modules.</summary>
    public const string Kilobytes = "kilobytes";

    /// <summary>The kind of part that is a motherboard (<c>base/motherboard/mb386</c>); it has the machine's sockets and ISA connectors as slots.</summary>
    public const string MotherboardKindId = "motherboard";

    /// <summary>The kind of part that is a processor (<c>base/cpu/c386</c>); it needs no fact of its own.</summary>
    public const string CpuKindId = "cpu";

    /// <summary>The kind of part that is a floppy drive (<c>base/floppy-drive/fd35</c>); it has the <see cref="Kilobytes"/> fact: what its disk holds.</summary>
    public const string FloppyKindId = "floppy-drive";

    /// <summary>The kind of part that is a memory module (<c>base/memory/simm1m</c>).</summary>
    public const string MemoryKindId = "memory";

    /// <summary>A fan's fact: how loud it is with the case's cover off, in decibels relative to the fan's sound file as it is.</summary>
    public const string VolumeDb = "volumeDb";

    /// <summary>A case's fact: how many decibels quieter a fan is with the cover on than with it off.</summary>
    public const string NoiseReductionDb = "noiseReductionDb";

    /// <summary>A graphics card's fact, a text: which kind of card it is (<see cref="CardKinds"/>).</summary>
    public const string CardKindFact = "cardKind";

    /// <summary>Reads the facts <paramref name="kind"/> requires from the part's data (the numbers, then the texts); each is checked and named in its error.</summary>
    internal static (IReadOnlyDictionary<string, double> Numbers, IReadOnlyDictionary<string, string> Words) ReadFacts(string kind, ShopJson json)
    {
        var numbers = new Dictionary<string, double>();
        var words = new Dictionary<string, string>();
        if (kind == HardDisk.KindId)
        {
            numbers[Megabytes] = json.PositiveWholeNumber(Megabytes);
        }
        else if (kind == MemoryKindId || kind == FloppyKindId)
        {
            numbers[Kilobytes] = json.PositiveWholeNumber(Kilobytes);
        }
        else if (kind == FanModel.KindId)
        {
            numbers[VolumeDb] = json.NonNegativeNumber(VolumeDb);
        }
        else if (kind == CaseModel.KindId)
        {
            numbers[NoiseReductionDb] = json.NonNegativeNumber(NoiseReductionDb);
        }
        else if (kind == CardKinds.GraphicsCardKindId)
        {
            var id = json.Text(CardKindFact);
            words[CardKindFact] = CardKinds.FromId(id) is null
                ? throw new ShopDataException($"'{json.Where(CardKindFact)}' names '{id}', which is not a card the game knows")
                : id;
        }

        return (numbers, words);
    }
}
