using System;
using System.IO;
using System.Linq;
using System.Text;

namespace PcShop.Core.Tests;

/// <summary>Writes the smallest <c>.glb</c> that <see cref="GlbModel"/> reads: a JSON chunk of named nodes, some turned, and no mesh. A fixture's model is built here so no binary is committed for it.</summary>
internal static class TinyGlb
{
    // A .glb starts with its magic, version and total length, then the JSON chunk's length and type; the JSON is padded with spaces to a multiple of four bytes.
    private const uint Magic = 0x46546C67;
    private const uint Version = 2;
    private const uint JsonType = 0x4E4F534A;
    private const int HeaderBytes = 12;
    private const int ChunkHeaderBytes = 8;
    private const int Alignment = 4;

    /// <summary>A rotation of a quarter turn about +X (the quaternion's x, y, z, w): it turns a point's up axis from +Y to +Z.</summary>
    public static readonly double[] QuarterTurnAboutX = [Math.Sqrt(0.5), 0, 0, Math.Sqrt(0.5)];

    /// <summary>A rotation of a quarter turn about -Z: it turns a point's up axis from +Y to +X, as the power supply's fan slot is drawn.</summary>
    public static readonly double[] QuarterTurnAboutMinusZ = [0, 0, -Math.Sqrt(0.5), Math.Sqrt(0.5)];

    /// <summary>A rotation of a half turn about +X: it turns a point's up axis from +Y to -Y.</summary>
    public static readonly double[] HalfTurnAboutX = [1, 0, 0, 0];

    /// <summary>Writes a model of <paramref name="nodes"/> to <paramref name="path"/>, each a name and a rotation (null for none), with a <c>label</c> extra on the first node when <paramref name="label"/> is given.</summary>
    public static void Write(string path, string? label, params (string Name, double[]? Rotation)[] nodes)
    {
        var parts = nodes.Select((node, index) =>
        {
            var rotation = node.Rotation is null ? string.Empty : $",\"rotation\":[{string.Join(",", node.Rotation.Select(n => n.ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}]";
            var extras = index == 0 && label is not null ? $",\"extras\":{{\"label\":\"{label}\"}}" : string.Empty;
            return $"{{\"name\":\"{node.Name}\"{rotation}{extras}}}";
        });
        var json = Encoding.UTF8.GetBytes($"{{\"asset\":{{\"version\":\"2.0\"}},\"nodes\":[{string.Join(",", parts)}]}}");
        var padded = (json.Length + Alignment - 1) / Alignment * Alignment;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Magic);
        writer.Write(Version);
        writer.Write((uint)(HeaderBytes + ChunkHeaderBytes + padded));
        writer.Write((uint)padded);
        writer.Write(JsonType);
        writer.Write(json);
        writer.Write(Enumerable.Repeat((byte)' ', padded - json.Length).ToArray());
        writer.Flush();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, stream.ToArray());
    }
}
