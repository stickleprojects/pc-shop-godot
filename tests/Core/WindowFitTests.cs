using Godot;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class WindowFitTests
{
    // The window opens twice as wide and high as the frame (R6): 1280x960 for 640x480.
    private const int TwiceTheFrame = 2;

    // A Windows 11 title bar and borders at 100% display scaling, as the window manager reports them, and the taskbar.
    private const int TitleBar100 = 32;
    private const int Border100 = 8;
    private const int Taskbar100 = 48;

    // The same at 125% and 150% display scaling.
    private const int TitleBar125 = 40;
    private const int Border125 = 10;
    private const int Taskbar125 = 60;
    private const int TitleBar150 = 48;
    private const int Border150 = 12;
    private const int Taskbar150 = 72;

    // Desktop sizes: the two small laptops of AC13, a Full HD one and a roomy one.
    private const int LaptopWidth = 1366;
    private const int LaptopHeight = 768;
    private const int RoomyWidth = 2560;
    private const int RoomyHeight = 1440;
    private const int OffsetRight = 1920;
    private const int OffsetDown = 120;
    private const int OffsetLeft = -2560;

    private const int BordersEachSide = 2;
    private const int HalfDivisor = 2;
    private const int WidthRatio = 4;
    private const int HeightRatio = 3;
    private const int OneStepUp = 4;

    private static readonly Vector2I Frame = TestValues.FrameSize;

    private static WindowDecorations Decorations(int titleBar, int border) =>
        new(new Vector2I(border, titleBar), new Vector2I(border * BordersEachSide, titleBar + border));

    private static Rect2I Screen(int width, int height, int taskbar, int x = 0, int y = 0) =>
        new(new Vector2I(x, y), new Vector2I(width, height - taskbar));

    private static void AssertFitsAndLargest(Rect2I usable, WindowDecorations decorations, Rect2I opened)
    {
        var allowed = WindowFit.Allow(decorations);
        var outerTopLeft = opened.Position - allowed.TopLeft;
        var outerSize = opened.Size + allowed.Total;
        Assert.True(outerTopLeft.X >= usable.Position.X && outerTopLeft.Y >= usable.Position.Y);
        Assert.True(outerTopLeft.X + outerSize.X <= usable.End.X && outerTopLeft.Y + outerSize.Y <= usable.End.Y);
        Assert.Equal(0, opened.Size.X * HeightRatio - opened.Size.Y * WidthRatio);

        var bigger = opened.Size + new Vector2I(OneStepUp, OneStepUp / WidthRatio * HeightRatio);
        var biggerOuter = bigger + allowed.Total;
        Assert.True(biggerOuter.X > usable.Size.X || biggerOuter.Y > usable.Size.Y);
    }

    [Fact]
    public void The_smallest_window_is_the_frame_itself()
    {
        Assert.Equal(Frame, WindowFit.MinimumSize(Frame));
    }

    [Fact]
    public void The_opening_size_is_twice_the_frame()
    {
        Assert.Equal(Frame * TwiceTheFrame, WindowFit.OpeningSize(Frame));
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    public void Where_there_is_room_the_window_opens_at_1280x960(int width, int height)
    {
        var decorations = Decorations(TitleBar100, Border100);
        var opened = WindowFit.Opening(Screen(width, height, Taskbar100), decorations, Frame);
        Assert.Equal(Frame * TwiceTheFrame, opened.Size);
    }

    [Fact]
    public void A_roomy_window_is_centred_with_its_title_bar_in_view()
    {
        var usable = Screen(RoomyWidth, RoomyHeight, Taskbar100);
        var decorations = Decorations(TitleBar100, Border100);
        var opened = WindowFit.Opening(usable, decorations, Frame);
        var outerWidth = opened.Size.X + decorations.Total.X;
        var outerHeight = opened.Size.Y + decorations.Total.Y;
        Assert.Equal((usable.Size.X - outerWidth) / HalfDivisor + Border100, opened.Position.X);
        Assert.Equal((usable.Size.Y - outerHeight) / HalfDivisor + TitleBar100, opened.Position.Y);
    }

    [Theory]
    [InlineData(1374, 752)]
    [InlineData(1366, 768)]
    public void On_a_small_desktop_the_window_is_the_largest_4_by_3_that_fits(int width, int height)
    {
        var usable = Screen(width, height, Taskbar100);
        var decorations = Decorations(TitleBar100, Border100);
        var opened = WindowFit.Opening(usable, decorations, Frame);
        Assert.True(opened.Size.X < Frame.X * TwiceTheFrame);
        AssertFitsAndLargest(usable, decorations, opened);
    }

    [Theory]
    [InlineData(1374, 752, TitleBar125, Border125, Taskbar125)]
    [InlineData(1366, 768, TitleBar125, Border125, Taskbar125)]
    [InlineData(1374, 752, TitleBar150, Border150, Taskbar150)]
    [InlineData(1366, 768, TitleBar150, Border150, Taskbar150)]
    public void With_display_scaling_at_125_and_150_percent_the_whole_window_fits_clear_of_the_taskbar(int width, int height, int titleBar, int border, int taskbar)
    {
        var usable = Screen(width, height, taskbar);
        var decorations = Decorations(titleBar, border);
        var opened = WindowFit.Opening(usable, decorations, Frame);
        AssertFitsAndLargest(usable, decorations, opened);
    }

    [Fact]
    public void A_screen_offset_from_the_origin_keeps_the_window_inside_its_own_usable_area()
    {
        var usable = Screen(LaptopWidth, LaptopHeight, Taskbar100, x: OffsetRight, y: OffsetDown);
        var decorations = Decorations(TitleBar100, Border100);
        var opened = WindowFit.Opening(usable, decorations, Frame);
        AssertFitsAndLargest(usable, decorations, opened);
    }

    [Fact]
    public void A_roomy_screen_offset_from_the_origin_centres_the_window_on_that_screen()
    {
        var usable = Screen(RoomyWidth, RoomyHeight, Taskbar100, x: OffsetLeft, y: 0);
        var decorations = Decorations(TitleBar100, Border100);
        var opened = WindowFit.Opening(usable, decorations, Frame);
        Assert.Equal(Frame * TwiceTheFrame, opened.Size);
        var outerWidth = opened.Size.X + decorations.Total.X;
        Assert.Equal(usable.Position.X + (usable.Size.X - outerWidth) / HalfDivisor + Border100, opened.Position.X);
    }

    [Fact]
    public void A_screen_too_small_for_the_frame_opens_at_the_frame_with_the_title_bar_in_view()
    {
        var usable = new Rect2I(new Vector2I(0, 0), new Vector2I(Frame.X - OneStepUp, Frame.Y - OneStepUp));
        var decorations = Decorations(TitleBar100, Border100);
        var opened = WindowFit.Opening(usable, decorations, Frame);
        Assert.Equal(Frame, opened.Size);
        Assert.Equal(new Vector2I(Border100, TitleBar100), opened.Position);
    }

    [Fact]
    public void With_no_title_bar_reported_the_allowance_stands_in_for_it()
    {
        var usable = Screen(LaptopWidth, LaptopHeight, Taskbar100);
        var none = new WindowDecorations(new Vector2I(0, 0), new Vector2I(0, 0));
        var opened = WindowFit.Opening(usable, none, Frame);
        var allowed = WindowFit.Allow(none);
        Assert.Equal(WindowFit.TitleBarAllowance, allowed.TopLeft.Y);
        Assert.True(opened.Position.Y >= usable.Position.Y + WindowFit.TitleBarAllowance);
        AssertFitsAndLargest(usable, none, opened);
    }

    [Fact]
    public void A_reported_title_bar_is_used_as_it_is()
    {
        var reported = Decorations(TitleBar125, Border125);
        Assert.Equal(reported, WindowFit.Allow(reported));
    }
}
