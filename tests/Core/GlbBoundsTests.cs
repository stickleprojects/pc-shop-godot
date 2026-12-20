using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>R11: part sizes are the models' own, read from the committed <c>.glb</c> files with no Blender, and equal an independent read of each model's vertices.</summary>
public class GlbBoundsTests
{
    // A .glb: a 12-byte header, then the JSON chunk (length, type, data), then the binary chunk the vertices are in (length, type, data).
    private const int HeaderBytes = 12;
    private const int ChunkHeaderBytes = 8;
    private const int FloatBytes = 4;
    private const int PositionBytes = 3 * FloatBytes;

    // The size of a drawn model agrees with its vertices to a float's rounding.
    private const double VertexTolerance = 1e-5;

    private const string Name = "test/part/model";
    private const float Side = 0.1f;
    private const float Offset = 0.5f;
    private const float Twice = 2; // a socket is as tall as the plate again, and the lever on it as tall again
    private const float Thrice = 3;
    private const int LeverIndex = 2; // the lever is the third node
    private const float Scale = 2; // a model's scale, to see it applied to the box

    // The places of the numbers in a vector and a quaternion.
    private const int AxisX = 0;
    private const int AxisY = 1;
    private const int AxisZ = 2;
    private const int AxisW = 3;

    // The second primitive of a mesh is wider than the first by this much.
    private const float ExtraWidth = 1;
    private const float WiderBy = 1;

    private static string[] ShippedModels() =>
        Directory.GetFiles(TestParts.Shipped, "model.glb", SearchOption.AllDirectories).Select(Path.GetFullPath).ToArray();

    public static IEnumerable<object[]> Shipped() => ShippedModels().Select(path => new object[] { Path.GetRelativePath(TestParts.Shipped, path) });

    [Theory]
    [MemberData(nameof(Shipped))]
    public void The_size_of_a_shipped_model_equals_the_box_of_its_vertices(string relative)
    {
        var path = Path.Combine(TestParts.Shipped, relative);
        var bounds = GlbBounds.Read(File.ReadAllBytes(path), relative).Value;
        var (low, high) = VertexBox(File.ReadAllBytes(path));
        Assert.Equal(low.X, bounds.Box.Position.X, VertexTolerance);
        Assert.Equal(low.Y, bounds.Box.Position.Y, VertexTolerance);
        Assert.Equal(low.Z, bounds.Box.Position.Z, VertexTolerance);
        Assert.Equal(high.X, bounds.Box.End.X, VertexTolerance);
        Assert.Equal(high.Y, bounds.Box.End.Y, VertexTolerance);
        Assert.Equal(high.Z, bounds.Box.End.Z, VertexTolerance);
        Assert.Equal(bounds.Box.Size, bounds.Size);
    }

    [Fact]
    public void The_shipped_case_has_its_slot_points_where_its_file_puts_them()
    {
        var bounds = GlbBounds.Read(File.ReadAllBytes(Path.Combine(TestParts.Shipped, "base", "case", "at-desktop", "model.glb")), Name).Value;
        using var model = GlbModel.OpenPart("base/case/at-desktop");
        foreach (var point in model.NodeNames().Where(name => name.StartsWith("slot.", StringComparison.Ordinal)))
        {
            Assert.Contains(point, bounds.PointNames);
            Assert.Equal(model.WorldTransform(point).Origin.X, bounds.Point(point)!.Value.Origin.X, VertexTolerance);
            Assert.Equal(model.WorldTransform(point).Origin.Y, bounds.Point(point)!.Value.Origin.Y, VertexTolerance);
            Assert.Equal(model.WorldTransform(point).Origin.Z, bounds.Point(point)!.Value.Origin.Z, VertexTolerance);
        }
    }

    [Fact]
    public void A_part_file_with_a_size_key_is_refused_so_sizes_are_never_written_by_hand()
    {
        var found = new PartCatalogue(_ => """{ "name": "Fan", "fits": "fan", "volumeDb": 1, "size": [1, 2, 3] }""").Find("test/fan/f1");
        Assert.False(found.IsValid);
        Assert.Contains("size", found.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_box_is_that_of_every_mesh_with_every_parent_placing_it()
    {
        var bytes = BoxGlb.Make(
            new BoxNode("root", Translation: [Offset, 0, 0], Scale: [Scale, Scale, Scale], Children: [1]),
            new BoxNode("body", Min: [0, 0, 0], Max: [Side, Side, Side], Translation: [0, Offset, 0]));
        var bounds = GlbBounds.Read(bytes, Name).Value;
        Assert.Equal(new Vector3(Offset, Offset * Scale, 0), bounds.Box.Position);
        Assert.Equal(Side * Scale, bounds.Size.X, VertexTolerance);
        Assert.Equal(Side * Scale, bounds.Size.Y, VertexTolerance);
        Assert.Equal(Side * Scale, bounds.Size.Z, VertexTolerance);
    }

    [Fact]
    public void A_mesh_with_two_primitives_gives_the_box_of_both()
    {
        var json = $$"""
            { "nodes": [ { "name": "body", "mesh": 0 } ],
              "meshes": [ { "primitives": [ { "attributes": { "POSITION": 0 } }, { "attributes": { "POSITION": 1 } } ] } ],
              "accessors": [ { "min": [0, 0, 0], "max": [1, 1, 1] }, { "min": [0, 0, 0], "max": [2, 1, 1] } ] }
            """;
        Assert.Equal(new Vector3(1 + WiderBy, ExtraWidth, 1), GlbBounds.Read(BoxGlb.FromJson(json), Name).Value.Size);
    }

    // A plate with a socket standing on it (a child of the plate), and a part under the socket (a child of the socket), as a board's piece is.
    private static GlbBounds Plate() => GlbBounds.Read(
        BoxGlb.Make(
            new BoxNode("plate", Min: [0, 0, 0], Max: [Side, Side, Side], Children: [1]),
            new BoxNode("socket", Min: [0, 0, Side], Max: [Side, Side, Side * Twice], Translation: [Offset, 0, 0], Children: [LeverIndex]),
            new BoxNode("lever", Min: [0, 0, Side * Twice], Max: [Side, Side, Side * Thrice]),
            new BoxNode("slot.one", Translation: [0, 0, Side])),
        Name).Value;

    [Fact]
    public void The_box_of_a_node_is_its_meshes_and_those_under_it_placed_in_the_models_space()
    {
        var socket = Plate().NodeBox("socket")!.Value;
        Assert.Equal(new Vector3(Offset, 0, Side), socket.Position);
        Assert.Equal(Side, socket.Size.X, VertexTolerance);
        Assert.Equal(Side * Twice, socket.Size.Z, VertexTolerance);
        Assert.Equal(Side, Plate().NodeBox("lever")!.Value.Size.Z, VertexTolerance);
        Assert.Null(Plate().NodeBox("slot.one"));
        Assert.Null(Plate().NodeBox("nowhere"));
        Assert.Throws<ArgumentNullException>(() => Plate().NodeBox(null!));
    }

    [Fact]
    public void The_model_without_a_node_has_the_box_of_what_remains_and_keeps_its_points()
    {
        var plate = Plate();
        var without = plate.Without(["socket"]);
        Assert.Equal(new Vector3(Side, Side, Side), without.Size);
        Assert.Equal(Vector3.Zero, without.Box.Position);
        Assert.Equal(new Vector3(Offset + Side, Side, Side * Thrice), plate.Box.End);
        Assert.Equal(["slot.one"], without.PointNames);
        Assert.Equal(without.Size, without.Without(["socket"]).Size);
        Assert.Equal(Side, plate.Without(["lever"]).Size.Z - Side, VertexTolerance);
        Assert.Same(plate, plate.Without([]));
        Assert.Equal(plate.Size, plate.Without(["nowhere"]).Size);
        Assert.Throws<ArgumentNullException>(() => plate.Without(null!));
    }

    [Fact]
    public void A_model_knows_which_nodes_it_has_with_a_mesh_or_without()
    {
        var plate = Plate();
        Assert.True(plate.HasNode("socket"));
        Assert.True(plate.HasNode("slot.one"));
        Assert.False(plate.HasNode("nowhere"));
        Assert.Throws<ArgumentNullException>(() => plate.HasNode(null!));
    }

    [Fact]
    public void A_node_without_a_mesh_is_a_point_with_its_place()
    {
        var bytes = BoxGlb.Make(
            new BoxNode("body", Min: [0, 0, 0], Max: [Side, Side, Side]),
            new BoxNode("slot.one", Translation: [Offset, 0, 0], Rotation: TinyGlb.QuarterTurnAboutX));
        var bounds = GlbBounds.Read(bytes, Name).Value;
        Assert.Equal(["slot.one"], bounds.PointNames);
        Assert.Equal(new Vector3(Offset, 0, 0), bounds.Point("slot.one")!.Value.Origin);
        Assert.Equal(Vector3.Back, bounds.Point("slot.one")!.Value.Basis.Column1.Round());
        Assert.Null(bounds.Point("slot.two"));
        Assert.Throws<ArgumentNullException>(() => bounds.Point(null!));
    }

    [Fact]
    public void The_first_of_two_points_with_one_name_is_the_one_used()
    {
        var bytes = BoxGlb.Make(
            new BoxNode("body", Min: [0, 0, 0], Max: [Side, Side, Side]),
            new BoxNode("slot.one", Translation: [Offset, 0, 0]),
            new BoxNode("slot.one", Translation: [0, Offset, 0]));
        Assert.Equal(new Vector3(Offset, 0, 0), GlbBounds.Read(bytes, Name).Value.Point("slot.one")!.Value.Origin);
    }

    [Fact]
    public void Bytes_that_are_not_a_glb_are_refused_naming_the_file()
    {
        var good = BoxGlb.Box(Side, Side, Side);
        Assert.Equal($"{Name}: not a .glb file", GlbBounds.Read([], Name).Error);
        var badMagic = (byte[])good.Clone();
        badMagic[0] = 0;
        Assert.Equal($"{Name}: not a .glb file", GlbBounds.Read(badMagic, Name).Error);
        Assert.Equal($"{Name}: the .glb has no complete JSON chunk", GlbBounds.Read(good[..(good.Length - HeaderBytes)], Name).Error);
        var badChunk = (byte[])good.Clone();
        badChunk[HeaderBytes + FloatBytes] = 0;
        Assert.Equal($"{Name}: the .glb has no complete JSON chunk", GlbBounds.Read(badChunk, Name).Error);
    }

    [Theory]
    [InlineData("""{ "nodes": [ { "name": "a" } ], "meshes": [], "accessors": [] }""", "has no mesh")]
    [InlineData("""{ "nodes": [ { "name": "a", "matrix": [1] } ], "meshes": [], "accessors": [] }""", "matrix")]
    [InlineData("""{ "nodes": [ { "name": "a", "rotation": [0, 0, 1] } ], "meshes": [], "accessors": [] }""", "rotation")]
    [InlineData("""{ "nodes": [ { "name": "a", "translation": [0, 1] } ], "meshes": [], "accessors": [] }""", "vector")]
    [InlineData("""{ "nodes": [ { "name": "a", "children": [1] }, { "name": "b", "children": [0] } ], "meshes": [], "accessors": [] }""", "own parents")]
    [InlineData("""{ "nodes": [ { "name": "a", "mesh": 0 } ], "meshes": [ { "primitives": [ { "attributes": {} } ] } ], "accessors": [] }""", "cannot be read")]
    [InlineData("""{ "meshes": [] }""", "cannot be read")]
    [InlineData("""{ not json""", "")]
    public void A_model_that_cannot_be_read_is_refused_naming_the_file(string json, string why)
    {
        var read = GlbBounds.Read(BoxGlb.FromJson(json), Name);
        Assert.False(read.IsValid);
        Assert.StartsWith($"{Name}: ", read.Error, StringComparison.Ordinal);
        Assert.Contains(why, read.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_to_read_is_refused_loudly()
    {
        Assert.Throws<ArgumentNullException>(() => GlbBounds.Read(null!, Name));
        Assert.Throws<ArgumentNullException>(() => GlbBounds.Read([], null!));
    }

    // The independent read: the model's vertices from its binary chunk, each placed by the nodes above its mesh, the least and greatest corner of them all.
    private static (Vector3 Low, Vector3 High) VertexBox(byte[] glb)
    {
        var jsonLength = (int)BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(HeaderBytes));
        using var document = JsonDocument.Parse(new ReadOnlyMemory<byte>(glb, HeaderBytes + ChunkHeaderBytes, jsonLength));
        var binary = HeaderBytes + ChunkHeaderBytes + jsonLength + ChunkHeaderBytes;
        var root = document.RootElement;
        var nodes = root.GetProperty("nodes").EnumerateArray().ToList();
        var low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var high = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        var children = nodes.SelectMany(node => node.TryGetProperty("children", out var c) ? c.EnumerateArray().Select(n => n.GetInt32()) : []).ToHashSet();
        void Visit(int index, Transform3D parent)
        {
            var node = nodes[index];
            var place = parent * Place(node);
            if (node.TryGetProperty("mesh", out var mesh))
            {
                foreach (var primitive in root.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
                {
                    var accessor = root.GetProperty("accessors")[primitive.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                    var view = root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()];
                    var start = binary + (view.TryGetProperty("byteOffset", out var vo) ? vo.GetInt32() : 0) + (accessor.TryGetProperty("byteOffset", out var ao) ? ao.GetInt32() : 0);
                    var stride = view.TryGetProperty("byteStride", out var s) ? s.GetInt32() : PositionBytes;
                    for (var vertex = 0; vertex < accessor.GetProperty("count").GetInt32(); vertex++)
                    {
                        var at = start + (vertex * stride);
                        var point = place * new Vector3(
                            BitConverter.ToSingle(glb, at), BitConverter.ToSingle(glb, at + FloatBytes), BitConverter.ToSingle(glb, at + (AxisZ * FloatBytes)));
                        low = new Vector3(Math.Min(low.X, point.X), Math.Min(low.Y, point.Y), Math.Min(low.Z, point.Z));
                        high = new Vector3(Math.Max(high.X, point.X), Math.Max(high.Y, point.Y), Math.Max(high.Z, point.Z));
                    }
                }
            }

            if (node.TryGetProperty("children", out var below))
            {
                foreach (var child in below.EnumerateArray())
                {
                    Visit(child.GetInt32(), place);
                }
            }
        }

        for (var index = 0; index < nodes.Count; index++)
        {
            if (!children.Contains(index))
            {
                Visit(index, Transform3D.Identity);
            }
        }

        return (low, high);
    }

    private static Transform3D Place(JsonElement node)
    {
        float[] Numbers(string key) => node.GetProperty(key).EnumerateArray().Select(n => (float)n.GetDouble()).ToArray();
        Vector3 Vector(string key, Vector3 none) => node.TryGetProperty(key, out _) ? new Vector3(Numbers(key)[AxisX], Numbers(key)[AxisY], Numbers(key)[AxisZ]) : none;
        var turn = node.TryGetProperty("rotation", out _) ? Numbers("rotation") : null;
        var basis = turn is null ? Basis.Identity : new Basis(new Quaternion(turn[AxisX], turn[AxisY], turn[AxisZ], turn[AxisW]));
        return new Transform3D(basis.Scaled(Vector("scale", Vector3.One)), Vector("translation", Vector3.Zero));
    }
}
