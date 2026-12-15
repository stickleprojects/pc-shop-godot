using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace PcShop.Tests;

/// <summary>
/// What the lettering on the parts box front should be, written out here on its own (not read from the tool that paints it), so a test
/// of the exported texture or of the drawn frame fails on a wrong or missing letter. The layout is the badge's: a one-texel border, a
/// one-texel margin, then 3x5 letters four texels apart.
/// </summary>
internal static class PartsLettering
{
    /// <summary>What the plate says.</summary>
    public const string Text = "PARTS";

    /// <summary>The material, image and texture name of the plate in the model.</summary>
    public const string Name = "tex_parts_label";

    /// <summary>The mesh of the plate in the parts box model, a child of the box.</summary>
    public const string MeshName = "parts_box_label";

    /// <summary>The texels from the plate's edge to its first letter, and from the last letter to the other edge: border and margin.</summary>
    public const int Margin = 2;

    /// <summary>Texels from one letter's left column to the next one's.</summary>
    public const int Pitch = 4;

    /// <summary>The letters' width in texels.</summary>
    public const int GlyphWidth = 3;

    /// <summary>The letters' height in texels, and the plate's height less its border and margin on both sides.</summary>
    public const int GlyphHeight = 5;

    /// <summary>The texels the plate has beyond its letters' pitch, across: the margins and the border, less the gap after the last letter.</summary>
    public const int SideExtra = 3;

    /// <summary>The plate's height in texels.</summary>
    public const int Rows = GlyphHeight + Margin + Margin;

    /// <summary>The plate's width in texels.</summary>
    public static int Columns => (Text.Length * Pitch) + SideExtra;

    // Each letter, row by row: "#" is ink.
    private static readonly string[][] Glyphs =
    {
        new[] { "##.", "#.#", "##.", "#..", "#.." },
        new[] { "###", "#.#", "###", "#.#", "#.#" },
        new[] { "##.", "#.#", "##.", "#.#", "#.#" },
        new[] { "###", ".#.", ".#.", ".#.", ".#." },
        new[] { "###", "#..", "###", "..#", "###" },
    };

    /// <summary>True when the texel at <paramref name="column"/>, <paramref name="row"/> of the plate is ink: the border or part of a letter.</summary>
    public static bool IsInk(int column, int row)
    {
        if (column == 0 || row == 0 || column == Columns - 1 || row == Rows - 1)
        {
            return true;
        }

        var letter = (column - Margin) / Pitch;
        var across = (column - Margin) % Pitch;
        var down = row - Margin;
        return column >= Margin && letter < Text.Length && across < GlyphWidth && down >= 0 && down < GlyphHeight && Glyphs[letter][down][across] == '#';
    }

    /// <summary>The texel of letter <paramref name="letter"/>'s cell (<paramref name="across"/>, <paramref name="down"/>) on the plate.</summary>
    public static Vector2I Texel(int letter, int across, int down) => new((Margin + (letter * Pitch)) + across, Margin + down);

    /// <summary>The image the .glb at <paramref name="path"/> holds under <paramref name="imageName"/>, read from the file's own data.</summary>
    /// <param name="path">A <c>res://</c> path of a .glb.</param>
    /// <param name="imageName">The image's name.</param>
    /// <returns>The decoded image.</returns>
    public static Image ReadImage(string path, string imageName)
    {
        var bytes = File.ReadAllBytes(ProjectSettings.GlobalizePath(path));
        using var json = ModelFiles.ReadJson(path);
        var root = json.RootElement;
        var image = root.GetProperty("images").EnumerateArray().First(i => i.TryGetProperty("name", out var n) && n.GetString() == imageName);
        var view = root.GetProperty("bufferViews")[image.GetProperty("bufferView").GetInt32()];
        var jsonLength = (int)BitConverter.ToUInt32(bytes, ModelFiles.GlbHeaderBytes);
        var binary = ModelFiles.GlbHeaderBytes + ModelFiles.ChunkHeaderBytes + jsonLength + ModelFiles.ChunkHeaderBytes;
        var start = binary + (view.TryGetProperty("byteOffset", out var offset) ? offset.GetInt32() : 0);
        var png = new byte[view.GetProperty("byteLength").GetInt32()];
        Array.Copy(bytes, start, png, 0, png.Length);
        var decoded = new Image();
        decoded.LoadPngFromBuffer(png);
        return decoded;
    }
}
