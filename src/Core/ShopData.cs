using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace PcShop.Core;

/// <summary>The machine's name and year as the ticket says them, and what it is made of.</summary>
/// <param name="Name">For example the model name on the case's badge.</param>
/// <param name="Year">The year the machine is from.</param>
/// <param name="StartUpSeconds">How long the machine takes from switch-on to its power-on checks (0 or more).</param>
/// <param name="CaseId">The key of the machine's case in the data's <c>caseModels</c>.</param>
public sealed record MachineInfo(string Name, int Year, double StartUpSeconds, string CaseId);

/// <summary>The parts inside the machine the data lists: its power supply, its drives (at least one) and the card fitted in the slot.</summary>
/// <param name="PowerSupply">The power supply, which names its fan.</param>
/// <param name="Drives">The drives, in the order the start-up text lists them.</param>
/// <param name="Card">The card fitted when the job starts, with its faults.</param>
/// <param name="FittedParts">The parts the job names and puts in a slot of the case, from their own files, each with the parts in its own slots: the power supply (with its fan), then the drives, in the same order as <paramref name="Drives"/>.</param>
public sealed record MachineParts(PowerSupply PowerSupply, IReadOnlyList<HardDisk> Drives, Card Card, IReadOnlyList<FittedPart> FittedParts);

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
    // What a drive's entry used to hold: its kind and its size, which now belong to the part's own file.
    private static readonly string[] OldDriveKeys = ["kind", "megabytes"];

    private const string SlotsKey = "slots";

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
        IReadOnlyDictionary<string, CaseModel> caseModels,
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
        CaseModels = caseModels;
        CaseModel = caseModels[machine.CaseId];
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

    /// <summary>The working VGA card on the stock panel.</summary>
    public StockItem Card { get; }

    /// <summary>The beep codes.</summary>
    public BeepSettings Beeps { get; }

    /// <summary>The POST screen.</summary>
    public PostScript Post { get; }

    /// <summary>Every case model the data describes, by key.</summary>
    public IReadOnlyDictionary<string, CaseModel> CaseModels { get; }

    /// <summary>The model of the machine's case.</summary>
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
        var machine = new MachineInfo(
            machineJson.Text("name"),
            machineJson.PositiveWholeNumber("year"),
            machineJson.NonNegativeNumber("startUpSeconds"),
            machineJson.Text("case"));
        var caseModels = ReadModels(root.Object("caseModels"), ReadCaseModel);
        RequireModel(caseModels, machine.CaseId, "machine.case", "caseModels");
        var parts = ReadParts(machineJson, caseModels[machine.CaseId], machine.CaseId, catalogue, out var fan);
        machineJson.End();
        var complaint = root.Text("complaint");
        var moneyJson = root.Object("money");
        var start = moneyJson.NonNegativeWholeNumber("start");
        var pay = moneyJson.PositiveWholeNumber("pay");
        moneyJson.End();
        var cardJson = root.Object("card");
        var card = new StockItem(cardJson.Text("name"), cardJson.PositiveWholeNumber("price"));
        cardJson.End();
        var criteria = ReadCriteria(root);
        var notDoneReplies = ReadReplies(root.Object("notDoneReplies"));
        var beeps = ReadBeeps(root.Object("beeps"));
        var post = ReadPost(root.Object("post"), parts.Drives);
        var captions = ReadCaptions(root.Object("sounds"));
        if (root.Has("fanModels"))
        {
            throw new ShopDataException("'fanModels' is the old format: a fan is a part, and its own file gives its volume ('volumeDb')");
        }

        root.End();
        return new ShopData(customer, machine, parts, complaint, start, pay, card, beeps, post, captions, caseModels, fan, criteria, notDoneReplies);
    }

    private static CaseModel ReadCaseModel(ShopJson model)
    {
        var noiseReduction = model.NonNegativeNumber("noiseReductionDb");
        var slotsJson = model.Object("slots");
        var slots = new Dictionary<string, string>();
        foreach (var slot in slotsJson.Keys)
        {
            if (!slot.StartsWith(SlotPoints.Prefix, StringComparison.Ordinal))
            {
                throw new ShopDataException($"'{slotsJson.Where(slot)}' is not a slot: a slot's name starts with '{SlotPoints.Prefix}'");
            }

            slots[slot] = slotsJson.Text(slot);
        }

        slotsJson.End();
        return new CaseModel(noiseReduction, slots);
    }

    private static MachineParts ReadParts(ShopJson machine, CaseModel caseModel, string caseId, PartCatalogue catalogue, out FanModel fan)
    {
        if (machine.Has("fan"))
        {
            throw new ShopDataException("'machine.fan' is the old format: the fan belongs to the power supply, as a part in its slot ('machine.powerSupply.slots')");
        }

        var owner = new SlotOwner($"the case '{caseId}'", caseModel.Slots, catalogue);
        var fitted = new List<FittedPart>();
        var supply = ReadPowerSupply(machine.Object("powerSupply"), owner, out fan);
        fitted.Add(supply.Fitted);
        var drives = new List<HardDisk>();
        foreach (var entry in machine.Objects("drives"))
        {
            var drive = ReadDrive(entry, owner);
            drives.Add(new HardDisk((int)drive.Part.Facts[PartKinds.Megabytes]));
            fitted.Add(drive);
        }

        var cardJson = machine.Object("card");
        var kindId = cardJson.Text("kind");
        var cardKind = CardKinds.FromId(kindId)
            ?? throw new ShopDataException($"'{cardJson.Where("kind")}' names '{kindId}', which is not a card the game knows");
        var faults = new List<CardFault>();
        foreach (var id in cardJson.TextsMayBeEmpty("faults"))
        {
            faults.Add(CardFaults.FromId(id)
                ?? throw new ShopDataException($"'{cardJson.Where("faults")}' names '{id}', which is not a card fault the game knows"));
        }

        cardJson.End();
        return new MachineParts(supply.PowerSupply, drives, new Card(cardKind, faults), fitted);
    }

    // The power supply: the part it names and the case slot it goes in, and the parts in its own slots, one of which has to be its fan.
    private static (PowerSupply PowerSupply, FittedPart Fitted) ReadPowerSupply(ShopJson entry, SlotOwner caseSlots, out FanModel fan)
    {
        if (entry.Has("fan"))
        {
            throw new ShopDataException($"'{entry.Where("fan")}' is the old format: the fan is a part in the power supply's slots ('{entry.Where(SlotsKey)}'), and its own file gives its volume");
        }

        var part = ReadPartKey(entry, caseSlots.Catalogue);
        if (part.Kind != PowerSupply.KindId)
        {
            throw new ShopDataException($"{part.Id}: '{entry.Where("part")}' is a {part.Kind}, which is not a power supply the game knows");
        }

        var fitted = Fit(entry, part, entry.Text("slot"), entry.Where("slot"), caseSlots);
        var fanPart = fitted.Parts.Select(f => f.Part).FirstOrDefault(p => p.Kind == FanModel.KindId)
            ?? throw new ShopDataException($"{part.Id}: it has no fan: '{entry.Where(SlotsKey)}' must fill a slot with a fan part");
        fan = new FanModel(fanPart.Facts[PartKinds.VolumeDb]);
        return (new PowerSupply(fanPart.Id), fitted);
    }

    // One entry of the drive list: the part it names, from its own file, and the slot of the case it goes in. The old keys, kind and megabytes, are refused by name.
    private static FittedPart ReadDrive(ShopJson entry, SlotOwner caseSlots)
    {
        foreach (var oldKey in OldDriveKeys)
        {
            if (entry.Has(oldKey))
            {
                throw new ShopDataException($"'{entry.Where(oldKey)}' is the old format: a drive names its part and its slot ('part' and 'slot'), and the part's own file gives its facts");
            }
        }

        var part = ReadPartKey(entry, caseSlots.Catalogue);
        if (part.Kind != HardDisk.KindId)
        {
            throw new ShopDataException($"{part.Id}: '{entry.Where("part")}' is a {part.Kind}, which is not a drive the game knows");
        }

        return Fit(entry, part, entry.Text("slot"), entry.Where("slot"), caseSlots);
    }

    // The part an entry names under its 'part' key, found in the catalogue.
    private static Part ReadPartKey(ShopJson entry, PartCatalogue catalogue)
    {
        var found = catalogue.Find(entry.Text("part"));
        return found.IsValid ? found.Value : throw new ShopDataException($"{found.Error} (named by '{entry.Where("part")}')");
    }

    // Puts a part in a slot of its owner, the one way every part in the job is placed: the owner must have the slot, the slot must take the part and
    // nothing else may be in it; then the parts in the part's own slots are fitted the same way, the keys of its 'slots' object naming them.
    private static FittedPart Fit(ShopJson entry, Part part, string slot, string slotPath, SlotOwner owner)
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

        var inside = new List<FittedPart>();
        if (entry.Has(SlotsKey))
        {
            var own = new SlotOwner($"the part '{part.Id}'", part.Slots.ToDictionary(s => s.Point, s => s.Takes), owner.Catalogue);
            var slotsJson = entry.Object(SlotsKey);
            foreach (var key in slotsJson.Keys)
            {
                var child = slotsJson.Object(key);
                inside.Add(Fit(child, ReadPartKey(child, owner.Catalogue), key, slotsJson.Where(key), own));
            }

            slotsJson.End();
        }

        entry.End();
        return new FittedPart(part, slot, inside);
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

    private static Dictionary<string, T> ReadModels<T>(ShopJson models, Func<ShopJson, T> read)
    {
        var result = new Dictionary<string, T>();
        foreach (var id in models.Keys)
        {
            var model = models.Object(id);
            result[id] = read(model);
            model.End();
        }

        models.End();
        return result;
    }

    private static void RequireModel<T>(Dictionary<string, T> models, string id, string key, string listKey)
    {
        if (!models.ContainsKey(id))
        {
            throw new ShopDataException($"'{key}' names '{id}', which '{listKey}' does not have");
        }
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

    private static PostScript ReadPost(ShopJson post, IReadOnlyList<HardDisk> drives)
    {
        var memoryKb = post.PositiveWholeNumber("memoryKb");
        var countSeconds = post.PositiveNumber("countSeconds");
        var lineSeconds = post.PositiveNumber("lineSeconds");
        var memoryLine = post.Text("memoryLine");
        if (!memoryLine.Contains(PostScreen.KbPlaceholder, StringComparison.Ordinal))
        {
            throw new ShopDataException($"'post.memoryLine' must contain {PostScreen.KbPlaceholder}, where the count goes");
        }

        var lines = WithDriveLines(post.Texts("lines"), drives, out var diskLine);
        var prompt = post.Text("prompt");
        post.End();
        return new PostScript(memoryKb, countSeconds, lineSeconds, memoryLine, lines, prompt, diskLine);
    }

    // The one line that holds both placeholders is the disk line; it is written once for every drive in the list, in the list's order.
    // diskLine is where the first drive's line lands in the result, or null when there is no drive.
    private static List<string> WithDriveLines(IReadOnlyList<string> lines, IReadOnlyList<HardDisk> drives, out int? diskLine)
    {
        var diskLines = lines.Count(PostScreen.IsDiskLine);
        if (diskLines != 1)
        {
            throw new ShopDataException(
                $"'post.lines' must hold exactly one line with both {PostScreen.DiskPlaceholder} and {PostScreen.MegabytesPlaceholder}, where each drive goes (found {diskLines.ToString(CultureInfo.InvariantCulture)})");
        }

        diskLine = null;
        var result = new List<string>();
        foreach (var line in lines)
        {
            if (PostScreen.IsDiskLine(line))
            {
                diskLine = drives.Count > 0 ? result.Count : null;
                result.AddRange(drives.Select((drive, index) => PostScreen.DriveLine(line, index, drive)));
            }
            else
            {
                result.Add(line);
            }
        }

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
