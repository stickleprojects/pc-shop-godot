using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace PcShop.Core.Parts;

/// <summary>
/// The size of a part's model and where its named points are, read by hand from the committed <c>.glb</c> (no Blender, no glTF library): the box that holds
/// every mesh, from each mesh's own position accessor (its least and greatest corner) and the transforms of the nodes above it, and the place of every node
/// that holds no mesh (the slot points). Core reads no file itself: the caller hands in the bytes.
/// </summary>
public sealed class GlbBounds
{
    // A .glb starts with its magic, version and total length (12 bytes); the JSON chunk follows, led by its length and its type.
    private const uint Magic = 0x46546C67;
    private const int MagicOffset = 0;
    private const int HeaderBytes = 12;
    private const int ChunkLengthBytes = 4;
    private const int ChunkTypeBytes = 4;
    private const int JsonLengthOffset = HeaderBytes;
    private const int JsonTypeOffset = JsonLengthOffset + ChunkLengthBytes;
    private const int JsonOffset = JsonTypeOffset + ChunkTypeBytes;
    private const uint JsonType = 0x4E4F534A;

    // The places of a vector's and a quaternion's numbers in a glTF array, and how many numbers each holds.
    private const int X = 0;
    private const int Y = 1;
    private const int Z = 2;
    private const int W = 3;
    private const int VectorSize = 3;
    private const int QuaternionSize = 4;

    private readonly Dictionary<string, Transform3D> _points;
    private readonly IReadOnlyList<MeshBox> _meshes;
    private readonly HashSet<string> _names;

    private GlbBounds(Aabb box, Dictionary<string, Transform3D> points, IReadOnlyList<MeshBox> meshes, HashSet<string> names)
    {
        Box = box;
        _points = points;
        _meshes = meshes;
        _names = names;
    }

    // The box of one mesh node in the model's space, and the names of the node and of every node above it (a mesh belongs to a node when that node's name is in the chain).
    private sealed record MeshBox(Aabb Box, IReadOnlyList<string> Chain);

    /// <summary>The box that holds every mesh of the model, in the model's own space (the space a slot point places it in).</summary>
    public Aabb Box { get; }

    /// <summary>The model's size along its own axes.</summary>
    public Vector3 Size => Box.Size;

    /// <summary>The names of the model's points: its nodes that hold no mesh, as the file spells them (<c>slot.bay_525_upper</c>).</summary>
    public IEnumerable<string> PointNames => _points.Keys;

    /// <summary>The place of the point called <paramref name="name"/> in the model's own space; null when the model has none.</summary>
    public Transform3D? Point(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _points.TryGetValue(name, out var place) ? place : null;
    }

    /// <summary>True when the model has a node called <paramref name="name"/>, with a mesh or without.</summary>
    public bool HasNode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _names.Contains(name);
    }

    /// <summary>The box, in the model's own space, of the mesh of the node called <paramref name="name"/> and of every node under it; null when no mesh is there.</summary>
    public Aabb? NodeBox(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return MergeOf(_meshes.Where(mesh => mesh.Chain.Contains(name)));
    }

    /// <summary>The same model without the meshes of the nodes called <paramref name="names"/> and of every node under them: its box is that of what remains; the points stay. A name the model lacks changes nothing.</summary>
    public GlbBounds Without(IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var left = names.ToList();
        if (left.Count == 0)
        {
            return this;
        }

        var kept = _meshes.Where(mesh => !mesh.Chain.Any(left.Contains)).ToList();
        return new GlbBounds(MergeOf(kept) ?? default, _points, kept, _names);
    }

    private static Aabb? MergeOf(IEnumerable<MeshBox> meshes)
    {
        Aabb? box = null;
        foreach (var mesh in meshes)
        {
            box = box is { } so ? so.Merge(mesh.Box) : mesh.Box;
        }

        return box;
    }

    /// <summary>Reads the bounds of the model in <paramref name="glb"/>, or says why it cannot: the error starts with <paramref name="what"/>.</summary>
    /// <param name="glb">The bytes of the <c>.glb</c> file.</param>
    /// <param name="what">What the file is, for an error (the part's id).</param>
    public static ModelDataResult<GlbBounds> Read(byte[] glb, string what)
    {
        ArgumentNullException.ThrowIfNull(glb);
        ArgumentNullException.ThrowIfNull(what);
        if (glb.Length < JsonOffset || BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(MagicOffset)) != Magic)
        {
            return ModelDataResult<GlbBounds>.Fail($"{what}: not a .glb file");
        }

        var length = BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(JsonLengthOffset));
        if (BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(JsonTypeOffset)) != JsonType || length > glb.Length - JsonOffset)
        {
            return ModelDataResult<GlbBounds>.Fail($"{what}: the .glb has no complete JSON chunk");
        }

        try
        {
            using var document = JsonDocument.Parse(new ReadOnlyMemory<byte>(glb, JsonOffset, (int)length));
            return ModelDataResult<GlbBounds>.Ok(FromJson(document.RootElement));
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or InvalidCastException or FormatException or ArgumentException)
        {
            return ModelDataResult<GlbBounds>.Fail($"{what}: the model's data cannot be read: {e.Message}");
        }
    }

    private static GlbBounds FromJson(JsonElement root)
    {
        var nodes = root.GetProperty("nodes").EnumerateArray().ToList();
        var parentOf = new Dictionary<int, int>();
        for (var index = 0; index < nodes.Count; index++)
        {
            if (nodes[index].TryGetProperty("children", out var children))
            {
                foreach (var child in children.EnumerateArray())
                {
                    parentOf[child.GetInt32()] = index;
                }
            }
        }

        var meshes = new List<MeshBox>();
        var names = new HashSet<string>();
        var points = new Dictionary<string, Transform3D>();
        for (var index = 0; index < nodes.Count; index++)
        {
            names.Add(NameOf(nodes[index]));
            var place = WorldTransform(nodes, parentOf, index);
            if (!nodes[index].TryGetProperty("mesh", out var mesh))
            {
                points.TryAdd(NameOf(nodes[index]), place);
                continue;
            }

            foreach (var primitive in root.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var accessor = root.GetProperty("accessors")[primitive.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                var low = Vector(accessor.GetProperty("min"));
                meshes.Add(new MeshBox(place * new Aabb(low, Vector(accessor.GetProperty("max")) - low), ChainOf(nodes, parentOf, index)));
            }
        }

        return new GlbBounds(MergeOf(meshes) ?? throw new InvalidOperationException("the model has no mesh"), points, meshes, names);
    }

    private static string NameOf(JsonElement node) => node.GetProperty("name").GetString() ?? string.Empty;

    // The names of a node and of every node above it. The count of nodes bounds the climb, as in WorldTransform.
    private static List<string> ChainOf(List<JsonElement> nodes, Dictionary<int, int> parentOf, int index)
    {
        var chain = new List<string> { NameOf(nodes[index]) };
        while (parentOf.TryGetValue(index, out var parent) && chain.Count <= nodes.Count)
        {
            chain.Add(NameOf(nodes[parent]));
            index = parent;
        }

        return chain;
    }

    // A node's place from the model's root: its own transform after every parent's. The count of nodes bounds the climb, so a loop in the file ends in an error.
    private static Transform3D WorldTransform(List<JsonElement> nodes, Dictionary<int, int> parentOf, int index)
    {
        var transform = Local(nodes[index]);
        var climbed = 0;
        while (parentOf.TryGetValue(index, out var parent))
        {
            climbed++;
            if (climbed > nodes.Count)
            {
                throw new InvalidOperationException("the nodes are their own parents");
            }

            transform = Local(nodes[parent]) * transform;
            index = parent;
        }

        return transform;
    }

    private static Transform3D Local(JsonElement node)
    {
        if (node.TryGetProperty("matrix", out _))
        {
            throw new InvalidOperationException("a node is placed by a matrix; the model must use translation, rotation and scale");
        }

        var translation = node.TryGetProperty("translation", out var t) ? Vector(t) : Vector3.Zero;
        var scale = node.TryGetProperty("scale", out var s) ? Vector(s) : Vector3.One;
        var basis = Basis.Identity;
        if (node.TryGetProperty("rotation", out var rotation))
        {
            var q = rotation.EnumerateArray().Select(n => (float)n.GetDouble()).ToArray();
            basis = q.Length == QuaternionSize
                ? new Basis(new Quaternion(q[X], q[Y], q[Z], q[W]))
                : throw new InvalidOperationException("a rotation must hold four numbers");
        }

        return new Transform3D(basis.Scaled(scale), translation);
    }

    private static Vector3 Vector(JsonElement numbers)
    {
        var v = numbers.EnumerateArray().Select(n => (float)n.GetDouble()).ToArray();
        return v.Length == VectorSize ? new Vector3(v[X], v[Y], v[Z]) : throw new InvalidOperationException("a vector must hold three numbers");
    }
}
