using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// R1 (AC1): at the start view before the job is accepted, the whole parts box is inside the 640x480 picture. Everything is read
/// from the model files (where the box stands, how big it is, the case's height and the view limits), never copied into the test,
/// and the eye is the one <see cref="OrbitView.StartWide"/> gives.
/// </summary>
public class StartViewTests
{
    private const string BenchProp = "bench";
    private const string BoxProp = "parts-box";
    private const string CaseFile = "case_at_desktop"; // the case model's own root node
    private const string CasePart = "base/case/at-desktop";
    private const string CoverFile = "cover.glb";
    private const string ScrewProp = "screw";
    private const string BoxPlace = "place.parts_box";
    private const string CaseOrigin = "case_origin";
    private const string ScrewPoints = "screw.M3.";

    // The game's camera (scenes/main.tscn): a vertical field of view in degrees, and the picture's shape.
    private const double FieldOfViewDegrees = 45;
    private const double HalfTurnDegrees = 180;
    private const double Half = 0.5;

    // Chosen, not derived: how many pixels of the frame the box must leave clear of the frame's edge, so that it is not cut at a border.
    private const double EdgeMarginPixels = 4;

    private sealed record Setup(ViewLimits Limits, Aabb Box, Vector3 Target);

    // The bench as the game builds it: the case on the turntable at the bench's origin point, with the cover and the screws on it; the
    // eye looks at the middle of the height of all of them, on the turntable's axis.
    private static Setup Read()
    {
        using var bench = GlbModel.OpenProp(BenchProp);
        using var box = GlbModel.OpenProp(BoxProp);
        using var body = GlbModel.OpenPart(CasePart);
        using var cover = GlbModel.OpenPart(CasePart, CoverFile);
        using var screw = GlbModel.OpenProp(ScrewProp);
        var limits = ModelData.ParseView(body.Extras(CaseFile));
        Assert.True(limits.IsValid, limits.Error);

        var origin = bench.WorldTransform(CaseOrigin).Origin;
        var meshes = new List<Aabb> { body.MeshBounds(Transform3D.Identity), cover.MeshBounds(Transform3D.Identity) };
        meshes.AddRange(body.WorldTransformsStartingWith(ScrewPoints).Select(screw.MeshBounds));
        var target = CaseBounds.Centre(origin, meshes.Select(m => new Aabb(m.Position + origin, m.Size)));
        return new Setup(limits.Value, box.MeshBounds(bench.WorldTransform(BoxPlace)), target);
    }

    // Where a world point falls in the 640x480 picture for an eye at eye looking at target (up is the world's up), as Godot's camera puts it.
    private static (Vector2 At, bool InFront) Project(Vector3 eye, Vector3 target, Vector3 point)
    {
        var forward = (target - eye).Normalized();
        var right = forward.Cross(Vector3.Up).Normalized();
        var up = right.Cross(forward);
        var offset = point - eye;
        var depth = offset.Dot(forward);
        var tan = Math.Tan(FieldOfViewDegrees * Math.PI / HalfTurnDegrees * Half);
        var aspect = (double)TestValues.FrameSize.X / TestValues.FrameSize.Y;
        var x = offset.Dot(right) / depth / (tan * aspect);
        var y = offset.Dot(up) / depth / tan;
        var at = new Vector2((float)((x + 1) * Half * TestValues.FrameSize.X), (float)((1 - y) * Half * TestValues.FrameSize.Y));
        return (at, depth > 0);
    }

    private static IEnumerable<Vector2> Corners(Vector3 eye, Vector3 target, Aabb box)
    {
        for (var corner = 0; corner < CornersOfBox; corner++)
        {
            var (at, inFront) = Project(eye, target, box.GetEndpoint(corner));
            Assert.True(inFront, "a corner of the parts box is behind the eye");
            yield return at;
        }
    }

    // The corners of a box (Aabb.GetEndpoint numbers them from 0).
    private const int CornersOfBox = 8;

    [Fact]
    public void The_start_view_is_the_furthest_zoom_at_the_models_start_elevation()
    {
        var read = Read();
        var view = new OrbitView(read.Limits);
        view.StartWide();
        Assert.Equal(read.Limits.ZoomOut, view.Distance);
        Assert.Equal(read.Limits.ElevationStart, view.Elevation);
        Assert.Equal(0, view.Yaw);
    }

    [Fact]
    public void At_the_start_view_the_whole_parts_box_is_inside_the_640_by_480_picture()
    {
        var read = Read();
        var view = new OrbitView(read.Limits);
        view.StartWide();
        var eye = read.Target + view.EyeOffset();

        var corners = Corners(eye, read.Target, read.Box).ToList();
        var low = new Vector2(corners.Min(c => c.X), corners.Min(c => c.Y));
        var high = new Vector2(corners.Max(c => c.X), corners.Max(c => c.Y));
        Assert.True(low.X >= EdgeMarginPixels, $"the box starts at x {low.X}");
        Assert.True(low.Y >= EdgeMarginPixels, $"the box starts at y {low.Y}");
        Assert.True(high.X <= TestValues.FrameSize.X - EdgeMarginPixels, $"the box ends at x {high.X}");
        Assert.True(high.Y <= TestValues.FrameSize.Y - EdgeMarginPixels, $"the box ends at y {high.Y}");
    }

    [Fact]
    public void The_box_is_out_of_the_picture_from_the_closest_zoom_so_the_test_can_tell_the_two_apart()
    {
        // the same reading at the nearest zoom must put part of the box outside, or the check above would pass for any view
        var read = Read();
        var view = new OrbitView(read.Limits);
        view.Zoom(1 - (read.Limits.ZoomIn / read.Limits.ZoomOut));
        Assert.Equal(read.Limits.ZoomIn, view.Distance, TestValues.Precision);
        var corners = Corners(read.Target + view.EyeOffset(), read.Target, read.Box).ToList();
        Assert.Contains(corners, c => c.X < 0 || c.Y < 0 || c.X > TestValues.FrameSize.X || c.Y > TestValues.FrameSize.Y);
    }
}
