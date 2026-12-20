using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Frames;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Display;

/// <summary>
/// A frame suite run headless (`make test-game FILTER=PanelsFramesTest`) used to wait until the session timeout, because a headless run never
/// draws. Capturing there now fails at once and says how to run the frame suites. This suite runs headless only: `make frames` leaves it out.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CaptureGuardTest
{
    [TestCase]
    public async Task Capturing_a_frame_headless_fails_at_once_naming_make_frames()
    {
        AssertThat(DisplayServer.GetName()).IsEqual(FrameHelpers.HeadlessDisplay);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        InvalidOperationException? thrown = null;
        try
        {
            await FrameHelpers.Capture(runner);
        }
        catch (InvalidOperationException e)
        {
            thrown = e;
        }

        AssertThat(thrown is not null).OverrideFailureMessage("Capture did not refuse a headless run").IsTrue();
        AssertThat(thrown!.Message.Contains("make frames")).IsTrue();
    }
}
