using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Core.Cables;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Jobs;

/// <summary>The machine's name and year as the ticket says them, and what it is made of.</summary>
/// <param name="Name">For example the model name on the case's badge.</param>
/// <param name="Year">The year the machine is from.</param>
/// <param name="StartUpSeconds">How long the machine takes from switch-on to its power-on checks (0 or more).</param>
/// <param name="CaseId">The id of the machine's case part (<c>base/case/at-desktop</c>), the root of <c>machine.build</c>.</param>
/// <param name="MainsPluggedIn">True when the machine comes in with its mains cable plugged in.</param>
/// <param name="Unplugged">The ids of the cables that arrive removed when the machine has cables (<c>machine.unplugged</c>); none when every cable arrives plugged in.</param>
/// <param name="StartsApart">True when the job starts with the machine taken apart: the desk empty and every part in the bin (change 0036, R21).</param>
public sealed record MachineInfo(string Name, int Year, double StartUpSeconds, string CaseId, bool MainsPluggedIn, bool StartsApart = false, IReadOnlyList<string>? Unplugged = null)
{
    /// <summary>The cables that arrive removed, by id; none for a machine whose job names none.</summary>
    public IReadOnlyList<string> LooseCables => Unplugged ?? [];
}

/// <summary>The parts the machine is built from: the tree the job names, and what the game takes from it.</summary>
/// <param name="FanId">The id of the fan part in the power supply; null when the machine has no power supply or its supply has no fan.</param>
/// <param name="Drives">The hard disks, in the order the start-up text lists them (the order of the job's tree).</param>
/// <param name="Card">The card fitted when the job starts, with its faults; null when the machine has no graphics card.</param>
/// <param name="Build">The case, the root of the tree: each part the job names, in the slot it is fitted in, with the parts in its own slots (the card on the motherboard, the fan in the power supply).</param>
/// <param name="CardPart">The graphics card's part, whose model the card is drawn from; null when the machine has none.</param>
/// <param name="CardConnector">The name of the connector (the motherboard's slot point) the card is fitted in; null when the machine has no graphics card.</param>
/// <param name="Floppies">The floppy drives, in the order of the job's tree.</param>
/// <param name="Board">What the motherboard has, read from the job's board with the parts fitted in it: the machine's board is built from it; null when the machine has no motherboard.</param>
/// <param name="Ids">The allocator that gave the board's cards their ids; the shop takes the ids of the parts it makes later (the stock's card) from it, so no two parts of one shop share an id.</param>
/// <param name="HasPowerSupply">True when the machine has a power supply; the machine has none otherwise.</param>
/// <param name="SupplyConnectors">The outlets the power supply's part has, where the power leads plug in; none for a machine with no supply or a supply with none.</param>
/// <param name="Bays">The case's drive bays with what is in each (a drive, or a cage with its drives), in the order the job's tree names them, then the empty ones; the chassis is built from them (change 0036).</param>
/// <param name="SupplyPart">The power supply's part data (its model, what it fits, its screws); null when the machine has none (change 0036).</param>
/// <param name="BoardPart">The motherboard's part data (its screws, what is in its way); null when the machine has none.</param>
/// <param name="CasePart">The case's part data (its model and what it fits: the desk).</param>
/// <param name="Screws">Where the cage and the drives are held by screws, and how many each: from the parts' own data (<c>screws</c>).</param>
public sealed record MachineParts(string? FanId, IReadOnlyList<HardDisk> Drives, Card? Card, FittedPart Build, Part? CardPart, string? CardConnector, IReadOnlyList<FloppyDrive> Floppies, BoardLayout? Board, UnitIds Ids, bool HasPowerSupply = true, IReadOnlyList<DriveBay>? Bays = null, IReadOnlyList<ScrewPlan>? Screws = null, Part? SupplyPart = null, Part? BoardPart = null, Part? CasePart = null, IReadOnlyList<ConnectorSpec>? SupplyConnectors = null);

/// <summary>Where a cage or a drive is held by screws and how many: a place named by strings (the chassis builds its <see cref="Place"/> from them) and the count from the part's data.</summary>
/// <param name="Takes">The kind of slot (<c>drive-5.25</c>).</param>
/// <param name="Point">The slot's point.</param>
/// <param name="Within">The point of the bay of the cage the slot is in, or null for a slot of the case's own.</param>
/// <param name="Count">How many screws hold it.</param>
public sealed record ScrewPlan(string Takes, string Point, string? Within, int Count);

/// <summary>The one item on the stock panel.</summary>
/// <param name="Name">What the panel calls it.</param>
/// <param name="Price">The price in pounds.</param>
public sealed record StockItem(string Name, int Price);

/// <summary>The beep codes: how long the tones last, and the pattern of each code.</summary>
/// <param name="Timings">Tone and gap lengths.</param>
/// <param name="VideoPattern">The video fault's code, long and short symbols (<see cref="BeepCode"/>).</param>
/// <param name="GoodPattern">The good boot's code.</param>
public sealed record BeepSettings(BeepTimings Timings, string VideoPattern, string GoodPattern)
{
    /// <summary>The pattern of one beep code.</summary>
    public string PatternFor(BeepKind kind) => kind switch
    {
        BeepKind.VideoFault => VideoPattern,
        BeepKind.GoodBoot => GoodPattern,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "a beep code without a pattern"),
    };
}

/// <summary>
/// Everything the first job takes from data/first_job.json (R12, R16): the customer and the ticket, the money, the one stock item,
/// the success criteria, the beep codes, the POST screen and the caption of every sound. <see cref="Parse"/> is the format's schema (docs/shop-data.md):
/// every key is checked, a missing or unknown key is an error, and each error names its key.
/// </summary>
public sealed class ShopData
{
    private const string SlotsKey = "slots";
    private const string PartKey = "part";
    private const string FaultsKey = "faults";
    private const string OldMemoryKey = "memoryKb";

    // The optional line of the drive controller card in the start-up text (R12): it is shown only while the machine has the card.
    private const string ControllerLineKey = "controllerLine";

    // The kind of every drive bay and cage slot a drive goes in: the case's slots that take one are its drive bays.
    private const string DriveSlotPrefix = "drive-";

    // The keys the machine used to have before it was a tree of parts: each is refused by name.
    private static readonly string[] OldMachineKeys = ["case", "powerSupply", "drives", "card", "fan"];

    private readonly IReadOnlyDictionary<string, string> _captions;

    private ShopData(
        string customer,
        MachineInfo machine,
        MachineParts parts,
        string complaint,
        int startMoney,
        int pay,
        StockItem card,
        BeepSettings beeps,
        PostScript post,
        IReadOnlyDictionary<string, string> captions,
        CaseModel caseModel,
        FanModel fanModel,
        IReadOnlyList<SuccessCriterion> criteria,
        IReadOnlyDictionary<HandBackProblem, IReadOnlyList<string>> notDoneReplies)
    {
        Criteria = criteria;
        NotDoneReplies = notDoneReplies;
        Customer = customer;
        Machine = machine;
        Parts = parts;
        Complaint = complaint;
        StartMoney = startMoney;
        Pay = pay;
        Card = card;
        Beeps = beeps;
        Post = post;
        _captions = captions;
        CaseModel = caseModel;
        FanModel = fanModel;
    }

    /// <summary>The customer's name.</summary>
    public string Customer { get; }

    /// <summary>The machine on the ticket.</summary>
    public MachineInfo Machine { get; }

    /// <summary>The power supply, drives and fitted card the machine is built from.</summary>
    public MachineParts Parts { get; }

    /// <summary>What the customer says is wrong.</summary>
    public string Complaint { get; }

    /// <summary>The money the player starts with, in pounds.</summary>
    public int StartMoney { get; }

    /// <summary>What the job pays, in pounds.</summary>
    public int Pay { get; }

    /// <summary>What the job asks of the machine when it is handed back, in the order the ticket lists it.</summary>
    public IReadOnlyList<SuccessCriterion> Criteria { get; }

    /// <summary>What the customer may say for each kind of problem when the machine is handed back unfinished; the game picks one at random (<see cref="ReplyPicker"/>).</summary>
    public IReadOnlyDictionary<HandBackProblem, IReadOnlyList<string>> NotDoneReplies { get; }

    /// <summary>The working VGA card on the stock panel: its name and price are the stocked part's own.</summary>
    public StockItem Card { get; }

    /// <summary>The beep codes.</summary>
    public BeepSettings Beeps { get; }

    /// <summary>The POST screen.</summary>
    public PostScript Post { get; }

    /// <summary>The machine's case, with the facts from its part's file.</summary>
    public CaseModel CaseModel { get; }

    /// <summary>The machine's fan: the part fitted in its power supply, with its volume from its own file.</summary>
    public FanModel FanModel { get; }

    /// <summary>The cue for a sound id, with its caption from the data; throws for an id the data does not know (<see cref="SoundIds"/>).</summary>
    public SoundCue CueFor(string soundId)
    {
        ArgumentNullException.ThrowIfNull(soundId);
        return _captions.TryGetValue(soundId, out var caption)
            ? new SoundCue(soundId, caption)
            : throw new KeyNotFoundException($"the data has no sound '{soundId}'");
    }

    /// <summary>The cue for a POST beep code.</summary>
    public SoundCue CueFor(BeepKind kind) => CueFor(SoundIds.For(kind));

    /// <summary>Reads and checks the data text: the data, or the first error found, naming its key.</summary>
    /// <param name="json">The job's data text.</param>
    /// <param name="catalogue">Where the parts the job names are read from.</param>
    public static ModelDataResult<ShopData> Parse(string json, PartCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(catalogue);
        try
        {
            using var document = JsonDocument.Parse(json);
            return ModelDataResult<ShopData>.Ok(Read(ShopJson.Root(document.RootElement), catalogue));
        }
        catch (ShopDataException e)
        {
            return ModelDataResult<ShopData>.Fail(e.Message);
        }
        catch (JsonException e)
        {
            return ModelDataResult<ShopData>.Fail($"the data is not valid JSON: {e.Message}");
        }
    }

    private static ShopData Read(ShopJson root, PartCatalogue catalogue)
    {
        var customer = root.Text("customer");
        var machineJson = root.Object("machine");
        RefuseOldKeys(machineJson);
        var config = MachineConfigReader.Read(machineJson.Element);
        var (parts, caseModel, fan) = ReadBuild(config.Build, "machine.build", catalogue);
        var machine = new MachineInfo(config.Name, config.Year, config.StartUpSeconds, parts.Build.Part.Id, config.MainsPluggedIn, config.StartsApart, config.Unplugged.Count > 0 ? config.Unplugged : null);
        var complaint = root.Text("complaint");
        var moneyJson = root.Object("money");
        var start = moneyJson.NonNegativeWholeNumber("start");
        var pay = moneyJson.PositiveWholeNumber("pay");
        moneyJson.End();
        RefuseOldRootKeys(root);
        var stock = ReadStock(root, catalogue, parts);
        var criteria = ReadCriteria(root);
        var notDoneReplies = ReadReplies(root.Object("notDoneReplies"));
        var beeps = ReadBeeps(root.Object("beeps"));
        var post = ReadPost(root.Object("post"), parts.Drives, parts.Floppies, MemoryKilobytes(parts.Build));
        var captions = ReadCaptions(root.Object("sounds"));
        root.End();
        return new ShopData(customer, machine, parts, complaint, start, pay, stock, beeps, post, captions, caseModel, fan, criteria, notDoneReplies);
    }

    private static void RefuseOldKeys(ShopJson machine)
    {
        foreach (var key in OldMachineKeys)
        {
            if (machine.Has(key))
            {
                throw new ShopDataException($"'{machine.Where(key)}' is the old format: the machine is a tree of parts under '{machine.Where("build")}', each named in its slot, and the parts' own files give their facts");
            }
        }
    }

    private static void RefuseOldRootKeys(ShopJson root)
    {
        if (root.Has("caseModels"))
        {
            throw new ShopDataException("'caseModels' is the old format: the case is a part, and its own file gives its slots and 'noiseReductionDb'");
        }

        if (root.Has("fanModels"))
        {
            throw new ShopDataException("'fanModels' is the old format: a fan is a part, and its own file gives its volume ('volumeDb')");
        }

        if (root.Has("card"))
        {
            throw new ShopDataException("'card' is the old format: 'stock' names the part for sale, and its own file gives its name and price");
        }
    }

    // The part on the stock panel: found in the catalogue, with a price, and the same as the card fitted (there is one card model for now).
    private static StockItem ReadStock(ShopJson root, PartCatalogue catalogue, MachineParts parts)
    {
        var id = root.Text("stock");
        var found = catalogue.Find(id);
        var part = found.IsValid ? found.Value : throw new ShopDataException($"{found.Error} (named by '{root.Where("stock")}')");
        var price = part.Price ?? throw new ShopDataException($"{id}: '{root.Where("stock")}' names a part with no price: its file needs 'price' to be sold");
        return parts.CardPart is null || part.Id == parts.CardPart.Id
            ? new StockItem(part.Name, price)
            : throw new ShopDataException($"{id}: '{root.Where("stock")}' names a card that is not the one fitted ('{parts.CardPart.Id}'): there is one card model for now");
    }

    // The tree of parts: the case at its root, and in each slot the part the job names. What the game needs is taken from it: the power supply with its fan,
    // the hard disks, the card with its faults.
    private static (MachineParts Parts, CaseModel CaseModel, FanModel Fan) ReadBuild(FittedPartConfig build, string path, PartCatalogue catalogue)
    {
        var casePart = ReadPartKey(build, path, catalogue);
        if (casePart.Kind != CaseModel.KindId)
        {
            throw new ShopDataException($"{casePart.Id}: '{path}.{PartKey}' is a {casePart.Kind}, which is not a case the game knows");
        }

        var root = Inside(build, path, casePart, new SlotOwner($"the case '{casePart.Id}'", SlotTakes(casePart), catalogue));
        var all = Walk(root).ToList();
        // a machine may have none of these parts (the model does not need them); one power supply, one motherboard and one graphics card is as many as it takes
        var supply = AtMostOne(all, PowerSupply.KindId, "power supply");
        var fanPart = supply?.Parts.Select(f => f.Part).FirstOrDefault(p => p.Kind == FanModel.KindId);
        var cardEntry = AtMostOne(all, CardKinds.GraphicsCardKindId, "graphics card");
        var board = AtMostOne(all, PartKinds.MotherboardKindId, "motherboard");
        var ids = new UnitIds();
        BoardLayout? layout = null;
        if (board is not null)
        {
            foreach (var fitted in board.Parts.Where(fitted => board.Part.Slots.Any(slot => slot.Point == fitted.Slot && slot.Takes == Motherboard.IsaTakes)))
            {
                if (CardKinds.IsaCardFrom(fitted, new UnitIds()) is null)
                {
                    throw new ShopDataException($"{fitted.Part.Id}: it is in the ISA connector '{fitted.Slot}' of the motherboard, and is a {fitted.Part.Kind}, which is not a card the game knows");
                }
            }

            layout = BoardLayout.From(board, ids);
        }

        // the graphics card is the one the board holds on its connector, so it has one id wherever it is looked at
        var card = cardEntry is null ? null : (layout?.Cards.GetValueOrDefault(cardEntry.Slot) as Card ?? CardKinds.CardFrom(cardEntry.Part, cardEntry.Faults, ids.Next()));

        var (bays, screws) = DriveBays(root, casePart, ids);
        var inBays = bays.SelectMany(bay => bay.Part is DriveCage cage ? cage.Held : bay.Part is null ? [] : [bay.Part]).ToList();
        var drives = inBays.OfType<HardDisk>().ToList();
        var floppies = inBays.OfType<FloppyDrive>().ToList();
        var caseModel = new CaseModel(casePart.Facts[PartKinds.NoiseReductionDb], SlotTakes(casePart));
        var fan = fanPart is null ? FanModel.None : new FanModel(fanPart.Facts[PartKinds.VolumeDb]);
        return (new MachineParts(fanPart?.Id, drives, card, root, cardEntry?.Part, cardEntry?.Slot, floppies, layout, ids, supply is not null, bays, screws, supply?.Part, board?.Part, casePart, supply?.Part.Connectors), caseModel, fan);
    }

    // The case's drive bays, the job's own first, then the empty ones: each with the drive, or the cage with its drives, the job puts there, and where screws hold them (R6, R9).
    // A drive the job puts in a slot that is neither the case's nor a cage's is kept in a bay of its own with a made-up point, so that no part the job names is lost.
    private static (List<DriveBay> Bays, List<ScrewPlan> Screws) DriveBays(FittedPart root, Part casePart, UnitIds ids)
    {
        var bays = new List<DriveBay>();
        var screws = new List<ScrewPlan>();
        var driveSlots = casePart.Slots.Where(slot => slot.Takes.StartsWith(DriveSlotPrefix, StringComparison.Ordinal)).ToDictionary(slot => slot.Point, slot => slot.Takes);
        var stray = 0;
        void Place(FittedPart fitted, string takes, string point)
        {
            if (MakeDrive(fitted, ids, screws, takes, point) is { } made)
            {
                bays.Add(new DriveBay(takes, point, made));
            }
        }

        foreach (var fitted in Walk(root))
        {
            var kind = fitted.Part.Kind;
            if (kind is not (HardDisk.KindId or FloppyDrive.KindId or DriveCage.KindId))
            {
                continue;
            }

            if (root.Parts.Any(top => ReferenceEquals(top, fitted)) && driveSlots.TryGetValue(fitted.Slot, out var takes))
            {
                Place(fitted, takes, fitted.Slot);
            }
            else if (!InCage(root, fitted))
            {
                stray++;
                Place(fitted, fitted.Part.Fits ?? HardDisk.SmallDriveFits, $"slot.drive.{stray.ToString(CultureInfo.InvariantCulture)}");
            }
        }

        foreach (var (point, takes) in driveSlots.Where(slot => bays.All(bay => bay.Point != slot.Key)))
        {
            bays.Add(new DriveBay(takes, point, null));
        }

        return (bays, screws);
    }

    // True when the part sits in a slot of a cage in the tree: the cage holds it, and the walk need not place it again.
    private static bool InCage(FittedPart root, FittedPart fitted) =>
        Walk(root).Any(parent => parent.Part.Kind == DriveCage.KindId && parent.Parts.Any(inside => ReferenceEquals(inside, fitted)));

    // The drive, or the cage with its drives, a fitted part is; null for a kind the game does not know as a drive. Each gets an id, the cage first, and its screws are planned.
    private static IPart? MakeDrive(FittedPart fitted, UnitIds ids, List<ScrewPlan> screws, string takes, string point, string? within = null)
    {
        var part = fitted.Part;
        IPart? made = part.Kind switch
        {
            HardDisk.KindId => new HardDisk((int)part.Facts[PartKinds.Megabytes], part.Connectors) { Unit = ids.Next(), ModelId = part.Id, Fits = part.Fits },
            FloppyDrive.KindId => new FloppyDrive((int)part.Facts[PartKinds.Kilobytes], part.Connectors) { Unit = ids.Next(), ModelId = part.Id, Fits = part.Fits },
            DriveCage.KindId => new DriveCage(ids.Next(), part.Id, part.Fits, part.Slots),
            _ => null,
        };
        if (made is null)
        {
            return null;
        }

        if (part.Screws > 0)
        {
            screws.Add(new ScrewPlan(takes, point, within, part.Screws));
        }

        if (made is DriveCage cage)
        {
            foreach (var inside in fitted.Parts)
            {
                var takesInside = part.Slots.First(slot => slot.Point == inside.Slot).Takes;
                if (MakeDrive(inside, ids, screws, takesInside, inside.Slot, point) is { } held)
                {
                    cage.TryHold(inside.Slot, held);
                }
            }
        }

        return made;
    }

    private static Dictionary<string, string> SlotTakes(Part part) => part.Slots.ToDictionary(slot => slot.Point, slot => slot.Takes);

    // Every part in the tree, each before the parts in its own slots.
    private static IEnumerable<FittedPart> Walk(FittedPart part) => part.Parts.SelectMany(child => Walk(child).Prepend(child));

    // The part of a kind a machine has none or one of: the machine is built with one at most, so a second is refused naming it.
    private static FittedPart? AtMostOne(IReadOnlyList<FittedPart> all, string kind, string what)
    {
        var found = all.Where(f => f.Part.Kind == kind).ToList();
        return found.Count switch
        {
            0 => null,
            1 => found[0],
            _ => throw new ShopDataException($"{found[1].Part.Id}: the machine has {found.Count.ToString(CultureInfo.InvariantCulture)} {what}s, and takes one"),
        };
    }

    // The part an entry names under its 'part' key, found in the catalogue.
    private static Part ReadPartKey(FittedPartConfig entry, string path, PartCatalogue catalogue)
    {
        var found = catalogue.Find(entry.Part);
        return found.IsValid ? found.Value : throw new ShopDataException($"{found.Error} (named by '{path}.{PartKey}')");
    }

    // Puts a part in a slot of its owner, the one way every part in the job is placed: the owner must have the slot, the slot must take the part and
    // nothing else may be in it; then the parts in the part's own slots are fitted the same way, the keys of its 'slots' object naming them.
    private static FittedPart Fit(FittedPartConfig entry, Part part, string slot, string slotPath, SlotOwner owner)
    {
        if (!owner.Takes.TryGetValue(slot, out var takes))
        {
            throw new ShopDataException($"{part.Id}: '{slotPath}' names '{slot}', which {owner.Label} does not have");
        }

        if (SlotFit.Refusal(takes, part) is { } refusal)
        {
            throw new ShopDataException($"{part.Id}: does not fit '{slot}' ('{slotPath}'): {refusal}");
        }

        if (!owner.Filled.Add(slot))
        {
            throw new ShopDataException($"{part.Id}: '{slotPath}' names '{slot}', which another part already fills");
        }

        var own = new SlotOwner($"the part '{part.Id}'", SlotTakes(part), owner.Catalogue);
        var inside = Inside(entry, slotPath, part, own);
        return new FittedPart(part, slot, inside.Parts, inside.Faults);
    }

    // What an entry holds besides its part: the parts in the part's own slots and its faults, read the same way for the case at the root and for every part.
    private static FittedPart Inside(FittedPartConfig entry, string path, Part part, SlotOwner own)
    {
        var faults = new List<CardFault>();
        if (entry.Faults is { } named)
        {
            if (part.Kind != CardKinds.GraphicsCardKindId)
            {
                throw new ShopDataException($"{part.Id}: '{path}.{FaultsKey}' is for a graphics card, and this is a {part.Kind}: no fault of it is known to the game");
            }

            foreach (var id in named)
            {
                faults.Add(CardFaults.FromId(id)
                    ?? throw new ShopDataException($"'{path}.{FaultsKey}' names '{id}', which is not a card fault the game knows"));
            }
        }
        else if (part.Kind == CardKinds.GraphicsCardKindId)
        {
            throw new ShopDataException($"missing '{path}.{FaultsKey}'");
        }

        var inside = new List<FittedPart>();
        foreach (var (key, child) in entry.Slots)
        {
            var childPath = $"{path}.{SlotsKey}.{key}";
            inside.Add(Fit(child, ReadPartKey(child, childPath, own.Catalogue), key, childPath, own));
        }

        return new FittedPart(part, string.Empty, inside, faults);
    }

    private static Dictionary<HandBackProblem, IReadOnlyList<string>> ReadReplies(ShopJson replies)
    {
        var result = new Dictionary<HandBackProblem, IReadOnlyList<string>>
        {
            [HandBackProblem.NotWorking] = replies.Texts("notWorking"),
            [HandBackProblem.LeftUndone] = replies.Texts("leftUndone"),
        };
        replies.End();
        return result;
    }

    private static List<SuccessCriterion> ReadCriteria(ShopJson root)
    {
        var criteria = new List<SuccessCriterion>();
        var seen = new HashSet<CriterionCheck>();
        foreach (var entry in root.Objects("criteria"))
        {
            var id = entry.Text("check");
            var check = CriterionChecks.FromId(id)
                ?? throw new ShopDataException($"'{entry.Where("check")}' names '{id}', which is not a check the game knows");
            if (!seen.Add(check))
            {
                throw new ShopDataException($"'{entry.Where("check")}' names '{id}' twice");
            }

            criteria.Add(new SuccessCriterion(check, entry.Text("words")));
            entry.End();
        }

        return criteria;
    }

    private static BeepSettings ReadBeeps(ShopJson beeps)
    {
        var timings = new BeepTimings(beeps.PositiveWholeNumber("longMs"), beeps.PositiveWholeNumber("shortMs"), beeps.PositiveWholeNumber("gapMs"));
        var patterns = beeps.Object("patterns");
        var video = Pattern(patterns, "video");
        var good = Pattern(patterns, "ok");
        patterns.End();
        beeps.End();
        return new BeepSettings(timings, video, good);
    }

    private static string Pattern(ShopJson patterns, string key)
    {
        var pattern = patterns.Text(key);
        return BeepCode.IsValidPattern(pattern)
            ? pattern
            : throw new ShopDataException($"'beeps.patterns.{key}' must be made of '{BeepCode.LongSymbol}' (long) and '{BeepCode.ShortSymbol}' (short)");
    }

    // The machine's memory: the sum of what its modules hold; a machine with none has 0.
    private static int MemoryKilobytes(FittedPart build) =>
        Walk(build).Where(f => f.Part.Kind == PartKinds.MemoryKindId).Sum(f => (int)f.Part.Facts[PartKinds.Kilobytes]);

    private static PostScript ReadPost(ShopJson post, IReadOnlyList<HardDisk> drives, IReadOnlyList<FloppyDrive> floppies, int memoryKb)
    {
        if (post.Has(OldMemoryKey))
        {
            throw new ShopDataException($"'{post.Where(OldMemoryKey)}' is the old format: the memory is the sum of the memory parts in the machine, each giving its 'kilobytes'");
        }

        var countSeconds = post.PositiveNumber("countSeconds");
        var lineSeconds = post.PositiveNumber("lineSeconds");
        var memoryLine = post.Text("memoryLine");
        if (!memoryLine.Contains(PostScreen.KbPlaceholder, StringComparison.Ordinal))
        {
            throw new ShopDataException($"'post.memoryLine' must contain {PostScreen.KbPlaceholder}, where the count goes");
        }

        var diskNotFound = post.Has("diskNotFound") ? post.Text("diskNotFound") : PostScreen.DefaultDiskNotFound;
        var floppyNotFound = post.Has("floppyNotFound") ? post.Text("floppyNotFound") : PostScreen.DefaultFloppyNotFound;
        if (!diskNotFound.Contains(PostScreen.DiskPlaceholder, StringComparison.Ordinal))
        {
            throw new ShopDataException($"'post.diskNotFound' must contain {PostScreen.DiskPlaceholder}, where the drive's number goes");
        }

        if (!floppyNotFound.Contains(PostScreen.FloppyPlaceholder, StringComparison.Ordinal))
        {
            throw new ShopDataException($"'post.floppyNotFound' must contain {PostScreen.FloppyPlaceholder}, where the drive's number goes");
        }

        var controllerText = post.Has(ControllerLineKey) ? post.Text(ControllerLineKey) : null;
        var lines = WithDriveLines(post.Texts("lines"), drives, floppies, controllerText, (diskNotFound, floppyNotFound), out var diskLine, out var controllerLine, out var owners, out var driveLines);
        var prompt = post.Text("prompt");
        post.End();
        return new PostScript(memoryKb, countSeconds, lineSeconds, memoryLine, lines, prompt, diskLine, controllerLine, owners, drives.Count, driveLines);
    }

    // The one line that holds both placeholders is the disk line; it is written once for every drive in the list, in the list's order.
    // diskLine is where the first drive's line lands in the result, or null when there is no drive.
    // The floppy line is written the same way, with its own two placeholders: it appears once for each floppy drive and not at all when there is none.
    // The data may leave it out only when the machine has no floppy drive.
    // The controller card's line, when the data has one, goes in front of the first drive line (the card comes up before the drives it runs), or at the end when no drive has one.
    private static List<string> WithDriveLines(IReadOnlyList<string> lines, IReadOnlyList<HardDisk> drives, IReadOnlyList<FloppyDrive> floppies, string? controllerText, (string Disk, string Floppy) notFound, out int? diskLine, out int? controllerLine, out List<UnitId?> owners, out List<DriveLine> driveLines)
    {
        var floppyLines = lines.Count(PostScreen.IsFloppyLine);
        if (floppyLines > 1 || (floppyLines == 0 && floppies.Count > 0))
        {
            throw new ShopDataException(
                $"'post.lines' must hold exactly one line with both {PostScreen.FloppyPlaceholder} and {PostScreen.FloppyKilobytesPlaceholder} when the machine has a floppy drive, and at most one without (found {floppyLines.ToString(CultureInfo.InvariantCulture)})");
        }

        var diskLines = lines.Count(PostScreen.IsDiskLine);
        if (diskLines > 1 || (diskLines == 0 && drives.Count > 0))
        {
            throw new ShopDataException(
                $"'post.lines' must hold exactly one line with both {PostScreen.DiskPlaceholder} and {PostScreen.MegabytesPlaceholder}, where each drive goes, when the machine has a hard disk, and at most one without (found {diskLines.ToString(CultureInfo.InvariantCulture)})");
        }

        diskLine = null;
        int? controllerAt = null;
        driveLines = [];
        var result = new List<string>();
        var lineOwners = new List<UnitId?>();
        void Add(string line, UnitId? owner)
        {
            result.Add(line);
            lineOwners.Add(owner);
        }

        void ControllerFirst(bool driveLine)
        {
            if (driveLine && controllerText is not null && controllerAt is null)
            {
                controllerAt = result.Count;
                Add(controllerText, null);
            }
        }

        foreach (var line in lines)
        {
            if (PostScreen.IsDiskLine(line))
            {
                ControllerFirst(drives.Count > 0);
                diskLine = drives.Count > 0 ? result.Count : null;
                foreach (var (drive, index) in drives.Select((drive, index) => (drive, index)))
                {
                    driveLines.Add(new DriveLine(result.Count, false, drive.Unit, PostScreen.DiskNotFoundLine(notFound.Disk, index)));
                    Add(PostScreen.DriveLine(line, index, drive), drive.Unit);
                }
            }
            else if (PostScreen.IsFloppyLine(line))
            {
                ControllerFirst(floppies.Count > 0);
                foreach (var (drive, index) in floppies.Select((drive, index) => (drive, index)))
                {
                    driveLines.Add(new DriveLine(result.Count, true, drive.Unit, PostScreen.FloppyNotFoundLine(notFound.Floppy, index)));
                    Add(PostScreen.FloppyLine(line, index, drive), drive.Unit);
                }
            }
            else
            {
                Add(line, null);
            }
        }

        ControllerFirst(driveLine: true);
        controllerLine = controllerAt;
        owners = lineOwners;
        return result;
    }

    private static Dictionary<string, string> ReadCaptions(ShopJson sounds)
    {
        var captions = new Dictionary<string, string>();
        foreach (var id in SoundIds.All)
        {
            var sound = sounds.Object(id);
            captions[id] = sound.Text("caption");
            sound.End();
        }

        sounds.End();
        return captions;
    }
}
