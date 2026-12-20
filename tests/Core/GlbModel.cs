using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using PcShop.Core.Parts;

namespace PcShop.Core.Tests;

/// <summary>
/// A model's own file, read as the game's tests need it: where its named points are, how big its meshes are and what extras its
/// nodes carry. Nothing is copied from the file into a test; the test asks the file.
/// </summary>
internal sealed class GlbModel : IDisposable
{
    // In a .glb, a header comes first; the JSON chunk follows it, led by its length and its type, and then the JSON itself.
    private const int HeaderBytes = 12;
    private const int ChunkLengthBytes = 4;
    private const int ChunkTypeBytes = 4;
    private const int JsonLengthOffset = HeaderBytes;
    private const int JsonOffset = HeaderBytes + ChunkLengthBytes + ChunkTypeBytes;

    // The places of a vector's and a quaternion's numbers in a glTF array.
    private const int X = 0;
    private const int Y = 1;
    private const int Z = 2;
    private const int W = 3;
    private const int VectorSize = 3;

    private readonly JsonDocument _json;
    private readonly JsonElement _nodes;
    private readonly Dictionary<int, int> _parentOf = new();

    private GlbModel(JsonDocument json)
    {
        _json = json;
        _nodes = json.RootElement.GetProperty("nodes");
        var index = 0;
        foreach (var node in _nodes.EnumerateArray())
        {
            if (node.TryGetProperty("children", out var children))
            {
                foreach (var child in children.EnumerateArray())
                {
                    _parentOf[child.GetInt32()] = index;
                }
            }

            index++;
        }
    }

    /// <summary>The folder of the repository: the one that holds <c>project.godot</c>.</summary>
    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    /// <summary>Opens the model of a prop in its own folder, <c>assets/props/&lt;prop&gt;/model.glb</c>.</summary>
    /// <param name="prop">The prop's folder name (<c>parts-box</c>).</param>
    /// <returns>The model; the caller disposes it.</returns>
    public static GlbModel OpenProp(string prop)
    {
        var bytes = File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Game", "assets", "props", prop, "model.glb"));
        var length = (int)BitConverter.ToUInt32(bytes, JsonLengthOffset);
        return new GlbModel(JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, JsonOffset, length)));
    }

    /// <summary>Opens the model of a part in its own folder, <c>assets/parts/&lt;id&gt;/model.glb</c>.</summary>
    /// <param name="partId">The part's id (<c>base/graphics-card/vga16</c>).</param>
    /// <returns>The model; the caller disposes it.</returns>
    /// <param name="file">The model's file in the folder.</param>
    public static GlbModel OpenPart(string partId, string file = "model.glb")
    {
        var bytes = File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Game", "assets", "parts", partId.Replace(PartId.Separator, Path.DirectorySeparatorChar), file));
        var length = (int)BitConverter.ToUInt32(bytes, JsonLengthOffset);
        return new GlbModel(JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, JsonOffset, length)));
    }

    /// <summary>Opens the model in any <c>.glb</c> file, as a library's folder or a test's own file holds it.</summary>
    /// <param name="path">The file's full path.</param>
    /// <returns>The model; the caller disposes it.</returns>
    public static GlbModel OpenFile(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var length = (int)BitConverter.ToUInt32(bytes, JsonLengthOffset);
        return new GlbModel(JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, JsonOffset, length)));
    }

    /// <inheritdoc />
    public void Dispose() => _json.Dispose();

    /// <summary>The place of the node called <paramref name="name"/> in the model's own space: its transform and every parent's.</summary>
    /// <param name="name">The node's name as the file has it (for example <c>place.parts_box</c>).</param>
    /// <returns>The node's transform from the model's root.</returns>
    public Transform3D WorldTransform(string name) => WorldTransform(IndexOf(name));

    /// <summary>The places of every node whose name starts with <paramref name="prefix"/>, in file order.</summary>
    /// <param name="prefix">The start of the names (for example <c>screw.M3.</c>).</param>
    /// <returns>Each node's transform from the model's root.</returns>
    public List<Transform3D> WorldTransformsStartingWith(string prefix) =>
        Names().Select((n, i) => (n, i)).Where(p => p.n.StartsWith(prefix, StringComparison.Ordinal)).Select(p => WorldTransform(p.i)).ToList();

    /// <summary>The box that holds every mesh of the model, with the model put at <paramref name="placement"/>.</summary>
    /// <param name="placement">Where the model's root is.</param>
    /// <returns>The box.</returns>
    public Aabb MeshBounds(Transform3D placement)
    {
        Aabb? union = null;
        var index = 0;
        foreach (var node in _nodes.EnumerateArray())
        {
            if (node.TryGetProperty("mesh", out var mesh))
            {
                var box = (placement * WorldTransform(index)) * LocalBox(mesh.GetInt32());
                union = union is { } so ? so.Merge(box) : box;
            }

            index++;
        }

        return union ?? throw new InvalidOperationException("the model has no mesh");
    }

    /// <summary>The box of the one mesh of the node called <paramref name="name"/>, in the model's own space.</summary>
    /// <param name="name">The node's name.</param>
    /// <returns>The box of that node's mesh, with the node's own place and every parent's applied.</returns>
    public Aabb NodeBounds(string name)
    {
        var index = IndexOf(name);
        return _nodes[index].TryGetProperty("mesh", out var mesh)
            ? WorldTransform(index) * LocalBox(mesh.GetInt32())
            : throw new InvalidOperationException($"the node '{name}' has no mesh");
    }

    /// <summary>The extras of the node called <paramref name="name"/>, as the game's own reader takes them: numbers in lists, text as text.</summary>
    /// <param name="name">The node's name.</param>
    /// <returns>The extras by key.</returns>
    public IReadOnlyDictionary<string, object?> Extras(string name)
    {
        var result = new Dictionary<string, object?>();
        if (_nodes[IndexOf(name)].TryGetProperty("extras", out var extras))
        {
            foreach (var property in extras.EnumerateObject())
            {
                result[property.Name] = property.Value.ValueKind == JsonValueKind.Array
                    ? property.Value.EnumerateArray().Select(n => (object?)n.GetDouble()).ToList()
                    : property.Value.ToString();
            }
        }

        return result;
    }

    /// <summary>The names of every node of the model, as the file has them (dotted, as Blender names them).</summary>
    /// <returns>The names in file order.</returns>
    public List<string> NodeNames() => Names().ToList();

    /// <summary>The names of the model's named points: its nodes that hold no mesh (a point is an empty in Blender, a mesh named <c>slot_covers</c> is not one).</summary>
    /// <returns>The names in file order.</returns>
    public List<string> PointNames() => _nodes.EnumerateArray().Where(n => !n.TryGetProperty("mesh", out _)).Select(n => n.GetProperty("name").GetString() ?? string.Empty).ToList();

    /// <summary>The way the node called <paramref name="name"/> points up (+Z in Blender, +Y in Godot), in the model's own space: the second column of its place.</summary>
    /// <param name="name">The node's name.</param>
    /// <returns>A unit vector, the node's own up axis.</returns>
    public Vector3 UpAxis(string name) => WorldTransform(name).Basis.Column1.Normalized();

    /// <summary>The <c>label</c> extra of every node that has one: the names the player sees on hover.</summary>
    /// <returns>The labels in file order.</returns>
    public List<string> Labels() => Names().Where(n => Extras(n).TryGetValue("label", out var label) && label is string).Select(n => (string)Extras(n)["label"]!).ToList();

    private IEnumerable<string> Names() => _nodes.EnumerateArray().Select(n => n.GetProperty("name").GetString() ?? string.Empty);

    private int IndexOf(string name)
    {
        var index = 0;
        foreach (var candidate in Names())
        {
            if (candidate == name)
            {
                return index;
            }

            index++;
        }

        throw new InvalidOperationException($"the model has no node '{name}'");
    }

    private Transform3D WorldTransform(int index)
    {
        var transform = Local(_nodes[index]);
        while (_parentOf.TryGetValue(index, out var parent))
        {
            transform = Local(_nodes[parent]) * transform;
            index = parent;
        }

        return transform;
    }

    private static Transform3D Local(JsonElement node)
    {
        var translation = Vector(node, "translation", Vector3.Zero);
        var scale = Vector(node, "scale", Vector3.One);
        var basis = Basis.Identity;
        if (node.TryGetProperty("rotation", out var rotation))
        {
            var q = rotation.EnumerateArray().Select(n => (float)n.GetDouble()).ToArray();
            basis = new Basis(new Quaternion(q[X], q[Y], q[Z], q[W]));
        }

        return new Transform3D(basis.Scaled(scale), translation);
    }

    private static Vector3 Vector(JsonElement node, string key, Vector3 fallback)
    {
        if (!node.TryGetProperty(key, out var value))
        {
            return fallback;
        }

        var v = value.EnumerateArray().Select(n => (float)n.GetDouble()).ToArray();
        return v.Length == VectorSize ? new Vector3(v[X], v[Y], v[Z]) : fallback;
    }

    // The box of a mesh in its own space: the position accessor of its first primitive carries its least and greatest corners.
    private Aabb LocalBox(int mesh)
    {
        var root = _json.RootElement;
        var primitive = root.GetProperty("meshes")[mesh].GetProperty("primitives")[0];
        var accessor = root.GetProperty("accessors")[primitive.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
        var low = accessor.GetProperty("min").EnumerateArray().Select(n => (float)n.GetDouble()).ToArray();
        var high = accessor.GetProperty("max").EnumerateArray().Select(n => (float)n.GetDouble()).ToArray();
        var from = new Vector3(low[X], low[Y], low[Z]);
        return new Aabb(from, new Vector3(high[X], high[Y], high[Z]) - from);
    }
}
