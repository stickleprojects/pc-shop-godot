using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// The protocol of change 0030-recognisable-parts: <c>docs/recognisable-parts.md</c> states the steps, the bar, the negative control, how a failed part is handled,
/// who runs the check and the answer rules (AC1), and its table gives each of the 8 parts its accepted synonyms, forbidden near-synonyms and control part. The table
/// is the single source the later checks of the change read (the check folders, the views file, the READMEs).
/// </summary>
public class RecognisablePartsTests
{
    private const string DocumentPath = "docs/recognisable-parts.md";
    private const string FirstJobPath = "data/first_job.json";
    private const string NotPossible = "not possible:";
    private const char ListSeparator = ';';
    private const char CellSeparator = '|';
    private const int PartCount = 8;
    private const int CellCount = 6;
    private const int HoverNameCell = 2;
    private const int SynonymsCell = 3;
    private const int ForbiddenCell = 4;
    private const int ControlCell = 5;
    private const string TableHeaderStart = "| Part id |";

    // The 8 parts of change 0026 (AC27), by node name in the first job's machine.
    private static readonly string[] PartIds =
    [
        "cpu", "drive_cage", "drive_controller_card", "floppy_drive", "hard_disk", "memory", "motherboard", "power_supply",
    ];

    // What the document has to say, each by a phrase of its own words (AC1).
    public static TheoryData<string> RequiredStatements => new()
    {
        "## Steps",
        "## Who runs it",
        "## The bar",
        "negative control",
        "## A part that fails",
        "## Where each check is committed",
        "4 views per part",
        "at least 3 of the 4",
        "Never confidently another kind",
        "one best answer first",
        "sure or unsure",
        "names no part, no list of kinds and no PC",
        "right kind given only among later alternatives does not count",
        "A hedged wrong answer is not confident, but the view does not count towards the 3",
        "committed before the first fresh agent runs, and not changed after the answers are in",
        "(\"drive\" alone does not count for the hard disk)",
        "`prompt.md`",
        "`answer.md`",
        "`mapping.txt`",
        "`control/`",
        "`control.md`",
        "`result.md`",
        "`view_N.png`",
        "changes/<slug>/checks/<part_id>/",
    };

    private sealed record PartRow(string Id, string Readme, string HoverName, string[] Synonyms, string[] Forbidden, string Control)
    {
        public string[] Kinds => [HoverName.ToLowerInvariant(), .. Synonyms];
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("project.godot not found above the test");
    }

    private static string ReadDocument() => File.ReadAllText(Path.Combine(Root(), DocumentPath));

    private static string[] SplitList(string cell) =>
        cell.Split(ListSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(item => item.ToLowerInvariant()).ToArray();

    private static List<PartRow> LoadTable()
    {
        var rows = new List<PartRow>();
        var inTable = false;
        foreach (var line in ReadDocument().Split('\n'))
        {
            if (line.StartsWith(TableHeaderStart, StringComparison.Ordinal))
            {
                inTable = true;
                continue;
            }

            if (!inTable)
            {
                continue;
            }

            if (!line.StartsWith(CellSeparator))
            {
                break;
            }

            var cells = line.Trim().Trim(CellSeparator).Split(CellSeparator, StringSplitOptions.TrimEntries);
            if (cells.Length != CellCount)
            {
                throw new InvalidOperationException($"the table row has {cells.Length} cells, not {CellCount}: {line}");
            }

            if (cells[0].StartsWith('-'))
            {
                continue;
            }

            rows.Add(new PartRow(cells[0], cells[1], cells[HoverNameCell], SplitList(cells[SynonymsCell]), SplitList(cells[ForbiddenCell]), cells[ControlCell]));
        }

        return rows;
    }

    private static bool ContainsWords(string text, string words) =>
        $" {text} ".Contains($" {words} ", StringComparison.Ordinal);

    [Theory]
    [MemberData(nameof(RequiredStatements))]
    public void The_document_states(string statement)
    {
        Assert.Contains(statement, ReadDocument(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_table_has_a_row_for_each_of_the_eight_parts()
    {
        var ids = LoadTable().Select(row => row.Id).ToArray();

        Assert.Equal(PartCount, ids.Length);
        Assert.Equal(PartIds.Order(), ids.Order());
    }

    [Fact]
    public void Each_row_names_a_readme_that_exists_and_a_library_part_the_first_job_uses()
    {
        var job = File.ReadAllText(Path.Combine(Root(), FirstJobPath));
        foreach (var row in LoadTable())
        {
            Assert.True(File.Exists(Path.Combine(Root(), row.Readme)), $"{row.Id}: README {row.Readme} does not exist");
            var libraryPart = Path.GetRelativePath("assets/parts", Path.GetDirectoryName(row.Readme)!).Replace('\\', '/');
            Assert.True(job.Contains($"\"{libraryPart}\"", StringComparison.Ordinal), $"{row.Id}: the first job does not use {libraryPart}");
        }
    }

    [Fact]
    public void Each_row_has_a_hover_name_synonyms_and_forbidden_near_synonyms()
    {
        foreach (var row in LoadTable())
        {
            Assert.False(string.IsNullOrWhiteSpace(row.HoverName), $"{row.Id}: no hover name");
            Assert.NotEmpty(row.Synonyms);
            Assert.NotEmpty(row.Forbidden);
        }
    }

    [Fact]
    public void No_synonym_is_also_forbidden_for_the_same_part()
    {
        foreach (var row in LoadTable())
        {
            Assert.Empty(row.Kinds.Intersect(row.Forbidden));
        }
    }

    [Fact]
    public void No_synonym_names_a_neighbours_kind()
    {
        var rows = LoadTable();
        foreach (var row in rows)
        {
            foreach (var other in rows.Where(r => r.Id != row.Id))
            {
                foreach (var synonym in row.Kinds)
                {
                    foreach (var otherKind in other.Kinds)
                    {
                        Assert.False(
                            ContainsWords(otherKind, synonym),
                            $"'{synonym}' ({row.Id}) is, or is part of, '{otherKind}' ({other.Id})");
                    }
                }
            }
        }
    }

    [Fact]
    public void The_hard_disk_does_not_accept_drive_alone_and_forbids_it()
    {
        var disk = LoadTable().Single(row => row.Id == "hard_disk");

        Assert.DoesNotContain("drive", disk.Kinds);
        Assert.Contains("drive", disk.Forbidden);
    }

    [Fact]
    public void Each_control_is_another_part_of_the_table_or_not_possible_with_a_reason()
    {
        var rows = LoadTable();
        foreach (var row in rows)
        {
            if (row.Control.StartsWith(NotPossible, StringComparison.Ordinal))
            {
                Assert.False(string.IsNullOrWhiteSpace(row.Control[NotPossible.Length..]), $"{row.Id}: no reason for 'not possible'");
                continue;
            }

            var control = rows.SingleOrDefault(r => r.Id == row.Control);
            Assert.True(control is not null, $"{row.Id}: control {row.Control} is not a part of the table");
            Assert.NotEqual(row.Id, control!.Id);
            Assert.Empty(row.Kinds.Intersect(control.Kinds));
        }
    }
}
