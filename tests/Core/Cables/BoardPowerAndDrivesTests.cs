using System;
using System.Linq;
using PcShop.Core.Bios;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC5, AC6, AC11 and AC13: the board's rails from P8 and P9, a drive that is not found, the first job's machine and the order and per-rail logic of the checks (change 0038, R5, R6, R11, R13).</summary>
public class BoardPowerAndDrivesTests
{
    private static Machine Open(params string[] loose) => CableTestData.Wired(loose).Machine;

    private static string[] AllRails => [.. PartPower.Rails];

    [Fact]
    public void With_p8_and_p9_plugged_in_the_rails_reach_the_boards_slots()
    {
        var machine = Open();
        var board = machine.Board();

        Assert.Equal(AllRails.Order(), board.Rails.Order());
        Assert.All(board.Cards, card => Assert.True(board.Feeds(card)));
        Assert.NotEmpty(board.Cards.OfType<Card>().Single().Rails);
        Assert.True(board.Post().ShowsPicture);
    }

    [Fact]
    public void With_p8_and_p9_off_the_board_has_no_rails_and_starves_the_parts_on_it_while_a_drive_on_its_own_lead_still_spins()
    {
        var machine = Open("p8", "p9");
        var board = machine.Board();

        Assert.Empty(board.Rails);
        Assert.False(board.Feeds(board.Cards.OfType<Card>().Single()));
        Assert.True(machine.Disk().IsPowered);
        Assert.True(machine.Disk().IsFound);
        Assert.True(machine.Floppy().IsFound);
    }

    [Theory]
    [InlineData("p8", "+12V")]
    [InlineData("p8", "-12V")]
    [InlineData("p9", "-5V")]
    public void Each_lead_gives_the_board_its_own_rails_so_a_card_is_starved_of_the_rail_only_that_lead_gives(string loose, string rail)
    {
        var board = Open(loose).Board();

        Assert.DoesNotContain(rail, board.Rails);
        Assert.False(board.Feeds(Card.WorkingVga with { Draws = [rail] }));
        Assert.True(board.Feeds(Card.WorkingVga), "the card the board holds draws +5V, which both leads give");
    }

    // Kieron, 21 Dec 2026: "I'm fine for us to add a base requirement on the mobo to have both rails powered". With either lead out, or both, no BIOS runs: the first stage (power) is dead, with no beep
    // and no picture, as for a board with no power at all. With both in the machine starts as before.
    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("p8", "p9")]
    public void With_either_board_lead_out_or_both_the_board_is_dead_no_picture_and_no_beep(params string[] removed)
    {
        var result = Open(removed).Board().Post();

        Assert.Equal(PostStage.Power, result.StoppedAt);
        Assert.False(result.ShowsPicture);
        Assert.Null(result.Beep);
    }

    [Fact]
    public void With_both_board_leads_in_the_machine_starts_with_its_picture()
    {
        var result = Open().Board().Post();

        Assert.True(result.Boots);
        Assert.True(result.ShowsPicture);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
    }

    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    public void With_one_board_lead_out_the_drives_on_their_own_lead_still_spin(string removed)
    {
        var machine = Open(removed);

        Assert.True(machine.Disk().IsPowered);
    }

    [Fact]
    public void A_card_the_board_does_not_feed_gives_no_answer_so_the_video_stage_is_dead_and_the_stages_are_still_asked_in_order()
    {
        var machine = Open();
        machine.OpenChassis();
        machine.Chassis.BracketScrew(TestMachines.CardConnector).Hold(ScrewState.DefaultHoldSeconds);
        Assert.Null(machine.TryPull(TestMachines.CardConnector, out _));
        Assert.Null(machine.TryFit(TestMachines.CardConnector, Card.WorkingVga with { Draws = ["+3.3V"] }));

        var result = machine.Board().Post();

        Assert.Equal(PostStage.Video, result.StoppedAt);
        Assert.False(result.ShowsPicture);
    }

    [Fact]
    public void A_disk_whose_ribbon_is_off_is_not_found_the_machine_starts_and_the_floppy_is_unchanged()
    {
        var machine = Open("disk-ribbon");

        var result = machine.Board().Post();

        Assert.True(result.Boots);
        Assert.True(result.ShowsPicture);
        Assert.Null(result.StartsFrom);
        Assert.False(machine.Disk().IsFound);
        Assert.True(machine.Floppy().IsFound);
    }

    [Fact]
    public void A_disk_whose_power_lead_is_off_is_not_found_and_neither_is_the_floppy_on_the_same_lead_but_the_machine_starts()
    {
        var machine = Open("drive-power");

        var result = machine.Board().Post();

        Assert.True(result.Boots);
        Assert.Null(result.StartsFrom);
        Assert.False(machine.Disk().IsPowered);
        Assert.False(machine.Disk().IsFound);
        Assert.False(machine.Floppy().IsFound);
    }

    [Fact]
    public void A_floppy_whose_ribbon_is_off_is_not_found_and_the_machine_still_starts_from_the_disk()
    {
        var machine = Open("floppy-ribbon");

        var result = machine.Board().Post();

        Assert.True(result.Boots);
        Assert.Same(machine.Disk(), result.StartsFrom);
        Assert.False(machine.Floppy().IsFound);
    }

    [Fact]
    public void A_drive_that_is_not_found_has_its_own_start_up_line_and_the_other_lines_are_unchanged()
    {
        var shop = CableTestData.Wired("disk-ribbon");
        var chassis = shop.Machine.Chassis;
        var all = CableTestData.Wired().Machine.Chassis;

        var found = shop.Data.Post.For(all.HardDisks, all.FloppyDrives).Lines;
        var script = shop.Data.Post.For(chassis.HardDisks, chassis.FloppyDrives);

        Assert.Equal(["Fixed disk 0 ... not found"], script.Lines.Except(found));
        Assert.Equal(found.Count, script.Lines.Count);
        Assert.Contains("Floppy drive 0 ... 1440 KB", script.Lines);
        Assert.Equal(shop.Data.Post.Lines, found);
    }

    [Fact]
    public void A_floppy_that_is_not_found_has_its_own_line_and_a_script_without_drive_lines_is_left_alone()
    {
        var shop = CableTestData.Wired("floppy-ribbon");
        var chassis = shop.Machine.Chassis;

        var script = shop.Data.Post.For(chassis.HardDisks, chassis.FloppyDrives);

        Assert.Contains("Floppy drive 0 ... not found", script.Lines);
        var bare = shop.Data.Post with { DriveLines = null };
        Assert.Equal(bare.Lines, bare.For(chassis.HardDisks, chassis.FloppyDrives).Lines);
        Assert.Throws<ArgumentNullException>(() => shop.Data.Post.For(null!, []));
        Assert.Throws<ArgumentNullException>(() => shop.Data.Post.For([], null!));
    }

    [Fact]
    public void The_not_found_lines_come_from_the_data_with_the_drive_s_number_and_need_it()
    {
        var text = ShopTests.ShippedText().Replace("\"diskNotFound\": \"Fixed disk {disk} ... not found\"", "\"diskNotFound\": \"Disk {disk}: missing\"", StringComparison.Ordinal);
        var data = ShopData.Parse(text, TestParts.Catalogue).Value;
        var shop = Shop.Open(data, 1, 1, 1, CableTestData.At(CableTestData.CableLevel));
        Assert.Contains("Disk 0: missing", data.Post.DriveLines!.Select(line => line.NotFound));
        Assert.NotNull(shop.Machine.Disk());

        foreach (var (key, line) in new[] { ("diskNotFound", "no number here"), ("floppyNotFound", "no number here") })
        {
            var broken = ShopTests.ShippedText().Replace($"\"{key}\": \"{(key == "diskNotFound" ? "Fixed disk {disk} ... not found" : "Floppy drive {floppy} ... not found")}\"", $"\"{key}\": \"{line}\"", StringComparison.Ordinal);
            var result = ShopData.Parse(broken, TestParts.Catalogue);
            Assert.False(result.IsValid);
            Assert.Contains($"post.{key}", result.Error);
        }
    }

    [Fact]
    public void The_not_found_lines_have_defaults_when_the_data_gives_none()
    {
        var text = ShopTests.ShippedText().Replace("    \"diskNotFound\": \"Fixed disk {disk} ... not found\",\n", string.Empty, StringComparison.Ordinal);
        var data = ShopData.Parse(text, TestParts.Catalogue).Value;

        Assert.Contains(PostScreen.DiskNotFoundLine(PostScreen.DefaultDiskNotFound, 0), data.Post.DriveLines!.Select(line => line.NotFound));
        Assert.Equal("Floppy drive 0 ... not found", PostScreen.FloppyNotFoundLine(PostScreen.DefaultFloppyNotFound, 0));
        Assert.Throws<ArgumentNullException>(() => PostScreen.DiskNotFoundLine(null!, 0));
        Assert.Throws<ArgumentNullException>(() => PostScreen.FloppyNotFoundLine(null!, 0));
    }

    [Fact]
    public void The_first_jobs_machine_boots_from_its_disk_with_every_cable_plugged_in()
    {
        var shop = CableTestData.Wired();

        var result = shop.Machine.Board().Post();

        Assert.True(result.Boots);
        Assert.Same(shop.Machine.Disk(), result.StartsFrom);
        Assert.All(shop.Machine.Chassis.Cables, cable => Assert.True(cable.IsPluggedAtEveryEnd));
    }

    [Fact]
    public void A_dead_card_in_the_first_job_still_stops_the_checks_at_video_at_a_cable_level()
    {
        var shop = TestMachines.Open(ShopData.Parse(ShopTests.ShippedText(), TestParts.Catalogue).Value);
        var wired = Shop.Open(ShopData.Parse(ShopTests.ShippedText(), TestParts.Catalogue).Value, 1, 1, 1, CableTestData.At(CableTestData.CableLevel));

        Assert.Equal(PostStage.Video, wired.Machine.Board().Post().StoppedAt);
        Assert.Equal(shop.Machine.Board().Post(), wired.Machine.Board().Post());
    }

    [Fact]
    public void Two_shops_from_the_same_data_do_not_share_what_is_plugged_in()
    {
        var data = ShopData.Parse(ShopTests.ShippedText(), TestParts.Catalogue).Value;
        var first = Shop.Open(data, 1, 1, 1, CableTestData.At(CableTestData.CableLevel));
        var second = Shop.Open(data, 1, 1, 1, CableTestData.At(CableTestData.CableLevel));

        first.Machine.TryRemoveCable(first.Machine.CableOf("disk-ribbon"));

        Assert.False(first.Machine.Disk().IsFound);
        Assert.True(second.Machine.Disk().IsFound);
        Assert.True(second.Machine.Board().CardIn("slot.isa.3")!.Fresh() is DriveControllerCard);
        Assert.NotSame(first.Machine.Controller(), second.Machine.Controller());
    }

    [Fact]
    public void A_job_that_names_a_cable_the_machine_does_not_have_is_refused_naming_the_key()
    {
        var error = Assert.Throws<InvalidOperationException>(() => CableTestData.Wired("ghost"));

        Assert.Contains("machine.unplugged", error.Message);
    }

    [Fact]
    public void A_blank_cable_id_in_the_job_is_refused_naming_the_key()
    {
        var text = ShopTests.ShippedText().Replace("\"mainsPluggedIn\": true,", "\"mainsPluggedIn\": true, \"unplugged\": [\" \"],", StringComparison.Ordinal);

        var result = ShopData.Parse(text, TestParts.Catalogue);

        Assert.False(result.IsValid);
        Assert.Contains("machine.unplugged[0]", result.Error);
    }

    [Fact]
    public void The_cables_are_not_what_decides_the_checks_the_part_answers_them_and_each_stage_is_asked_once_in_its_order()
    {
        var board = Open().Board();
        var asked = new System.Collections.Generic.List<PostStage>();

        _ = PowerOnChecks.Run(stage =>
        {
            asked.Add(stage);
            return board.AnswerAt(stage);
        }, Open().Chassis.HardDisks);

        Assert.Equal(Enum.GetValues<PostStage>(), asked);
    }

    // Kieron's playtest, B7 (21 Dec 2026): "beeps" with a lead out. The first job as it ships has a dead graphics card, and a dead card beeps its video fault (1 long, 2 short) whenever the board starts:
    // that is the job, not the cables. With a lead out the board no longer starts, so nothing beeps and nothing is shown.
    [Fact]
    public void The_first_job_as_it_ships_beeps_its_dead_card_s_video_fault_with_both_leads_in_and_is_silent_with_either_out()
    {
        var inBoth = CableTestData.Open(CableTestData.At(CableTestData.CableLevel), deadCard: true);
        Assert.Equal(BeepKind.VideoFault, inBoth.Machine.Board().Post().Beep);
        Assert.False(inBoth.Machine.Board().Post().ShowsPicture);

        foreach (var lead in new[] { "p8", "p9" })
        {
            var shop = CableTestData.Open(CableTestData.At(CableTestData.CableLevel), deadCard: true);
            shop.Machine.TryRemoveCable(shop.Machine.CableOf(lead));
            var result = shop.Machine.Board().Post();
            Assert.Null(result.Beep);
            Assert.False(result.ShowsPicture);
            Assert.Equal(PostStage.Power, result.StoppedAt);
        }
    }
}
