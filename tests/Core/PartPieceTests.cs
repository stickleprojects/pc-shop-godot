using System;
using System.IO;
using System.Linq;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC16 (R2, R6, R11): a part may hold pieces in its parent's folder; the catalogue reads them or refuses them naming the key, and a piece is a part of the tree with its own box.</summary>
public class PartPieceTests
{
    private const string BoardPartId = "test/board/main";
    private const string Piece = "socket";
    private const string Point = "slot.card";

    private static string Board(string pieces, string slots = "") =>
        $$"""{ "name": "Board", "fits": "motherboard", {{slots}} "pieces": {{pieces}} }""";

    private static string OnePiece(string removable = "false", string point = Point, string node = Piece) =>
        $$"""[{ "node": "{{node}}", "name": "Card socket", "removable": {{removable}}, "slots": [{ "point": "{{point}}", "takes": "isa" }] }]""";

    private static ModelDataResult<Part> Find(string text, bool withModel = true) =>
        new PartCatalogue(_ => text, withModel ? _ => GlbBounds.Read(Model(), BoardPartId).Value : null).Find(BoardPartId);

    private static byte[] Model() => BoxGlb.Make(
        new BoxNode("plate", Min: [0, 0, 0], Max: [Small, Small, Small], Children: [1, OtherIndex]),
        new BoxNode(Piece, Min: [0, 0, Small], Max: [Small, Small, Small * Twice]),
        new BoxNode("other"));

    private const double Small = 0.1;
    private const int OtherIndex = 2; // the third node of the model
    private const double Twice = 2; // the socket stands as tall as the plate

    [Fact]
    public void A_piece_is_read_with_its_node_name_and_slots_and_its_slots_are_the_parts_slots_too()
    {
        var part = Find(Board(OnePiece())).Value;
        var piece = Assert.Single(part.Pieces);
        Assert.Equal((Piece, "Card socket"), (piece.Node, piece.Name));
        Assert.Equal([new PartSlot(Point, "isa")], piece.Slots);
        Assert.Equal([new PartSlot(Point, "isa")], part.Slots);
        Assert.Empty(part.OwnSlots);
        Assert.Equal(piece, part.PieceHolding(Point));
        Assert.Equal([Piece], part.PieceNodes);
        Assert.Null(part.PieceHolding("slot.other"));
    }

    [Fact]
    public void A_piece_with_no_slots_key_holds_nothing_and_adds_no_slot_to_its_part()
    {
        var part = Find(Board("""[{ "node": "socket", "name": "Chip", "removable": false }]""")).Value;
        var piece = Assert.Single(part.Pieces);
        Assert.Empty(piece.Slots);
        Assert.Empty(part.Slots);
        Assert.Null(part.PieceHolding(Point));
        Assert.Equal([Piece], part.PieceNodes);
    }

    [Fact]
    public void A_piece_has_an_id_of_its_own_made_from_its_parents_and_a_kind_of_its_parents()
    {
        var part = Find(Board(OnePiece())).Value;
        var asPart = part.OfPiece(part.Pieces[0]);
        Assert.Equal($"{BoardPartId}#{Piece}", asPart.Id);
        Assert.True(asPart.IsPiece);
        Assert.False(part.IsPiece);
        Assert.Equal(part.Kind, asPart.Kind);
        Assert.Null(asPart.Fits);
        Assert.Null(asPart.Price);
        Assert.Equal("Card socket", asPart.Name);
    }

    [Fact]
    public void A_part_with_its_own_slots_and_a_piece_has_both_and_the_own_slots_leave_out_the_pieces()
    {
        var part = Find(Board(OnePiece(), "\"slots\": [{ \"point\": \"slot.board\", \"takes\": \"motherboard\" }],")).Value;
        Assert.Equal(["slot.board", Point], part.Slots.Select(slot => slot.Point));
        Assert.Equal(["slot.board"], part.OwnSlots.Select(slot => slot.Point));
    }

    [Theory]
    [InlineData("true", "'pieces[0].removable' is true, which is not supported yet")]
    [InlineData("\"no\"", "'pieces[0].removable' must be true or false")]
    public void A_piece_that_is_removable_or_has_a_wrong_flag_is_refused_naming_the_key(string removable, string expected)
    {
        var result = Find(Board(OnePiece(removable)));
        Assert.False(result.IsValid);
        Assert.StartsWith($"{BoardPartId}: ", result.Error, StringComparison.Ordinal);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_piece_without_the_removable_key_is_refused()
    {
        var result = Find(Board("""[{ "node": "socket", "name": "Socket", "slots": [{ "point": "slot.card", "takes": "isa" }] }]"""));
        Assert.Equal($"{BoardPartId}: missing 'pieces[0].removable'", result.Error);
    }

    [Fact]
    public void A_node_the_model_lacks_is_refused_and_with_no_model_to_ask_it_is_not_checked()
    {
        var result = Find(Board(OnePiece(node: "nowhere")));
        Assert.Equal($"{BoardPartId}: 'pieces[0].node' is 'nowhere', which is not a node of the part's model", result.Error);
        Assert.True(Find(Board(OnePiece(node: "nowhere")), withModel: false).IsValid);
    }

    [Fact]
    public void A_point_in_both_the_slots_and_a_piece_is_refused()
    {
        var result = Find(Board(OnePiece(), $"\"slots\": [{{ \"point\": \"{Point}\", \"takes\": \"isa\" }}],"));
        Assert.Contains($"'pieces[0].slots[0].point' names '{Point}', which 'slots' or another piece has too", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_point_in_two_pieces_a_point_twice_in_one_piece_and_a_node_twice_are_refused()
    {
        var other = """{ "node": "other", "name": "Other", "removable": false, "slots": [{ "point": "slot.card", "takes": "isa" }] }""";
        Assert.Contains("'pieces[1].slots[0].point' names 'slot.card'", Find(Board($"[{OnePiece()[1..^1]}, {other}]")).Error, StringComparison.Ordinal);
        var twice = """[{ "node": "socket", "name": "S", "removable": false, "slots": [{ "point": "slot.card", "takes": "isa" }, { "point": "slot.card", "takes": "isa" }] }]""";
        Assert.Contains("'pieces[0].slots[1].point' names 'slot.card' twice", Find(Board(twice)).Error, StringComparison.Ordinal);
        var sameNode = other.Replace("other", Piece, StringComparison.Ordinal).Replace("slot.card", "slot.two", StringComparison.Ordinal);
        var found = Find(Board($"[{OnePiece()[1..^1]}, {sameNode}]")).Error;
        Assert.Contains("'pieces[1].node' names 'socket' twice", found, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""[{ "node": "socket", "name": "S", "removable": false, "slots": [{ "point": "slot.card", "takes": "isa" }], "box": [1, 2, 3] }]""", "unknown key 'pieces[0].box'")]
    [InlineData("[]", "'pieces' must hold at least one entry")]
    [InlineData("""[{ "name": "S", "removable": false, "slots": [{ "point": "slot.card", "takes": "isa" }] }]""", "missing 'pieces[0].node'")]
    [InlineData("""[{ "node": "socket", "removable": false, "slots": [{ "point": "slot.card", "takes": "isa" }] }]""", "missing 'pieces[0].name'")]
    [InlineData("""[{ "node": "socket", "name": "S", "removable": false, "slots": [{ "point": "card", "takes": "isa" }] }]""", "'pieces[0].slots[0].point' is not a slot")]
    [InlineData("""[{ "node": "socket", "name": "S", "removable": false, "slots": [] }]""", "'pieces[0].slots' must hold at least one entry")]
    public void Every_other_mistake_in_a_piece_names_the_key(string pieces, string expected)
    {
        var result = Find(Board(pieces));
        Assert.StartsWith($"{BoardPartId}: ", result.Error, StringComparison.Ordinal);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_shipped_motherboards_sockets_are_pieces_of_its_folder_holding_its_slots_and_every_node_is_in_its_model()
    {
        var board = TestParts.Catalogue.Find("base/motherboard/mb386").Value;
        var model = GlbBounds.Read(File.ReadAllBytes(Path.Combine(TestParts.Shipped, "base", "motherboard", "mb386", "model.glb")), board.Id).Value;
        var held = board.Pieces.Where(piece => piece.Slots.Count > 0).ToDictionary(piece => piece.Node);
        Assert.Equal(["cpu_socket", "memory_sockets", "isa_slot"], board.Pieces.Where(piece => piece.Slots.Count > 0).Select(piece => piece.Node));
        Assert.Equal("ISA slot", held["isa_slot"].Name);
        Assert.Equal(Enumerable.Range(1, IsaSockets).Select(number => new PartSlot($"slot.isa.{number}", "isa")), held["isa_slot"].Slots);
        Assert.Equal(Enumerable.Range(1, MemorySockets).Select(number => new PartSlot($"slot.memory.{number}", "memory-30pin")), held["memory_sockets"].Slots);
        Assert.Equal([new PartSlot("slot.cpu", "cpu-socket")], held["cpu_socket"].Slots);
        Assert.Empty(board.OwnSlots);
        Assert.All(board.Pieces, piece => Assert.True(model.HasNode(piece.Node), piece.Node));
        Assert.All(board.Slots, slot => Assert.NotNull(model.Point(slot.Point)));
        // the board's own box is its plate: everything that stands above it is a piece of its own
        Assert.True(model.Without(board.PieceNodes).Size.Y < PlateAndSocketsLimit);
    }

    private const int IsaSockets = 6; // the row of ISA sockets on the board
    private const int MemorySockets = 4; // the row of memory sockets
    private const double PlateAndSocketsLimit = 0.005; // the plate is 4 mm thick
}
