using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// 0026 (AC1): the first job's machine is a tree of nodes in the engine: every part of the job, at every depth, is a node under the point its slot names in its
/// owner's model, and nothing else is under a point. What each part is and which slot it takes is the core's (ShopDataTests); this shows what the engine adds, the nodes.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartTreeTest
{
    // Every fitted part of the job with the node it should stand in: each part's node is the child of the point named after its slot, in the owner's node.
    private static void Walk(Node3D owner, IEnumerable<FittedPart> fitted, List<string> problems, ref int count)
    {
        foreach (var part in fitted)
        {
            var point = Nodes.FindAll<Node3D>(owner, ModelNames.ToGodotName(part.Slot), atLeast: 0).FirstOrDefault(n => n is not VisualInstance3D);
            var expectedModel = MachineAssembly.ModelPath(part.Part.Id);
            var node = point?.GetChildren().OfType<Node3D>().FirstOrDefault(n => n.SceneFilePath == expectedModel);
            if (node is null)
            {
                problems.Add($"{part.Part.Id}: no node under the point '{part.Slot}'");
                continue;
            }

            count++;
            Walk(node, part.Parts, problems, ref count);
        }
    }

    private static int Total(IEnumerable<FittedPart> fitted) => fitted.Sum(part => 1 + Total(part.Parts));

    [TestCase]
    public async Task Every_part_of_the_first_job_is_a_node_under_the_point_of_its_slot()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var job = bench.Shop.Data.Parts.Build.Parts;
        var problems = new List<string>();
        var count = 0;
        Walk(bench.CaseBody, job, problems, ref count);
        AssertThat(string.Join("\n", problems)).IsEmpty();
        AssertThat(count).OverrideFailureMessage("the job's parts and the nodes differ in number").IsEqual(Total(job));
        AssertThat(bench.FittedParts.Count).OverrideFailureMessage("the bench holds nodes that the job does not name").IsEqual(Total(job));
    }

    [TestCase]
    public async Task The_nodes_carry_the_kinds_the_job_names_ten_kinds_in_all()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var kinds = new HashSet<string>();
        void Collect(IEnumerable<FittedPart> fitted)
        {
            foreach (var part in fitted)
            {
                kinds.Add(part.Part.Kind);
                Collect(part.Parts);
            }
        }

        Collect(BenchOf(runner).Shop.Data.Parts.Build.Parts);
        AssertThat(kinds.Count).OverrideFailureMessage($"the first job has these kinds: {string.Join(", ", kinds.Order())}").IsEqual(ExpectedKinds);
    }

    // Chosen, not derived: how many kinds of part the first job holds (the plan said nine and counted the two cards as one, and the fan and power supply as one: board, CPU, memory, card, drive controller, power supply, fan, drive cage, hard disk, floppy drive; the graphics and controller cards are kinds of their own).
    private const int ExpectedKinds = 10;
}
