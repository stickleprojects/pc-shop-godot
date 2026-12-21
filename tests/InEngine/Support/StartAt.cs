using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Presentation;
using PcShop.Domain.Chassis;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Support;

/// <summary>
/// Starts a test close to the state it checks (0021 R4, R13): each helper sets the core state, lets the views catch up and returns, with no mouse and
/// no hold in between. A test that checks the way to a state (the screw hold, the drag of the cover, the card swap by the mouse) does not use one:
/// the four mouse tests and the first-job test play there. The list of helpers, and of the suites that still play there, is
/// <c>changes/0021-test-speed/start-states.md</c>; <c>tools/tests/start_states_test.sh</c> keeps the second list honest.
/// </summary>
public static class StartAt
{
    private static readonly PcShop.Core.Chassis.Place CardSlot = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.CardConnector);

    /// <summary>
    /// The case open: every cover screw out and in the tray, the cover set aside in the background. The bench is as it is after
    /// the screws and the cover have been done by hand.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench.</param>
    /// <returns>The task that ends once the cover has reached the background and the views have settled.</returns>
    public static Task CoverOff(ISceneRunner runner) => CardHelpers.TakeCoverOff(runner);

    /// <summary>
    /// The case open and the card's bracket screw out and in the tray, the dead card still seated in its slot. Starts from <see cref="CoverOff"/>, which this calls.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the cover on.</param>
    /// <returns>The task that ends once the screw has landed in the tray.</returns>
    public static async Task BracketScrewOut(ISceneRunner runner)
    {
        await CoverOff(runner);
        await ChassisStates.UndoBracket(runner);
    }

    /// <summary>
    /// The case open and the bracket screw of the card on <paramref name="connector"/> out and in the tray, the card still seated; a second card's screw can be undone
    /// the same way once the case is open. Starts from <see cref="CoverOff"/> when the cover is still on.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench.</param>
    /// <param name="connector">The connector the card is on.</param>
    /// <returns>The task that ends once the screw has landed in the tray.</returns>
    public static async Task CardScrewOut(ISceneRunner runner, string connector)
    {
        if (!BenchOf(runner).CoverControl.State.IsAside)
        {
            await CoverOff(runner);
        }

        await ChassisStates.UndoBracket(runner, connector);
    }

    /// <summary>
    /// The case open and the screws that hold the cage, a drive or the disk in the cage (the part at <paramref name="place"/>) out and in the tray, the part still fitted. Starts from
    /// <see cref="CoverOff"/> when the cover is still on.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench.</param>
    /// <param name="place">The place the part is fitted in.</param>
    /// <returns>The task that ends once the screws have landed in the tray.</returns>
    public static async Task DriveScrewsOut(ISceneRunner runner, PcShop.Core.Chassis.Place place)
    {
        if (!BenchOf(runner).CoverControl.State.IsAside)
        {
            await CoverOff(runner);
        }

        var screws = BenchOf(runner).FixingScrewsAt(place);
        var before = HudOf(runner).Tray.Tray.Count;
        foreach (var screw in screws)
        {
            screw.State.Hold(ScrewState.MaxHoldSeconds);
            screw.Apply();
        }

        await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before + screws.Count, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the screws to land in the tray");
    }

    /// <summary>
    /// The parts at <paramref name="places"/> taken out of the machine one after the other and put in the parts box: for each, its screws undone (through the chassis, as the
    /// screwdriver's hold ends), the part lifted and dropped in the box. The cover is taken off first when it is still on. A part that cannot come out stops the test with the reason.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench.</param>
    /// <param name="places">The places to empty, in an order the chassis allows (the cards, the cage and the drives, the supply, the board, the case).</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task PartsInBox(ISceneRunner runner, params PcShop.Core.Chassis.Place[] places)
    {
        if (!BenchOf(runner).CoverControl.State.IsAside)
        {
            await CoverOff(runner);
        }

        var chassis = BenchOf(runner).Shop.Machine.Chassis;
        var carry = BenchOf(runner).Cards.Carry;
        var before = HudOf(runner).Tray.Tray.Count;
        var undone = 0;
        foreach (var place in places)
        {
            IReadOnlyList<ScrewState> screws = place.Takes == PcShop.Core.Parts.Motherboard.IsaTakes ? [chassis.BracketScrew(place.Point)] : chassis.ScrewedPlaces.Contains(place) ? chassis.ScrewsOf(place) : [];
            foreach (var screw in screws)
            {
                screw.Hold(ScrewState.MaxHoldSeconds);
                undone++;
            }

            Check(carry.TryLiftFromMachine(place), $"the part at '{place.Point}' could not be lifted");
            Check(carry.Drop(CarryTarget.Box, place).Refusal, $"the part at '{place.Point}' could not be put in the box");
            await runner.SimulateFrames(TestFrames.SettleFrames);
        }

        await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before + undone, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the screws to land in the tray");
    }

    /// <summary>
    /// The dead card taken out of its slot and dropped on the bin, the slot empty. Starts from <see cref="BracketScrewOut"/>, which this calls.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the cover on.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task DeadCardBinned(ISceneRunner runner)
    {
        await BracketScrewOut(runner);
        var carry = BenchOf(runner).Cards.Carry;
        Check(carry.TryLiftFromMachine(CardSlot), "the dead card could not be lifted");
        carry.Drop(CarryTarget.Bin, CardSlot);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>
    /// The dead card in the parts box, the slot empty. Starts from <see cref="BracketScrewOut"/>, which this calls.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the cover on.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task DeadCardInBox(ISceneRunner runner)
    {
        await BracketScrewOut(runner);
        await SlotCardToBox(runner);
    }

    /// <summary>The card in the slot (its bracket screw out, the cover off, the power off) taken out and put in the parts box.</summary>
    /// <param name="runner">The scene runner of the accepted bench.</param>
    /// <param name="connector">The connector the card is on; the graphics card's by default.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task SlotCardToBox(ISceneRunner runner, string connector = ChassisStates.CardConnector)
    {
        var carry = BenchOf(runner).Cards.Carry;
        var place = PcShop.Core.Chassis.Chassis.IsaPlace(connector);
        Check(carry.TryLiftFromMachine(place), "the card could not be lifted");
        Check(carry.Drop(CarryTarget.Box, place).Refusal, "the card could not be put in the box");
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>
    /// The drive controller card in the parts box, the cover off and its bracket screw out and in the tray, the graphics card still screwed in its slot. Starts from
    /// <see cref="CardScrewOut"/>, which this calls.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the cover on.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task ControllerInBox(ISceneRunner runner)
    {
        await CardScrewOut(runner, ChassisStates.ControllerConnector);
        await SlotCardToBox(runner, ChassisStates.ControllerConnector);
    }

    /// <summary>
    /// The dead card binned, then a bought working card (the money paid) seated in the slot, its bracket screw still out. Starts from
    /// <see cref="DeadCardBinned"/>, which this calls.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the cover on.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task BoughtCardFitted(ISceneRunner runner)
    {
        await DeadCardBinned(runner);
        await FitBought(runner);
    }

    /// <summary>
    /// A working card bought (the money paid) and seated in the empty slot, its bracket screw still out; whatever lies in the parts box stays there.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the slot empty and the cover off.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task FitBought(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var carry = bench.Cards.Carry;
        Check(bench.Shop.Stock.TryTake(), "the card could not be bought");
        Check(carry.TryLiftFromRest(), "the bought card could not be lifted");
        Check(carry.Drop(CarryTarget.Slot, CardSlot).Refusal, "the bought card could not be fitted");
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>The bracket screw done up again, after <see cref="BoughtCardFitted"/> or <see cref="FitBought"/>.</summary>
    /// <param name="runner">The scene runner of the accepted bench, with a card seated and its bracket screw out.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task BracketScrewIn(ISceneRunner runner)
    {
        var bracket = BenchOf(runner).BracketScrew;
        bracket.State.Refit(ScrewState.MaxHoldSeconds);
        bracket.Apply();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>
    /// The dead card swapped for a bought working one, with the cover off: the bracket screw out and back in, the dead card in the bin, the card bought
    /// (the money paid), fitted and screwed. The machine is still off. Starts from <see cref="CoverOff"/>, which this calls.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the cover on.</param>
    /// <returns>The task that ends once the swap is done and the views have settled.</returns>
    public static async Task CardSwapped(ISceneRunner runner)
    {
        await BoughtCardFitted(runner);
        await BracketScrewIn(runner);
    }

    /// <summary>
    /// The machine switched on and its start-up delay passed, so the power-on checks have run: the lights, the fan, the beep and the screen are
    /// as they are once it has started. Works with whatever card is fitted.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the machine off.</param>
    /// <returns>The task that ends once the views have settled.</returns>
    public static async Task PoweredOn(ISceneRunner runner)
    {
        var machine = BenchOf(runner).Shop.Machine;
        machine.PowerOn();
        FinishStartUp(machine);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static void Check(Refusal? refusal, string what)
    {
        if (refusal is not null)
        {
            throw new InvalidOperationException($"{what}: {refusal}");
        }
    }
}
