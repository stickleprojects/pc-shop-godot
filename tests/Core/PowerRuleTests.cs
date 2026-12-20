using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC7, AC8 (R7, R8): the power fitted parts draw is summed per rail against the power supply's, and nothing about it is stored.</summary>
public class PowerRuleTests
{
    private const string Rail5 = "+5V";
    private const string Rail12 = "+12V";
    private const string SupplyId = "test/power-supply/box";
    private const string SupplySlot = "slot.supply";
    private const double Supplied = 5;
    private const double Own = 2;
    private const double Contained = 2;
    private const double Extra = 2;
    private const double Bigger = 10;
    private const double Shortfall = 1;
    private const int BothRails = 2;

    private static PartPower Draw(string rail, double amps) => new(new Dictionary<string, PowerFigure> { [rail] = new(amps, "test sheet") }, new Dictionary<string, PowerFigure>());

    private static PartPower Supply(string rail, double amps) => new(new Dictionary<string, PowerFigure>(), new Dictionary<string, PowerFigure> { [rail] = new(amps, "test sheet") });

    private static FittedPart Supplier(double amps, string rail = Rail5) =>
        Fitted(Plain(SupplyId, null) with { Power = Supply(rail, amps) }, SupplySlot);

    private static FittedPart Drawing(string id, string slot, string rail, double amps, params FittedPart[] inside) =>
        Fitted(Plain(id, null) with { Power = Draw(rail, amps) }, slot, inside);

    private static FittedPart Case(params FittedPart[] parts) => Fitted(Plain(CaseId, null), string.Empty, parts);

    private static List<MachineProblem> Power(FittedPart machine) =>
        machine.Problems(Conditions(GoodModels())).Where(problem => problem.Kind == PowerRule.Kind).ToList();

    [Fact]
    public void A_rail_drawn_over_what_the_supply_gives_is_an_error_naming_the_rail_and_both_amounts()
    {
        var machine = Case(Supplier(Supplied), Drawing(BoardId, BoardSlot, Rail5, Supplied + Extra));
        var problem = Assert.Single(Power(machine));
        Assert.Equal(new MachineProblem($"{SupplyId} (in {SupplySlot} of {CaseId})", PowerRule.Kind, "cannot carry what is fitted on +5V: 7.00 A drawn against 5.00 A supplied", Severity.Error), problem);
    }

    [Fact]
    public void A_rail_drawn_within_or_exactly_at_what_the_supply_gives_is_fine()
    {
        Assert.Empty(Power(Case(Supplier(Supplied), Drawing(BoardId, BoardSlot, Rail5, Supplied - Extra))));
        Assert.Empty(Power(Case(Supplier(Supplied), Drawing(BoardId, BoardSlot, Rail5, Supplied))));
    }

    [Fact]
    public void A_parts_draw_is_its_own_plus_that_of_the_parts_in_it()
    {
        var card = Drawing(CardId, CardSlot, Rail5, Contained);
        var board = Drawing(BoardId, BoardSlot, Rail5, Own, card);
        Assert.Empty(Power(Case(Supplier(Own + Contained), board)));
        var problem = Assert.Single(Power(Case(Supplier(Own + Contained - Shortfall), board)));
        Assert.Contains("4.00 A drawn against 3.00 A supplied", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Drives_are_summed_against_the_supply_and_not_the_motherboard_and_each_rail_on_its_own()
    {
        var board = Drawing(BoardId, BoardSlot, Rail5, Own);
        var disk = Drawing(DriveId, BaySlot, Rail5, Own);
        Assert.Empty(Power(Case(Supplier(Own + Own), board, disk)));
        Assert.Single(Power(Case(Supplier(Own + Own - Shortfall), board, disk)));

        var onTwelve = Drawing(DriveId, BaySlot, Rail12, Own);
        var problem = Assert.Single(Power(Case(Supplier(Supplied), Drawing(BoardId, BoardSlot, Rail5, Own), onTwelve)));
        Assert.Contains("+12V: 2.00 A drawn against 0.00 A supplied", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_overdrawn_rails_are_two_errors_and_two_supplies_add_up()
    {
        var both = Fitted(Plain(BoardId, null) with { Power = new PartPower(new Dictionary<string, PowerFigure> { [Rail5] = new(Bigger, "s"), [Rail12] = new(Bigger, "s") }, new Dictionary<string, PowerFigure>()) }, BoardSlot);
        Assert.Equal(BothRails, Power(Case(Supplier(Supplied), both)).Count);
        var second = Fitted(Plain("test/power-supply/other", null) with { Power = Supply(Rail5, Supplied) }, "slot.other");
        var problem = Assert.Single(Power(Case(Supplier(Supplied), second, both)));
        Assert.Contains("+12V", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_part_with_no_power_figure_draws_nothing_and_a_machine_with_no_supply_has_nothing_to_check()
    {
        Assert.Empty(Power(Case(Supplier(Supplied), Fitted(Plain(BoardId, null), BoardSlot))));
        Assert.Empty(Power(Case(Drawing(BoardId, BoardSlot, Rail5, Bigger))));
        Assert.Empty(Power(Machine()));
    }

    [Fact]
    public void Nothing_is_stored_so_a_bigger_supply_clears_the_error_when_asked_again()
    {
        var board = Drawing(BoardId, BoardSlot, Rail5, Supplied + Extra);
        Assert.Single(Power(Case(Supplier(Supplied), board)));
        Assert.Empty(Power(Case(Supplier(Bigger), board)));
    }

    [Fact]
    public void No_type_of_the_part_tree_holds_a_problem_and_a_dead_chip_stays_on_the_part_and_is_never_listed()
    {
        var tree = new[] { typeof(FittedPart), typeof(Part), typeof(PartPower), typeof(PowerFigure), typeof(PartSlot), typeof(CardFault), typeof(DeadCardFault) };
        var holders = tree.SelectMany(type => type.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
            .OfType<System.Reflection.PropertyInfo>().Concat<System.Reflection.MemberInfo>(tree.SelectMany(type => type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)))
            .Select(member => member switch { System.Reflection.PropertyInfo property => property.PropertyType, System.Reflection.FieldInfo field => field.FieldType, _ => typeof(object) });
        Assert.DoesNotContain(holders, type => type == typeof(MachineProblem) || (type.IsGenericType && type.GetGenericArguments().Contains(typeof(MachineProblem))));

        var dead = new FittedPart(Plain(CardId, null), CardSlot, [], [new DeadCardFault()]);
        var machine = Case(Supplier(Supplied), dead);
        Assert.DoesNotContain(machine.Problems(Conditions(GoodModels())), problem => problem.Kind == PowerRule.Kind);
        Assert.IsType<DeadCardFault>(Assert.Single(machine.Parts[1].Faults));
    }
}
