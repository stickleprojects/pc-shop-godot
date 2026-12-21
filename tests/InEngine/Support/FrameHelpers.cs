using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Config;

namespace PcShop.Tests.Support;

/// <summary>
/// What the frame suites share. They run under a real (software) renderer, <c>make frames</c>, and
/// read what was drawn: the game's frame, or the window's pixels from the screen. Nothing is compared
/// with a reference image: each check counts colours or compares regions of one run against another.
/// </summary>
public static class FrameHelpers
{
    // The bits in one colour channel of a packed colour.
    private const int BitsPerChannel = 8;

    /// <summary>The corners of a box (<see cref="Aabb.GetEndpoint"/> numbers them from 0), which is where its screen extent comes from.</summary>
    public const int BoxCorners = 8;

    /// <summary>The weight of red in how light a colour looks (ITU-R BT.709, as WCAG's relative luminance uses too).</summary>
    public const double RedWeight = 0.2126;

    /// <summary>The weight of green in how light a colour looks (ITU-R BT.709).</summary>
    public const double GreenWeight = 0.7152;

    /// <summary>The weight of blue in how light a colour looks (ITU-R BT.709).</summary>
    public const double BlueWeight = 0.0722;

    /// <summary>
    /// A frame of the scene has more colours than this, in either colour mode: the backdrop, the bench, the case and
    /// its parts each add their own, where a blank or a flat fill has one or two.
    /// </summary>
    public const int FewestSceneColours = 5;

    /// <summary>The least contrast ratio body text may have against its background (WCAG 2.x).</summary>
    public const double MinimumTextContrast = 4.5;

    /// <summary>The display server name of a headless run, which draws nothing.</summary>
    public const string HeadlessDisplay = "headless";

    /// <summary>Where comparison frames go; CI uploads this folder.</summary>
    public static readonly string ReportsDir = RepoFiles.At("reports/frames");

    /// <summary>
    /// Hides the job's panels (ticket, money, stock, bin, the bin's list): a check on how the scene looks then measures the scene, not a panel
    /// drawn over it. Checks on the panels themselves (<c>PanelsFramesTest</c>) leave them shown.
    /// </summary>
    public static void HideJobPanels(ISceneRunner runner)
    {
        var hud = BenchHelpers.HudOf(runner);
        foreach (Control panel in new Control[] { hud.Ticket, hud.Money, hud.Stock, hud.Bin, hud.BinList })
        {
            panel.Visible = false;
        }
    }

    /// <summary>
    /// Hides the monitor: its screen is a large black area of the bench, so a check that counts dark pixels of the case measures the case
    /// alone with it gone. Checks on the monitor itself (<c>MonitorFramesTest</c>) leave it shown.
    /// </summary>
    /// <param name="runner">The scene runner whose bench the monitor is on.</param>
    public static void HideMonitor(ISceneRunner runner) => BenchHelpers.BenchOf(runner).Monitor.Visible = false;

    /// <summary>The frame as the game draws it (after the colour limit).</summary>
    public static async Task<Image> Capture(ISceneRunner runner)
    {
        // a headless run never draws, so FramePostDraw would never come and the test would wait for the session timeout (0008 M1)
        if (DisplayServer.GetName() == HeadlessDisplay)
        {
            throw new InvalidOperationException("a frame cannot be captured headless: run the frame suites with `heavy make frames` (a real renderer under xvfb)");
        }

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
        var dir = ReportsDir;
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

    /// <summary>How many pixels of a rectangle (the whole of <paramref name="a"/> when none is given) differ between two frames.</summary>
    /// <param name="a">One frame.</param>
    /// <param name="b">The other frame, the same size as <paramref name="a"/>.</param>
    /// <param name="area">The rectangle compared, inside both frames.</param>
    /// <returns>The number of pixels whose colours are not the same.</returns>
    public static int Differing(Image a, Image b, Rect2I? area = null)
    {
        var rect = area ?? new Rect2I(Vector2I.Zero, a.GetSize());
        var count = 0;
        for (var y = rect.Position.Y; y < rect.End.Y; y++)
        {
            for (var x = rect.Position.X; x < rect.End.X; x++)
            {
                if (Pack(a.GetPixel(x, y)) != Pack(b.GetPixel(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>The colour packed as 0xRRGGBB.</summary>
    public static int Pack(Color c) => (c.R8 << (BitsPerChannel + BitsPerChannel)) | (c.G8 << BitsPerChannel) | c.B8;

    /// <summary>The colour a packed 0xRRGGBB stands for: the reverse of <see cref="Pack"/>.</summary>
    public static Color Unpack(int packed) =>
        Color.Color8((byte)(packed >> (BitsPerChannel + BitsPerChannel)), (byte)(packed >> BitsPerChannel), (byte)packed);

    /// <summary>True when every channel of <paramref name="c"/> is at most <see cref="Tolerances.NearBlack"/>: an outline, or a dark hole in the scene.</summary>
    public static bool IsNearBlack(Color c) =>
        c.R8 <= Tolerances.NearBlack && c.G8 <= Tolerances.NearBlack && c.B8 <= Tolerances.NearBlack;

    /// <summary>How light a pixel is, on the scale of a colour channel (the usual weighting of red, green and blue).</summary>
    public static double Luminance(Color c) => (RedWeight * c.R8) + (GreenWeight * c.G8) + (BlueWeight * c.B8);

    /// <summary>Loads the shipped palette (assets/palette/palette.gpl).</summary>
    public static Palette LoadPalette()
    {
        using var file = Godot.FileAccess.Open("res://assets/palette/palette.gpl", Godot.FileAccess.ModeFlags.Read);
        var parsed = Palette.Parse(file.GetAsText());
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException(parsed.Error);
    }

    /// <summary>The eye turned, tilted and zoomed in, inside the player's limits (the rig's own Apply is private: the view is moved here as PartPicturesTest does).</summary>
    public static async Task LookFrom(ISceneRunner runner, double turn, double tilt, int zoomSteps)
    {
        var camera = BenchHelpers.CameraOf(runner);
        var view = camera.View ?? throw new InvalidOperationException("the camera has no view");
        view.Turn(turn);
        view.Tilt(tilt);
        for (var z = 0; z < zoomSteps; z++)
        {
            view.ZoomStep(true);
        }

        typeof(PcShop.Game.Workbench.CameraRig).GetMethod("Apply", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(camera, null);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
    }

    /// <summary>
    /// Puts the eye back where <see cref="LookFrom"/> found it (the same turn, tilt and zoom steps, which stood inside the limits and so were not clamped), so one
    /// scene can be looked at from several views in turn. Each zoom step in took the distance to nine tenths, so the way back is the one division.
    /// </summary>
    public static async Task LookBack(ISceneRunner runner, double turn, double tilt, int zoomSteps)
    {
        var camera = BenchHelpers.CameraOf(runner);
        var view = camera.View ?? throw new InvalidOperationException("the camera has no view");
        view.Zoom(1 - (1 / Math.Pow(1 - PcShop.Controller.OrbitView.ZoomPerStep, zoomSteps)));
        view.Tilt(-tilt);
        view.Turn(-turn);
        typeof(PcShop.Game.Workbench.CameraRig).GetMethod("Apply", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(camera, null);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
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

    // WCAG 2.x relative luminance of an sRGB colour: the linear segment's limit and slope, the curve's offset, scale and exponent, and the flare added to both luminances.
    private const double LinearLimit = 0.03928;
    private const double LinearSlope = 12.92;
    private const double CurveOffset = 0.055;
    private const double CurveScale = 1.055;
    private const double CurveExponent = 2.4;
    private const double Flare = 0.05;

    private static double Linear(double channel) => channel <= LinearLimit ? channel / LinearSlope : Math.Pow((channel + CurveOffset) / CurveScale, CurveExponent);

    private static double Relative(Color c) => (RedWeight * Linear(c.R)) + (GreenWeight * Linear(c.G)) + (BlueWeight * Linear(c.B));

    /// <summary>The contrast ratio of two colours (WCAG 2.x).</summary>
    /// <param name="a">One colour.</param>
    /// <param name="b">The other colour.</param>
    /// <returns>The ratio, at least 1.</returns>
    public static double Contrast(Color a, Color b)
    {
        var (high, low) = (Math.Max(Relative(a), Relative(b)), Math.Min(Relative(a), Relative(b)));
        return (high + Flare) / (low + Flare);
    }

    /// <summary>
    /// How legible the text in a rectangle of the frame is: its background is the colour most of the pixels have, its ink the colour
    /// furthest in contrast from that, and the tallest glyph is the longest run of ink rows in any one column.
    /// </summary>
    /// <param name="frame">The frame.</param>
    /// <param name="area">The rectangle the text is in, inside the frame.</param>
    /// <returns>The ink's contrast with the background, and the tallest glyph in pixels.</returns>
    public static (double Contrast, int TallestGlyph) MeasureText(Image frame, Rect2I area)
    {
        var counts = new Dictionary<int, int>();
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var key = Pack(frame.GetPixel(x, y));
                counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
            }
        }

        var background = Unpack(counts.MaxBy(pair => pair.Value).Key);
        var ink = counts.Keys.Select(Unpack).MaxBy(colour => Contrast(colour, background));
        var tallest = 0;
        for (var x = area.Position.X; x < area.End.X; x++)
        {
            var rows = Enumerable.Range(area.Position.Y, area.Size.Y).Where(y => Pack(frame.GetPixel(x, y)) == Pack(ink)).ToList();
            if (rows.Count > 0)
            {
                tallest = Math.Max(tallest, rows.Max() - rows.Min() + 1);
            }
        }

        return (Contrast(ink, background), tallest);
    }

    /// <summary>The rectangle shrunk by a fraction of its size on every side.</summary>
    public static Rect2I Inset(Rect2I rect, double fraction)
    {
        var dx = (int)(rect.Size.X * fraction);
        var dy = (int)(rect.Size.Y * fraction);
        return new Rect2I(rect.Position.X + dx, rect.Position.Y + dy, Math.Max(1, rect.Size.X - dx - dx), Math.Max(1, rect.Size.Y - dy - dy));
    }
}
