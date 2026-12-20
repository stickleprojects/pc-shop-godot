using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace PcShop.Tests.Support;

/// <summary>
/// What the lettering on the parts box front should be, written out here on its own (not read from the tool that paints it), so a test
/// of the exported texture or of the drawn frame fails on a wrong or missing letter. Each letter is checked at a 5x7 grid of points.
/// </summary>
public static class PartsLettering
{
    /// <summary>What the plate says.</summary>
    public const string Text = "PARTS";

    /// <summary>The material, image and texture name of the plate in the model.</summary>
    public const string Name = "tex_parts_label";

    /// <summary>The mesh of the plate in the parts box model, a child of the box.</summary>
    public const string MeshName = "parts_box_label";

    /// <summary>The plate's width in texels.</summary>
    public const int Columns = 200;

    /// <summary>The plate's height in texels.</summary>
    public const int Rows = 64;

    // The letters' place on the plate, in texels: the first letter's top left corner, a letter's size, and the step from one to the next.
    private const int Left = 14;
    private const int Top = 11;
    private const int GlyphWidth = 28;
    private const int GlyphHeight = 42;
    private const int Pitch = 36;

    // From a letter's edge to the middle of the stroke along it. The grid's outer points lie there, not at the edge, where a pixel is only part ink.
    private const int Inset = 4;

    // Each letter, row by row: "#" is ink, "." is plate, and "?" is too near a stroke's edge to say.
    private static readonly string[][] Glyphs =
    {
        new[] { "####?", "#???#", "#?.?#", "####?", "#???.", "#?...", "#?..." },
        new[] { ".?#?.", ".???.", "?????", "?#?#?", "?###?", "?????", "#?.?#" },
        new[] { "####?", "#???#", "#?.?#", "####?", "#????", "#??#?", "#?.?#" },
        new[] { "#####", "??#??", ".?#?.", ".?#?.", ".?#?.", ".?#?.", ".?#?." },
        new[] { "?###?", "#????", "#???.", "?###?", ".???#", "????#", "?###?" },
    };

    /// <summary>The rectangle of the plate, in texels, that the letters fill.</summary>
    public static Rect2 Block => new(Left, Top, ((Text.Length - 1) * Pitch) + GlyphWidth, GlyphHeight);

    /// <summary>The points of the plate where the letters say what is there: the letter, the place in texels, and whether it is ink.</summary>
    /// <returns>Every point that is clearly ink or clearly plate.</returns>
    public static IEnumerable<(char Letter, Vector2 Texel, bool Ink)> Points()
    {
        for (var letter = 0; letter < Text.Length; letter++)
        {
            var glyph = Glyphs[letter];
            for (var down = 0; down < glyph.Length; down++)
            {
                for (var across = 0; across < glyph[down].Length; across++)
                {
                    if (glyph[down][across] == '?')
                    {
                        continue;
                    }

                    var x = Left + (letter * Pitch) + Inset + (across * (GlyphWidth - Inset - Inset) / (glyph[down].Length - 1f));
                    var y = Top + Inset + (down * (GlyphHeight - Inset - Inset) / (glyph.Length - 1f));
                    yield return (Text[letter], new Vector2(x, y), glyph[down][across] == '#');
                }
            }
        }
    }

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
