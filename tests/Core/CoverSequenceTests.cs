using System.Collections.Generic;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class CoverSequenceTests
{
    // A guard on Run's loop: a trip that never ends fails the test instead of hanging it.
    private const int MaxCalls = 1000;

    // The length of one call to Advance in Run.
    private const double CallSeconds = 0.05;

    // An early share of the travel time, still in the slow start of the ease, and a step of that share for checking the first moments.
    private const double EarlyShare = 0.1;
    private const double ShortStep = CoverSequence.TravelSeconds * EarlyShare;

    // How many calls the eye is made to ease for at each end of a trip, unless a test says otherwise.
    private const int EyeEasingCalls = 2;

    // A step about one frame long: short next to every leg, so it only takes a leg's first moments.
    private const double FrameLikeStep = 0.016;

    // How close to 0, and to a constant-speed pace, the cover may be after the early share: it has moved, and is behind that pace.
    private const double SlowStartMargin = 0.0001;

    // The middle of the trip. The ease is symmetric, so half the travel time brings the cover half way along; it is also where the lift peaks.
    private const double MidTrip = 0.5;

    // The travel leg must be long enough to see and short enough not to hold the player up.
    private const double ShortestTravelSeconds = 0.4;
    private const double LongestTravelSeconds = 0.8;

    // Runs a whole trip with an eye that eases for the given number of calls at each end.
    private static void Run(CoverSequence trip, int easingCalls = EyeEasingCalls)
    {
        var easing = easingCalls;
        for (var i = 0; i < MaxCalls && trip.Running; i++)
        {
            var wait = trip.Leg != CoverLeg.Travelling;
            trip.Advance(CallSeconds, wait && easing > 0);
            if (wait && easing > 0)
            {
                easing--;
            }

            if (trip.Leg == CoverLeg.Travelling)
            {
                easing = easingCalls;
            }
        }
    }

    [Fact]
    public void A_new_sequence_is_idle_and_on_the_turntable()
    {
        var trip = new CoverSequence();
        Assert.Equal(CoverLeg.Idle, trip.Leg);
        Assert.False(trip.Running);
        Assert.False(trip.Detached);
        Assert.False(trip.CanFetch);
        Assert.Equal(0, trip.Along);
    }

    [Fact]
    public void A_trip_to_the_background_eases_out_then_travels_then_eases_in()
    {
        var trip = new CoverSequence();
        var legs = new List<CoverLeg>();
        trip.LegChanged += legs.Add;

        Assert.True(trip.SendToBackground());
        Run(trip);

        Assert.Equal(new[] { CoverLeg.EasingOut, CoverLeg.Travelling, CoverLeg.EasingIn, CoverLeg.Idle }, legs);
        Assert.True(trip.ToBackground);
        Assert.True(trip.Detached);
        Assert.True(trip.CanFetch);
        Assert.Equal(1, trip.Along);
    }

    [Fact]
    public void The_cover_leaves_the_turntable_when_the_travel_starts_and_not_before()
    {
        var trip = new CoverSequence();
        trip.SendToBackground();
        trip.Advance(ShortStep, eyeEasing: true);
        Assert.Equal(CoverLeg.EasingOut, trip.Leg);
        Assert.False(trip.Detached);

        var detachedWhenTravelling = false;
        trip.LegChanged += leg => detachedWhenTravelling = leg == CoverLeg.Travelling && trip.Detached;
        trip.Advance(ShortStep, eyeEasing: false);
        Assert.Equal(CoverLeg.Travelling, trip.Leg);
        Assert.True(detachedWhenTravelling);
    }

    [Fact]
    public void The_travel_takes_its_time_and_is_slow_at_both_ends()
    {
        var trip = new CoverSequence();
        trip.SendToBackground();
        trip.Advance(0, eyeEasing: false);
        Assert.Equal(CoverLeg.Travelling, trip.Leg);
        Assert.Equal(0, trip.Along);

        trip.Advance(CoverSequence.TravelSeconds * EarlyShare, eyeEasing: false);
        Assert.InRange(trip.Along, SlowStartMargin, EarlyShare - SlowStartMargin);
        trip.Advance(CoverSequence.TravelSeconds * (MidTrip - EarlyShare), eyeEasing: false);
        Assert.Equal(MidTrip, trip.Along, TestValues.Precision);
        Assert.Equal(CoverLeg.Travelling, trip.Leg);
        trip.Advance(CoverSequence.TravelSeconds, eyeEasing: false);
        Assert.Equal(CoverLeg.EasingIn, trip.Leg);
        Assert.Equal(1, trip.Along);
    }

    [Fact]
    public void The_travel_leg_is_short_enough_to_watch()
    {
        Assert.InRange(CoverSequence.TravelSeconds, ShortestTravelSeconds, LongestTravelSeconds);
    }

    [Fact]
    public void Time_standing_still_moves_nothing_while_travelling()
    {
        var trip = new CoverSequence();
        trip.SendToBackground();
        trip.Advance(0, eyeEasing: false);
        trip.Advance(0, eyeEasing: false);
        trip.Advance(-1, eyeEasing: false);
        Assert.Equal(CoverLeg.Travelling, trip.Leg);
        Assert.Equal(0, trip.Along);
    }

    [Fact]
    public void A_fetch_runs_the_same_legs_back_and_ends_on_the_turntable()
    {
        var trip = new CoverSequence();
        trip.SendToBackground();
        Run(trip);

        var legs = new List<CoverLeg>();
        var detached = new List<bool>();
        trip.LegChanged += leg =>
        {
            legs.Add(leg);
            detached.Add(trip.Detached);
        };
        Assert.True(trip.FetchBack());
        Run(trip);

        Assert.Equal(new[] { CoverLeg.EasingOut, CoverLeg.Travelling, CoverLeg.EasingIn, CoverLeg.Idle }, legs);
        // still in the background through the eye's ease out and the travel's start; back on the turntable once it has arrived
        Assert.Equal(new[] { true, true, false, false }, detached);
        Assert.False(trip.ToBackground);
        Assert.False(trip.Detached);
        Assert.False(trip.CanFetch);
    }

    [Fact]
    public void A_trip_that_is_running_cannot_be_started_again_or_reversed()
    {
        var trip = new CoverSequence();
        Assert.True(trip.SendToBackground());
        Assert.False(trip.SendToBackground());
        Assert.False(trip.FetchBack());
        Assert.Equal(CoverLeg.EasingOut, trip.Leg);
    }

    [Fact]
    public void There_is_nothing_to_fetch_or_send_when_the_cover_is_already_there()
    {
        var trip = new CoverSequence();
        Assert.False(trip.FetchBack());
        trip.SendToBackground();
        Run(trip);
        Assert.False(trip.SendToBackground());
        Assert.True(trip.FetchBack());
    }

    [Fact]
    public void An_eye_that_never_needs_to_ease_does_not_hold_the_trip_up()
    {
        var trip = new CoverSequence();
        trip.SendToBackground();
        trip.Advance(FrameLikeStep, eyeEasing: false);
        Assert.Equal(CoverLeg.Travelling, trip.Leg);
        trip.Advance(CoverSequence.TravelSeconds, eyeEasing: false);
        trip.Advance(FrameLikeStep, eyeEasing: false);
        Assert.Equal(CoverLeg.Idle, trip.Leg);
    }

    [Fact]
    public void Idle_time_changes_nothing()
    {
        var trip = new CoverSequence();
        var raised = 0;
        trip.LegChanged += _ => raised++;
        trip.Advance(1, eyeEasing: true);
        trip.Advance(1, eyeEasing: false);
        Assert.Equal(0, raised);
        Assert.Equal(CoverLeg.Idle, trip.Leg);
    }

    // Sine at 0 and at pi is zero only to the precision of pi as a double.
    private const double LiftEpsilon = 1e-12;

    // Early in the trip, before the lift peaks, and mirrored by the same distance from the end.
    private const double EarlyTrip = 0.25;

    [Fact]
    public void The_cover_is_not_lifted_at_either_end_of_its_trip()
    {
        Assert.Equal(0, CoverSequence.Lift(0), LiftEpsilon);
        Assert.Equal(0, CoverSequence.Lift(1), LiftEpsilon);
    }

    [Fact]
    public void The_cover_is_lifted_its_full_height_in_the_middle_of_its_trip()
    {
        Assert.Equal(CoverSequence.LiftMetres, CoverSequence.Lift(MidTrip), LiftEpsilon);
    }

    [Fact]
    public void The_lift_is_the_same_on_the_way_out_and_back()
    {
        Assert.Equal(CoverSequence.Lift(EarlyTrip), CoverSequence.Lift(1 - EarlyTrip), LiftEpsilon);
        Assert.InRange(CoverSequence.Lift(EarlyTrip), LiftEpsilon, CoverSequence.LiftMetres - LiftEpsilon);
    }
}
