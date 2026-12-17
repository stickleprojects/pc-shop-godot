using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace PcShop.Core.Tests;

/// <summary>
/// One node of a model built for a test: a name, a place, the corners of its mesh's box when it has a mesh (a node without corners is a point, as a slot
/// point is), and its children by their position in the list.
/// </summary>
internal sealed record BoxNode(string Name, double[]? Min = null, double[]? Max = null, double[]? Translation = null, double[]? Rotation = null, double[]? Scale = null, int[]? Children = null);

/// <summary>Writes the smallest <c>.glb</c> that <see cref="GlbBounds"/> reads: a JSON chunk of nodes, meshes and the position accessors that carry each mesh's least and greatest corner, and no vertex data. A test model is built here, so no binary is committed for it.</summary>
internal static class BoxGlb
{
    // A .glb starts with its magic, version and total length, then the JSON chunk's length and type; the JSON is padded with spaces to a multiple of four bytes.
    private const uint Magic = 0x46546C67;
    private const uint Version = 2;
    private const uint JsonType = 0x4E4F534A;
    private const int HeaderBytes = 12;
    private const int ChunkHeaderBytes = 8;
    private const int Alignment = 4;

    /// <summary>The bytes of a model of <paramref name="nodes"/>.</summary>
    public static byte[] Make(params BoxNode[] nodes) => Wrap(Json(nodes.Select(Node).ToList(), nodes));

    /// <summary>The bytes of a model whose JSON is exactly <paramref name="json"/>, for a file that is wrong in some way.</summary>
    public static byte[] FromJson(string json) => Wrap(json);

    /// <summary>The distance between the slot points of <see cref="Box"/>, in metres: far more than any room a test slot has, so slots of a test part never overlap unless the test places them.</summary>
    public const double SlotSpacing = 1;

    /// <summary>A model of one box with its least corner at the origin and the sizes <paramref name="width"/>, <paramref name="reach"/> and <paramref name="length"/> along x, y and z, and the slot points <paramref name="slots"/> (each a name and a rotation, or null for none), the first at the origin and each next <see cref="SlotSpacing"/> further along x.</summary>
    public static byte[] Box(double width, double reach, double length, params (string Name, double[]? Rotation)[] slots) =>
        Make([new BoxNode("body", Min: [0, 0, 0], Max: [width, reach, length]), .. slots.Select((slot, index) => new BoxNode(slot.Name, Translation: [index * SlotSpacing, 0, 0], Rotation: slot.Rotation))]);

    private static Dictionary<string, object?> Node(BoxNode node, int index)
    {
        var result = new Dictionary<string, object?> { ["name"] = node.Name };
        if (node.Min is not null)
        {
            result["mesh"] = index;
        }

        if (node.Translation is not null)
        {
            result["translation"] = node.Translation;
        }

        if (node.Rotation is not null)
        {
            result["rotation"] = node.Rotation;
        }

        if (node.Scale is not null)
        {
            result["scale"] = node.Scale;
        }

        if (node.Children is not null)
        {
            result["children"] = node.Children;
        }

        return result;
    }

    private static string Json(List<Dictionary<string, object?>> nodes, BoxNode[] source)
    {
        var meshes = new List<object>();
        var accessors = new List<object>();
        for (var index = 0; index < source.Length; index++)
        {
            if (source[index].Min is not null)
            {
                meshes.Add(new { primitives = new[] { new { attributes = new { POSITION = accessors.Count } } } });
                accessors.Add(new { min = source[index].Min, max = source[index].Max });
            }
        }

        // A node's mesh is the number of the mesh, which counts only the nodes that have one.
        var meshIndex = 0;
        for (var index = 0; index < source.Length; index++)
        {
            if (source[index].Min is not null)
            {
                nodes[index]["mesh"] = meshIndex++;
            }
        }

        return JsonSerializer.Serialize(new { nodes, meshes, accessors });
    }

    private static byte[] Wrap(string json)
    {
        var text = Encoding.UTF8.GetBytes(json);
        var padded = text.Concat(Enumerable.Repeat((byte)' ', (Alignment - text.Length % Alignment) % Alignment)).ToArray();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Magic);
        writer.Write(Version);
        writer.Write((uint)(HeaderBytes + ChunkHeaderBytes + padded.Length));
        writer.Write((uint)padded.Length);
        writer.Write(JsonType);
        writer.Write(padded);
        writer.Flush();
        return stream.ToArray();
    }
}
