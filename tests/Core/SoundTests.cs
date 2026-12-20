using System;
using System.Linq;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using Xunit;

namespace PcShop.Core.Tests;

public class SoundIdsTests
{
    [Fact]
    public void The_ids_are_distinct_and_non_empty()
    {
        Assert.All(SoundIds.All, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        Assert.Equal(SoundIds.All.Count, SoundIds.All.Distinct().Count());
    }

    [Fact]
    public void Every_beep_code_has_its_own_listed_id()
    {
        foreach (var kind in Enum.GetValues<BeepKind>())
        {
            Assert.Contains(SoundIds.For(kind), SoundIds.All);
        }

        Assert.NotEqual(SoundIds.For(BeepKind.VideoFault), SoundIds.For(BeepKind.GoodBoot));
    }

    [Fact]
    public void An_undefined_beep_code_is_an_error()
    {
        const int Undefined = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => SoundIds.For((BeepKind)Undefined));
    }
}

public class SoundCueTests
{
    [Theory]
    [InlineData("", "Click")]
    [InlineData(" ", "Click")]
    [InlineData("click", "")]
    [InlineData("click", "  ")]
    [InlineData(null, "Click")]
    [InlineData("click", null)]
    public void A_cue_needs_an_id_and_a_caption(string? id, string? caption)
    {
        Assert.ThrowsAny<ArgumentException>(() => new SoundCue(id!, caption!));
    }
}

public class SoundLogTests
{
    private const double At = 3.5;
    private const double Later = 4.25;

    [Fact]
    public void A_new_log_is_empty_so_no_sound_means_no_entry()
    {
        Assert.Empty(new SoundLog().Entries);
    }

    [Fact]
    public void Recording_keeps_the_cue_and_time_in_order_and_returns_the_line()
    {
        var log = new SoundLog();
        var click = new SoundCue(SoundIds.Click, "Click");
        var beep = new SoundCue(SoundIds.BeepVideo, "Beep: 1 long, 2 short");
        Assert.Equal("[sound] click: Click", log.Record(click, At));
        log.Record(beep, Later);
        Assert.Equal([new SoundLogEntry(click, At), new SoundLogEntry(beep, Later)], log.Entries);
    }

    [Fact]
    public void The_line_carries_the_caption_exactly_as_written()
    {
        var line = SoundLog.Line(new SoundCue(SoundIds.BeepGood, "♪ weird music ♪"));
        Assert.Equal($"{SoundLog.LinePrefix} beep.ok: ♪ weird music ♪", line);
    }

    [Fact]
    public void A_null_cue_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => SoundLog.Line(null!));
    }
}

public class CaptionsTests
{
    private static readonly SoundCue Cue = new(SoundIds.Click, "♪ weird music ♪");

    [Fact]
    public void Captions_are_on_in_a_fresh_game_and_show_the_caption_as_written()
    {
        var captions = new Captions();
        Assert.True(captions.Enabled);
        Assert.Equal(Captions.DefaultEnabled, captions.Enabled);
        Assert.Equal("♪ weird music ♪", captions.Shown(Cue));
    }

    [Fact]
    public void Off_shows_nothing_and_on_again_shows_it()
    {
        var captions = new Captions();
        captions.Set(false);
        Assert.Null(captions.Shown(Cue));
        captions.Set(true);
        Assert.NotNull(captions.Shown(Cue));
    }

    [Fact]
    public void Only_a_real_change_is_announced()
    {
        var captions = new Captions();
        var seen = new System.Collections.Generic.List<bool>();
        captions.Changed += seen.Add;
        captions.Set(true);
        captions.Set(false);
        captions.Set(false);
        Assert.Equal([false], seen);
    }

    [Fact]
    public void A_null_cue_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => new Captions().Shown(null!));
    }
}
