using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC1, AC15a (the pixels): at 640x480 the ticket, money, stock, bin and message text is inside the frame, has glyphs at least 8 px tall and a contrast of at least 4.5:1 with its background. Measured properties only, no reference image.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PanelsFramesTest
{
    // The control's own pixels: its text must have at least the least contrast and glyphs at least the least height.
    private static void CheckText(Image frame, Control control, string what)
    {
        var rect = control.GetGlobalRect();
        AssertThat(rect.Position.X >= 0 && rect.Position.Y >= 0 && rect.End.X <= TestFrames.Width && rect.End.Y <= TestFrames.Height)
            .OverrideFailureMessage($"{what} is not inside the frame").IsTrue();
        var area = new Rect2I((int)rect.Position.X, (int)rect.Position.Y, (int)rect.Size.X, (int)rect.Size.Y);
        var text = MeasureText(frame, area);
        AssertThat(text.Contrast).OverrideFailureMessage($"{what}: contrast {text.Contrast:F2}:1 is below {MinimumTextContrast}:1").IsGreaterEqual(MinimumTextContrast);
        AssertThat(text.TallestGlyph).OverrideFailureMessage($"{what}: the tallest glyph is {text.TallestGlyph} px high, under {Tolerances.MinGlyphHeight}").IsGreaterEqual(Tolerances.MinGlyphHeight);
    }

    private static (Control Control, string What)[] PanelTexts(Hud hud) => new (Control, string)[]
    {
        (hud.Ticket.Customer, "the ticket's customer"),
        (hud.Ticket.Machine, "the ticket's machine"),
        (hud.Ticket.Complaint, "the ticket's complaint"),
        (hud.Ticket.Pay, "the ticket's pay"),
        (hud.Ticket.State, "the ticket's state"),
        (hud.Ticket.Accept, "the Accept button"),
        (hud.Money.Text, "the money"),
        (hud.Stock.Item, "the stock item"),
        (hud.Stock.Take, "the Take button"),
        (Nodes.Find<Label>(hud.Bin, "BinText"), "the bin"),
    };

    [TestCase]
    public async Task The_ticket_money_stock_and_bin_text_is_legible_at_640x480()
    {
        var runner = ISceneRunner.Load(GameScene);
        var hud = HudOf(runner);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels.png");
        foreach (var (control, what) in PanelTexts(hud))
        {
            CheckText(frame, control, what);
        }

        runner.Dispose();
    }

    [TestCase]
    public async Task The_message_line_text_is_legible_at_640x480()
    {
        using var poor = ShopDataPath.Use(ShopDataPath.PoorShop);
        var runner = ISceneRunner.Load(GameScene);
        var hud = HudOf(runner);
        await Click(runner, hud.Stock.Take);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels_message.png");
        AssertThat(hud.Message.Visible).IsTrue();
        CheckText(frame, hud.Message.Text, "the message");
        runner.Dispose();
    }

    [TestCase]
    public async Task The_accepted_bench_shows_the_monitor_beside_the_case_in_the_frame()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        var frame = await Capture(runner);
        Save(frame, "panels_accepted.png");
        var area = ScreenRect(CameraOf(runner), MeshBox(bench.Monitor), TestFrames.Size);
        AssertThat(area.Size.X).OverrideFailureMessage("the monitor is not in the frame").IsGreater(0);
        AssertThat(Colours(frame, area).Count).OverrideFailureMessage("the monitor's area is a single colour").IsGreater(1);
        runner.Dispose();
    }

    [TestCase]
    public void The_panel_font_has_a_glyph_for_the_pound_sign_the_money_is_written_with()
    {
        var runner = ISceneRunner.Load(GameScene);
        var money = HudOf(runner).Money.Text;
        AssertThat(money.GetThemeFont("font").HasChar(Wallet.Pounds(0)[0])).OverrideFailureMessage("the font has no pound sign").IsTrue();
        runner.Dispose();
    }
}
