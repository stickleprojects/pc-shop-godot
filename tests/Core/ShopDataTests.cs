using System;
using System.IO;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

public class ShopDataTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("project.godot not found above the test");
    }

    private static string Read(params string[] path) => File.ReadAllText(Path.Combine([RepoRoot(), .. path]));

    private static ShopData Shipped() => ShopData.Parse(Read("data", "first_job.json"), TestParts.Catalogue).Value;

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
        Assert.Equal(new MachineInfo("386 AT", Year, ShippedStartUpSeconds, "at-desktop"), data.Machine);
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
        Assert.Equal(new PowerSupply(TestMachines.ShippedFanId), parts.PowerSupply);
        Assert.Equal([new HardDisk(DiskMegabytes)], parts.Drives);
        Assert.Equal(CardKind.Vga, parts.Card.Kind);
        Assert.Equal(StageAnswer.Dead, parts.Card.Answer());
        Assert.True(parts.Card.LooksBurnt);
    }

    [Fact]
    public void The_shop_builds_its_machine_from_the_data_parts()
    {
        var alt = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value;
        var machine = Shop.Open(alt).Machine;
        Assert.Equal(new PowerSupply("test/fan/quiet"), machine.PowerSupply);
        Assert.Equal(alt.Parts.Drives, machine.Drives);
        Assert.True(machine.Slot.Card!.IsWorking);
    }

    [Fact]
    public void The_repaired_first_jobs_machine_shows_todays_start_up_text_and_ends_with_the_good_beep()
    {
        var parts = Shipped().Parts;
        var machine = new Machine(parts.PowerSupply, Card.WorkingVga, parts.Drives, 0);
        var result = machine.Post();
        Assert.True(result.Boots);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
        Assert.Equal(
            [
                "Memory test: 4096 KB",
                "Millbrook System ROM v1.04",
                "Keyboard ... found",
                "Fixed disk 0 ... 40 MB",
                "Video ... VGA found",
                @"C:\>",
            ],
            new PostScreen(Shipped().Post).LinesAt(double.MaxValue));
    }

    [Fact]
    public void The_disk_line_follows_the_drive_list_for_each_size_and_each_drive()
    {
        const int AltMegabytes = 120;
        Assert.Contains("Fixed disk 0 ... 40 MB", Shipped().Post.Lines);
        var post = Shipped().Post;
        Assert.Equal("Fixed disk 0 ... 40 MB", post.Lines[post.DiskLineIndex!.Value]);
        var alt = ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value;
        Assert.Equal([new HardDisk(AltMegabytes)], alt.Parts.Drives);
        Assert.Equal(["Tanner Test ROM 2.0", "Disk 0 ... 120 MB"], alt.Post.Lines);
        var two = Read("tests", "Core", "Fixtures", "shop", "valid_alt.json")
            .Replace(
                "\"drives\": [{ \"part\": \"test/hard-disk/td120\", \"slot\": \"slot.bay_525_upper\" }]",
                "\"drives\": [{ \"part\": \"test/hard-disk/td120\", \"slot\": \"slot.bay_525_upper\" }, { \"part\": \"test/hard-disk/td200\", \"slot\": \"slot.bay_525_lower\" }]",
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
        Assert.Throws<ArgumentNullException>(() => PostScreen.DriveLine(null!, 0, new HardDisk(1)));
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
            new[] { "machine.powerSupply.part", "machine.powerSupply.slot", "machine.powerSupply.slots", "machine.drives", "machine.drives[].part", "machine.drives[].slot", "caseModels.<id>.slots", "machine.card.kind", "machine.card.faults", "{disk}", "{mb}" },
            key => Assert.Contains(key, docs, StringComparison.Ordinal));
    }

    [Fact]
    public void The_shipped_job_lists_the_five_checks_in_order_with_their_words()
    {
        Assert.Equal(
            [
                new SuccessCriterion(CriterionCheck.ShowsPicture, "Shows a picture"),
                new SuccessCriterion(CriterionCheck.BootsWithoutFault, "Boots, no faults"),
                new SuccessCriterion(CriterionCheck.CardSecure, "Card secure"),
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
        Assert.NotEmpty(data.CaseModels);
        Assert.Equal(ShippedFanDecibels, data.FanModel.VolumeDecibels);
        Assert.All(data.CaseModels.Values, model => Assert.True(model.NoiseReductionDecibels >= 0));
        Assert.Same(data.CaseModels[data.Machine.CaseId], data.CaseModel);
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
        var machine = Shop.Open(ShopData.Parse(Read("tests", "Core", "Fixtures", "shop", "valid_alt.json"), TestParts.Catalogue).Value).Machine;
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
    [InlineData("price_zero", "'card.price' must be more than 0")]
    [InlineData("year_text", "'machine.year' must be a whole number")]
    [InlineData("year_huge", "'machine.year' must be a whole number")]
    [InlineData("pattern_bad_symbol", "'beeps.patterns.video' must be made of")]
    [InlineData("pattern_empty", "'beeps.patterns.ok' must not be empty")]
    [InlineData("long_ms_zero", "'beeps.longMs' must be more than 0")]
    [InlineData("count_seconds_zero", "'post.countSeconds' must be a number more than 0")]
    [InlineData("count_seconds_text", "'post.countSeconds' must be a number")]
    [InlineData("memory_line_no_placeholder", "'post.memoryLine' must contain {kb}")]
    [InlineData("lines_empty", "'post.lines' must hold at least one text")]
    [InlineData("lines_not_list", "'post.lines' must be a list of texts")]
    [InlineData("lines_item_not_text", "'post.lines[1]' must be a non-empty text")]
    [InlineData("machine_not_object", "'machine' must be an object")]
    [InlineData("sound_caption_blank", "'sounds.click.caption' must not be empty")]
    [InlineData("start_up_missing", "missing 'machine.startUpSeconds'")]
    [InlineData("start_up_negative", "'machine.startUpSeconds' must be a number, 0 or more")]
    [InlineData("fan_volume_missing", "test/fan/vol-missing: missing 'volumeDb' (named by 'machine.powerSupply.slots.slot.fan.part')")]
    [InlineData("fan_volume_negative", "test/fan/vol-negative: 'volumeDb' must be a number, 0 or more (named by 'machine.powerSupply.slots.slot.fan.part')")]
    [InlineData("noise_reduction_missing", "missing 'caseModels.slim-tower.noiseReductionDb'")]
    [InlineData("noise_reduction_negative", "'caseModels.slim-tower.noiseReductionDb' must be a number, 0 or more")]
    [InlineData("unknown_fan_model", "base/fan/jet: there is no such part (no part.json for it) (named by 'machine.powerSupply.slots.slot.fan.part')")]
    [InlineData("power_supply_old_fan", "'machine.powerSupply.fan' is the old format")]
    [InlineData("fan_models_old", "'fanModels' is the old format")]
    [InlineData("power_supply_part_missing", "missing 'machine.powerSupply.part'")]
    [InlineData("power_supply_part_unknown", "base/power-supply/nope: there is no such part (no part.json for it) (named by 'machine.powerSupply.part')")]
    [InlineData("power_supply_part_bad_id", "'abc1' is not a part id")]
    [InlineData("power_supply_slot_missing", "missing 'machine.powerSupply.slot'")]
    [InlineData("power_supply_slot_unknown", "base/power-supply/abc1: 'machine.powerSupply.slot' names 'slot.psu', which the case 'at-desktop' does not have")]
    [InlineData("power_supply_slot_wrong_kind", "base/power-supply/abc1: does not fit 'slot.bay_525_upper' ('machine.powerSupply.slot'): the slot takes 'drive-5.25' and base/power-supply/abc1 fits 'power-supply'")]
    [InlineData("power_supply_not_a_power_supply", "base/fan/f80: 'machine.powerSupply.part' is a fan, which is not a power supply the game knows")]
    [InlineData("power_supply_unknown_key", "unknown key 'machine.powerSupply.watts'")]
    [InlineData("fan_missing", "base/power-supply/abc1: it has no fan: 'machine.powerSupply.slots' must fill a slot with a fan part")]
    [InlineData("fan_slots_empty", "base/power-supply/abc1: it has no fan")]
    [InlineData("fan_part_missing", "missing 'machine.powerSupply.slots.slot.fan.part'")]
    [InlineData("fan_part_unknown_in_slot", "base/fan/nope: there is no such part (no part.json for it) (named by 'machine.powerSupply.slots.slot.fan.part')")]
    [InlineData("fan_slot_unknown", "base/fan/f80: 'machine.powerSupply.slots.slot.fan2' names 'slot.fan2', which the part 'base/power-supply/abc1' does not have")]
    [InlineData("fan_slot_wrong_kind", "base/hard-disk/hd40: does not fit 'slot.fan' ('machine.powerSupply.slots.slot.fan'): the slot takes 'fan' and base/hard-disk/hd40 fits 'drive-5.25'")]
    [InlineData("fan_unknown_key", "unknown key 'machine.powerSupply.slots.slot.fan.rpm'")]
    [InlineData("unknown_case_model", "'machine.case' names 'tower', which 'caseModels' does not have")]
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
    [InlineData("power_supply_missing", "missing 'machine.powerSupply'")]
    [InlineData("drives_missing", "missing 'machine.drives'")]
    [InlineData("drives_empty", "'machine.drives' must hold at least one entry")]
    [InlineData("drives_not_list", "'machine.drives' must be a list of objects")]
    [InlineData("drive_kind_unknown", "base/floppy/fd144: 'machine.drives[0].part' is a floppy, which is not a drive the game knows")]
    [InlineData("drive_megabytes_zero", "test/hard-disk/mb-zero: 'megabytes' must be more than 0 (named by 'machine.drives[0].part')")]
    [InlineData("drive_megabytes_missing", "test/hard-disk/mb-missing: missing 'megabytes' (named by 'machine.drives[0].part')")]
    [InlineData("drive_old_kind", "'machine.drives[0].kind' is the old format")]
    [InlineData("drive_old_megabytes", "'machine.drives[0].megabytes' is the old format")]
    [InlineData("drive_old_format", "'machine.drives[0].kind' is the old format")]
    [InlineData("drive_part_missing", "missing 'machine.drives[0].part'")]
    [InlineData("drive_slot_missing", "missing 'machine.drives[0].slot'")]
    [InlineData("drive_part_unknown", "base/hard-disk/hd99: there is no such part (no part.json for it) (named by 'machine.drives[0].part')")]
    [InlineData("drive_part_bad_id", "'hd40' is not a part id")]
    [InlineData("drive_slot_unknown", "base/hard-disk/hd40: 'machine.drives[0].slot' names 'slot.bay_9', which the case 'at-desktop' does not have")]
    [InlineData("drive_slot_wrong_kind", "test/hard-disk/td35: does not fit 'slot.bay_525_upper' ('machine.drives[0].slot'): the slot takes 'drive-5.25' and test/hard-disk/td35 fits 'drive-3.5'")]
    [InlineData("drive_slot_repeated", "base/hard-disk/hd40: 'machine.drives[1].slot' names 'slot.bay_525_upper', which another part already fills")]
    [InlineData("case_slots_missing", "missing 'caseModels.at-desktop.slots'")]
    [InlineData("case_slot_not_a_slot", "'caseModels.at-desktop.slots.bay_525_upper' is not a slot: a slot's name starts with 'slot.'")]
    [InlineData("case_slot_takes_blank", "'caseModels.at-desktop.slots.slot.bay_525_upper' must not be empty")]
    [InlineData("card_kind_unknown", "'machine.card.kind' names 'sound', which is not a card the game knows")]
    [InlineData("card_fault_unknown", "'machine.card.faults' names 'melted', which is not a card fault the game knows")]
    [InlineData("card_faults_missing", "missing 'machine.card.faults'")]
    [InlineData("disk_line_missing", "'post.lines' must hold exactly one line with both {disk} and {mb}")]
    [InlineData("old_shape_machine_fan", "'machine.fan' is the old format")]
    [InlineData("not_json", "not valid JSON")]
    [InlineData("not_an_object", "must be one JSON object")]
    public void Each_invalid_fixture_is_refused_with_an_error_that_names_its_key(string fixture, string expected)
    {
        var result = Invalid(fixture);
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
        var fitted = Shipped().Parts.FittedParts[1];
        Assert.Equal("base/hard-disk/hd40", fitted.Part.Id);
        Assert.Equal("slot.bay_525_upper", fitted.Slot);
        Assert.Equal("Hard disk", fitted.Part.Name);
        Assert.Equal(DiskMegabytes, Shipped().Parts.Drives[0].Megabytes);
        Assert.Equal("drive-5.25", Shipped().CaseModel.Slots[fitted.Slot]);
    }

    [Fact]
    public void The_shipped_job_names_the_power_supply_in_its_slot_with_the_fan_in_the_power_supplys_own_slot()
    {
        const double FanDecibels = 2.5; // today's fan, written out here and not read from its file (0019 AC3)
        var parts = Shipped().Parts;
        Assert.Equal(["base/power-supply/abc1", "base/hard-disk/hd40"], parts.FittedParts.Select(f => f.Part.Id));
        var supply = parts.FittedParts[0];
        Assert.Equal("base/power-supply/abc1", supply.Part.Id);
        Assert.Equal("slot.power_supply", supply.Slot);
        Assert.Equal("power-supply", Shipped().CaseModel.Slots[supply.Slot]);
        var fan = Assert.Single(supply.Parts);
        Assert.Equal("base/fan/f80", fan.Part.Id);
        Assert.Equal("slot.fan", fan.Slot);
        Assert.Equal("fan", Assert.Single(supply.Part.Slots).Takes);
        Assert.Empty(fan.Parts);
        Assert.Equal(new PowerSupply(fan.Part.Id), parts.PowerSupply);
        Assert.Equal(FanDecibels, Shipped().FanModel.VolumeDecibels);
    }

    [Fact]
    public void The_shipped_job_holds_no_fact_of_the_power_supply_or_its_fan()
    {
        // 0019 R3: the job names the parts and their slots; the fan's volume, names and fits are in their own files
        var job = Read("data", "first_job.json");
        Assert.DoesNotContain("volumeDb", job, StringComparison.Ordinal);
        Assert.DoesNotContain("fanModels", job, StringComparison.Ordinal);
        Assert.DoesNotContain("psu-fan", job, StringComparison.Ordinal);
    }

    [Fact]
    public void The_shipped_job_holds_no_fact_of_the_hard_disk()
    {
        // 0019 R3: the job names the disk and its slot; its size, name and fit are in its own file
        var job = Read("data", "first_job.json");
        Assert.DoesNotContain("megabytes", job, StringComparison.Ordinal);
        Assert.DoesNotContain("\"kind\": \"hard-disk\"", job, StringComparison.Ordinal);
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
        Assert.Throws<ArgumentOutOfRangeException>(() => new PostScreen(new PostScript(0, CountSeconds, LineSeconds, "{kb}", Texts, Prompt)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PostScreen(new PostScript(MemoryKb, 0, LineSeconds, "{kb}", Texts, Prompt)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PostScreen(new PostScript(MemoryKb, CountSeconds, 0, "{kb}", Texts, Prompt)));
    }
}
