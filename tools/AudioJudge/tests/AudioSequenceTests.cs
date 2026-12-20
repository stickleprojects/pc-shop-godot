using System;
using System.IO;
using PcShop.Core.Audio;
using PcShop.Core;
using PcShop.Core.Tests;
using Xunit;

namespace PcShop.Tools.Tests;

public class AudioSequenceTests
{
    private const string Valid =
        """{ "pattern": "-.", "timings": { "longMs": 400, "shortMs": 120, "gapMs": 80 }, "beepSound": "beep.video", "clickSound": "click", "leadSeconds": 0.5, "toleranceMs": 30 }""";

    private static readonly BeepTimings Timings = new(LongMs: 400, ShortMs: 120, GapMs: 80); // the same as Valid's

    [Fact]
    public void A_valid_sequence_is_read()
    {
        var sequence = AudioSequence.Parse(Valid).Value;
        Assert.Equal("-.", sequence.Pattern);
        Assert.Equal(Timings, sequence.Timings);
        Assert.Equal(SoundIds.BeepVideo, sequence.BeepSound);
        Assert.Equal(SoundIds.Click, sequence.ClickSound);
    }

    [Theory]
    [InlineData("""{ "pattern": "-x" }""", "'pattern'")]
    [InlineData("""{ "pattern": "-", "timings": { "longMs": 1, "shortMs": 1, "gapMs": 1 }, "beepSound": "nope", "clickSound": "click", "leadSeconds": 1, "toleranceMs": 1 }""", "'beepSound'")]
    [InlineData("""{ "pattern": "-", "timings": { "longMs": 1, "shortMs": 1, "gapMs": 1 }, "beepSound": "click", "clickSound": "click", "leadSeconds": 1, "toleranceMs": 1, "extra": 1 }""", "extra")]
    [InlineData("not json", "not valid JSON")]
    public void A_bad_sequence_names_what_is_wrong(string json, string expected)
    {
        var result = AudioSequence.Parse(json);
        Assert.False(result.IsValid);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_shipped_fixture_is_valid()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        var root = dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
        var result = AudioSequence.Parse(File.ReadAllText(Path.Combine(root, "tests", "InEngine", "Fixtures", "audio_sequence.json")));
        Assert.True(result.IsValid, result.Error);
    }

    [Fact]
    public void A_null_text_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => AudioSequence.Parse(null!));
    }
}
