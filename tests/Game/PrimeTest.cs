using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>
/// AC22 (decision 7): the first drag must not hitch. The one-off costs of the first pointer event (reading every
/// mesh's triangles for the ray test, and the highlight shaders' first draw) are paid while the scene loads.
/// A frame time cannot show this reliably (CI's renderer is far slower than a hitch), so the test checks the
/// causes: the tables are built before any pointer exists, the load frames end by themselves, and nothing
/// is left highlighted afterwards.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PrimeTest
{
    [TestCase]
    public async Task The_face_tables_exist_before_the_first_pointer_event()
    {
        var runner = ISceneRunner.Load(MainScene);
        var picker = PickerOf(runner);
        var meshes = Nodes.FindAll<MeshInstance3D>(BenchOf(runner).Turntable, "*").Count;
        AssertThat(meshes).IsGreater(0);
        AssertThat(picker.FacesCached).IsEqual(meshes);
        await runner.SimulateFrames(1);
        AssertThat(picker.FacesCached).IsEqual(meshes);
        runner.Dispose();
    }

    [TestCase]
    public async Task The_load_frames_end_and_leave_nothing_highlighted()
    {
        var runner = ISceneRunner.Load(MainScene);
        var picker = PickerOf(runner);
        var meshes = Nodes.FindAll<MeshInstance3D>(BenchOf(runner).Turntable, "*").ToList();
        AssertThat(picker.Primed).IsFalse();
        AssertThat(meshes.Any(m => m.MaterialOverlay is not null)).IsTrue();
        // the priming runs for a few frames of the game's own, so it ends within the slack alone
        await Wait.Until(runner, () => picker.Primed, TestTimings.Slack, "the picker's load frames to end");
        AssertThat(picker.Primed).IsTrue();
        AssertThat(meshes.Any(m => m.MaterialOverlay is not null)).IsFalse();
        AssertThat(picker.HoveredPart is null).IsTrue();
        runner.Dispose();
    }
}
