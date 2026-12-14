using System;
using System.Collections.Generic;
using System.Globalization;

namespace PcShop.Core;

/// <summary>
/// The game's fixed colour table (assets/palette/palette.gpl, a GIMP palette file): the colours
/// the post-process pass may leave on screen in palette mode.
/// </summary>
public sealed class Palette
{
    /// <summary>The most colours a palette may hold.</summary>
    public const int MaxColours = 256;

    private readonly HashSet<int> _packed = [];

    private Palette(IReadOnlyList<(byte R, byte G, byte B)> colours)
    {
        Colours = colours;
        foreach (var (r, g, b) in colours)
        {
            _packed.Add(Pack(r, g, b));
        }
    }

    /// <summary>The colours, in file order.</summary>
    public IReadOnlyList<(byte R, byte G, byte B)> Colours { get; }

    /// <summary>Reads a GIMP palette file: lines of "R G B name"; the header and comments are skipped.</summary>
    public static ModelDataResult<Palette> Parse(string gpl)
    {
        ArgumentNullException.ThrowIfNull(gpl);
        var colours = new List<(byte, byte, byte)>();
        foreach (var raw in gpl.Split('\n'))
        {
            var parts = raw.Split([' ', '\t', '\r'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || !IsNumber(parts[0]))
            {
                continue;
            }

            if (!TryChannel(parts[0], out var r) || !TryChannel(parts[1], out var g) || !TryChannel(parts[2], out var b))
            {
                return ModelDataResult<Palette>.Fail($"palette line '{raw.Trim()}': a colour is three numbers from 0 to 255");
            }

            colours.Add((r, g, b));
        }

        if (colours.Count == 0)
        {
            return ModelDataResult<Palette>.Fail("the palette has no colours");
        }

        if (colours.Count > MaxColours)
        {
            return ModelDataResult<Palette>.Fail($"the palette has {colours.Count} colours; at most {MaxColours}");
        }

        return ModelDataResult<Palette>.Ok(new Palette(colours));
    }

    /// <summary>True when the colour is in the table.</summary>
    public bool Contains(byte r, byte g, byte b) => _packed.Contains(Pack(r, g, b));

    private static int Pack(byte r, byte g, byte b) => (r << 16) | (g << 8) | b;

    private static bool IsNumber(string text) => text.Length > 0 && text[0] is >= '0' and <= '9';

    private static bool TryChannel(string text, out byte value) =>
        byte.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
}
