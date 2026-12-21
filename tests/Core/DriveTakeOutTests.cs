using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;
using Xunit;

namespace PcShop.Core.Tests;

// Change 0036, milestone 2: the drive cage, the hard disk in it and the floppy drive are held by screws from the parts' data, come out and go back through the chassis,
// travel together or one after the other, drop their start-up lines when missing, and count in the hand back.
public class DriveTakeOutTests
{
    private const double Hold = ScrewState.DefaultHoldSeconds;
    private const string CageBay = "slot.bay_525_upper";
    private const string DiskSlot = "slot.drive_35";
    private const string FloppyBay = "slot.bay_35";
    private const string FloppyLine = "Floppy drive 0 ... 1440 KB";
    private const string DiskLine = "Fixed disk 0 ... 40 MB";
    private const int ScrewsEach = 2;
    private const int LinesBeyondScript = 2;
    private const string UnknownBay = "slot.bay_525_lower";
    private const int ScrewedPartsInShippedJob = 3; // the cage, the disk and the floppy drive
    private const int ShippedCardScrews = 2;
    private const int SupplyAndBoard = 2; // the places of the supply and of the board
    private const int SupplyAndBoardScrews = 10; // the power supply's 4 and the motherboard's 6 (change 0036, M3)
    private const int PartsWithIds = 3;
    private const int ChangesPerMove = 1;
    private const int DiskMegabytes = 40;
    private const int FirstId = 1;
    private const int SecondId = 2;
    private const int ThirdId = 3;
    private const int LedProbes = 100;
    private const double LedProbeStep = 0.1;
    private const double AnyTravel = 0.4;
    private const int FloppyKilobytes = 1;
    private const int ListedBays = 2;

    private static readonly Place Cage = new("drive-5.25", CageBay);
    private static readonly Place Disk = new("drive-3.5", DiskSlot, CageBay);
    private static readonly Place Floppy = new("drive-3.5", FloppyBay);

    private static Shop Open()
    {
        var shop = TestMachines.Open(ShopTests.Shipped());
        shop.Machine.OpenChassis();
        return shop;
    }

    private static void Unscrew(Shop shop, Place place)
    {
        foreach (var screw in shop.Machine.Chassis.ScrewsOf(place))
        {
            screw.Hold(Hold);
        }
    }

    private static void Screw(Shop shop, Place place)
    {
        foreach (var screw in shop.Machine.Chassis.ScrewsOf(place))
        {
            screw.Refit(Hold);
        }
    }

    private static IPart Out(Shop shop, Place place)
    {
        Unscrew(shop, place);
        Assert.Null(shop.Machine.Chassis.TakeOut(place, out var part));
        return part!;
    }

    [Fact]
    public void The_shipped_parts_data_gives_the_cage_the_disk_and_the_floppy_drive_their_screws_and_the_chassis_has_them()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        foreach (var place in new[] { Cage, Disk, Floppy })
        {
            Assert.Equal(ScrewsEach, chassis.ScrewsOf(place).Count);
            Assert.All(chassis.ScrewsOf(place), screw => Assert.False(screw.IsOut));
        }

        Assert.Equal(ScrewedPartsInShippedJob + SupplyAndBoard, chassis.ScrewedPlaces.Count);
        Assert.Equal(TestMachines.ShippedCoverScrews + ShippedCardScrews + (ScrewedPartsInShippedJob * ScrewsEach) + SupplyAndBoardScrews, chassis.Screws.Count);
        Assert.Equal([CageBay, FloppyBay, UnknownBay], chassis.BayPoints);
        Assert.Throws<ArgumentException>(() => chassis.ScrewsOf(new Place("drive-3.5", "slot.nowhere")));
        Assert.Throws<ArgumentException>(() => chassis.AddScrews(Cage, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => chassis.AddScrews(new Place("drive-3.5", "slot.other"), 0));
    }

    [Theory]
    [InlineData(CageBay, null, "drive-5.25")]
    [InlineData(DiskSlot, CageBay, "drive-3.5")]
    [InlineData(FloppyBay, null, "drive-3.5")]
    public void Each_is_held_while_any_screw_is_in_and_comes_out_when_all_are_out_and_doing_them_up_holds_it_again(string point, string? within, string takes)
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var place = new Place(takes, point, within);
        var screws = chassis.ScrewsOf(place);
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(place, out var held));
        Assert.Null(held);
        Assert.Equal("a screw is still in", Refusal.ScrewIn.Reason());
        screws[0].Hold(Hold);
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(place, out _));
        screws[1].Hold(Hold);
        Assert.Null(chassis.TakeOut(place, out var part));
        Assert.NotNull(part);
        Assert.Null(chassis.PartAt(place));
        Assert.Null(chassis.PlaceOf(part!));
        Assert.False(chassis.IsFitted(part!.Unit));
        Assert.Null(chassis.Fit(place, part));
        Assert.Equal(place, chassis.PlaceOf(part));
        Assert.True(chassis.IsFitted(part.Unit));
        Assert.All(screws, screw => screw.Refit(Hold));
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(place, out _));
        Assert.Same(part, chassis.PartAt(place));
    }

    [Fact]
    public void Taking_a_drive_out_or_fitting_it_is_refused_with_the_cover_on_or_the_power_on_and_allowed_with_them_off()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        Unscrew(shop, Floppy);
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, chassis.TakeOut(Floppy, out _));
        shop.Machine.OpenChassis();
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, chassis.TakeOut(Floppy, out _));
        shop.Machine.PowerOff();
        Assert.Null(chassis.TakeOut(Floppy, out var part));
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, chassis.Fit(Floppy, part!));
        shop.Machine.PowerOff();
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, chassis.Fit(Floppy, part!));
        shop.Machine.OpenChassis();
        Assert.Null(chassis.Fit(Floppy, part!));
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Floppy, part!));
    }

    [Fact]
    public void The_cage_comes_out_with_its_disk_in_it_and_goes_back_with_the_disk_still_fitted_in_it()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var disk = chassis.PartAt(Disk)!;
        var cage = Assert.IsType<DriveCage>(Out(shop, Cage));
        Assert.Same(disk, cage.In(DiskSlot));
        Assert.Same(disk, Assert.Single(cage.Held));
        Assert.Empty(chassis.HardDisks);
        Assert.Null(chassis.PartAt(Disk));
        Assert.Null(chassis.PlaceOf(disk));
        Assert.False(chassis.IsFitted(disk.Unit));
        Assert.Equal(Refusal.SlotEmpty, chassis.TakeOut(Cage, out _));
        Assert.Null(chassis.Fit(Cage, cage));
        Assert.Equal(Disk, chassis.PlaceOf(disk));
        Assert.Same(disk, Assert.Single(chassis.HardDisks));
        Assert.Same(cage, chassis.PartAt(Cage));
    }

    [Fact]
    public void The_disk_comes_out_of_the_cage_first_then_the_cage_and_both_go_back_with_the_disk_fitted_in_the_cage()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var disk = Out(shop, Disk);
        Assert.Empty(chassis.HardDisks);
        var cage = Assert.IsType<DriveCage>(Out(shop, Cage));
        Assert.Empty(cage.Held);
        Assert.Equal(Refusal.NoHolder, chassis.Fit(Disk, disk));
        Assert.Equal(Refusal.NoHolder, chassis.TakeOut(Disk, out _));
        Assert.Null(chassis.Fit(Cage, cage));
        Assert.Null(chassis.Fit(Disk, disk));
        Assert.Same(disk, cage.In(DiskSlot));
        Assert.Same(disk, Assert.Single(chassis.HardDisks));
        Assert.Equal(Disk, chassis.PlaceOf(disk));
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Disk, disk));
    }

    [Fact]
    public void A_cage_is_never_held_by_its_disk_whose_own_screws_stay_in_and_the_disk_still_asks_for_its_own()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(Disk, out _));
        var cage = Out(shop, Cage);
        Assert.All(chassis.ScrewsOf(Disk), screw => Assert.False(screw.IsOut));
        Assert.Null(chassis.Fit(Cage, cage));
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(Disk, out _));
    }

    [Fact]
    public void A_drive_goes_only_in_a_bay_of_the_kind_it_fits_and_only_where_the_job_has_a_bay()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var floppy = Out(shop, Floppy);
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-5.25", FloppyBay), floppy));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-3.5", "slot.nowhere"), floppy));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-3.5", FloppyBay, CageBay), floppy));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place(Motherboard.IsaTakes, "slot.isa.2"), floppy));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-3.5", FloppyBay), Card.Working(TestMachines.NewUnit())));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-3.5", FloppyBay), new Stray()));
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Disk, floppy));
        Assert.Equal(Refusal.SlotEmpty, chassis.TakeOut(new Place("drive-3.5", "slot.nowhere"), out _));
        Assert.Equal(Refusal.SlotEmpty, chassis.TakeOut(new Place("drive-5.25", UnknownBay), out _));
        Assert.Null(chassis.PartAt(new Place(Motherboard.IsaTakes, "slot.isa.9")));
        Assert.Null(chassis.PartAt(new Place("drive-3.5", DiskSlot, "slot.nowhere")));
        Assert.Null(chassis.PartAt(new Place("drive-3.5", DiskSlot, FloppyBay)));
        Assert.Null(chassis.Fit(Floppy, floppy));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-5.25", UnknownBay), floppy));
    }

    [Fact]
    public void A_drive_can_be_put_in_a_free_cage_slot_only_when_the_slot_takes_its_kind()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var floppy = Out(shop, Floppy);
        var disk = Out(shop, Disk);
        Assert.Null(chassis.Fit(Disk, floppy));
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Disk, disk));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-5.25", DiskSlot, CageBay), disk));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(new Place("drive-3.5", "slot.other", CageBay), disk));
        Assert.Equal(Disk, chassis.PlaceOf(floppy));
    }

    [Fact]
    public void A_missing_drive_drops_its_start_up_line_and_the_other_lines_stay_and_it_comes_back_when_fitted()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var script = shop.Data.Post;
        var seconds = script.CountSeconds + (script.LineSeconds * (script.Lines.Count + LinesBeyondScript));
        var board = chassis.Motherboard!;
        PcShop.Core.Bios.PostScreen Screen() => new(script, () => board.HasDriveController, chassis.IsFitted);
        var with = Screen().LinesAt(seconds);
        Assert.Contains(FloppyLine, with);
        Assert.Contains(DiskLine, with);
        var floppy = Out(shop, Floppy);
        var withoutFloppy = Screen().LinesAt(seconds);
        Assert.Equal(with.Where(line => line != FloppyLine), withoutFloppy);
        var disk = Out(shop, Disk);
        var withoutBoth = Screen().LinesAt(seconds);
        Assert.Equal(with.Where(line => line is not (FloppyLine or DiskLine)), withoutBoth);
        Assert.Null(chassis.Fit(Floppy, floppy));
        Assert.Null(chassis.Fit(Disk, disk));
        Assert.Equal(with, Screen().LinesAt(seconds));
        Out(shop, Cage);
        Assert.DoesNotContain(DiskLine, Screen().LinesAt(seconds));
        Assert.Contains(FloppyLine, Screen().LinesAt(seconds));
    }

    [Fact]
    public void The_disk_led_follows_the_first_disk_line_that_is_shown_and_never_lights_without_a_disk()
    {
        var shop = Open();
        var script = shop.Data.Post;
        var chassis = shop.Machine.Chassis;
        var screen = new PcShop.Core.Bios.PostScreen(script, () => true, chassis.IsFitted);
        var lit = script.CountSeconds + ((script.DiskLineIndex!.Value + 1) * script.LineSeconds);
        Assert.True(screen.DiskLedLitAt(lit));
        Out(shop, Floppy);
        Assert.True(new PcShop.Core.Bios.PostScreen(script, () => true, chassis.IsFitted).DiskLedLitAt(lit));
        Out(shop, Disk);
        var none = new PcShop.Core.Bios.PostScreen(script, () => true, chassis.IsFitted);
        Assert.DoesNotContain(true, Enumerable.Range(0, LedProbes).Select(step => none.DiskLedLitAt(step * LedProbeStep)));
    }

    [Fact]
    public void The_machine_starts_from_nothing_without_its_disk_and_a_change_of_drive_clears_what_the_last_boot_found()
    {
        var shop = Open();
        var machine = shop.Machine;
        var board = machine.Chassis.Motherboard!;
        Assert.NotNull(PcShop.Core.Bios.PowerOnChecks.Run(_ => PcShop.Domain.Bios.StageAnswer.Healthy, machine.Chassis.HardDisks).StartsFrom);
        var changes = 0;
        machine.Changed += () => changes++;
        var disk = Out(shop, Disk);
        Assert.False(machine.BootedSinceChange);
        Assert.False(machine.ShowedPictureSinceChange);
        Assert.Equal(ChangesPerMove, changes);
        Assert.Null(PcShop.Core.Bios.PowerOnChecks.Run(_ => PcShop.Domain.Bios.StageAnswer.Healthy, machine.Chassis.HardDisks).StartsFrom);
        Assert.Null(machine.Chassis.Fit(Disk, disk));
        Assert.NotNull(PcShop.Core.Bios.PowerOnChecks.Run(_ => PcShop.Domain.Bios.StageAnswer.Healthy, machine.Chassis.HardDisks).StartsFrom);
        Assert.Same(board, machine.Chassis.Motherboard);
        Assert.Equal(ChangesPerMove + ChangesPerMove, changes);
    }

    [Fact]
    public void A_machine_handed_back_with_a_drive_or_the_cage_missing_or_loose_is_left_undone_and_with_all_held_is_not()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
        foreach (var place in new[] { Floppy, Disk, Cage })
        {
            chassis.ScrewsOf(place)[0].Hold(Hold);
            Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
            chassis.ScrewsOf(place)[0].Refit(Hold);
            Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
            var part = Out(shop, place);
            Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
            Assert.Null(chassis.Fit(place, part));
            Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
            Screw(shop, place);
            Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
        }

        Assert.Equal(HandBackProblem.LeftUndone, CriterionCheck.CardSecure.Problem());
    }

    [Fact]
    public void A_cage_taken_out_with_its_disk_in_it_is_left_undone_until_both_are_back_and_screwed()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var cage = Out(shop, Cage);
        Assert.False(chassis.PartsHeld);
        Assert.Null(chassis.Fit(Cage, cage));
        Screw(shop, Cage);
        Assert.True(chassis.PartsHeld);
    }

    [Fact]
    public void Where_a_drive_is_comes_from_the_chassis_alone_and_two_drives_of_one_model_are_two_parts()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var floppy = chassis.PartAt(Floppy)!;
        var disk = chassis.PartAt(Disk)!;
        var cage = chassis.PartAt(Cage)!;
        Assert.Equal(PartsWithIds, new[] { floppy.Unit, disk.Unit, cage.Unit }.Distinct().Count());
        var ids = new UnitIds();
        Assert.NotEqual(new FloppyDrive(FloppyKilobytes) { Unit = ids.Next() }.Unit, new FloppyDrive(FloppyKilobytes) { Unit = ids.Next() }.Unit);
        Assert.Equal("base/floppy-drive/fd35", floppy.ModelId);
        Assert.Equal("drive-3.5", floppy.Fits);
        Assert.Equal("base/hard-disk/hd40", disk.ModelId);
        Assert.Equal("base/drive-cage/cage525", cage.ModelId);
        Assert.Equal("drive-5.25", cage.Fits);
        Assert.Single(Assert.IsType<DriveCage>(cage).Slots);
    }

    [Fact]
    public void The_saved_shape_of_a_drive_and_of_a_cage_with_its_disk_gives_back_the_same_ids_and_sizes_through_the_serialiser()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        foreach (var part in new[] { chassis.PartAt(Floppy)!, chassis.PartAt(Disk)!, chassis.PartAt(Cage)! })
        {
            var json = JsonSerializer.Serialize(PartShape.Of(part));
            var back = JsonSerializer.Deserialize<PartShape>(json)!.ToPart();
            Assert.Equal(part.Unit, back.Unit);
            Assert.Equal(part.ModelId, back.ModelId);
            Assert.Equal(part.GetType(), back.GetType());
            Assert.Equal((part as HardDisk)?.Megabytes, (back as HardDisk)?.Megabytes);
            Assert.Equal((part as FloppyDrive)?.Kilobytes, (back as FloppyDrive)?.Kilobytes);
            Assert.Equal((part as DriveCage)?.Held.Select(held => held.Unit), (back as DriveCage)?.Held.Select(held => held.Unit));
        }

        var twice = new PartShape
        {
            Unit = FirstId,
            Model = "base/drive-cage/cage525",
            Slots = [new SlotShape { Point = DiskSlot, Takes = "drive-3.5" }],
            Held = [new HeldShape { Slot = DiskSlot, Part = new PartShape { Unit = SecondId, Model = "base/hard-disk/hd40", Capacity = DiskMegabytes } }, new HeldShape { Slot = DiskSlot, Part = new PartShape { Unit = ThirdId, Model = "base/hard-disk/hd40", Capacity = DiskMegabytes } }],
        };
        Assert.Throws<InvalidOperationException>(() => twice.ToPart());
    }

    [Fact]
    public void A_chassis_given_two_lists_of_drives_puts_each_in_a_bay_of_its_own_and_one_given_bays_uses_them()
    {
        var disk = TestMachines.OneDisk[0];
        var floppy = new FloppyDrive(FloppyKilobytes) { Unit = TestMachines.NewUnit() };
        var listed = new Chassis.Chassis(AnyTravel, 0, Hold, null, null, [disk], [floppy]) { Unit = TestMachines.NewUnit() };
        Assert.Equal(ListedBays, listed.BayPoints.Count);
        Assert.Equal(new Place("drive-3.5", listed.BayPoints[0]), listed.PlaceOf(disk));
        Assert.Same(floppy, Assert.Single(listed.FloppyDrives));
        var bays = new Chassis.Chassis(AnyTravel, 0, Hold, null, null, null, null, [new DriveBay("drive-5.25", "slot.a", null), new DriveBay("drive-3.5", "slot.b", disk)]) { Unit = TestMachines.NewUnit() };
        Assert.Equal(["slot.a", "slot.b"], bays.BayPoints);
        Assert.Same(disk, Assert.Single(bays.HardDisks));
        bays.DragCover(bays.Cover.Travel);
        Assert.Null(bays.TakeOut(new Place("drive-3.5", "slot.b"), out var taken));
        Assert.Same(disk, taken);
        Assert.Empty(bays.HardDisks);
    }

    [Fact]
    public void A_part_with_no_screws_in_its_data_has_none_and_the_docs_describe_the_key()
    {
        var shop = TestMachines.Open(ShopTests.Alt());
        Assert.DoesNotContain(shop.Machine.Chassis.ScrewedPlaces, place => place.Takes.StartsWith("drive", StringComparison.Ordinal));
        Assert.All(new[] { "model-data.md", "shop-data.md" }, file => Assert.Contains("screws", System.IO.File.ReadAllText(System.IO.Path.Combine(ShopTests.RepoRoot(), "docs", file)), StringComparison.Ordinal));
    }

    private sealed class Stray : IPart
    {
        public UnitId Unit { get; } = TestMachines.NewUnit();

        public string ModelId => "base/x/y";

        public string? Fits => "drive-3.5";
    }
}
