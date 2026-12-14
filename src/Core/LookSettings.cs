using System;
using Godot;

namespace PcShop.Core;

/// <summary>How the post-process pass limits colour (R6): to a fixed palette, or by cutting each channel to a few levels.</summary>
public enum ColourMode
{
    /// <summary>Every colour is snapped to the nearest colour of the 256-colour palette.</summary>
    Palette,

    /// <summary>Each colour channel is cut to a fixed number of levels.</summary>
    Posterise,
}

/// <summary>The two project settings that choose the colour look: the mode and the posterise levels.</summary>
/// <param name="Mode">Which way colour is limited.</param>
/// <param name="PosteriseLevels">Levels per channel in <see cref="ColourMode.Posterise"/> mode.</param>
public sealed record LookSettings(ColourMode Mode, int PosteriseLevels)
{
    /// <summary>The project setting that selects the mode: "palette" or "posterise".</summary>
    public const string ModeSetting = "pc_shop/look/colour_mode";

    /// <summary>The project setting for the number of levels per channel in posterise mode.</summary>
    public const string LevelsSetting = "pc_shop/look/posterise_levels";

    /// <summary>The fewest levels a channel can have (black and white).</summary>
    public const int MinLevels = 2;

    /// <summary>The most levels a channel can have (one per 8-bit value).</summary>
    public const int MaxLevels = 256;

    /// <summary>The window may not be smaller than the frame at this whole multiple of it.</summary>
    public const int MinimumScale = 2;

    /// <summary>The smallest window the game allows for a frame of <paramref name="frame"/> pixels: the frame at the lowest whole multiple.</summary>
    public static Vector2I MinimumWindowSize(Vector2I frame) => frame * MinimumScale;

    /// <summary>The setting value for <paramref name="mode"/>.</summary>
    public static string ModeName(ColourMode mode) => mode switch
    {
        ColourMode.Palette => "palette",
        ColourMode.Posterise => "posterise",
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    /// <summary>Reads the two settings, refusing an unknown mode or a level count outside the range.</summary>
    public static ModelDataResult<LookSettings> Parse(string? mode, long levels)
    {
        ColourMode parsed;
        if (string.Equals(mode, ModeName(ColourMode.Palette), StringComparison.Ordinal))
        {
            parsed = ColourMode.Palette;
        }
        else if (string.Equals(mode, ModeName(ColourMode.Posterise), StringComparison.Ordinal))
        {
            parsed = ColourMode.Posterise;
        }
        else
        {
            return ModelDataResult<LookSettings>.Fail(
                $"'{ModeSetting}' must be '{ModeName(ColourMode.Palette)}' or '{ModeName(ColourMode.Posterise)}', not '{mode}'");
        }

        if (levels < MinLevels || levels > MaxLevels)
        {
            return ModelDataResult<LookSettings>.Fail(
                $"'{LevelsSetting}' must be from {MinLevels} to {MaxLevels}, not {levels}");
        }

        return ModelDataResult<LookSettings>.Ok(new LookSettings(parsed, (int)levels));
    }
}
