using System;
using System.IO;
using System.Linq;
using Xunit;

namespace PcShop.Tools.Tests;

/// <summary>
/// AC13, AC15 and AC17 (change 0028): the PR template asks for the report, the check chain and the workflows never call the bench command, and the README and CLAUDE.md
/// describe the command, its report folder and the PR checklist line, with the window and how to open it.
/// </summary>
public class PartBenchDocumentedTests
{
    private const string Command = "tools/part_bench.sh";
    private const int ChecklistLines = 3;

    private static string Read(string file) => File.ReadAllText(Path.Combine(PartBenchRepo.Root(), file));

    [Theory]
    [InlineData("a part report is committed for each part whose model, size, slots or power changes")]
    [InlineData("holds no fail mark")]
    [InlineData("a single part's pr needs no playthrough")]
    public void The_pr_template_has_the_three_checklist_lines(string text)
    {
        var lines = Read(".github/pull_request_template.md").Split('\n').Where(line => line.StartsWith("- [ ] ", StringComparison.Ordinal)).ToList();
        Assert.Equal(ChecklistLines, lines.Count);
        Assert.Single(lines, line => line.Contains(text, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_pr_template_is_not_a_workflow()
    {
        Assert.False(File.Exists(Path.Combine(PartBenchRepo.Root(), ".github", "workflows", "pull_request_template.md")));
        Assert.DoesNotContain("on:", Read(".github/pull_request_template.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_check_chain_and_the_workflows_do_not_call_the_command()
    {
        var chain = CheckChain(Read("Makefile"));
        Assert.Contains("check-machines", chain, StringComparison.Ordinal);
        Assert.DoesNotContain("part_bench", chain, StringComparison.Ordinal);
        Assert.DoesNotContain("PartBench", chain, StringComparison.Ordinal);
        foreach (var workflow in Directory.GetFiles(Path.Combine(PartBenchRepo.Root(), ".github", "workflows")))
        {
            var text = File.ReadAllText(workflow);
            Assert.DoesNotContain("part_bench", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PartBench", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_search_of_the_chain_bites()
    {
        Assert.Contains("part_bench", CheckChain("check:\n\ttools/part_bench.sh x\n\nother:\n\ttrue\n"), StringComparison.Ordinal);
        Assert.DoesNotContain("part_bench", CheckChain("check:\n\ttrue\n\nother:\n\ttools/part_bench.sh x\n"), StringComparison.Ordinal);
    }

    // The recipe of the `check` target: its lines up to the next line that is not indented (a blank line or the next target).
    private static string CheckChain(string makefile)
    {
        var lines = makefile.Split('\n').SkipWhile(line => !line.StartsWith("check:", StringComparison.Ordinal)).ToList();
        return string.Join('\n', lines.Take(1).Concat(lines.Skip(1).TakeWhile(line => line.StartsWith('\t') || line.StartsWith(' '))));
    }

    [Theory]
    [InlineData("README.md", Command)]
    [InlineData("README.md", "~/.local/bin/heavy")]
    [InlineData("README.md", "changes/<slug>/reports/<part-id>/")]
    [InlineData("README.md", ".github/pull_request_template.md")]
    [InlineData("README.md", "calling `tools/part_pictures.sh` of the recognisable-parts check (change 0030) as it is")]
    [InlineData("README.md", "in its `in_place/` folder `view_1.png` to `view_4.png`")]
    [InlineData("README.md", "a line in the report saying there are no in-place pictures")]
    [InlineData("CLAUDE.md", "four in place")]
    [InlineData("README.md", "make bench PART=base/hard-disk/hd40")]
    [InlineData("README.md", "scenes/part_bench_window.tscn")]
    [InlineData("README.md", "no tool bar or other control")]
    [InlineData("README.md", "takes the CPU lock and the quiet marker")]
    [InlineData("README.md", "not part of `make check`")]
    [InlineData("CLAUDE.md", Command)]
    [InlineData("CLAUDE.md", "The part test bench")]
    public void The_document_describes_the_bench(string file, string text)
    {
        Assert.Contains(text, Read(file), StringComparison.Ordinal);
    }

    [Fact]
    public void Claude_md_gets_one_line_for_the_bench()
    {
        Assert.Single(Read("CLAUDE.md").Split('\n'), line => line.Contains(Command, StringComparison.Ordinal));
    }
}
