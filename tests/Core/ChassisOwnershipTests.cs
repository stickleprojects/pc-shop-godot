using System;
using System.Linq;
using System.Reflection;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

// Change 0032, step 1: the machine asks the chassis, and the card's guards cannot be passed by (R2 to R5).
public class ChassisOwnershipTests
{
    private const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    // AC3: no caller tells the core where the cover is.
    [Fact]
    public void Nothing_in_the_core_takes_coverOff_from_its_caller()
    {
        const BindingFlags All = Public | BindingFlags.NonPublic;
        var parameters = typeof(Machine).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All)))
            .SelectMany(method => method.GetParameters())
            .ToList();
        Assert.NotEmpty(parameters);
        Assert.DoesNotContain(parameters, parameter => parameter.Name == "coverOff");
    }

    [Fact]
    public void The_machine_refuses_to_move_the_card_with_the_cover_on()
    {
        var machine = TestMachines.Of(Card.DeadVga);
        Assert.Equal(Refusal.CoverMustBeOff, machine.TryPull(TestMachines.CardConnector, out var card));
        Assert.Null(card);
        Assert.Equal(Refusal.CoverMustBeOff, machine.TryFit(TestMachines.CardConnector, Card.WorkingVga));
        Assert.Same(Card.DeadVga, machine.SlotCard());
    }

    // AC4: the screw is the chassis's, so seating a card and driving that screw is all there is to it.
    [Fact]
    public void A_seated_card_is_screwed_in_by_the_chassis_screw_and_reported_loose_without_it()
    {
        var machine = TestMachines.Of(Card.DeadVga);
        machine.Unscrew();
        Assert.Null(machine.TryPull(TestMachines.CardConnector, out _));
        Assert.Null(machine.TryFit(TestMachines.CardConnector, Card.WorkingVga));
        Assert.Equal(Refusal.NotScrewedIn, machine.Chassis.Secure(TestMachines.CardConnector));
        machine.Screw();
        Assert.Null(machine.Chassis.Secure(TestMachines.CardConnector));
        Assert.Equal(Refusal.BracketScrewIn, machine.TryPull(TestMachines.CardConnector, out _));
    }

    [Fact]
    public void The_slot_keeps_no_record_of_a_screw()
    {
        Assert.DoesNotContain(typeof(IsaSlot).GetMembers(Public), member => member.Name.Contains("Screw", StringComparison.OrdinalIgnoreCase));
    }

    // AC6: the guards cannot be passed by.
    [Fact]
    public void The_machine_does_not_give_out_its_slot_and_only_the_core_can_seat_or_remove()
    {
        Assert.DoesNotContain(typeof(Machine).GetProperties(Public), property => property.PropertyType == typeof(IsaSlot));
        Assert.DoesNotContain(typeof(Machine).GetMethods(Public), method => method.ReturnType == typeof(IsaSlot));
        Assert.DoesNotContain(typeof(Machine).GetFields(Public), field => field.FieldType == typeof(IsaSlot));
        Assert.DoesNotContain(typeof(IsaSlot).GetMethods(Public), method => method.Name is nameof(IsaSlot.TrySeat) or nameof(IsaSlot.TryRemove));
    }

    [Fact]
    public void A_connector_the_machine_does_not_have_is_a_programming_error()
    {
        Assert.Throws<ArgumentException>(() => TestMachines.Of(Card.DeadVga).CardIn("slot.isa.3"));
    }

    // AC7: a card boots without its bracket screw.
    [Fact]
    public void A_card_seated_and_not_screwed_in_boots_with_the_power_on()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        machine.Unscrew();
        machine.PowerOn();
        machine.Advance(0);
        Assert.True(machine.BootedSinceChange);
        Assert.True(machine.HasPicture);
    }
}
