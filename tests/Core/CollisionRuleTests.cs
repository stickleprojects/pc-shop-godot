using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC6 (R6): parts that run into each other are an error; boxes that only touch, or overlap by no more than the sit-in-slot depth, are not; the case holds what is in it.</summary>
public class CollisionRuleTests
{
    private const string ChipId = "test/chip/c1";
    private const string SinkId = "test/sink/s1";
    private const string CageId = "test/drive/cage";
    private const string Corner = "slot.corner";
    private const string SlotA = "slot.a";
    private const string SlotB = "slot.b";
    private const double Part = 0.1; // the edge of a test block
    private const double Small = 0.02; // the edge of a chip
    private const double Tiny = 0.005; // less than the card slot's sit-in depth, more than the touch allowance
    private const double Deep = 0.02; // more than the card slot's sit-in depth
    private const double LongCard = 0.3;
    private const double Near = 0.25; // a drive beside the end of the long card
    private const double Roomy = 0.5; // a drive clear of the long card
    private const double Half = 0.5;
    private const double CageDepth = 0.15; // how far a cage reaches below its slot point
    private const double CornerAt = 0.07; // inside the L-shape's box, in the corner its two arms leave empty

    private static BoxNode Point(string name, double x, double y, double z) => new(name, Translation: [x, y, z]);

    private static byte[] Block(double edge, params BoxNode[] points) => BoxGlb.Make([new BoxNode("body", Min: [0, 0, 0], Max: [edge, edge, edge]), .. points]);

    private static List<MachineProblem> Collisions(FittedPart machine, Dictionary<string, byte[]> models, MachineRules? rules = null) =>
        machine.Problems(Conditions(models, rules)).Where(problem => problem.Kind == CollisionRule.Kind).ToList();

    // A case of two slots holding a board with a card in its slot, and a drive: the card is long, and the drive stands where the test says.
    private static (FittedPart Machine, Dictionary<string, byte[]> Models) LongCardMachine(double driveX)
    {
        var card = Fitted(Plain(CardId, CardSlotType), CardSlot);
        var board = Fitted(WithSlots(BoardId, BoardSlotType, (CardSlot, CardSlotType)), SlotA, card);
        var drive = Fitted(Plain(DriveId, DriveSlotType), SlotB);
        var machine = Fitted(WithSlots(CaseId, null, (SlotA, BoardSlotType), (SlotB, DriveSlotType)), string.Empty, board, drive);
        var models = new Dictionary<string, byte[]>
        {
            [CaseId] = Block(1, Point(SlotA, 0, 0, 0), Point(SlotB, driveX, 0, Part * Half)),
            [BoardId] = Block(Part, Point(CardSlot, Small, Small, Part)),
            [CardId] = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [LongCard, Small, Small])),
            [DriveId] = Block(Part),
        };
        return (machine, models);
    }

    // A board in a case with a card in the board's slot: the card's slot is at the given depth, so it stands that much in the board, and the slot is of the given type.
    private static List<MachineProblem> CardSunkIn(double sunk, string cardSlotType)
    {
        var card = Fitted(Plain(CardId, cardSlotType), CardSlot);
        var board = Fitted(WithSlots(BoardId, BoardSlotType, (CardSlot, cardSlotType)), SlotA, card);
        var machine = Fitted(WithSlots(CaseId, null, (SlotA, BoardSlotType)), string.Empty, board);
        var models = new Dictionary<string, byte[]>
        {
            [CaseId] = Block(1, Point(SlotA, 0, 0, 0)),
            [BoardId] = Block(Part, Point(CardSlot, Small, Small, Part - sunk)),
            [CardId] = Block(Small),
        };
        return Collisions(machine, models);
    }

    [Fact]
    public void A_chip_with_a_heat_sink_stacked_into_it_is_one_error_naming_both_and_the_overlap()
    {
        var sink = Fitted(Plain(SinkId, BoardSlotType), "slot.sink");
        var chip = Fitted(WithSlots(ChipId, CardSlotType, ("slot.sink", BoardSlotType)), CardSlot, sink);
        var board = Fitted(WithSlots(BoardId, BoardSlotType, (CardSlot, CardSlotType)), SlotA, chip);
        var machine = Fitted(WithSlots(CaseId, null, (SlotA, BoardSlotType)), string.Empty, board);
        var models = new Dictionary<string, byte[]>
        {
            [CaseId] = Block(1, Point(SlotA, Part, Part, Part)),
            [BoardId] = Block(Part, Point(CardSlot, Small, Small, Part)),
            [ChipId] = Block(Small, Point("slot.sink", 0, 0, Small * Half)),
            [SinkId] = Block(Small),
        };
        var problem = Assert.Single(Collisions(machine, models));
        Assert.Equal(
            new MachineProblem(
                $"{ChipId} (in {CardSlot} of {BoardId})",
                CollisionRule.Kind,
                $"runs into {SinkId} (in slot.sink of {ChipId}): their boxes overlap by 0.020 m by 0.020 m by 0.010 m, and at most 0.001 m is allowed",
                Severity.Error),
            problem);
    }

    [Fact]
    public void A_card_that_reaches_a_drive_on_another_branch_is_an_error_and_in_a_roomier_case_it_is_not()
    {
        var (machine, models) = LongCardMachine(Near);
        var problem = Assert.Single(Collisions(machine, models));
        Assert.Equal(Severity.Error, problem.Severity);
        Assert.Equal($"{CardId} (in {CardSlot} of {BoardId})", problem.Part);
        Assert.Contains($"runs into {DriveId} (in {SlotB} of {CaseId})", problem.Message);

        (machine, models) = LongCardMachine(Roomy);
        Assert.Empty(Collisions(machine, models));
    }

    [Fact]
    public void A_second_drive_in_the_lower_bay_under_the_cage_of_the_first_is_an_error()
    {
        const double LowerBay = 0.4;
        const double UpperBay = 0.5;
        var upper = Fitted(Plain(CageId, DriveSlotType), SlotA);
        var lower = Fitted(Plain(DriveId, DriveSlotType), SlotB);
        var models = new Dictionary<string, byte[]>
        {
            [CaseId] = Block(1, Point(SlotA, UpperBay, UpperBay, UpperBay), Point(SlotB, UpperBay, UpperBay, LowerBay)),
            [CageId] = BoxGlb.Make(new BoxNode("body", Min: [0, 0, -CageDepth], Max: [Part, Part, Small])),
            [DriveId] = Block(Part),
        };
        var caseOnly = Fitted(WithSlots(CaseId, null, (SlotA, DriveSlotType), (SlotB, DriveSlotType)), string.Empty, upper);
        Assert.Empty(Collisions(caseOnly, models));
        var both = Fitted(WithSlots(CaseId, null, (SlotA, DriveSlotType), (SlotB, DriveSlotType)), string.Empty, upper, lower);
        var problem = Assert.Single(Collisions(both, models));
        Assert.Equal($"{CageId} (in {SlotA} of {CaseId})", problem.Part);
        Assert.Contains($"runs into {DriveId} (in {SlotB} of {CaseId})", problem.Message);
    }

    [Theory]
    [InlineData(0.0, false)] // touching: the card's edge on the board's top
    [InlineData(Tiny, false)] // inside the card slot's sit-in depth
    [InlineData(CardSitIn, false)] // exactly the depth
    [InlineData(Deep, true)] // deeper than the depth
    public void A_card_may_stand_in_its_slot_by_the_slot_types_sit_in_depth_and_no_more(double sunk, bool collides)
    {
        Assert.Equal(collides, CardSunkIn(sunk, CardSlotType).Count == 1);
    }

    [Fact]
    public void The_sit_in_depth_belongs_to_the_slot_type_so_a_slot_with_none_allows_only_the_touch_allowance()
    {
        Assert.Single(CardSunkIn(Tiny, BoardSlotType));
        Assert.Empty(CardSunkIn(Touch * Half, BoardSlotType));
    }

    [Fact]
    public void A_part_in_the_empty_corner_of_an_l_shaped_part_is_a_collision_because_boxes_are_compared()
    {
        var l = Fitted(Plain(BoardId, BoardSlotType), SlotA);
        var small = Fitted(Plain(CardId, BoardSlotType), SlotB);
        var machine = Fitted(WithSlots(CaseId, null, (SlotA, BoardSlotType), (SlotB, BoardSlotType)), string.Empty, l, small);
        var lShape = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [Part, Part, Small]), new BoxNode("upright", Min: [0, 0, 0], Max: [Small, Part, Part]));
        BoxNode Inside(double x) => Point(SlotB, x, Part + Small, Part + CornerAt);
        var models = new Dictionary<string, byte[]>
        {
            [CaseId] = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [1, 1, 1]), Point(SlotA, Part, Part, Part), Inside(Part + CornerAt)),
            [BoardId] = lShape,
            [CardId] = Block(Small),
        };
        Assert.Single(Collisions(machine, models));
        models[CaseId] = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [1, 1, 1]), Point(SlotA, Part, Part, Part), Inside(Roomy));
        Assert.Empty(Collisions(machine, models));
    }

    [Fact]
    public void The_case_is_not_compared_with_what_is_in_it_unless_the_rules_do_not_list_it_as_a_container()
    {
        var (machine, models) = LongCardMachine(Roomy);
        Assert.Empty(Collisions(machine, models));
        var withoutContainers = Rules(containers: string.Empty);
        Assert.NotEmpty(Collisions(machine, models, withoutContainers));
    }

    [Fact]
    public void A_part_with_no_model_is_left_out_with_what_is_in_it_and_each_pair_is_reported_once()
    {
        var (machine, models) = LongCardMachine(Near);
        models.Remove(BoardId);
        Assert.Empty(Collisions(machine, models));
        Assert.Empty(Collisions(machine, []));
        var asked = machine.Problems(Conditions(LongCardMachine(Near).Models));
        Assert.Single(asked, problem => problem.Kind == CollisionRule.Kind);
    }

    [Fact]
    public void A_part_fitted_where_its_holders_model_has_no_point_is_left_out()
    {
        var (machine, models) = LongCardMachine(Near);
        models[CaseId] = Block(1, Point(SlotA, 0, 0, 0));
        Assert.Empty(Collisions(machine, models));
    }

    [Fact]
    public void The_rule_checks_arguments()
    {
        var rule = new CollisionRule();
        var (machine, models) = LongCardMachine(Near);
        Assert.True(rule.Applies(machine));
        Assert.Throws<System.ArgumentNullException>(() => rule.Problems(null!, Conditions(models)));
        Assert.Throws<System.ArgumentNullException>(() => rule.Problems(machine, null!));
    }

    // A board of a plate and a socket on it (a piece with the card's slot), a card in the socket, and a part standing over the socket's level beside the plate (as a supply does).
    private const string SocketNode = "socket";
    private const double SocketHeight = 0.008;
    private const double PlateThickness = 0.004;
    private const double CardSeat = 0.004;
    private const int SocketIndex = 1; // the socket and the card point are the second and third nodes of the board model
    private const int CardPointIndex = 2;
    private const int BoardPlace = 1; // where the board, its piece and the card come in the placed list
    private const int PiecePlace = 2;
    private const int CardPlace = 3;
    private const double SizeTolerance = 1e-6;
    private const double Twice = 2; // the drive stands beside the socket, clear of it

    private static (FittedPart Machine, Dictionary<string, byte[]> Models) BoardWithSocket(bool withSupply, bool withPiece = true)
    {
        var socket = new PartPiece(SocketNode, "Socket", [new PartSlot(CardSlot, CardSlotType)]);
        var boardPart = WithSlots(BoardId, BoardSlotType, (CardSlot, CardSlotType)) with { PieceList = withPiece ? [socket] : null };
        var card = Fitted(Plain(CardId, CardSlotType), CardSlot);
        var board = Fitted(boardPart, SlotA, card);
        var supply = Fitted(Plain(DriveId, DriveSlotType), SlotB);
        var machine = Fitted(WithSlots(CaseId, null, (SlotA, BoardSlotType), (SlotB, DriveSlotType)), string.Empty, [board, .. withSupply ? [supply] : Array.Empty<FittedPart>()]);
        var models = new Dictionary<string, byte[]>
        {
            [CaseId] = Block(1, Point(SlotA, 0, 0, 0), Point(SlotB, Small * Twice, 0, PlateThickness)),
            // the plate, the socket on it over a small part of it, and the card's point in the socket, as the shipped board is
            [BoardId] = BoxGlb.Make(
                new BoxNode("plate", Min: [0, 0, 0], Max: [Part, Part, PlateThickness], Children: [SocketIndex, CardPointIndex]),
                new BoxNode(SocketNode, Min: [0, 0, PlateThickness], Max: [Small, Part, PlateThickness + SocketHeight]),
                Point(CardSlot, Small * Half, 0, PlateThickness + SocketHeight - CardSeat)),
            [CardId] = Block(Small),
            [DriveId] = Block(Part),
        };
        return (machine, models);
    }

    [Fact]
    public void A_board_is_its_plate_so_a_part_standing_over_the_sockets_level_is_not_run_into()
    {
        var (machine, models) = BoardWithSocket(withSupply: true);
        Assert.Empty(Collisions(machine, models));

        // the same board with its socket as part of one box is run into: that is what a piece avoids
        var (whole, _) = BoardWithSocket(withSupply: true, withPiece: false);
        Assert.Contains(Collisions(whole, models), problem => problem.Message.Contains(DriveId, StringComparison.Ordinal));
    }

    [Fact]
    public void A_card_in_a_socket_is_held_by_the_piece_and_is_named_by_it_and_a_deeper_seat_than_the_slot_type_allows_collides()
    {
        var (machine, models) = BoardWithSocket(withSupply: false);
        var placed = PlacedPart.Of(machine, Conditions(models));
        Assert.Equal([CaseId, BoardId, $"{BoardId}#{SocketNode}", CardId], placed.Select(part => part.Part.Part.Id));
        var piece = placed[PiecePlace];
        Assert.True(piece.IsPieceOf(placed[BoardPlace]));
        Assert.False(placed[BoardPlace].IsPieceOf(piece));
        Assert.Same(piece, placed[CardPlace].Holder);
        Assert.Equal($"{BoardId}#{SocketNode}", piece.Name);
        Assert.Equal($"{CardId} (in {CardSlot} of {BoardId}#{SocketNode})", placed[CardPlace].Name);
        Assert.Equal(PlateThickness, placed[BoardPlace].Box.Size.Z, SizeTolerance);
        Assert.Equal(SocketHeight, piece.Box.Size.Z, SizeTolerance);
        Assert.Empty(Collisions(machine, models));

        // the card stands in the socket's own box by the seat, within the sit-in depth, and so does not collide; a deeper seat does
        var deep = models.ToDictionary(entry => entry.Key, entry => entry.Value);
        deep[BoardId] = BoxGlb.Make(
            new BoxNode("plate", Min: [0, 0, 0], Max: [Part, Part, PlateThickness], Children: [SocketIndex, CardPointIndex]),
            new BoxNode(SocketNode, Min: [0, 0, PlateThickness], Max: [Small, Part, PlateThickness + SocketHeight]),
            Point(CardSlot, Small * Half, 0, PlateThickness + SocketHeight - Deep));
        Assert.Contains(Collisions(machine, deep), problem => problem.Message.Contains($"{BoardId}#{SocketNode}", StringComparison.Ordinal));
    }

    [Fact]
    public void The_shipped_first_job_has_no_collision_and_its_board_does_not_run_into_the_supply_or_the_disk()
    {
        var shipped = MachineConditions.Standard(
            MachineRules.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", "machine_rules.json"))).Value,
            id => GlbBounds.Read(File.ReadAllBytes(Path.Combine(TestParts.Shipped, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), "model.glb")), id).Value);
        var problems = ShopTests.Shipped().Parts.Build.Problems(shipped);
        Assert.DoesNotContain(problems, problem => problem.Severity == Severity.Error);
        Assert.Contains(PlacedPart.Of(ShopTests.Shipped().Parts.Build, shipped), part => part.Part.Part.Id == "base/motherboard/mb386#isa_slot");
    }
}
