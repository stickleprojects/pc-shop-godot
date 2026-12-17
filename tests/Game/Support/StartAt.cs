using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using PcShop.Core;
using PcShop.Game;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>
/// Starts a test close to the state it checks (0021 R4, R13): each helper sets the core state, lets the views catch up and returns, with no mouse and
/// no hold in between. A test that checks the way to a state (the screw hold, the drag of the cover, the card swap by the mouse) does not use one:
/// the four mouse tests and the first-job test play there. The list of helpers, and of the suites that still play there, is
/// <c>changes/0021-test-speed/start-states.md</c>; <c>tools/tests/start_states_test.sh</c> keeps the second list honest.
/// </summary>
internal static class StartAt
{
    /// <summary>
    /// The case open: every cover screw out and in the tray, the cover set aside in the background. The bench is as it is after
    /// the screws and the cover have been done by hand.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench.</param>
    /// <returns>The task that ends once the cover has reached the background and the views have settled.</returns>
    public static Task CoverOff(ISceneRunner runner) => CardHelpers.TakeCoverOff(runner);

    /// <summary>
    /// The dead card swapped for a bought working one, with the cover off: the bracket screw out and back in, the dead card in the bin, the card bought
    /// (the money paid), fitted and screwed. The machine is still off. Starts from <see cref="CoverOff"/>, which this calls.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with the cover on.</param>
    /// <returns>The task that ends once the swap is done and the views have settled.</returns>
    public static async Task CardSwapped(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        await CoverOff(runner);
        var bracket = bench.BracketScrew;
        var before = HudOf(runner).Tray.Tray.Count;
        bracket.State.Hold(ScrewState.MaxHoldSeconds);
        bracket.Apply();
        await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before + 1, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the bracket screw to land in the tray");

        var carry = bench.Cards.Carry;
        const bool coverOff = true;
        Check(carry.TryLift(CardOrigin.Slot, coverOff), "the dead card could not be lifted");
        carry.Drop(CardDropTarget.Bin, coverOff);
        Check(bench.Shop.Stock.TryTake(), "the card could not be bought");
        Check(carry.TryLift(CardOrigin.Rest, coverOff), "the bought card could not be lifted");
        var dropped = carry.Drop(CardDropTarget.Slot, coverOff);
        Check(dropped.Refusal, "the bought card could not be fitted");

        bracket.State.Refit(ScrewState.MaxHoldSeconds);
        bracket.Apply();
        await runner.SimulateFrames(TestFrames.SettleFrames);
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
