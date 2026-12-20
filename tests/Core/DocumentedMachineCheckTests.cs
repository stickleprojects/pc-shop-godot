using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// AC14 and AC15 (change 0027): the README, docs/model-data.md and CLAUDE.md describe the machine check command, docs/pc-architecture.md states the rule that
/// only lasting facts are stored and the rest is worked out when asked, and no rule of the check is written outside src/Core.
/// </summary>
public class DocumentedMachineCheckTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(Root(), file));

    [Theory]
    [InlineData("README.md")]
    [InlineData("docs/model-data.md")]
    [InlineData("CLAUDE.md")]
    public void The_command_is_in_the_document(string file)
    {
        Assert.Contains("make check-machines", Read(file), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("README.md", "`--parts`")]
    [InlineData("README.md", "`--job`")]
    [InlineData("README.md", "`--shipped-parts`")]
    [InlineData("README.md", "`typical_power.json`")]
    [InlineData("README.md", "**Errors**")]
    [InlineData("README.md", "**Notes**")]
    [InlineData("docs/model-data.md", "src/Game/data/machine_rules.json")]
    [InlineData("docs/model-data.md", "`touchAllowance`")]
    [InlineData("docs/model-data.md", "`containers`")]
    [InlineData("docs/model-data.md", "`slotTypes`")]
    [InlineData("docs/model-data.md", "`opening`")]
    [InlineData("docs/model-data.md", "`standard.sizes`")]
    [InlineData("docs/model-data.md", "`standard.source`")]
    [InlineData("docs/model-data.md", "`standard.starts`")]
    [InlineData("docs/model-data.md", "`labels`")]
    [InlineData("docs/model-data.md", "`sitIn`")]
    public void The_document_describes_the_command_and_every_key_of_the_rules(string file, string text)
    {
        Assert.Contains(text, Read(file), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("**Only lasting facts are stored; the rest is worked out when asked.**")]
    [InlineData("a dead chip stays on its part")]
    public void The_architecture_states_the_rule_of_working_it_out_when_asked(string text)
    {
        Assert.Contains(text, Read("docs/pc-architecture.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_key_the_rules_file_reads_is_in_the_data_and_documented()
    {
        var model = Read("docs/model-data.md");
        foreach (var key in new[] { "touchAllowance", "containers", "slotTypes", "opening", "standard", "sizes", "source", "starts", "labels", "sitIn" })
        {
            Assert.Contains(key, model, StringComparison.Ordinal);
        }
    }

    private static List<string> RuleNames() =>
        Directory.GetFiles(Path.Combine(Root(), "src", "Core"), "*Rule.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetFileNameWithoutExtension(file))
            .ToList();

    // The sources outside src/Core that write a rule of the check, or make one of its rules.
    private static List<string> RulesOutsideCore(string root)
    {
        var rules = RuleNames();
        return SourceWalk.Files(root)
            .Where(file => !file.StartsWith("src/Core/", StringComparison.Ordinal))
            .Where(file =>
            {
                var text = File.ReadAllText(Path.Combine(root, file));
                return text.Contains(": IMachineRule", StringComparison.Ordinal)
                    || text.Contains("IMachineRule>", StringComparison.Ordinal)
                    || rules.Any(rule => text.Contains($"class {rule}", StringComparison.Ordinal) || text.Contains($"new {rule}(", StringComparison.Ordinal));
            })
            .ToList();
    }

    [Fact]
    public void No_rule_of_the_check_is_written_outside_src_Core()
    {
        Assert.Contains("OpeningRule", RuleNames());
        Assert.Empty(RulesOutsideCore(Root()));
    }

    [Theory]
    [InlineData("src/Controller/New.cs", "class Mine : IMachineRule { }")]
    [InlineData("src/Presentation/Deep/New.cs", "var rule = new OpeningRule();")]
    [InlineData("tools/NewTool/src/New.cs", "class PowerRule { }")]
    public void A_new_file_that_writes_a_rule_is_found_with_no_list_edited(string path, string line)
    {
        using var tree = new TempSources().With(path, line);
        Assert.Equal([path], RulesOutsideCore(tree.Root));
    }
}
