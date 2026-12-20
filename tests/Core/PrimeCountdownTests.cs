using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class PrimeCountdownTests
{
    [Fact]
    public void A_countdown_that_has_not_begun_is_done()
    {
        var countdown = new PrimeCountdown();
        Assert.True(countdown.IsDone);
        Assert.Equal(0, countdown.Left);
    }

    [Fact]
    public void Beginning_it_leaves_the_frames_to_count()
    {
        var countdown = new PrimeCountdown();
        countdown.Begin();
        Assert.False(countdown.IsDone);
        Assert.Equal(PrimeCountdown.Frames, countdown.Left);
    }

    [Fact]
    public void Only_the_last_frame_says_the_overlay_must_come_off()
    {
        var countdown = new PrimeCountdown();
        countdown.Begin();
        for (var frame = 1; frame < PrimeCountdown.Frames; frame++)
        {
            Assert.False(countdown.Tick());
            Assert.False(countdown.IsDone);
        }

        Assert.True(countdown.Tick());
        Assert.True(countdown.IsDone);
    }

    [Fact]
    public void A_frame_after_it_is_done_changes_nothing()
    {
        var countdown = new PrimeCountdown();
        Assert.False(countdown.Tick());
        Assert.Equal(0, countdown.Left);
    }

    [Fact]
    public void Finishing_early_ends_it_at_once()
    {
        var countdown = new PrimeCountdown();
        countdown.Begin();
        countdown.Finish();
        Assert.True(countdown.IsDone);
        Assert.False(countdown.Tick());
    }
}
