using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>AC14 (R11): the tool bar sits at the top left with a screwdriver button; with the screwdriver, a screw is highlighted under the pointer and the case body is not.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ToolbarTest
{
    // Chosen, not derived: how far from the frame's edge the corner bars may start, in pixels, and the most of the
    // frame the tool bar may take up in a corner.
    private const float EdgeMargin = 32;
    private const float ToolbarMaxWidth = 320;
    private const float ToolbarMaxHeight = 120;

    private static Button ScrewdriverOf(ISceneRunner runner) => HudOf(runner).Toolbar.ScrewdriverButton;

    private static async Task MoveTo(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    [TestCase]
    public async Task The_tool_bar_is_at_the_top_left_with_a_screwdriver_button()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bar = HudOf(runner).Toolbar;
        var button = ScrewdriverOf(runner);
        AssertThat(bar.IsVisibleInTree()).IsTrue();
        AssertThat(button.IsVisibleInTree()).IsTrue();
        AssertThat(button.Text).IsEqual("Screwdriver");
        var rect = bar.GetGlobalRect();
        AssertThat(rect.Position.X).IsLess(EdgeMargin);
        AssertThat(rect.Position.Y).IsLess(EdgeMargin);
        AssertThat(rect.End.X).IsLess(ToolbarMaxWidth);
        AssertThat(rect.End.Y).IsLess(ToolbarMaxHeight);
        AssertThat(bar.State.Selected).IsEqual(Tool.Hand);
    }

    [TestCase]
    public async Task Clicking_the_screwdriver_chooses_it_and_clicking_again_puts_it_back()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bar = HudOf(runner).Toolbar;
        await Click(runner, ScrewdriverOf(runner));
        AssertThat(bar.State.Selected).IsEqual(Tool.Screwdriver);
        AssertThat(ScrewdriverOf(runner).ButtonPressed).IsTrue();
        await Click(runner, ScrewdriverOf(runner));
        AssertThat(bar.State.Selected).IsEqual(Tool.Hand);
        AssertThat(ScrewdriverOf(runner).ButtonPressed).IsFalse();
    }

    [TestCase]
    public async Task With_the_screwdriver_a_screw_is_highlighted_and_the_case_body_is_not()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await Click(runner, ScrewdriverOf(runner));
        var camera = CameraOf(runner);
        var picker = PickerOf(runner);

        // a screw, from whichever side it is on
        Vector2? onScrew = null;
        Node3D? screw = null;
        for (var turn = 0; turn < SidesOfCase && onScrew is null; turn++)
        {
            foreach (var candidate in Nodes.InGroup<Node3D>(runner.Scene(), Bench.ScrewGroup))
            {
                foreach (var centre in TriangleCentres(candidate))
                {
                    var at = camera.UnprojectPosition(centre);
                    if (!camera.IsPositionBehind(centre) && at.X > 0 && at.Y > 0 && at.X < TestFrames.Width && at.Y < TestFrames.Height
                        && !HudOf(runner).Toolbar.GetGlobalRect().Grow(ToolbarClearance).HasPoint(at)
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
                await TurnBy(runner, SideTurnDegrees);
            }
        }

        AssertThat(onScrew is not null).IsTrue();
        await MoveTo(runner, onScrew!.Value);
        AssertThat(picker.HoveredLabel).IsEqual("Screw");
        AssertThat(picker.HoveredPart is not null && (screw!.IsAncestorOf(picker.HoveredPart) || picker.HoveredPart == screw)).IsTrue();
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(picker.HoveredPart!, "*", atLeast: 0))
        {
            AssertThat(mesh.MaterialOverlay is not null).IsTrue();
        }

        // the case body: a point on its mesh where nothing named is flush with it
        var body = BenchOf(runner).CaseBody;
        Vector2? onBody = null;
        foreach (var centre in TriangleCentres(body))
        {
            var at = camera.UnprojectPosition(centre);
            if (!camera.IsPositionBehind(centre) && at.X > 0 && at.Y > 0 && at.X < TestFrames.Width && at.Y < TestFrames.Height
                && !HudOf(runner).Toolbar.GetGlobalRect().Grow(ToolbarClearance).HasPoint(at)
                && picker.PickAt(at, out var label) is null && label is null)
            {
                onBody = at;
                break;
            }
        }

        AssertThat(onBody is not null).IsTrue();
        await MoveTo(runner, onBody!.Value);
        AssertThat(picker.HoveredPart).IsNull();
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(runner.Scene(), "*", atLeast: 0))
        {
            AssertThat(mesh.MaterialOverlay).IsNull();
        }
    }

    [TestCase]
    public async Task Tray()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var tray = HudOf(runner).Tray;
        AssertThat(tray.IsVisibleInTree()).IsTrue();
        var rect = tray.GetGlobalRect();
        AssertThat(rect.End.X).IsGreater(TestFrames.Width - EdgeMargin);
        AssertThat(rect.End.Y).IsGreater(TestFrames.Height - EdgeMargin);
        AssertThat(rect.Position.X).IsGreater(TestFrames.Width * TestFrames.Middle);
        AssertThat(rect.Position.Y).IsGreater(TestFrames.Height * TestFrames.Middle);
        AssertThat(rect.End.X).IsLessEqual(TestFrames.Width);
        AssertThat(rect.End.Y).IsLessEqual(TestFrames.Height);
        AssertThat(tray.Text.Text).IsEqual("Tray: 0");

        // the count follows the screws that are out, from none to all of them
        var screws = Screws(runner);
        AssertThat(screws.Count).IsEqual(BenchPoints.ScrewsOnCase);
        var seen = new System.Collections.Generic.List<string> { tray.Text.Text };
        foreach (var screw in screws)
        {
            var view = Nodes.ScrewViewOf(screw);
            view.State.Hold(ScrewState.MaxHoldSeconds);
            view.Apply();
            var taken = screws.Count(s => Nodes.ScrewViewOf(s).State.IsOut);
            await Wait.Until(runner, () => tray.Tray.Count == taken, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the screw to land in the tray");
            seen.Add(tray.Text.Text);
        }

        AssertThat(string.Join(",", seen)).IsEqual(string.Join(",", Enumerable.Range(0, screws.Count + 1).Select(n => $"Tray: {n}")));
        // the tray has room for the card's bracket screw too, and then one more would not fit
        var bracketScrews = BenchOf(runner).BracketScrewCount + BenchOf(runner).FixingScrewCount;
        AssertThat(tray.Tray.Capacity).IsEqual(screws.Count + bracketScrews);
        for (var n = 0; n < bracketScrews; n++)
        {
            AssertThat(tray.Tray.Add()).IsTrue();
        }

        AssertThat(tray.Tray.Add()).IsFalse();
        AssertThat(tray.Text.Text).IsEqual($"Tray: {tray.Tray.Capacity}");
    }

    // Kieron, playtesting M5 (15 Dec 2026): "change the mouse icon to a screwdriver and add another button to deselect the screwdriver (perhaps an empty hand)".
    [TestCase]
    public async Task The_tool_bar_has_an_empty_hand_button_with_an_icon_that_shows_pressed_while_no_tool_is_in_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bar = HudOf(runner).Toolbar;
        AssertThat(bar.HandButton.IsVisibleInTree()).IsTrue();
        AssertThat(bar.HandButton.Text).IsEqual("Hand");
        AssertThat(bar.HandButton.TooltipText).IsEqual("Hand");
        AssertThat(bar.HandButton.Icon).IsNotNull();
        AssertThat(bar.HandButton.ButtonPressed).IsTrue();
        AssertThat(bar.ScrewdriverButton.ButtonPressed).IsFalse();
    }

    [TestCase]
    public async Task Clicking_the_hand_puts_the_screwdriver_back_and_clicking_it_again_leaves_it_pressed()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bar = HudOf(runner).Toolbar;
        await Click(runner, ScrewdriverOf(runner));
        AssertThat(bar.State.Selected).IsEqual(Tool.Screwdriver);
        AssertThat(bar.HandButton.ButtonPressed).IsFalse();
        await Click(runner, bar.HandButton);
        AssertThat(bar.State.Selected).IsEqual(Tool.Hand);
        AssertThat(bar.HandButton.ButtonPressed).IsTrue();
        AssertThat(bar.ScrewdriverButton.ButtonPressed).IsFalse();
        await Click(runner, bar.HandButton);
        AssertThat(bar.State.Selected).IsEqual(Tool.Hand);
        AssertThat(bar.HandButton.ButtonPressed).IsTrue();
    }

    [TestCase]
    public async Task The_cursor_is_a_screwdriver_with_its_tip_as_the_hot_spot_while_it_is_in_hand_and_the_arrow_otherwise()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bar = HudOf(runner).Toolbar;
        AssertThat(bar.CursorTexture).IsNull();
        await Click(runner, ScrewdriverOf(runner));
        var picture = bar.CursorTexture ?? throw new System.InvalidOperationException("the screwdriver has no cursor picture");
        var image = picture.GetImage();
        var hot = new Vector2I((int)bar.CursorHotSpot.X, (int)bar.CursorHotSpot.Y);
        AssertThat(hot.X).IsBetween(0, image.GetWidth() - 1);
        AssertThat(hot.Y).IsBetween(0, image.GetHeight() - 1);
        AssertThat(image.GetPixelv(hot).A).OverrideFailureMessage("the hot spot is not on the screwdriver").IsGreater(0f);
        await Click(runner, bar.HandButton);
        AssertThat(bar.CursorTexture).IsNull();
        await Click(runner, ScrewdriverOf(runner));
        AssertThat(bar.CursorTexture).IsNotNull();
        await Click(runner, ScrewdriverOf(runner));
        AssertThat(bar.CursorTexture).IsNull();
    }
}
