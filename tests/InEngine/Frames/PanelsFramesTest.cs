using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Jobs;
using PcShop.Game.Display;
using PcShop.Game.Jobs;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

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
        using var runner = SceneRunners.Load(GameScene);
        var hud = HudOf(runner);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels.png");
        foreach (var (control, what) in PanelTexts(hud))
        {
            CheckText(frame, control, what);
        }

    }

    // Change 0036, definition of done (UI): the bin's list of parts is as legible as the other panels, a greyed row (dimmed, a part that fits nowhere yet) included.
    [TestCase]
    public async Task The_bin_lists_rows_are_legible_at_640x480_the_greyed_ones_too()
    {
        using var apart = ShopDataPath.Use(ShopDataPath.ApartJob);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var list = HudOf(runner).BinList;
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels_bin_list.png");
        AssertThat(list.Visible).IsTrue();
        // the main scene has the job accepted, so the ticket is at its full height: the list overlaps no other panel and stays inside the frame
        var hud = HudOf(runner);
        var rect = list.GetGlobalRect();
        AssertThat(rect.End.X <= TestFrames.Width && rect.End.Y <= TestFrames.Height).OverrideFailureMessage("the bin list is not inside the frame").IsTrue();
        foreach (var (panel, what) in new (Control, string)[] { (hud.Ticket, "the ticket"), (hud.Money, "the money"), (hud.Stock, "the stock"), (hud.Bin, "the bin") })
        {
            AssertThat(rect.Intersects(panel.GetGlobalRect())).OverrideFailureMessage($"the bin list covers {what}").IsFalse();
        }

        AssertThat(list.Greyed.Contains(true)).OverrideFailureMessage("no row is greyed, so the dimmed colour is not measured").IsTrue();
        AssertThat(list.Greyed.Contains(false)).OverrideFailureMessage("every row is greyed, so the plain colour is not measured").IsTrue();
        for (var index = 0; index < list.PartButtons.Count; index++)
        {
            CheckText(frame, list.PartButtons[index], $"the bin list's row {index} ({(list.Greyed[index] ? "greyed" : "plain")})");
        }
    }

    // A non-text contrast: the hovered bin's border against the panel's own colour, as drawn (after the colour limit), at least 3:1.
    private const double MinimumBorderContrast = 3.0;

    // Chosen, not derived: how far in from the bin's top left corner the sample of its fill is taken, clear of the border and the text.
    private const int FillInset = 4;

    [TestCase]
    public async Task The_hovered_bins_border_is_at_least_3_to_1_against_its_panel()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bin = HudOf(runner).Bin;
        runner.SimulateMouseMove(bin.GetGlobalRect().GetCenter());
        var frame = await Capture(runner);
        Save(frame, "panels_bin_hovered.png");
        AssertThat(bin.Highlighted).IsTrue();
        AssertThat(Contrast(bin.BorderColour, bin.FillColour)).OverrideFailureMessage("the border's colour is too near the fill's").IsGreaterEqual(MinimumBorderContrast);
        var rect = bin.GetGlobalRect();
        var border = frame.GetPixel((int)rect.Position.X, (int)rect.GetCenter().Y);
        var fill = frame.GetPixel((int)rect.Position.X + FillInset, (int)rect.Position.Y + FillInset);
        AssertThat(Contrast(border, fill)).OverrideFailureMessage("the drawn border is too near the drawn fill").IsGreaterEqual(MinimumBorderContrast);
    }

    [TestCase]
    public async Task The_message_line_text_is_legible_at_640x480()
    {
        using var poor = ShopDataPath.Use(ShopDataPath.PoorShop);
        using var runner = SceneRunners.Load(GameScene);
        var hud = HudOf(runner);
        await Click(runner, hud.Stock.Take);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels_message.png");
        AssertThat(hud.Message.Visible).IsTrue();
        CheckText(frame, hud.Message.Text, "the message");
    }

    [TestCase]
    public async Task The_accepted_bench_shows_the_monitor_beside_the_case_in_the_frame()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var frame = await Capture(runner);
        Save(frame, "panels_accepted.png");
        var area = ScreenRect(CameraOf(runner), MeshBox(bench.Monitor), TestFrames.Size);
        AssertThat(area.Size.X).OverrideFailureMessage("the monitor is not in the frame").IsGreater(0);
        AssertThat(Colours(frame, area).Count).OverrideFailureMessage("the monitor's area is a single colour").IsGreater(1);
    }

    // Kieron, 16 Dec 2026: one press of Hand back with nothing right must show that every check works.
    [TestCase]
    public async Task Handing_back_with_nothing_right_crosses_every_criterion_on_the_ticket()
    {
        using var runner = SceneRunners.Load(MainScene);
        var ticket = HudOf(runner).Ticket;
        AssertThat(ticket.Marks.All(mark => mark.Mark == CriterionMark.NotChecked)).OverrideFailureMessage("a criterion is marked before any hand back").IsTrue();
        await CardHelpers.TakeCoverOff(runner);
        await CardHelpers.UndoBracketScrew(runner);
        await Click(runner, ticket.HandBack);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels_all_crossed.png");
        AssertThat(ticket.Marks.Count).IsEqual(BenchOf(runner).Shop.Data.Criteria.Count);
        AssertThat(ticket.Marks.All(mark => mark.Mark == CriterionMark.NotMet)).OverrideFailureMessage("a criterion is not crossed").IsTrue();
        AssertTicketClear(runner, frame, "the crossed ticket");
        AssertMarksDrawn(frame, ticket, CriterionMark.NotMet);
    }

    // Chosen, not derived: how many times stronger a mark's own colour channel must be than the other one to count as red or as green.
    private const float ChannelLead = 1.5f;

    // Chosen, not derived: the fewest pixels of its colour that make a mark a drawn tick or cross and not a stray dot.
    private const int FewestMarkPixels = 8;

    // Every mark on the ticket is really drawn in its colour: a tick in green, a cross in red.
    private static void AssertMarksDrawn(Image frame, TicketPanel ticket, CriterionMark drawn)
    {
        foreach (var mark in ticket.Marks)
        {
            var rect = mark.GetGlobalRect();
            var pixels = 0;
            for (var y = (int)rect.Position.Y; y < (int)rect.End.Y; y++)
            {
                for (var x = (int)rect.Position.X; x < (int)rect.End.X; x++)
                {
                    var colour = frame.GetPixel(x, y);
                    var (own, other) = drawn == CriterionMark.Met ? (colour.G, colour.R) : (colour.R, colour.G);
                    pixels += own > other * ChannelLead ? 1 : 0;
                }
            }

            AssertThat(pixels).OverrideFailureMessage($"a {drawn} mark has only {pixels} pixels of its colour").IsGreaterEqual(FewestMarkPixels);
        }
    }

    // The ticket's list at the start view (640x480), in one state of its marks: the ticket overlaps neither the tool bar nor the monitor's glass, and every line
    // and its mark is inside the ticket and the frame; the words have the contrast and glyph height the other panels' text has.
    private static void AssertTicketClear(ISceneRunner runner, Image frame, string what)
    {
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        var ticket = hud.Ticket.GetGlobalRect();
        var bounds = new Rect2(Vector2.Zero, TestFrames.Size);
        // the glass is a slanted quad in the frame: its outline is the hull of its box's corners, not the box that holds them
        var box = OwnBox(bench.MonitorDisplay.Screen!);
        var glass = Geometry2D.ConvexHull(Enumerable.Range(0, BoxCorners).Select(corner => ToScreen(CameraOf(runner), box.GetEndpoint(corner))).ToArray());
        var glassBounds = new Rect2(glass[0], Vector2.Zero);
        foreach (var point in glass)
        {
            glassBounds = glassBounds.Expand(point);
        }

        GD.Print($"[layout] {what}: ticket {ticket}, monitor glass {glassBounds}, toolbar {hud.Toolbar.GetGlobalRect()}");
        AssertThat(bounds.Encloses(ticket)).OverrideFailureMessage($"{what} is not inside the frame: {ticket}").IsTrue();
        AssertThat(ticket.Intersects(hud.Toolbar.GetGlobalRect())).OverrideFailureMessage($"{what} overlaps the tool bar").IsFalse();
        var ticketOutline = new[] { ticket.Position, new Vector2(ticket.End.X, ticket.Position.Y), ticket.End, new Vector2(ticket.Position.X, ticket.End.Y) };
        AssertThat(glassBounds.Size.X).OverrideFailureMessage("the monitor's glass cannot be seen").IsGreater(0);
        AssertThat(Geometry2D.IntersectPolygons(ticketOutline, glass).Count).OverrideFailureMessage($"{what} overlaps the monitor's glass {glassBounds}: {ticket}").IsEqual(0);
        AssertThat(hud.Ticket.Criteria.Count).IsEqual(bench.Shop.Data.Criteria.Count);
        for (var index = 0; index < hud.Ticket.Criteria.Count; index++)
        {
            var words = hud.Ticket.Criteria[index];
            var mark = hud.Ticket.Marks[index];
            AssertThat(ticket.Encloses(words.GetGlobalRect())).OverrideFailureMessage($"{what}: the line '{words.Text}' is not inside the ticket").IsTrue();
            AssertThat(ticket.Encloses(mark.GetGlobalRect())).OverrideFailureMessage($"{what}: the mark of '{words.Text}' is not inside the ticket").IsTrue();
            AssertThat(words.GetGlobalRect().Intersects(mark.GetGlobalRect())).OverrideFailureMessage($"{what}: the mark of '{words.Text}' lies on its words").IsFalse();
            AssertThat(words.GetMinimumSize().X <= words.Size.X).OverrideFailureMessage($"{what}: the line '{words.Text}' is clipped").IsTrue();
            CheckText(frame, words, $"{what}: the line '{words.Text}'");
        }
    }

    [TestCase]
    public async Task The_ticket_with_empty_boxes_keeps_clear_of_the_toolbar_and_the_monitor_s_glass_at_the_start_view()
    {
        using var runner = SceneRunners.Load(MainScene);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels_ticket_empty.png");
        AssertThat(HudOf(runner).Ticket.Marks.All(mark => mark.Mark == CriterionMark.NotChecked)).IsTrue();
        AssertTicketClear(runner, frame, "the ticket with empty boxes");
    }

    [TestCase]
    public async Task The_ticket_with_every_line_ticked_keeps_clear_of_the_toolbar_and_the_monitor_s_glass_at_the_start_view()
    {
        using var runner = SceneRunners.Load(MainScene);
        var ticket = HudOf(runner).Ticket;
        // set up through Core, with the case left shut, so that the view stays at the start view the layout is judged at
        var machine = BenchOf(runner).Shop.Machine;
        await FitWorkingCard(runner);
        machine.PowerOn();
        FinishStartUp(machine);
        await Click(runner, ticket.HandBack);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels_ticket_ticked.png");
        AssertThat(ticket.Marks.All(mark => mark.Mark == CriterionMark.Met)).OverrideFailureMessage("a criterion is not ticked").IsTrue();
        AssertTicketClear(runner, frame, "the ticked ticket");
        AssertMarksDrawn(frame, ticket, CriterionMark.Met);
    }

    [TestCase]
    public async Task The_longest_customer_reply_fits_the_message_line_inside_the_frame_and_clear_of_the_stock_and_bin()
    {
        using var runner = SceneRunners.Load(GameScene);
        var hud = HudOf(runner);
        var longest = BenchOf(runner).Shop.Data.NotDoneReplies.Values.SelectMany(replies => replies).OrderByDescending(reply => reply.Length).First();
        hud.Message.ShowText(longest);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        var frame = await Capture(runner);
        Save(frame, "panels_longest_reply.png");
        var rect = hud.Message.GetGlobalRect();
        GD.Print($"[layout] longest reply '{longest}': message {rect}, stock {hud.Stock.GetGlobalRect()}, bin {hud.Bin.GetGlobalRect()}");
        AssertThat(hud.Message.Text.Text).IsEqual(longest);
        AssertThat(new Rect2(Vector2.Zero, TestFrames.Size).Encloses(rect)).OverrideFailureMessage($"the longest reply is not inside the frame: {rect}").IsTrue();
        AssertThat(rect.Intersects(hud.Stock.GetGlobalRect())).OverrideFailureMessage("the longest reply overlaps the stock panel").IsFalse();
        AssertThat(rect.Intersects(hud.Bin.GetGlobalRect())).OverrideFailureMessage("the longest reply overlaps the bin").IsFalse();
        CheckText(frame, hud.Message.Text, "the longest reply");
    }

    [TestCase]
    public void The_panel_font_has_a_glyph_for_the_pound_sign_the_money_is_written_with()
    {
        using var runner = SceneRunners.Load(GameScene);
        var money = HudOf(runner).Money.Text;
        AssertThat(money.GetThemeFont("font").HasChar(Wallet.Pounds(0)[0])).OverrideFailureMessage("the font has no pound sign").IsTrue();
    }
}
