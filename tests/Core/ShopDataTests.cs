using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;
using Xunit;

namespace PcShop.Core.Tests;

public class ShopDataTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    private static string Read(params string[] path) => File.ReadAllText(Path.Combine([RepoRoot(), .. path]));

    private static ShopData Shipped() => ShopData.Parse(Read("src", "Game", "data", "first_job.json"), TestParts.Catalogue).Value;

    private static ModelDataResult<ShopData> Invalid(string name) =>
        ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "invalid", name + ".json"), TestParts.Catalogue);

    [Fact]
    public void The_shipped_data_is_valid_and_holds_the_job_the_spec_describes()
    {
        const int StartMoney = 50;
        const int Pay = 120;
        const int CardPrice = 45;
        const int Year = 1989;
        const double ShippedStartUpSeconds = 1;
        var data = Shipped();
        Assert.Equal(StartMoney, data.StartMoney);
        Assert.Equal(Pay, data.Pay);
        Assert.Equal(CardPrice, data.Card.Price);
        Assert.Equal(new MachineInfo("386 AT", Year, ShippedStartUpSeconds, "base/case/at-desktop", MainsPluggedIn: true), data.Machine);
        Assert.Equal("won't show a picture", data.Complaint);
        Assert.Equal("-..", data.Beeps.PatternFor(BeepKind.VideoFault));
        Assert.Equal(".", data.Beeps.PatternFor(BeepKind.GoodBoot));
        Assert.Equal(@"C:\>", data.Post.Prompt);
    }

    [Fact]
    public void The_shipped_machine_has_its_power_supply_exactly_one_hard_disk_and_the_dead_card_from_the_data()
    {
        const int DiskMegabytes = 40;
        var parts = Shipped().Parts;
        Assert.Equal(TestMachines.ShippedFanId, parts.FanId);
        Assert.Equal([DiskMegabytes], parts.Drives.Select(drive => drive.Megabytes));
        Assert.Equal(CardKind.Vga, parts.Card!.Kind);
        Assert.Equal(StageAnswer.Dead, parts.Card!.Answer());
        Assert.True(parts.Card!.LooksBurnt);
    }

    [Fact]
    public void The_memory_total_is_the_sum_of_the_modules_kilobytes_and_changes_with_a_module_size()
    {
        const int ModuleKb = 1024;
        const int Modules = 4;
        const int SmallModuleKb = 512;
        var shipped = Read("src", "Game", "data", "first_job.json");
        Assert.Equal(ModuleKb * Modules, Shipped().Post.MemoryKb);
        var smaller = shipped.Replace("\"slot.memory.4\": { \"part\": \"base/memory/simm1m\" }", "\"slot.memory.4\": { \"part\": \"test/memory/simm512\" }", StringComparison.Ordinal);
        Assert.NotEqual(shipped, smaller);
        Assert.Equal((ModuleKb * (Modules - 1)) + SmallModuleKb, ShopData.Parse(smaller, TestParts.Catalogue).Value.Post.MemoryKb);
        var one = shipped.Replace("\"slot.memory.2\": { \"part\": \"base/memory/simm1m\" }, \"slot.memory.3\": { \"part\": \"base/memory/simm1m\" }, \"slot.memory.4\": { \"part\": \"base/memory/simm1m\" }, ", string.Empty, StringComparison.Ordinal);
        Assert.NotEqual(shipped, one);
        Assert.Equal(ModuleKb, ShopData.Parse(one, TestParts.Catalogue).Value.Post.MemoryKb);
    }

    [Fact]
    public void The_cpu_and_memory_stages_pass_for_the_fuller_tree_of_the_first_job()
    {
        var parts = Shipped().Parts;
        var machine = TestMachines.Of(Card.WorkingVga);
        Assert.Equal(StageAnswer.Healthy, machine.Board().AnswerAt(PostStage.Cpu));
        Assert.Equal(StageAnswer.Healthy, machine.Board().AnswerAt(PostStage.Memory));
        Assert.True(machine.Board().Post().Boots);
        Assert.Contains(parts.Build.Parts.Single(f => f.Slot == "slot.motherboard").Parts, f => f.Part.Kind == PartKinds.CpuKindId);
    }

    [Fact]
    public void The_shipped_job_has_no_memory_count_of_its_own_and_fills_the_cpu_four_memory_sockets_and_the_first_isa_socket()
    {
        Assert.DoesNotContain("memoryKb", Read("src", "Game", "data", "first_job.json"), StringComparison.Ordinal);
        var board = Shipped().Parts.Build.Parts.Single(f => f.Slot == "slot.motherboard");
        Assert.Equal(["slot.cpu", "slot.memory.1", "slot.memory.2", "slot.memory.3", "slot.memory.4", "slot.isa.1", "slot.isa.3"], board.Parts.Select(f => f.Slot));
        Assert.Equal(["cpu-socket", "memory-30pin", "memory-30pin", "memory-30pin", "memory-30pin", "isa", "isa", "isa", "isa", "isa", "isa"], board.Part.Slots.Select(s => s.Takes));
        Assert.Equal(["slot.cpu", "slot.memory.1", "slot.memory.2", "slot.memory.3", "slot.memory.4", "slot.isa.1", "slot.isa.2", "slot.isa.3", "slot.isa.4", "slot.isa.5", "slot.isa.6"], board.Part.Slots.Select(s => s.Point));
    }

    [Fact]
    public void The_shop_builds_its_machine_from_the_data_parts()
    {
        var alt = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value;
        var machine = TestMachines.Open(alt).Machine;
        Assert.Equal("test/fan/quiet", machine.Supply().FanId);
        Assert.Equal(alt.Parts.Drives, machine.Chassis.HardDisks);
        Assert.True(Assert.IsType<Card>(machine.SlotCard()).IsWorking);
    }

    [Fact]
    public void The_repaired_first_jobs_machine_shows_todays_start_up_text_and_ends_with_the_good_beep()
    {
        var parts = Shipped().Parts;
        var machine = TestMachines.Of(Card.WorkingVga);
        var result = machine.Board().Post();
        Assert.True(result.Boots);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
        // AC12 of change 0026: the whole text is the recorded one, with the floppy drive's line after the disk's.
        Assert.Equal(
            Read("tests", "Core", "Fixtures", "shop", "first_job_start_up.txt").ReplaceLineEndings("\n").TrimEnd('\n').Split('\n'),
            new PostScreen(Shipped().Post).LinesAt(double.MaxValue));
    }

    [Fact]
    public void The_floppy_line_appears_once_for_each_floppy_drive_and_not_when_there_is_none()
    {
        const int FloppyKilobytes = 1440;
        const string Floppy = "\"slot.bay_35\": { \"part\": \"base/floppy-drive/fd35\" }";
        const string FloppyLine = "\"Floppy drive {floppy} ... {floppyKb} KB\",";
        var shipped = Read("src", "Game", "data", "first_job.json");
        Assert.Equal(["Floppy drive 0 ... 1440 KB"], Shipped().Post.Lines.Where(line => line.StartsWith("Floppy", StringComparison.Ordinal)));
        Assert.Equal([FloppyKilobytes], Floppies(shipped).Select(drive => drive.Kilobytes));

        // two floppy drives (the second in the lower 5.25-inch bay's place is not a 3.5-inch bay, so it goes in a cage of its own): one line each, numbered
        var none = shipped.Replace(", " + Floppy, string.Empty, StringComparison.Ordinal);
        Assert.NotEqual(shipped, none);
        Assert.Empty(Floppies(none));
        Assert.DoesNotContain(ShopData.Parse(none, TestParts.Catalogue).Value.Post.Lines, line => line.StartsWith("Floppy", StringComparison.Ordinal));
        var twoCages = none.Replace(
            "\"slot.bay_525_upper\": { \"part\": \"base/drive-cage/cage525\", \"slots\": {\"slot.drive_35\": {\"part\": \"base/hard-disk/hd40\"}} }",
            "\"slot.bay_525_upper\": { \"part\": \"base/drive-cage/cage525\", \"slots\": {\"slot.drive_35\": {\"part\": \"base/floppy-drive/fd35\"}} }, \"slot.bay_525_lower\": { \"part\": \"base/drive-cage/cage525\", \"slots\": {\"slot.drive_35\": {\"part\": \"base/floppy-drive/fd35\"}} }, "
            + "\"slot.bay_35\": { \"part\": \"base/hard-disk/hd40\" }",
            StringComparison.Ordinal);
        Assert.NotEqual(none, twoCages);
        var two = ShopData.Parse(twoCages, TestParts.Catalogue);
        Assert.True(two.IsValid, two.Error);
        Assert.Equal(["Floppy drive 0 ... 1440 KB", "Floppy drive 1 ... 1440 KB"], two.Value.Post.Lines.Where(line => line.StartsWith("Floppy", StringComparison.Ordinal)));

        // the data may leave the line out when there is no floppy drive, and then nothing shows; with a floppy drive and no line, or two lines, it is an error
        var noLine = none.Replace(FloppyLine, string.Empty, StringComparison.Ordinal);
        Assert.NotEqual(none, noLine);
        Assert.True(ShopData.Parse(noLine, TestParts.Catalogue).IsValid);
        var floppyNoLine = shipped.Replace(FloppyLine, string.Empty, StringComparison.Ordinal);
        Assert.Contains("'post.lines' must hold exactly one line with both {floppy} and {floppyKb}", ShopData.Parse(floppyNoLine, TestParts.Catalogue).Error, StringComparison.Ordinal);
        var twoLines = shipped.Replace(FloppyLine, FloppyLine + " " + FloppyLine, StringComparison.Ordinal);
        Assert.Contains("found 2", ShopData.Parse(twoLines, TestParts.Catalogue).Error, StringComparison.Ordinal);
    }

    private static List<FloppyDrive> Floppies(string job)
    {
        var data = ShopData.Parse(job, TestParts.Catalogue);
        Assert.True(data.IsValid, data.Error);
        return [.. data.Value.Parts.Floppies];
    }

    private static IEnumerable<FittedPart> Flatten(FittedPart part) => part.Parts.SelectMany(child => Flatten(child).Prepend(child));

    [Fact]
    public void The_floppy_line_helpers_refuse_nothing_but_null_and_need_both_placeholders()
    {
        Assert.False(PostScreen.IsFloppyLine("Floppy {floppy}"));
        Assert.True(PostScreen.IsFloppyLine("Floppy {floppy} {floppyKb}"));
        Assert.Throws<ArgumentNullException>(() => PostScreen.IsFloppyLine(null!));
        Assert.Throws<ArgumentNullException>(() => PostScreen.FloppyLine(null!, 0, new FloppyDrive(1) { Unit = TestMachines.NewUnit() }));
        Assert.Throws<ArgumentNullException>(() => PostScreen.FloppyLine("x", 0, null!));
    }

    [Fact]
    public void The_first_job_has_one_hard_disk_one_floppy_drive_the_graphics_card_and_the_controller_card_each_in_its_named_slot()
    {
        // AC10 and AC17 of change 0026
        var build = Shipped().Parts.Build;
        var all = Flatten(build).ToList();
        Assert.Single(all, f => f.Part.Kind == HardDisk.KindId);
        Assert.Single(all, f => f.Part.Kind == FloppyDrive.KindId);
        Assert.Single(all, f => f.Part.Kind == "graphics-card");
        Assert.Single(all, f => f.Part.Kind == "drive-controller");
        Assert.Equal(("slot.drive_35", "base/drive-cage/cage525"), all.Where(f => f.Part.Kind == HardDisk.KindId).Select(f => (f.Slot, Owner(f))).Single());
        Assert.Equal(("slot.bay_35", "base/case/at-desktop"), all.Where(f => f.Part.Kind == FloppyDrive.KindId).Select(f => (f.Slot, Owner(f))).Single());
        Assert.Equal("slot.isa.1", all.Single(f => f.Part.Kind == "graphics-card").Slot);
        Assert.Equal("slot.isa.3", all.Single(f => f.Part.Kind == "drive-controller").Slot);
        Assert.Equal("base/motherboard/mb386", Owner(all.Single(f => f.Part.Kind == "drive-controller")));

        string Owner(FittedPart fitted) => Flatten(build).Prepend(build).Single(p => p.Parts.Contains(fitted)).Part.Id;
    }

    [Fact]
    public void The_disk_line_follows_the_drive_list_for_each_size_and_each_drive()
    {
        const int AltMegabytes = 120;
        Assert.Contains("Fixed disk 0 ... 40 MB", Shipped().Post.Lines);
        var post = Shipped().Post;
        Assert.Equal("Fixed disk 0 ... 40 MB", post.Lines[post.DiskLineIndex!.Value]);
        var alt = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value;
        Assert.Equal([AltMegabytes], alt.Parts.Drives.Select(drive => drive.Megabytes));
        Assert.Equal(["Tanner Test ROM 2.0", "Disk 0 ... 120 MB"], alt.Post.Lines);
        var two = Read("tests", "Core", "Fixtures", "shop", "valid_alt.json")
            .Replace(
                "\"slot.bay_525_upper\": { \"part\": \"test/hard-disk/td120\" }",
                "\"slot.bay_525_upper\": { \"part\": \"test/hard-disk/td120\" }, \"slot.bay_525_lower\": { \"part\": \"test/hard-disk/td200\" }",
                StringComparison.Ordinal);
        Assert.NotEqual(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), two);
        Assert.Equal(["Tanner Test ROM 2.0", "Disk 0 ... 120 MB", "Disk 1 ... 200 MB"], ShopData.Parse(two, TestParts.Catalogue).Value.Post.Lines);
    }

    [Fact]
    public void The_drive_line_helpers_refuse_nothing_but_null()
    {
        Assert.False(PostScreen.IsDiskLine("Disk {disk}"));
        Assert.True(PostScreen.IsDiskLine("Disk {disk} {mb}"));
        Assert.Throws<ArgumentNullException>(() => PostScreen.IsDiskLine(null!));
        Assert.Throws<ArgumentNullException>(() => PostScreen.DriveLine(null!, 0, new HardDisk(1) { Unit = TestMachines.NewUnit() }));
        Assert.Throws<ArgumentNullException>(() => PostScreen.DriveLine("x", 0, null!));
    }

    [Fact]
    public void The_card_kind_ids_and_the_hard_disk_kind_are_known_to_the_game()
    {
        Assert.Equal(CardKind.Vga, CardKinds.FromId("vga"));
        Assert.Null(CardKinds.FromId("sound"));
        Assert.Throws<ArgumentNullException>(() => CardKinds.FromId(null!));
        Assert.Equal("hard-disk", HardDisk.KindId);
    }

    [Fact]
    public void The_docs_describe_the_power_supply_the_drive_list_and_the_card_keys()
    {
        var docs = Read("docs", "shop-data.md");
        Assert.All(
            new[] { "machine.build", "machine.build.part", "machine.build.slots", "slots.<slot>.part", "slots.<slot>.faults", "stock", "{disk}", "{mb}" },
            key => Assert.Contains(key, docs, StringComparison.Ordinal));
    }

    [Fact]
    public void The_shipped_job_lists_the_five_checks_in_order_with_their_words()
    {
        Assert.Equal(
            [
                new SuccessCriterion(CriterionCheck.ShowsPicture, "Shows a picture"),
                new SuccessCriterion(CriterionCheck.BootsWithoutFault, "Boots, no faults"),
                new SuccessCriterion(CriterionCheck.CardSecure, "Parts secure"),
                new SuccessCriterion(CriterionCheck.CoverOn, "Cover back on"),
                new SuccessCriterion(CriterionCheck.CoverScrewsIn, "5 cover screws in"),
            ],
            Shipped().Criteria);
    }

    [Fact]
    public void The_shipped_data_has_replies_for_both_kinds_of_problem_and_the_alternative_has_its_own()
    {
        var shipped = Shipped().NotDoneReplies;
        var alt = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value.NotDoneReplies;
        Assert.All(Enum.GetValues<HandBackProblem>(), problem => Assert.NotEmpty(shipped[problem]));
        Assert.All(Enum.GetValues<HandBackProblem>(), problem => Assert.NotEmpty(alt[problem]));
        Assert.All(shipped.Values.SelectMany(replies => replies), reply => Assert.False(string.IsNullOrWhiteSpace(reply)));
    }

    [Fact]
    public void Every_check_has_its_own_id_and_the_data_finds_it_by_that_id()
    {
        var checks = Enum.GetValues<CriterionCheck>();
        Assert.Equal(checks.Length, checks.Select(check => check.Id()).Distinct().Count());
        Assert.All(checks, check => Assert.Equal(check, CriterionChecks.FromId(check.Id())));
        Assert.Null(CriterionChecks.FromId("fan-spins"));
        const int Undefined = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => ((CriterionCheck)Undefined).Id());
        Assert.Throws<ArgumentNullException>(() => CriterionChecks.FromId(null!));
    }

    [Fact]
    public void A_part_on_an_ISA_connector_must_be_a_card_the_game_knows_and_the_board_holds_it_there()
    {
        var shipped = Read("src", "Game", "data", "first_job.json");
        var sound = shipped.Replace("\"slot.isa.3\": { \"part\": \"base/drive-controller/dc16\" }", "\"slot.isa.3\": { \"part\": \"test/sound-card/sb16\" }", StringComparison.Ordinal);
        Assert.NotEqual(shipped, sound);
        var parsed = ShopData.Parse(sound, TestParts.Catalogue);
        Assert.False(parsed.IsValid);
        Assert.Contains("test/sound-card/sb16", parsed.Error, StringComparison.Ordinal);
        Assert.Contains("slot.isa.3", parsed.Error, StringComparison.Ordinal);
        Assert.Contains("not a card the game knows", parsed.Error, StringComparison.Ordinal);

        var none = shipped.Replace(", \"slot.isa.3\": { \"part\": \"base/drive-controller/dc16\" }", string.Empty, StringComparison.Ordinal);
        Assert.NotEqual(shipped, none);
        Assert.Null(TestMachines.Open(ShopData.Parse(none, TestParts.Catalogue).Value).Machine.CardIn("slot.isa.3"));
    }

    [Fact]
    public void A_criterion_is_an_entry_with_named_fields_and_the_alternative_fixture_lists_other_ones()
    {
        var alt = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value;
        Assert.Equal([CriterionCheck.ShowsPicture, CriterionCheck.BootsWithoutFault], alt.Criteria.Select(c => c.Check));
        Assert.NotEqual(Shipped().Criteria.Select(c => c.Check), alt.Criteria.Select(c => c.Check));
    }

    [Fact]
    public void The_shipped_machine_takes_one_second_to_start_up()
    {
        const double OneSecond = 1;
        Assert.Equal(OneSecond, Shipped().Machine.StartUpSeconds);
    }

    [Fact]
    public void The_shipped_fan_and_case_model_have_their_value_and_the_machine_uses_models_that_exist()
    {
        const double ShippedFanDecibels = 2.5; // today's fan, written out here and not read from its file (0019 AC3)
        var data = Shipped();
        const double ShippedNoiseReductionDecibels = 4.5; // today's case, written out here and not read from its file (0019 AC3)
        Assert.Equal(ShippedFanDecibels, data.FanModel.VolumeDecibels);
        Assert.Equal(ShippedNoiseReductionDecibels, data.CaseModel.NoiseReductionDecibels);
        Assert.Equal("base/case/at-desktop", data.Machine.CaseId);
    }

    [Fact]
    public void The_start_money_covers_the_card_and_the_pay_is_more_than_the_card_costs()
    {
        var data = Shipped();
        Assert.True(data.StartMoney >= data.Card.Price);
        Assert.True(data.Pay > data.Card.Price);
    }

    [Fact]
    public void The_alternative_fixture_changes_every_value_the_game_must_follow()
    {
        var shipped = Shipped();
        var alt = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value;
        Assert.NotEqual(shipped.StartMoney, alt.StartMoney);
        Assert.NotEqual(shipped.Pay, alt.Pay);
        Assert.NotEqual(shipped.Card.Price, alt.Card.Price);
        Assert.NotEqual(shipped.Beeps.VideoPattern, alt.Beeps.VideoPattern);
        Assert.NotEqual(shipped.Beeps.GoodPattern, alt.Beeps.GoodPattern);
        Assert.NotEqual(shipped.Post.Prompt, alt.Post.Prompt);
        Assert.NotEqual(shipped.Post.Lines, alt.Post.Lines);
        Assert.NotEqual(shipped.Machine.StartUpSeconds, alt.Machine.StartUpSeconds);
        Assert.NotEqual(shipped.FanModel, alt.FanModel);
        Assert.NotEqual(shipped.CaseModel, alt.CaseModel);
        Assert.Equal("♪ weird music ♪", alt.CueFor(SoundIds.Click).Caption);
    }

    [Fact]
    public void A_shop_opened_from_data_with_another_delay_has_a_machine_that_checks_after_that_delay()
    {
        const double DelayInFile = 2.5; // valid_alt.json's machine.startUpSeconds
        const double JustUnder = 2.4;
        var machine = TestMachines.Open(ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value).Machine;
        var checks = 0;
        machine.Checked += _ => checks++;
        machine.PowerOn();
        machine.Advance(JustUnder);
        Assert.Equal(0, checks);
        machine.Advance(DelayInFile - JustUnder);
        Assert.Equal(1, checks);
    }

    [Fact]
    public void The_screen_shows_the_same_text_for_the_same_time()
    {
        var post = Shipped().Post;
        var screen = new PostScreen(post);
        var text = screen.TextAt(post.LineSeconds);
        Assert.NotEqual(screen.TextAt(0), text);
        Assert.Equal(text, screen.TextAt(post.LineSeconds));
    }

    [Fact]
    public void Every_sound_id_has_a_caption_in_the_data()
    {
        var data = Shipped();
        Assert.All(SoundIds.All, id => Assert.False(string.IsNullOrWhiteSpace(data.CueFor(id).Caption)));
        Assert.Equal(SoundIds.BeepVideo, data.CueFor(BeepKind.VideoFault).Id);
        Assert.Equal(SoundIds.BeepGood, data.CueFor(BeepKind.GoodBoot).Id);
    }

    [Fact]
    public void An_unknown_sound_id_is_an_error_to_ask_for()
    {
        Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => Shipped().CueFor("honk"));
        Assert.Throws<ArgumentNullException>(() => Shipped().CueFor((string)null!));
    }

    [Fact]
    public void A_beep_kind_without_a_pattern_is_an_error()
    {
        const int Undefined = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => Shipped().Beeps.PatternFor((BeepKind)Undefined));
    }

    [Theory]
    [InlineData("missing_customer", "missing 'customer'")]
    [InlineData("missing_money_pay", "missing 'money.pay'")]
    [InlineData("missing_sound_caption", "missing 'sounds.beep.video.caption'")]
    [InlineData("missing_sound", "missing 'sounds.click'")]
    [InlineData("unknown_root_key", "unknown key 'extra'")]
    [InlineData("unknown_sound", "unknown key 'sounds.honk'")]
    [InlineData("unknown_nested_key", "unknown key 'post.extra'")]
    [InlineData("customer_not_text", "'customer' must be a text")]
    [InlineData("customer_blank", "'customer' must not be empty")]
    [InlineData("pay_fractional", "'money.pay' must be a whole number")]
    [InlineData("pay_zero", "'money.pay' must be more than 0")]
    [InlineData("start_negative", "'money.start' must not be negative")]
    [InlineData("price_zero", "test/graphics-card/price-zero: 'price' must be more than 0 (named by 'stock')")]
    [InlineData("year_text", "'machine.year'")]
    [InlineData("year_huge", "'machine.year'")]
    [InlineData("pattern_bad_symbol", "'beeps.patterns.video' must be made of")]
    [InlineData("pattern_empty", "'beeps.patterns.ok' must not be empty")]
    [InlineData("long_ms_zero", "'beeps.longMs' must be more than 0")]
    [InlineData("count_seconds_zero", "'post.countSeconds' must be a number more than 0")]
    [InlineData("count_seconds_text", "'post.countSeconds' must be a number")]
    [InlineData("post_memory_kb_old", "'post.memoryKb' is the old format: the memory is the sum of the memory parts in the machine, each giving its 'kilobytes'")]
    [InlineData("memory_kilobytes_missing", "test/memory/kb-missing: missing 'kilobytes'")]
    [InlineData("floppy_kilobytes_missing", "test/floppy-drive/kb-missing: missing 'kilobytes'")]
    [InlineData("card_in_cpu_socket", "base/graphics-card/vga16: does not fit 'slot.cpu' ('machine.build.slots.slot.motherboard.slots.slot.cpu'): the slot takes 'cpu-socket' and base/graphics-card/vga16 fits 'isa'")]
    [InlineData("memory_in_cpu_socket", "base/memory/simm1m: does not fit 'slot.cpu' ('machine.build.slots.slot.motherboard.slots.slot.cpu'): the slot takes 'cpu-socket' and base/memory/simm1m fits 'memory-30pin'")]
    [InlineData("memory_line_no_placeholder", "'post.memoryLine' must contain {kb}")]
    [InlineData("lines_empty", "'post.lines' must hold at least one text")]
    [InlineData("lines_not_list", "'post.lines' must be a list of texts")]
    [InlineData("lines_item_not_text", "'post.lines[1]' must be a non-empty text")]
    [InlineData("machine_not_object", "'machine' must be an object")]
    [InlineData("sound_caption_blank", "'sounds.click.caption' must not be empty")]
    // A missing key is refused by the serialiser, whose wording differs between .NET runtimes (net8 writes the key bare): only the key itself is asked for.
    [InlineData("start_up_missing", "'machine'", "startUpSeconds")]
    [InlineData("mains_missing", "'machine'", "mainsPluggedIn")]
    [InlineData("mains_text", "'machine.mainsPluggedIn'")]
    [InlineData("start_up_negative", "'machine.startUpSeconds' must be a number, 0 or more")]
    [InlineData("fan_volume_missing", "test/fan/vol-missing: missing 'volumeDb' (named by 'machine.build.slots.slot.power_supply.slots.slot.fan.part')")]
    [InlineData("fan_volume_negative", "test/fan/vol-negative: 'volumeDb' must be a number, 0 or more (named by 'machine.build.slots.slot.power_supply.slots.slot.fan.part')")]
    [InlineData("noise_reduction_missing", "test/case/noise-missing: missing 'noiseReductionDb' (named by 'machine.build.part')")]
    [InlineData("noise_reduction_negative", "test/case/noise-negative: 'noiseReductionDb' must be a number, 0 or more (named by 'machine.build.part')")]
    [InlineData("unknown_fan_model", "base/fan/jet: there is no such part (no part.json for it) (named by 'machine.build.slots.slot.power_supply.slots.slot.fan.part')")]
    [InlineData("fan_models_old", "'fanModels' is the old format")]
    [InlineData("power_supply_part_missing", "'machine.build.slots.slot.power_supply'", "part")]
    [InlineData("power_supply_part_unknown", "base/power-supply/nope: there is no such part (no part.json for it) (named by 'machine.build.slots.slot.power_supply.part')")]
    [InlineData("power_supply_part_bad_id", "'abc1' is not a part id")]
    [InlineData("power_supply_slot_unknown", "base/power-supply/abc1: 'machine.build.slots.slot.psu' names 'slot.psu', which the case 'base/case/at-desktop' does not have")]
    [InlineData("power_supply_slot_wrong_kind", "base/power-supply/abc1: does not fit 'slot.bay_525_upper' ('machine.build.slots.slot.bay_525_upper'): the slot takes 'drive-5.25' and base/power-supply/abc1 fits 'power-supply'")]
    [InlineData("power_supply_not_a_power_supply", "base/fan/f80: does not fit 'slot.power_supply' ('machine.build.slots.slot.power_supply'): the slot takes 'power-supply' and base/fan/f80 fits 'fan'")]
    [InlineData("power_supply_unknown_key", "'machine.build.slots.slot.power_supply.watts'")]
    [InlineData("fan_part_missing", "'machine.build.slots.slot.power_supply.slots.slot.fan'", "part")]
    [InlineData("fan_part_unknown_in_slot", "base/fan/nope: there is no such part (no part.json for it) (named by 'machine.build.slots.slot.power_supply.slots.slot.fan.part')")]
    [InlineData("fan_slot_unknown", "base/fan/f80: 'machine.build.slots.slot.power_supply.slots.slot.fan2' names 'slot.fan2', which the part 'base/power-supply/abc1' does not have")]
    [InlineData("fan_slot_wrong_kind", "base/hard-disk/hd40: does not fit 'slot.fan' ('machine.build.slots.slot.power_supply.slots.slot.fan'): the slot takes 'fan' and base/hard-disk/hd40 fits 'drive-3.5'")]
    [InlineData("fan_unknown_key", "'machine.build.slots.slot.power_supply.slots.slot.fan.rpm'")]
    [InlineData("unknown_case_model", "base/case/tower: there is no such part (no part.json for it) (named by 'machine.build.part')")]
    [InlineData("criteria_missing", "missing 'criteria'")]
    [InlineData("criteria_empty", "'criteria' must hold at least one entry")]
    [InlineData("criteria_not_list", "'criteria' must be a list of objects")]
    [InlineData("criterion_bare_word", "'criteria[1]' must be an object")]
    [InlineData("criterion_unknown_check", "'criteria[1].check' names 'fan-spins', which is not a check the game knows")]
    [InlineData("criterion_repeated", "'criteria[2].check' names 'cover-on' twice")]
    [InlineData("criterion_words_blank", "'criteria[1].words' must not be empty")]
    [InlineData("criterion_words_missing", "missing 'criteria[1].words'")]
    [InlineData("criterion_check_missing", "missing 'criteria[1].check'")]
    [InlineData("criterion_unknown_field", "unknown key 'criteria[1].points'")]
    [InlineData("replies_missing", "missing 'notDoneReplies'")]
    [InlineData("replies_group_missing", "missing 'notDoneReplies.leftUndone'")]
    [InlineData("replies_group_empty", "'notDoneReplies.leftUndone' must hold at least one text")]
    [InlineData("replies_blank", "'notDoneReplies.leftUndone[1]' must be a non-empty text")]
    [InlineData("replies_unknown_group", "unknown key 'notDoneReplies.angry'")]
    [InlineData("drive_kind_unknown", "base/floppy/fd144: does not fit 'slot.bay_525_upper' ('machine.build.slots.slot.bay_525_upper'): the slot takes 'drive-5.25' and base/floppy/fd144 fits 'drive-3.5'")]
    [InlineData("drive_megabytes_zero", "test/hard-disk/mb-zero: 'megabytes' must be more than 0 (named by 'machine.build.slots.slot.bay_525_upper.part')")]
    [InlineData("drive_megabytes_missing", "test/hard-disk/mb-missing: missing 'megabytes' (named by 'machine.build.slots.slot.bay_525_upper.part')")]
    [InlineData("drive_part_missing", "'machine.build.slots.slot.bay_525_upper'", "part")]
    [InlineData("drive_part_unknown", "base/hard-disk/hd99: there is no such part (no part.json for it) (named by 'machine.build.slots.slot.bay_525_upper.part')")]
    [InlineData("drive_part_bad_id", "'hd40' is not a part id")]
    [InlineData("drive_slot_unknown", "base/hard-disk/hd40: 'machine.build.slots.slot.bay_9' names 'slot.bay_9', which the case 'base/case/at-desktop' does not have")]
    [InlineData("drive_slot_wrong_kind", "test/hard-disk/td35: does not fit 'slot.bay_525_upper' ('machine.build.slots.slot.bay_525_upper'): the slot takes 'drive-5.25' and test/hard-disk/td35 fits 'drive-3.5'")]
    [InlineData("drive_slot_repeated", "base/drive-cage/cage525: 'machine.build.slots.slot.bay_525_upper' names 'slot.bay_525_upper', which another part already fills")]
    [InlineData("case_slot_not_a_slot", "test/case/slot-not-a-slot: 'slots[0].point' is not a slot: a slot's name starts with 'slot.' (named by 'machine.build.part')")]
    [InlineData("case_slot_takes_blank", "test/case/takes-blank: 'slots[0].takes' must not be empty (named by 'machine.build.part')")]
    [InlineData("card_kind_unknown", "test/graphics-card/kind-sound: 'cardKind' names 'sound', which is not a card the game knows (named by 'machine.build.slots.slot.motherboard.slots.slot.isa.1.part')")]
    [InlineData("card_fault_unknown", "'machine.build.slots.slot.motherboard.slots.slot.isa.1.faults' names 'melted', which is not a card fault the game knows")]
    [InlineData("card_faults_missing", "missing 'machine.build.slots.slot.motherboard.slots.slot.isa.1.faults'")]
    [InlineData("disk_line_missing", "'post.lines' must hold exactly one line with both {disk} and {mb}")]
    [InlineData("old_shape_machine_fan", "'machine.fan' is the old format")]
    [InlineData("not_json", "not valid JSON")]
    [InlineData("not_an_object", "must be one JSON object")]
    [InlineData("build_part_missing", "'machine.build'", "part")]
    [InlineData("build_slot_key_in_root", "'machine.build.slot'")]
    [InlineData("build_slots_not_object", "'machine.build.slots'")]
    [InlineData("card_fits_no_other_slot", "base/graphics-card/vga16: 'machine.build.slots.slot.motherboard.slots.slot.isa.7' names 'slot.isa.7', which the part 'base/motherboard/mb386' does not have")]
    [InlineData("card_in_a_drive_bay", "base/graphics-card/vga16: does not fit 'slot.bay_525_lower' ('machine.build.slots.slot.bay_525_lower'): the slot takes 'drive-5.25' and base/graphics-card/vga16 fits 'isa'")]
    [InlineData("card_kind_missing_in_part", "test/graphics-card/kind-missing: missing 'cardKind' (named by 'machine.build.slots.slot.motherboard.slots.slot.isa.1.part')")]
    [InlineData("card_twice", "base/graphics-card/vga16: does not fit 'slot.bay_35' ('machine.build.slots.slot.bay_35'): the slot takes 'drive-3.5' and base/graphics-card/vga16 fits 'isa'")]
    [InlineData("case_not_a_case", "base/fan/f80: 'machine.build.part' is a fan, which is not a case the game knows")]
    [InlineData("case_with_no_slots", "base/motherboard/mb386: 'machine.build.slots.slot.motherboard' names 'slot.motherboard', which the case 'test/case/no-slots' does not have")]
    [InlineData("drive_entry_old_kind", "'machine.build.slots.slot.bay_525_upper.slots.slot.drive_35.kind'")]
    [InlineData("drive_entry_old_megabytes", "'machine.build.slots.slot.bay_525_upper.slots.slot.drive_35.megabytes'")]
    [InlineData("drive_in_the_bay_for_3_5", "base/drive-cage/cage525: does not fit 'slot.bay_35' ('machine.build.slots.slot.bay_35'): the slot takes 'drive-3.5' and base/drive-cage/cage525 fits 'drive-5.25'")]
    [InlineData("faults_on_a_disk", "base/hard-disk/hd40: 'machine.build.slots.slot.bay_525_upper.slots.slot.drive_35.faults' is for a graphics card, and this is a hard-disk: no fault of it is known to the game")]
    [InlineData("motherboard_missing_slot_on_case", "base/motherboard/mb386: 'machine.build.slots.slot.mainboard' names 'slot.mainboard', which the case 'base/case/at-desktop' does not have")]
    [InlineData("old_card_name_and_price", "'card' is the old format: 'stock' names the part for sale, and its own file gives its name and price")]
    [InlineData("old_case_models", "'caseModels' is the old format: the case is a part, and its own file gives its slots and 'noiseReductionDb'")]
    [InlineData("old_machine_card", "'machine.card' is the old format: the machine is a tree of parts under 'machine.build', each named in its slot, and the parts' own files give their facts")]
    [InlineData("old_machine_case", "'machine.case' is the old format: the machine is a tree of parts under 'machine.build', each named in its slot, and the parts' own files give their facts")]
    [InlineData("old_machine_drives", "'machine.drives' is the old format: the machine is a tree of parts under 'machine.build', each named in its slot, and the parts' own files give their facts")]
    [InlineData("old_machine_power_supply", "'machine.powerSupply' is the old format: the machine is a tree of parts under 'machine.build', each named in its slot, and the parts' own files give their facts")]
    [InlineData("power_supply_twice", "base/power-supply/abc1: does not fit 'slot.bay_525_lower' ('machine.build.slots.slot.bay_525_lower'): the slot takes 'drive-5.25' and base/power-supply/abc1 fits 'power-supply'")]
    [InlineData("stock_bad_id", "'vga16' is not a part id: it must be <library>/<kind>/<model>, each of lower-case letters and digits with single hyphens between (named by 'stock')")]
    [InlineData("stock_missing", "missing 'stock'")]
    [InlineData("stock_no_price", "test/graphics-card/price-missing: 'stock' names a part with no price: its file needs 'price' to be sold")]
    [InlineData("stock_not_the_fitted_card", "test/graphics-card/vga60: 'stock' names a card that is not the one fitted ('base/graphics-card/vga16'): there is one card model for now")]
    [InlineData("stock_unknown_part", "base/graphics-card/vga99: there is no such part (no part.json for it) (named by 'stock')")]
    public void Each_invalid_fixture_is_refused_with_an_error_that_names_its_key(string fixture, string expected, string? also = null)
    {
        var result = Invalid(fixture);
        Assert.False(result.IsValid);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
        Assert.Contains(also ?? expected, result.Error, StringComparison.Ordinal);
    }

    // A machine may have none of a part (Kieron, 21 Dec 2026): the job loads, and the part is simply not there.
    [Theory]
    [InlineData("machine_no_memory")]
    [InlineData("fan_missing")]
    [InlineData("fan_slots_empty")]
    [InlineData("power_supply_missing")]
    [InlineData("card_missing")]
    [InlineData("disk_missing")]
    [InlineData("chassis_with_nothing")]
    [InlineData("power_supply_only")]
    public void A_job_whose_machine_leaves_a_part_out_loads(string fixture)
    {
        var result = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "bare", fixture + ".json"), TestParts.Catalogue);
        Assert.True(result.IsValid, result.Error);
    }

    [Fact]
    public void What_a_bare_machine_has_is_nothing()
    {
        var bare = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "bare", "chassis_with_nothing.json"), TestParts.Catalogue).Value;

        Assert.False(bare.Parts.HasPowerSupply);
        Assert.Null(bare.Parts.FanId);
        Assert.Empty(bare.Parts.Drives);
        Assert.Empty(bare.Parts.Floppies);
        Assert.Null(bare.Parts.Card);
        Assert.Null(bare.Parts.CardPart);
        Assert.Null(bare.Parts.CardConnector);
        Assert.Null(bare.Parts.Board);
        Assert.Equal(0, bare.Post.MemoryKb);
        Assert.Equal(FanModel.None, bare.FanModel);

        var supplyOnly = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "bare", "power_supply_only.json"), TestParts.Catalogue).Value;
        Assert.True(supplyOnly.Parts.HasPowerSupply);
        Assert.Equal(TestMachines.ShippedFanId, supplyOnly.Parts.FanId);
        Assert.Null(supplyOnly.Parts.Board);

        var noFan = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "bare", "fan_missing.json"), TestParts.Catalogue).Value;
        Assert.True(noFan.Parts.HasPowerSupply);
        Assert.Null(noFan.Parts.FanId);
    }

    [Fact]
    public void A_shop_opens_on_a_bare_machine_and_the_machine_answers_without_throwing()
    {
        foreach (var fixture in new[] { "chassis_with_nothing", "power_supply_only" })
        {
            var data = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "bare", fixture + ".json"), TestParts.Catalogue).Value;
            var machine = TestMachines.Open(data).Machine;
            machine.PowerOn();
            machine.Advance(1);
            Assert.False(machine.HasPicture);
            Assert.Null(machine.Chassis.Motherboard);
            Assert.Empty(machine.Chassis.HardDisks);
        }
    }

    // What the types of the config record cannot refuse by themselves: a JSON null gets past 'required'.
    [Theory]
    [InlineData("\"name\": \"386 AT\"", "\"name\": null", "'machine.name' must not be empty")]
    [InlineData("\"part\": \"base/cpu/c386\"", "\"part\": \" \"", "'machine.build.slots.slot.motherboard.slots.slot.cpu.part' must not be empty")]
    [InlineData("{\"slot.fan\": {\"part\": \"base/fan/f80\"}}", "null", "'machine.build.slots.slot.power_supply.slots' must be an object")]
    [InlineData("{\"part\": \"base/fan/f80\"}", "null", "'machine.build.slots.slot.power_supply.slots.slot.fan' must be an object")]
    [InlineData("[\"dead-card\"]", "[null]", "'machine.build.slots.slot.motherboard.slots.slot.isa.1.faults[0]' must not be empty")]
    public void A_null_or_blank_in_the_machine_is_refused_naming_its_key(string text, string changed, string expected)
    {
        var shipped = Read("src", "Game", "data", "first_job.json");
        Assert.Contains(text, shipped, StringComparison.Ordinal);
        var result = ShopData.Parse(shipped.Replace(text, changed, StringComparison.Ordinal), TestParts.Catalogue);
        Assert.False(result.IsValid);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Reading_the_value_of_a_refused_parse_throws()
    {
        Assert.Throws<InvalidOperationException>(() => Invalid("missing_customer").Value);
    }

    [Fact]
    public void A_null_text_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => ShopData.Parse(null!, TestParts.Catalogue));
        Assert.Throws<ArgumentNullException>(() => ShopData.Parse("{}", null!));
    }

    [Fact]
    public void The_shipped_job_names_the_hard_disk_part_and_its_slot_and_takes_its_size_from_the_part_file()
    {
        const int DiskMegabytes = 40;
        var cage = Shipped().Parts.Build.Parts.Single(f => f.Slot == "slot.bay_525_upper");
        Assert.Equal("base/drive-cage/cage525", cage.Part.Id);
        Assert.Equal("Drive cage", cage.Part.Name);
        Assert.Equal("drive-5.25", Shipped().CaseModel.Slots[cage.Slot]);
        var fitted = Assert.Single(cage.Parts);
        Assert.Equal("base/hard-disk/hd40", fitted.Part.Id);
        Assert.Equal("slot.drive_35", fitted.Slot);
        Assert.Equal("Hard disk", fitted.Part.Name);
        Assert.Equal(DiskMegabytes, Shipped().Parts.Drives[0].Megabytes);
        Assert.Equal("drive-3.5", Assert.Single(cage.Part.Slots).Takes);
    }

    [Fact]
    public void The_shipped_job_is_a_tree_the_case_holds_the_motherboard_with_the_card_the_power_supply_with_its_fan_and_the_disk()
    {
        const double FanDecibels = 2.5; // today's fan, written out here and not read from its file (0019 AC3)
        var parts = Shipped().Parts;
        Assert.Equal("base/case/at-desktop", parts.Build.Part.Id);
        Assert.Equal(["base/motherboard/mb386", "base/power-supply/abc1", "base/drive-cage/cage525", "base/floppy-drive/fd35"], parts.Build.Parts.Select(f => f.Part.Id));
        Assert.Equal(["slot.motherboard", "slot.power_supply", "slot.bay_525_upper", "slot.bay_35"], parts.Build.Parts.Select(f => f.Slot));
        var board = parts.Build.Parts[0];
        Assert.Equal(["base/cpu/c386", "base/memory/simm1m", "base/memory/simm1m", "base/memory/simm1m", "base/memory/simm1m", "base/graphics-card/vga16", "base/drive-controller/dc16"], board.Parts.Select(f => f.Part.Id));
        var card = board.Parts.Single(f => f.Part.Kind == CardKinds.GraphicsCardKindId);
        Assert.Equal("base/graphics-card/vga16", card.Part.Id);
        Assert.Equal("slot.isa.1", card.Slot);
        Assert.IsType<DeadCardFault>(Assert.Single(card.Faults));
        Assert.Equal(parts.CardPart, card.Part);
        var supply = parts.Build.Parts[1];
        var fan = Assert.Single(supply.Parts);
        Assert.Equal("base/fan/f80", fan.Part.Id);
        Assert.Equal("slot.fan", fan.Slot);
        Assert.Empty(fan.Parts);
        Assert.Equal(fan.Part.Id, parts.FanId);
        Assert.Equal(FanDecibels, Shipped().FanModel.VolumeDecibels);
    }

    [Fact]
    public void The_shipped_job_holds_no_fact_of_any_part_at_any_depth()
    {
        // 0019 R3, AC4: the job names the parts and their slots, and the faults of this customer's card; every fact is in the parts' own files
        var job = Read("src", "Game", "data", "first_job.json");
        foreach (var fact in new[] { "volumeDb", "megabytes", "noiseReductionDb", "cardKind", "price", "fits", "\"name\": \"VGA", "caseModels", "fanModels", "psu-fan" })
        {
            Assert.DoesNotContain(fact, job, StringComparison.Ordinal);
        }

        using var document = System.Text.Json.JsonDocument.Parse(Read("src", "Game", "data", "first_job.json"));
        var entry = document.RootElement.GetProperty("machine").GetProperty("build");
        Assert.Equal(["part", "slots"], entry.EnumerateObject().Select(p => p.Name));
        Assert.All(Entries(entry), e => Assert.All(e.EnumerateObject().Select(p => p.Name), key => Assert.Contains(key, new[] { "part", "slots", "faults" })));
    }

    private static IEnumerable<System.Text.Json.JsonElement> Entries(System.Text.Json.JsonElement entry)
    {
        yield return entry;
        if (entry.TryGetProperty("slots", out var slots))
        {
            foreach (var child in slots.EnumerateObject().SelectMany(slot => Entries(slot.Value)))
            {
                yield return child;
            }
        }
    }

    [Fact]
    public void A_second_job_with_the_same_parts_loads_with_other_values_and_no_part_fact_of_its_own()
    {
        var other = Read("src", "Game", "data", "first_job.json").Replace("Mrs Edna Fairweather", "Mr Test", StringComparison.Ordinal).Replace("[\"dead-card\"]", "[]", StringComparison.Ordinal);
        var parsed = ShopData.Parse(other, TestParts.Catalogue);
        Assert.True(parsed.IsValid, parsed.IsValid ? string.Empty : parsed.Error);
        Assert.Equal("Mr Test", parsed.Value.Customer);
        Assert.Equal(Shipped().Parts.Drives, parsed.Value.Parts.Drives);
    }
}

public class PostScreenTests
{
    private const int MemoryKb = 4096;
    private const double CountSeconds = 2.0;
    private const double LineSeconds = 0.5;
    private const double MidCount = 0.5; // the share of the count done at one moment
    private const double EarlyCount = 0.25; // a share done earlier than MidCount
    private const double Margin = 0.01; // just past an instant, clear of rounding
    private const string Prompt = @"C:\>";
    private static readonly string[] Texts = ["first line", "second line"];

    private static PostScreen Screen() => new(new PostScript(MemoryKb, CountSeconds, LineSeconds, "Memory: {kb} KB", Texts, Prompt));

    private static double AfterLines(int lines) => CountSeconds + (lines * LineSeconds);

    private static string Counted(int kb) => $"Memory: {kb} KB";

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    public void Nothing_is_shown_before_the_boot(double seconds)
    {
        Assert.Empty(Screen().LinesAt(seconds));
    }

    [Fact]
    public void The_count_starts_at_zero_and_rises_while_it_runs()
    {
        var screen = Screen();
        Assert.Equal([Counted(0)], screen.LinesAt(0));
        var halfway = screen.LinesAt(CountSeconds * MidCount);
        Assert.Equal([Counted((int)(MemoryKb * MidCount))], halfway);
        var earlier = screen.LinesAt(CountSeconds * EarlyCount);
        Assert.True(string.CompareOrdinal(earlier[0], halfway[0]) < 0);
    }

    [Fact]
    public void When_the_count_ends_the_lines_appear_one_by_one_then_the_prompt()
    {
        var screen = Screen();
        var during = screen.LinesAt(CountSeconds - Margin);
        Assert.Single(during);
        Assert.NotEqual(Counted(MemoryKb), during[0]);
        Assert.Equal([Counted(MemoryKb)], screen.LinesAt(CountSeconds));
        Assert.Equal([Counted(MemoryKb), Texts[0]], screen.LinesAt(AfterLines(1)));
        Assert.Equal([Counted(MemoryKb), Texts[0], Texts[1]], screen.LinesAt(AfterLines(Texts.Length)));
        Assert.Equal([Counted(MemoryKb), Texts[0], Texts[1]], screen.LinesAt(AfterLines(Texts.Length) + Margin));
        Assert.Equal([Counted(MemoryKb), Texts[0], Texts[1], Prompt], screen.LinesAt(AfterLines(Texts.Length + 1)));
    }

    private const int DiskLine = 0; // the first of Texts is the disk line in the LED tests

    private static PostScreen ScreenWithDisk() => new(new PostScript(MemoryKb, CountSeconds, LineSeconds, "Memory: {kb} KB", Texts, Prompt, DiskLine));

    private static double DiskLineAppears => AfterLines(DiskLine + 1);

    private static double PromptAppears => AfterLines(Texts.Length + 1);

    [Fact]
    public void The_disk_LED_is_dark_until_the_disk_line_appears()
    {
        var screen = ScreenWithDisk();
        Assert.False(screen.DiskLedLitAt(0));
        Assert.False(screen.DiskLedLitAt(CountSeconds));
        Assert.False(screen.DiskLedLitAt(DiskLineAppears - Margin));
        Assert.False(screen.DiskLedLitAt(-1));
        Assert.False(screen.DiskLedLitAt(double.NaN));
    }

    [Fact]
    public void The_disk_LED_flickers_from_the_disk_line_until_the_prompt()
    {
        var screen = ScreenWithDisk();
        var lit = 0;
        var dark = 0;
        for (var at = DiskLineAppears; at < PromptAppears; at += PostScreen.DiskFlickerSeconds)
        {
            if (screen.DiskLedLitAt(at + Margin))
            {
                lit++;
            }
            else
            {
                dark++;
            }
        }

        Assert.True(lit > 1);
        Assert.True(dark > 1);
        Assert.True(screen.DiskLedLitAt(DiskLineAppears + Margin));
        Assert.False(screen.DiskLedLitAt(DiskLineAppears + PostScreen.DiskFlickerSeconds + Margin));
        Assert.True(screen.DiskLedLitAt(DiskLineAppears + (PostScreen.DiskFlickerSeconds + PostScreen.DiskFlickerSeconds) + Margin));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.05)]
    [InlineData(1.0)]
    [InlineData(1000.0)]
    public void The_disk_LED_is_dark_from_the_prompt_on(double after)
    {
        Assert.False(ScreenWithDisk().DiskLedLitAt(PromptAppears + after));
    }

    [Fact]
    public void A_script_without_a_disk_line_never_lights_the_LED()
    {
        var screen = Screen();
        for (var at = 0.0; at < PromptAppears + 1; at += PostScreen.DiskFlickerSeconds)
        {
            Assert.False(screen.DiskLedLitAt(at));
        }
    }

    [Fact]
    public void The_screen_is_as_big_as_its_widest_line_and_all_its_rows()
    {
        var screen = Screen();
        Assert.Equal(screen.LinesAt(double.MaxValue).Count, screen.Rows);
        Assert.Equal(screen.LinesAt(double.MaxValue).Max(line => line.Length), screen.Columns);
    }

    [Fact]
    public void The_text_is_the_lines_one_to_a_row()
    {
        var screen = Screen();
        Assert.Equal(string.Empty, screen.TextAt(-1));
        Assert.Equal(string.Join('\n', screen.LinesAt(AfterLines(1))), screen.TextAt(AfterLines(1)));
        Assert.Equal(screen.LinesAt(AfterLines(1)).Count, screen.TextAt(AfterLines(1)).Split('\n').Length);
    }

    [Fact]
    public void The_screen_stays_complete_however_long_it_is_left()
    {
        var last = Screen().LinesAt(double.MaxValue);
        Assert.Equal(Prompt, last[^1]);
        Assert.Equal(Counted(MemoryKb), last[0]);
    }

    [Fact]
    public void A_script_that_cannot_run_is_refused()
    {
        Assert.Throws<ArgumentNullException>(() => new PostScreen(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PostScreen(new PostScript(-1, CountSeconds, LineSeconds, "{kb}", Texts, Prompt)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PostScreen(new PostScript(MemoryKb, 0, LineSeconds, "{kb}", Texts, Prompt)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PostScreen(new PostScript(MemoryKb, CountSeconds, 0, "{kb}", Texts, Prompt)));
    }
}
