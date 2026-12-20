using System;
using System.Linq;
using System.Runtime.Loader;
using GdUnit4;
using PcShop.Core.Audio;
using PcShop.Game.Audio;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Audio;

/// <summary>Change 0031 (R9, AC15): the judging code is in no assembly of ours that the built game loads, and the sound log still is.</summary>
[TestSuite]
[RequireGodotRuntime]
public class GameOutputTest
{
    private static readonly string[] Judging = ["ToneCheck", "ToneEnvelope", "WhirrCheck", "AudioSequence"];

    [TestCase]
    public void The_built_game_holds_no_judging_code()
    {
        var game = typeof(SoundPlayer).Assembly;
        var ours = game.GetReferencedAssemblies()
            .Where(name => name.Name!.StartsWith("PcShop", StringComparison.Ordinal))
            .Select(AssemblyLoadContext.GetLoadContext(game)!.LoadFromAssemblyName)
            .Prepend(game);
        var types = ours.SelectMany(assembly => assembly.GetTypes()).ToList();

        AssertThat(types.Any(type => Judging.Contains(type.Name))).IsFalse();
        AssertThat(types.Contains(typeof(SoundLog))).IsTrue();
    }
}
