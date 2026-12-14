using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;

namespace PcShop.Tests.Frames;

/// <summary>
/// What the frame suites share. They run under a real (software) renderer, <c>make frames</c>, and
/// read what was drawn: the game's frame, or the window's pixels from the screen. Nothing is compared
/// with a reference image: each check counts colours or compares regions of one run against another.
/// </summary>
internal static class FrameHelpers
{
    // The bits in one colour channel of a packed colour.
    private const int BitsPerChannel = 8;

    // The corners of a box, which is where its screen extent comes from.
    private const int BoxCorners = 8;

    // The weights of red, green and blue in how light a colour looks (ITU-R BT.709).
    private const double RedWeight = 0.2126;
    private const double GreenWeight = 0.7152;
    private const double BlueWeight = 0.0722;

    /// <summary>Where comparison frames go; CI uploads this folder.</summary>
    public const string ReportsDir = "res://reports/frames";

    /// <summary>The frame as the game draws it (after the colour limit).</summary>
    public static async Task<Image> Capture(ISceneRunner runner)
    {
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var scene = runner.Scene();
        await scene.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = scene.GetViewport().GetTexture().GetImage();
        image.Convert(Image.Format.Rgb8);
        return image;
    }

    /// <summary>Writes <paramref name="image"/> as <paramref name="name"/> in <see cref="ReportsDir"/>, where CI uploads it.</summary>
    public static void Save(Image image, string name)
    {
        var dir = ProjectSettings.GlobalizePath(ReportsDir);
        Directory.CreateDirectory(dir);
        image.SavePng(Path.Combine(dir, name));
    }

    /// <summary>Every distinct colour in a rectangle (the whole image when none is given), packed as 0xRRGGBB.</summary>
    public static HashSet<int> Colours(Image image, Rect2I? area = null)
    {
        var rect = area ?? new Rect2I(Vector2I.Zero, image.GetSize());
        var colours = new HashSet<int>();
        for (var y = rect.Position.Y; y < rect.End.Y; y++)
        {
            for (var x = rect.Position.X; x < rect.End.X; x++)
            {
                var c = image.GetPixel(x, y);
                colours.Add(Pack(c));
            }
        }

        return colours;
    }

    /// <summary>The colour packed as 0xRRGGBB.</summary>
    public static int Pack(Color c) => (c.R8 << (BitsPerChannel + BitsPerChannel)) | (c.G8 << BitsPerChannel) | c.B8;

    /// <summary>How light a pixel is, on the scale of a colour channel (the usual weighting of red, green and blue).</summary>
    public static double Luminance(Color c) => (RedWeight * c.R8) + (GreenWeight * c.G8) + (BlueWeight * c.B8);

    /// <summary>Loads the shipped palette (assets/palette/palette.gpl).</summary>
    public static Palette LoadPalette()
    {
        using var file = Godot.FileAccess.Open("res://assets/palette/palette.gpl", Godot.FileAccess.ModeFlags.Read);
        var parsed = Palette.Parse(file.GetAsText());
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException(parsed.Error);
    }

    /// <summary>The screen position of a world point, in the game's frame.</summary>
    public static Vector2 ToScreen(Camera3D camera, Vector3 world) => camera.UnprojectPosition(world);

    /// <summary>The rectangle in the frame that the box covers, clipped to the frame.</summary>
    public static Rect2I ScreenRect(Camera3D camera, Aabb box, Vector2I frame)
    {
        var low = new Vector2(float.MaxValue, float.MaxValue);
        var high = new Vector2(float.MinValue, float.MinValue);
        for (var corner = 0; corner < BoxCorners; corner++)
        {
            var p = ToScreen(camera, box.GetEndpoint(corner));
            low = new Vector2(Mathf.Min(low.X, p.X), Mathf.Min(low.Y, p.Y));
            high = new Vector2(Mathf.Max(high.X, p.X), Mathf.Max(high.Y, p.Y));
        }

        var rect = new Rect2I((int)Mathf.Floor(low.X), (int)Mathf.Floor(low.Y), (int)Mathf.Ceil(high.X - low.X), (int)Mathf.Ceil(high.Y - low.Y));
        return rect.Intersection(new Rect2I(Vector2I.Zero, frame));
    }

    /// <summary>The rectangle shrunk by a fraction of its size on every side.</summary>
    public static Rect2I Inset(Rect2I rect, double fraction)
    {
        var dx = (int)(rect.Size.X * fraction);
        var dy = (int)(rect.Size.Y * fraction);
        return new Rect2I(rect.Position.X + dx, rect.Position.Y + dy, Math.Max(1, rect.Size.X - dx - dx), Math.Max(1, rect.Size.Y - dy - dy));
    }
}
