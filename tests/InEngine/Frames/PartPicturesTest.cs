using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// The pictures for the recognisable-parts check (0030), made by <c>tools/part_pictures.sh PART_ID OUT_DIR [CONTROL_ID]</c>: the part in place in the first job's machine, cover off,
/// the hover label and panels hidden, 640x480, from the four views of <c>tools/part_views.json</c>, the part marked with the game's own tint on its own meshes only (the edge outline
/// is off, because it also joins a neighbour). With <c>PART_PICTURES_MARK</c> it marks that control part instead, in the same views. It checks nothing: with no
/// <c>PART_PICTURES_ID</c> in the environment it ends at once, so <c>make frames</c> is not slowed by it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartPicturesTest
{
    private const string PartVariable = "PART_PICTURES_ID";
    private const string OutVariable = "PART_PICTURES_OUT";
    private const string MarkVariable = "PART_PICTURES_MARK";

    [TestCase]
    public async Task Pictures_of_the_part_in_place()
    {
        var id = System.Environment.GetEnvironmentVariable(PartVariable);
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var markId = System.Environment.GetEnvironmentVariable(MarkVariable);
        var marked = string.IsNullOrEmpty(markId) ? id : markId;
        var outDir = System.Environment.GetEnvironmentVariable(OutVariable) ?? throw new InvalidOperationException($"{OutVariable} is not set");
        Directory.CreateDirectory(outDir);
        using var data = ShopDataPath.Use("res://data/first_job.json");
        using var runner = SceneRunners.Load(MainScene);
        BenchHelpers.HudOf(runner).Visible = false;
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeCoverOff(runner);
        Nodes.Find<Outlines>(runner, "Outlines").SetVisible(false);
        var tint = PartPicker.NewTint();
        foreach (var mesh in PartPicker.OwnMeshes(Nodes.Find<Node3D>(runner, marked)))
        {
            mesh.MaterialOverlay = tint;
        }

        var mapping = new StringBuilder($"part {id}, marked part {marked}\n");
        foreach (var view in PartViewsFile.For(id))
        {
            await LookFrom(runner, view.Turn, view.Tilt, view.ZoomSteps);
            var name = $"view_{view.Number}.png";
            (await Capture(runner)).SavePng(Path.Combine(outDir, name));
            mapping.Append(MappingLine(name, view));
            await LookBack(runner, view.Turn, view.Tilt, view.ZoomSteps);
        }

        File.WriteAllText(Path.Combine(outDir, "mapping.txt"), mapping.ToString());
    }

    private static string MappingLine(string name, PartViewSpec view) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{name}: case turned {view.Turn} degrees, eye tilted up {view.Tilt} degrees, {view.ZoomSteps} zoom steps in; reason: {view.Reason}\n");
}
