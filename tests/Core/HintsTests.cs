using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Domain.Parts;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC20 of change 0036: each hint is given only at or above its own lowest level, level 1 gives none, a refusal's reason is shown at every level; the slots and rows the hints work from are the chassis's.</summary>
public class HintsTests
{
    private const int BelowEveryHint = 1;
    private const int TopLevel = 10;
    private const int PartsInTheMachine = 8; // the two cards, the disk, the cage, the floppy drive, the supply, the board and the case

    private static readonly Place Desk = Chassis.Chassis.DeskPlace;
    private static readonly Place Board = Chassis.Chassis.BoardPlace;
    private static readonly Place Supply = Chassis.Chassis.SupplyPlace;

    private static IReadOnlyList<HintedRow> Rows(Shop shop, int level, Place? hovered = null) =>
        Hints.Rows(BinList.Rows(shop.Box, shop.Machine.Chassis), shop.Box, shop.Machine.Chassis, hovered, level);

    private static IPart InTheBin(Shop shop, Func<IPart, bool> which) => Enumerable.Range(0, shop.Box.Count).Select(shop.Box.At).Single(which);

    private static void PutCaseOnTheDesk(Shop shop)
    {
        var chassis = shop.Machine.Chassis;
        Assert.Null(chassis.Fit(Desk, shop.Box.TakeById(chassis.Unit)));
    }

    public static TheoryData<HintKind, int> LowestLevels => new()
    {
        { HintKind.SortList, Hints.SortAndGreyLevel },
        { HintKind.GreyList, Hints.SortAndGreyLevel },
        { HintKind.LightSlots, Hints.LightSlotsLevel },
        { HintKind.FilterList, Hints.FilterLevel },
    };

    [Theory]
    [MemberData(nameof(LowestLevels))]
    public void Each_hint_is_given_only_at_or_above_its_own_level(HintKind kind, int lowest)
    {
        Assert.Equal(lowest, Hints.LowestLevel(kind));
        for (var level = CareerSettings.LowestHintLevel; level <= CareerSettings.HighestHintLevel; level++)
        {
            Assert.Equal(level >= lowest, Hints.IsGiven(kind, level));
        }
    }

    [Fact]
    public void Level_1_gives_no_hint_and_level_10_gives_every_hint()
    {
        foreach (var kind in Enum.GetValues<HintKind>())
        {
            Assert.False(Hints.IsGiven(kind, BelowEveryHint));
            Assert.True(Hints.IsGiven(kind, TopLevel));
        }
    }

    [Fact]
    public void A_refusals_reason_is_shown_at_every_level()
    {
        for (var level = CareerSettings.LowestHintLevel; level <= CareerSettings.HighestHintLevel; level++)
        {
            Assert.True(Hints.ShowsRefusal(level));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void A_level_outside_the_range_is_a_programming_error(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Hints.IsGiven(HintKind.LightSlots, level));
        Assert.Throws<ArgumentOutOfRangeException>(() => Hints.ShowsRefusal(level));
        Assert.Throws<ArgumentOutOfRangeException>(() => Hints.LowestLevel((HintKind)(-1)));
    }

    [Fact]
    public void On_an_empty_desk_only_the_case_fits_anywhere_and_every_other_part_is_greyed_and_after_it()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        Assert.Equal([Desk], Hints.FittingPlaces(InTheBin(shop, part => part.Unit == chassis.Unit), chassis));
        Assert.Empty(Hints.FittingPlaces(InTheBin(shop, part => part is PcShop.Core.Parts.Motherboard), chassis));
        var rows = Rows(shop, TopLevel);
        Assert.Equal(PartsInTheMachine, rows.Count(row => row.Row.Unit is not null));
        Assert.Equal(chassis.Unit, rows[0].Row.Unit);
        Assert.False(rows[0].Greyed);
        Assert.All(rows.Skip(1).Where(row => row.Row.Unit is not null), row => Assert.True(row.Greyed));
    }

    [Fact]
    public void With_the_case_on_the_desk_the_board_and_the_supply_fit_their_places_and_a_card_fits_nowhere_without_a_board()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        PutCaseOnTheDesk(shop);
        var board = InTheBin(shop, part => part is PcShop.Core.Parts.Motherboard);
        var supply = InTheBin(shop, part => part is PcShop.Core.Boot.PowerSupply);
        var card = Enumerable.Range(0, shop.Box.Count).Select(shop.Box.At).First(part => part is IIsaCard);
        Assert.Equal([Board], Hints.FittingPlaces(board, chassis));
        Assert.Equal([Supply], Hints.FittingPlaces(supply, chassis));
        Assert.Empty(Hints.FittingPlaces(card, chassis));
        Assert.Equal([Board], Hints.SlotsToLight(board, chassis, TopLevel));
        Assert.Contains(Rows(shop, TopLevel), row => row.Row.Unit == card.Unit && row.Greyed);
        Assert.Contains(Rows(shop, TopLevel), row => row.Row.Unit == board.Unit && !row.Greyed);
    }

    [Fact]
    public void With_the_board_fitted_a_card_fits_every_empty_connector_and_no_drive_bay()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        PutCaseOnTheDesk(shop);
        Assert.Null(chassis.Fit(Board, shop.Box.TakeById(InTheBin(shop, part => part is PcShop.Core.Parts.Motherboard).Unit)));
        var card = Enumerable.Range(0, shop.Box.Count).Select(shop.Box.At).First(part => part is IIsaCard);
        var fits = Hints.FittingPlaces(card, chassis);
        Assert.Equal(chassis.Motherboard!.IsaConnectors.Count, fits.Count);
        Assert.All(fits, place => Assert.Equal(PcShop.Core.Parts.Motherboard.IsaTakes, place.Takes));
    }

    [Fact]
    public void Every_fitted_place_is_one_of_the_machines_places_and_the_desk_is_among_them()
    {
        var chassis = TestMachines.Open(ShopTests.Shipped()).Machine.Chassis;
        var places = chassis.Places().ToList();
        Assert.Contains(Desk, places);
        Assert.All(chassis.FittedPlaces(), place => Assert.Contains(place, places));
        Assert.Contains(places, place => chassis.PartAt(place) is null);
    }

    [Fact]
    public void Below_the_sort_and_grey_level_the_list_is_as_the_bin_has_it_and_nothing_is_greyed()
    {
        var shop = TestMachines.OpenApart();
        var plain = BinList.Rows(shop.Box, shop.Machine.Chassis);
        var rows = Rows(shop, Hints.SortAndGreyLevel - 1);
        Assert.Equal(plain, rows.Select(row => row.Row));
        Assert.All(rows, row => Assert.False(row.Greyed));
        Assert.Equal(plain, Rows(shop, BelowEveryHint).Select(row => row.Row));
    }

    [Fact]
    public void At_the_sort_and_grey_level_the_case_comes_first_in_the_list_and_the_rest_keep_the_bins_order()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        var plain = BinList.Rows(shop.Box, chassis);
        var rows = Rows(shop, Hints.SortAndGreyLevel);
        Assert.Equal(chassis.Unit, rows[0].Row.Unit);
        Assert.Equal(plain.Where(row => row.Unit != chassis.Unit), rows.Skip(1).Select(row => row.Row));
        Assert.True(rows.Skip(1).Where(row => row.Row.Unit is not null).All(row => row.Greyed));
    }

    [Fact]
    public void The_screws_row_is_last_when_sorted_and_never_greyed()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        PutCaseOnTheDesk(shop);
        var screw = chassis.Screws[0];
        screw.Hold(ScrewHold);
        var rows = Rows(shop, TopLevel);
        Assert.Null(rows[^1].Row.Unit);
        Assert.False(rows[^1].Greyed);
    }

    private const double ScrewHold = ScrewState.DefaultHoldSeconds;

    [Fact]
    public void Hovering_an_empty_slot_filters_the_list_to_the_parts_that_fit_it_at_the_filter_level_and_not_below()
    {
        var shop = TestMachines.OpenApart();
        PutCaseOnTheDesk(shop);
        var board = InTheBin(shop, part => part is PcShop.Core.Parts.Motherboard);
        var filtered = Rows(shop, Hints.FilterLevel, Board);
        Assert.Equal([board.Unit], filtered.Select(row => row.Row.Unit));
        var unfiltered = BinList.Rows(shop.Box, shop.Machine.Chassis).Count;
        Assert.Equal(unfiltered, Rows(shop, Hints.FilterLevel - 1, Board).Count);
        Assert.Equal(unfiltered, Rows(shop, Hints.FilterLevel).Count);
    }

    [Fact]
    public void Hovering_a_slot_leaves_out_the_screws_row_and_a_taken_slot_filters_everything_out()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        PutCaseOnTheDesk(shop);
        chassis.Screws[0].Hold(ScrewHold);
        Assert.DoesNotContain(Rows(shop, TopLevel, Supply), row => row.Row.Unit is null);
        Assert.Null(chassis.Fit(Board, shop.Box.TakeById(InTheBin(shop, part => part is PcShop.Core.Parts.Motherboard).Unit)));
        Assert.Empty(Rows(shop, TopLevel, Board));
    }

    [Fact]
    public void No_slot_lights_up_for_no_part_in_hand_or_below_the_light_level()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        Assert.Empty(Hints.SlotsToLight(null, chassis, TopLevel));
        var theCase = InTheBin(shop, part => part.Unit == chassis.Unit);
        Assert.Empty(Hints.SlotsToLight(theCase, chassis, Hints.LightSlotsLevel - 1));
        Assert.Empty(Hints.SlotsToLight(theCase, chassis, BelowEveryHint));
        Assert.Equal([Desk], Hints.SlotsToLight(theCase, chassis, Hints.LightSlotsLevel));
    }

    [Fact]
    public void A_null_argument_is_a_programming_error()
    {
        var shop = TestMachines.OpenApart();
        var chassis = shop.Machine.Chassis;
        var rows = BinList.Rows(shop.Box, chassis);
        Assert.Throws<ArgumentNullException>(() => Hints.FittingPlaces(null!, chassis));
        Assert.Throws<ArgumentNullException>(() => Hints.FittingPlaces(shop.Box.At(0), null!));
        Assert.Throws<ArgumentNullException>(() => Hints.SlotsToLight(null, null!, TopLevel));
        Assert.Throws<ArgumentNullException>(() => Hints.Rows(null!, shop.Box, chassis, null, TopLevel));
        Assert.Throws<ArgumentNullException>(() => Hints.Rows(rows, null!, chassis, null, TopLevel));
        Assert.Throws<ArgumentNullException>(() => Hints.Rows(rows, shop.Box, null!, null, TopLevel));
    }
}
