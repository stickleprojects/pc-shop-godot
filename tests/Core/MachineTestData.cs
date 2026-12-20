using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Parts;

namespace PcShop.Core.Tests;

/// <summary>The rules, parts and models the machine-check suites share: the test rules' sizes are the tests' own, chosen to be easy to tell apart, and not the shipped rules'.</summary>
internal static class MachineTestData
{
    /// <summary>The kind of slot a test drive bay takes.</summary>
    public const string DriveSlotType = "drive-test";

    /// <summary>The kind of slot a test card slot takes; its opening fixes nothing (a card's length is free).</summary>
    public const string CardSlotType = "card-test";

    /// <summary>The kind of slot the test case's board slot takes.</summary>
    public const string BoardSlotType = "board-test";

    /// <summary>The width the test drive bay's opening fixes, in metres.</summary>
    public const double BayWidth = 0.15;

    /// <summary>The standard width of a test drive, a little under the bay.</summary>
    public const double StandardWidth = 0.14;

    /// <summary>The standard depth of a test drive (the way the bay points).</summary>
    public const double StandardReach = 0.2;

    /// <summary>A drive that fits the test bay and is standard.</summary>
    public const double DriveWidth = StandardWidth;

    /// <summary>How much a test part is made bigger or smaller than a limit to be clearly over or under it.</summary>
    public const double Margin = 0.02;

    /// <summary>How far boxes may overlap in the test rules and only touch, in metres.</summary>
    public const double Touch = 0.001;

    /// <summary>A drive's size along the bay, deeper than standard.</summary>
    public const double DeepReach = StandardReach + Margin;

    /// <summary>A size no test cares about: a part's other measurements.</summary>
    public const double AnySize = 0.05;

    /// <summary>The size of the case model of <see cref="GoodModels"/>, in each direction: room for the board, the long card and the drive without any of them touching the walls or each other.</summary>
    public const double RoomyCase = 3 * CaseSize;

    /// <summary>Where the board's and the drive's slot points are in the good case, in metres from its corner.</summary>
    public const double BoardAt = 0.1;
    public const double BayAt = 0.3;

    /// <summary>A case's size in each direction, bigger than any part a test fits.</summary>
    public const double CaseSize = 0.5;

    /// <summary>The source the test rules give for their standard size.</summary>
    public const string StandardSource = "Test book, page 1";

    /// <summary>The names of the test case, board, card and drive.</summary>
    public const string CaseId = "test/case/tower";
    public const string BoardId = "test/board/main";
    public const string CardId = "test/card/vga";
    public const string DriveId = "test/drive/disk";

    /// <summary>The slot points of the test case, board and drive cage.</summary>
    public const string BaySlot = "slot.bay";
    public const string BoardSlot = "slot.board";
    public const string CardSlot = "slot.card";

    /// <summary>A rotation of a quarter turn about +X (the quaternion's x, y, z, w), as the shipped case's drive bays are placed.</summary>
    public static readonly double[] QuarterTurnAboutX = TinyGlb.QuarterTurnAboutX;

    /// <summary>A rotation of a quarter turn about -Z: it turns a slot's x axis to the part's -y.</summary>
    public static readonly double[] QuarterTurnAboutMinusZ = TinyGlb.QuarterTurnAboutMinusZ;

    /// <summary>A rotation of a quarter turn about +Y: it turns a slot's x axis to the part's -z.</summary>
    public static readonly double[] QuarterTurnAboutY = [0, System.Math.Sqrt(0.5), 0, System.Math.Sqrt(0.5)];

    /// <summary>How deep a part may sit in a test card slot, in metres: the depth a card's edge stands in its socket.</summary>
    public const double CardSitIn = 0.01;

    /// <summary>The test rules' text: a drive bay fixing a width with a standard size, and a card slot and a board slot fixing nothing.</summary>
    public static string RulesText(double bayWidth = BayWidth, double standardWidth = StandardWidth, string containers = "\"case\"", string extraTypes = "") => $$"""
        { "touchAllowance": {{Number(Touch)}}, "containers": [{{containers}}],
          "slotTypes": {
            {{extraTypes}}
            "{{BoardSlotType}}": { "opening": {} },
            "{{CardSlotType}}": { "opening": {}, "sitIn": {{Number(CardSitIn)}} },
            "{{DriveSlotType}}": {
              "opening": { "width": {{Number(bayWidth)}} },
              "standard": { "sizes": { "width": {{Number(standardWidth)}}, "reach": {{Number(StandardReach)}} }, "source": "{{StandardSource}}" }
            } } }
        """;

    /// <summary>The test rules.</summary>
    public static MachineRules Rules(double bayWidth = BayWidth, double standardWidth = StandardWidth, string containers = "\"case\"", string extraTypes = "") =>
        MachineRules.Parse(RulesText(bayWidth, standardWidth, containers, extraTypes)).Value;

    /// <summary>A part with no slots of its own.</summary>
    public static Part Plain(string id, string? fits) => new(id, id, fits, new Dictionary<string, double>(), []);

    /// <summary>A part with slots of its own, each a point and the kind of slot it takes.</summary>
    public static Part WithSlots(string id, string? fits, params (string Point, string Takes)[] slots) =>
        new(id, id, fits, new Dictionary<string, double>(), slots.Select(slot => new PartSlot(slot.Point, slot.Takes)).ToList());

    /// <summary>A part fitted in <paramref name="slot"/> of its holder, with the parts in its own slots.</summary>
    public static FittedPart Fitted(Part part, string slot, params FittedPart[] inside) => new(part, slot, inside, []);

    /// <summary>The test conditions: the models are the bytes in <paramref name="models"/> by part id, and a part with none has no model. No typical power range is recorded unless <paramref name="ranges"/> gives them.</summary>
    public static MachineConditions Conditions(IReadOnlyDictionary<string, byte[]> models, MachineRules? rules = null, TypicalPower? ranges = null) =>
        MachineConditions.Standard(rules ?? Rules(), id => models.TryGetValue(id, out var bytes) ? GlbBounds.Read(bytes, id).Value : null, ranges ?? new TypicalPower(new Dictionary<PowerRangeKey, PowerRange>()));

    /// <summary>A model that is a plain box of the given sizes along its three axes.</summary>
    public static byte[] Model(double width, double reach, double length) => BoxGlb.Box(width, reach, length);

    /// <summary>The models of a machine whose parts all fit: a big case with a board slot and a bay (turned as the shipped ones are), a board with a card slot, a card and a drive.</summary>
    public static Dictionary<string, byte[]> GoodModels() => new()
    {
        [CaseId] = BoxGlb.Make(
            new BoxNode("body", Min: [0, 0, 0], Max: [RoomyCase, RoomyCase, RoomyCase]),
            new BoxNode(BoardSlot, Translation: [BoardAt, BoardAt, BoardAt]),
            new BoxNode(BaySlot, Translation: [BayAt, BayAt, BayAt], Rotation: QuarterTurnAboutX)),
        [BoardId] = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [AnySize, AnySize, AnySize]), new BoxNode(CardSlot, Translation: [0, 0, AnySize])),
        [CardId] = Model(AnySize, AnySize, CaseSize),
        [DriveId] = Model(DriveWidth, StandardReach, AnySize),
    };

    /// <summary>The parts of the machine: a case with a board (with a card) and a drive in the bay.</summary>
    public static FittedPart Machine(Part? drive = null)
    {
        var card = Fitted(Plain(CardId, CardSlotType), CardSlot);
        var board = Fitted(WithSlots(BoardId, BoardSlotType, (CardSlot, CardSlotType)), BoardSlot, card);
        var disk = Fitted(drive ?? Plain(DriveId, DriveSlotType), BaySlot);
        return Fitted(WithSlots(CaseId, null, (BoardSlot, BoardSlotType), (BaySlot, DriveSlotType)), string.Empty, board, disk);
    }

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
}
