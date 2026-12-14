using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>AC14 (R11): the tool bar sits at the top left with a screwdriver button; with the screwdriver, a screw is highlighted under the pointer and the case body is not.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ToolbarTest
{
    private static Button ScrewdriverOf(ISceneRunner runner) => HudOf(runner).Toolbar.ScrewdriverButton;

    private static async Task MoveTo(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
    }

    [TestCase]
    public async Task The_tool_bar_is_at_the_top_left_with_a_screwdriver_button()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var bar = HudOf(runner).Toolbar;
        var button = ScrewdriverOf(runner);
        AssertThat(bar.IsVisibleInTree()).IsTrue();
        AssertThat(button.IsVisibleInTree()).IsTrue();
        AssertThat(button.Text).IsEqual("Screwdriver");
        var rect = bar.GetGlobalRect();
        AssertThat(rect.Position.X).IsLess(32f);
        AssertThat(rect.Position.Y).IsLess(32f);
        AssertThat(rect.End.X).IsLess(320f);
        AssertThat(rect.End.Y).IsLess(120f);
        AssertThat(bar.State.Selected).IsEqual(Tool.None);
    }

    [TestCase]
    public async Task Clicking_the_screwdriver_chooses_it_and_clicking_again_puts_it_back()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var bar = HudOf(runner).Toolbar;
        await Click(runner, ScrewdriverOf(runner));
        AssertThat(bar.State.Selected).IsEqual(Tool.Screwdriver);
        AssertThat(ScrewdriverOf(runner).ButtonPressed).IsTrue();
        await Click(runner, ScrewdriverOf(runner));
        AssertThat(bar.State.Selected).IsEqual(Tool.None);
        AssertThat(ScrewdriverOf(runner).ButtonPressed).IsFalse();
    }

    [TestCase]
    public async Task With_the_screwdriver_a_screw_is_highlighted_and_the_case_body_is_not()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        await Click(runner, ScrewdriverOf(runner));
        var camera = CameraOf(runner);
        var picker = PickerOf(runner);

        // a screw, from whichever side it is on
        Vector2? onScrew = null;
        Node3D? screw = null;
        for (var turn = 0; turn < 4 && onScrew is null; turn++)
        {
            foreach (Node3D candidate in runner.Scene().GetTree().GetNodesInGroup(Bench.ScrewGroup))
            {
                foreach (var centre in TriangleCentres(candidate))
                {
                    var at = camera.UnprojectPosition(centre);
                    if (!camera.IsPositionBehind(centre) && at.X > 0 && at.Y > 0 && at.X < 640 && at.Y < 480
                        && !HudOf(runner).Toolbar.GetGlobalRect().Grow(8).HasPoint(at)
                        && picker.PickAt(at, out var label) is not null && label == "Screw")
                    {
                        onScrew = at;
                        screw = candidate;
                        break;
                    }
                }

                if (onScrew is not null)
                {
                    break;
                }
            }

            if (onScrew is null)
            {
                await TurnBy(runner, 90);
            }
        }

        AssertThat(onScrew is not null).IsTrue();
        await MoveTo(runner, onScrew!.Value);
        AssertThat(picker.HoveredLabel).IsEqual("Screw");
        AssertThat(picker.HoveredPart is not null && (screw!.IsAncestorOf(picker.HoveredPart) || picker.HoveredPart == screw)).IsTrue();
        foreach (var node in picker.HoveredPart!.FindChildren("*", "MeshInstance3D", true, false))
        {
            AssertThat(((MeshInstance3D)node).MaterialOverlay is not null).IsTrue();
        }

        // the case body: a point on its mesh where nothing named is flush with it
        var body = BenchOf(runner).CaseBody;
        Vector2? onBody = null;
        foreach (var centre in TriangleCentres(body))
        {
            var at = camera.UnprojectPosition(centre);
            if (!camera.IsPositionBehind(centre) && at.X > 0 && at.Y > 0 && at.X < 640 && at.Y < 480
                && !HudOf(runner).Toolbar.GetGlobalRect().Grow(8).HasPoint(at)
                && picker.PickAt(at, out var label) is null && label is null)
            {
                onBody = at;
                break;
            }
        }

        AssertThat(onBody is not null).IsTrue();
        await MoveTo(runner, onBody!.Value);
        AssertThat(picker.HoveredPart).IsNull();
        foreach (var node in runner.Scene().FindChildren("*", "MeshInstance3D", true, false))
        {
            AssertThat(((MeshInstance3D)node).MaterialOverlay).IsNull();
        }
    }

    [TestCase]
    public async Task Tray()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var tray = HudOf(runner).Tray;
        AssertThat(tray.IsVisibleInTree()).IsTrue();
        var rect = tray.GetGlobalRect();
        AssertThat(rect.End.X).IsGreater(640f - 32f);
        AssertThat(rect.End.Y).IsGreater(480f - 32f);
        AssertThat(rect.Position.X).IsGreater(320f);
        AssertThat(rect.Position.Y).IsGreater(240f);
        AssertThat(rect.End.X).IsLessEqual(640f);
        AssertThat(rect.End.Y).IsLessEqual(480f);
        AssertThat(tray.Text.Text).IsEqual("Tray: 0");

        // the count follows the screws that are out: 0 to 5 (the case has five)
        var screws = Screws(runner);
        AssertThat(screws.Count).IsEqual(5);
        var seen = new System.Collections.Generic.List<string> { tray.Text.Text };
        foreach (var screw in screws)
        {
            var view = ScrewView.Of(screw)!;
            view.State.Hold(2.0);
            view.Apply();
            await runner.AwaitMillis(600);
            seen.Add(tray.Text.Text);
            AssertThat(tray.Tray.Count).IsEqual(screws.Count(s => ScrewView.Of(s)!.State.IsOut));
        }

        AssertThat(string.Join(",", seen)).IsEqual("Tray: 0,Tray: 1,Tray: 2,Tray: 3,Tray: 4,Tray: 5");
        // a sixth would not fit
        AssertThat(tray.Tray.Add()).IsFalse();
        AssertThat(tray.Text.Text).IsEqual("Tray: 5");
    }
}
