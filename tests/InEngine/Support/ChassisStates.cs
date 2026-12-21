using System;
using System.Threading.Tasks;
using GdUnit4;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using PcShop.Domain.Chassis;
using PcShop.Presentation;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Support;

/// <summary>Where the slot's card is, as a test asks it: the card is the slot's, the screw the chassis's.</summary>
public enum SlotState
{
    /// <summary>No card.</summary>
    Empty,

    /// <summary>A card, its bracket screw out.</summary>
    Seated,

    /// <summary>A card, screwed in.</summary>
    Fitted,
}

/// <summary>Asks and sets how the machine's card and its bracket screw stand, through the chassis and the machine's own guards.</summary>
public static class ChassisStates
{
    /// <summary>The connector the shipped job's graphics card is on: what the extensions below ask the machine about.</summary>
    public const string CardConnector = "slot.isa.1";

    /// <summary>The connector the shipped job's drive controller card is on.</summary>
    public const string ControllerConnector = "slot.isa.3";

    /// <summary>The card in the slot, or null.</summary>
    public static IIsaCard? SlotCard(this Machine machine) => machine.CardIn(CardConnector);

    /// <summary>Where the slot's card is.</summary>
    public static SlotState SlotState(this Machine machine) =>
        machine.SlotCard() is null ? Support.SlotState.Empty :
        machine.Chassis.Secure(CardConnector) is null ? Support.SlotState.Fitted : Support.SlotState.Seated;

    /// <summary>The bracket screw of the card on <paramref name="connector"/> undone through the chassis, and landed in the tray.</summary>
    /// <param name="runner">The scene runner of the accepted bench, with the bracket screw in.</param>
    /// <param name="connector">The connector the card is on; the graphics card's by default.</param>
    /// <returns>The task that ends once the screw has landed in the tray.</returns>
    public static async Task UndoBracket(ISceneRunner runner, string connector = CardConnector)
    {
        var bracket = BenchOf(runner).BracketScrewAt(connector);
        var before = HudOf(runner).Tray.Tray.Count;
        bracket.State.Hold(ScrewState.MaxHoldSeconds);
        bracket.Apply();
        await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before + 1, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the bracket screw to land in the tray");
    }

    /// <summary>
    /// The card pulled out of the slot and gone, its bracket screw left in the tray, with the power off. A shut chassis is opened for the reach and shut
    /// again, so nothing of the cover is drawn differently.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench.</param>
    /// <returns>The task that ends once the card is out.</returns>
    public static async Task PullSlotCard(ISceneRunner runner)
    {
        await UndoBracket(runner);
        var machine = BenchOf(runner).Shop.Machine;
        ReachingIn(machine, () => machine.TryPull(CardConnector, out _));
    }

    /// <summary>The working card seated in the empty slot, its bracket screw still out; the chassis is left as <see cref="PullSlotCard"/> leaves it.</summary>
    /// <param name="machine">The machine on the bench, with its power off and its slot empty.</param>
    public static void SeatWorkingCard(Machine machine) => ReachingIn(machine, () => machine.TryFit(CardConnector, Card.WorkingVga));

    private static void ReachingIn(Machine machine, Func<Refusal?> act)
    {
        ArgumentNullException.ThrowIfNull(machine);
        var cover = machine.Chassis.Cover;
        var shut = !cover.IsOff;
        if (shut)
        {
            cover.Drag(cover.Travel, locked: false);
        }

        var refusal = act();
        if (shut)
        {
            cover.Drag(-cover.Travel, locked: false);
        }

        if (refusal is not null)
        {
            throw new InvalidOperationException($"the card could not be moved: {refusal}");
        }
    }
}
