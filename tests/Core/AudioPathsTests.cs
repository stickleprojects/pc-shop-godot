using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using PcShop.Core.Audio;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0031, the audio folders: the patterns in tools/AudioJudge/audio_paths.txt are the ones the Audio workflow filters on (AC17),
/// no audio code sits outside them (AC18, AC27), and the judging code is out of the core and out of reach of the game (AC15).
/// </summary>
public partial class AudioPathsTests
{
    private const string PatternsFile = "tools/AudioJudge/audio_paths.txt";
    private const string Workflow = ".github/workflows/audio.yml";

    // The workflow edit until Kieron applies it: Claude cannot push workflow files.
    private const string PreparedPatch = "changes/0031-project-layout/audio-workflow.patch";

    private const int FilteredEvents = 2; // pull requests, and pushes to main
    private const int ListMarkLength = 2; // the "- " before a list item

    private static readonly string Root = ShopTests.RepoRoot();

    [Fact]
    public void The_workflow_filters_on_the_patterns()
    {
        var workflow = File.ReadAllText(Path.Combine(Root, Workflow));
        if (!workflow.Contains("\n    paths:\n", StringComparison.Ordinal))
        {
            workflow = Patched(File.ReadAllLines(Path.Combine(Root, PreparedPatch)));
        }

        var filters = Filters(workflow);
        Assert.Equal(FilteredEvents, filters.Count);
        Assert.All(filters, filter => Assert.Equal(Patterns(), filter));
    }

    [Fact]
    public void A_workflow_that_leaves_a_pattern_out_is_told_apart()
    {
        var filter = Assert.Single(Filters("on:\n  push:\n    paths:\n      - \"src/Core/Audio/**\"\njobs:\n"));
        Assert.NotEqual(Patterns(), filter);
    }

    [Fact]
    public void No_audio_code_sits_outside_the_patterns() => Assert.Empty(Outside(Root, Patterns()));

    [Theory]
    [InlineData("src/Game/Display/Buzzer.cs", "class Buzzer { AudioStreamPlayer player; }")]
    [InlineData("src/Game/Case/Lid.cs", "class Lid { void Mute() => AudioServer.SetBusMute(0, true); }")]
    [InlineData("src/Core/Bios/Chime.cs", "class Chime { short[] Tone(byte[] b) => Pcm16.ToSamples(b); }")]
    [InlineData("tools/Other/Play.cs", "class Play { WavAudio? sound; }")]
    [InlineData("src/Game/scenes/bell.tscn", "[node name=\"Bell\" type=\"AudioStreamPlayer\" parent=\".\"]")]
    public void Audio_code_outside_the_patterns_is_named(string file, string text)
    {
        var tree = Directory.CreateTempSubdirectory("audio").FullName;
        try
        {
            Write(tree, "src/Game/Audio/Fine.cs", "class Fine { AudioStreamPlayer player; }");
            Write(tree, "src/Game/Case/Quiet.cs", "// the AudioServer is only named in a comment here\nclass Quiet { }");
            Write(tree, file, text);
            Assert.Equal([file], Outside(tree, Patterns()));
        }
        finally
        {
            Directory.Delete(tree, recursive: true);
        }
    }

    [Theory]
    [InlineData("class SoundPlayer", "PcShop.Game.Audio")]
    [InlineData("class AudioDriver", "PcShop.Tests.Audio")]
    public void The_player_and_the_driver_are_in_an_audio_folder(string declaration, string space)
    {
        var file = Assert.Single(Sources(Root, "src", "tests/InEngine"), source => File.ReadAllText(Path.Combine(Root, source)).Contains(declaration, StringComparison.Ordinal));
        Assert.True(Matches(Patterns(), file), file);
        Assert.Contains($"namespace {space};", File.ReadAllText(Path.Combine(Root, file)), StringComparison.Ordinal);
    }

    [Fact]
    public void The_core_keeps_the_sound_log_and_none_of_the_judging_code()
    {
        var types = typeof(SoundLog).Assembly.GetTypes().Select(type => type.Name).ToList();
        Assert.Contains("SoundLog", types);
        Assert.Empty(types.Intersect(["ToneCheck", "ToneEnvelope", "WhirrCheck", "AudioSequence"]));
    }

    [Fact]
    public void Nothing_the_game_is_built_from_references_the_judge()
    {
        var projects = new List<string> { Path.Combine(Root, "src", "Game", "PcShop.csproj") };
        for (var i = 0; i < projects.Count; i++)
        {
            var folder = Path.GetDirectoryName(projects[i])!;
            projects.AddRange(XDocument.Load(projects[i])
                .Descendants("ProjectReference")
                .Select(reference => Path.GetFullPath(Path.Combine(folder, ((string)reference.Attribute("Include")!).Replace('\\', '/'))))
                .Where(path => !projects.Contains(path)));
        }

        Assert.Contains(projects, path => Path.GetFileName(path) == "PcShop.Core.csproj");
        Assert.DoesNotContain(projects, path => Path.GetFileName(path) == "PcShop.AudioJudge.csproj");
    }

    // What makes a file audio code: Godot's audio classes, or the core's sample types. Cues, captions and the log are data that the
    // shop and the panels pass around, so naming one of those does not.
    [GeneratedRegex(@"\bAudio(Server|Stream\w*|Effect\w*|Listener\w*)\b|\b(Pcm16|WavFile|WavAudio)\b|\bBeepCode\.Render\b")]
    private static partial Regex AudioCode();

    [GeneratedRegex(@"^\s*//.*$", RegexOptions.Multiline)]
    private static partial Regex Comment();

    private static List<string> Patterns() =>
        File.ReadAllLines(Path.Combine(Root, PatternsFile))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToList();

    private static bool Matches(IEnumerable<string> patterns, string file) =>
        patterns.Any(pattern => Regex.IsMatch(file, "^" + Regex.Escape(pattern).Replace(@"\*\*", ".*").Replace(@"\*", "[^/]*") + "$"));

    // The C# and scene files of the folders, as paths from the root with forward slashes, without build output.
    private static IEnumerable<string> Sources(string root, params string[] folders) =>
        folders
            .Select(folder => Path.Combine(root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".tscn", StringComparison.Ordinal))
            .Where(file => !file.Split('/').Any(part => part is "bin" or "obj" || part.StartsWith('.')));

    // The analyzers never run as part of the game.
    private static List<string> Outside(string root, List<string> patterns) =>
        Sources(root, "src", "tools")
            .Where(file => !Matches(patterns, file))
            .Where(file => AudioCode().IsMatch(Comment().Replace(File.ReadAllText(Path.Combine(root, file)), string.Empty)))
            .ToList();

    // The file as the patch leaves it: the patch carries the whole file as context.
    private static string Patched(IEnumerable<string> patch) =>
        string.Concat(patch
            .SkipWhile(line => !line.StartsWith("@@", StringComparison.Ordinal))
            .Skip(1)
            .Where(line => !line.StartsWith('-'))
            .Select(line => (line.Length > 0 ? line[1..] : line) + "\n"));

    // Each `paths:` list of a workflow, in order.
    private static List<List<string>> Filters(string workflow)
    {
        var filters = new List<List<string>>();
        var inList = false;
        foreach (var line in workflow.Split('\n').Select(line => line.Trim()))
        {
            if (line == "paths:")
            {
                filters.Add([]);
                inList = true;
            }
            else if (inList && line.StartsWith("- ", StringComparison.Ordinal))
            {
                filters[^1].Add(line[ListMarkLength..].Trim('"'));
            }
            else
            {
                inList = false;
            }
        }

        return filters;
    }

    private static void Write(string tree, string file, string text)
    {
        var path = Path.Combine(tree, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
