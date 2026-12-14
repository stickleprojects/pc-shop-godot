using System;
using Xunit;

namespace PcShop.Core.Tests;

public class FaultSetTests
{
    private const bool CoverOff = true;

    [Fact]
    public void There_is_exactly_one_fault_the_dead_VGA_card()
    {
        Assert.Equal([Fault.DeadVgaCard], FaultSet.All);
        Assert.Single(Enum.GetValues<Fault>());
    }

    [Fact]
    public void A_machine_with_the_dead_card_has_the_fault_and_one_with_a_working_card_has_none()
    {
        Assert.Equal([Fault.DeadVgaCard], FaultSet.Present(new Machine(Card.DeadVga)));
        Assert.Empty(FaultSet.Present(new Machine(Card.WorkingVga)));
    }

    [Fact]
    public void An_emptied_machine_has_no_fault_card_in_it()
    {
        var machine = new Machine(Card.DeadVga);
        machine.TryUnscrew(CoverOff);
        machine.TryPull(CoverOff, out _);
        Assert.Empty(FaultSet.Present(machine));
    }

    [Fact]
    public void A_null_machine_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => FaultSet.Present(null!));
    }
}
