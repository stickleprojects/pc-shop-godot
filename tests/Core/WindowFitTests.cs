using Xunit;

namespace PcShop.Core.Tests;

public class WindowFitTests
{
    // The window opens twice as wide and high as the frame (R6): 1280x960 for 640x480.
    private const int TwiceTheFrame = 2;

    [Fact]
    public void The_smallest_window_is_the_frame_itself()
    {
        Assert.Equal(TestValues.FrameSize, WindowFit.MinimumSize(TestValues.FrameSize));
    }

    [Fact]
    public void The_window_opens_at_twice_the_frame()
    {
        Assert.Equal(TestValues.FrameSize * TwiceTheFrame, WindowFit.OpeningSize(TestValues.FrameSize));
    }
}
