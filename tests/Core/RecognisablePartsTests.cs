using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using PcShop.Controller;
using PcShop.Core.Parts;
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
    private const string FirstJobPath = "src/Game/data/first_job.json";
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
    private const string ViewsPath = "tools/part_views.json";
    private const string FeaturesHeading = "## Recognisable features";
    private const string SectionStart = "## ";
    private const string NotVisible = "not visible to the player";
    private const string NoRearFeatures = "Rear or connector end: no features there.";
    private const string CasePart = "base/case/at-desktop";
    private const string CaseFile = "case_at_desktop"; // the case model's own root node
    private const string HardDiskId = "hard_disk";
    private const int ViewsPerPart = 4;
    private const double Tolerance = 1e-9;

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
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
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
            var libraryPart = Path.GetRelativePath("src/Game/assets/parts", Path.GetDirectoryName(row.Readme)!).Replace('\\', '/');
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

    private sealed record PartView(int Number, double Turn, double Tilt, int ZoomSteps, string Reason, int[] Features, bool ShowsRear);

    private sealed record Feature(int Number, string Text, string[] Views, bool IsNotVisible);

    private static Dictionary<string, PartView[]> LoadViews()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(), ViewsPath)));
        var views = new Dictionary<string, PartView[]>();
        foreach (var part in json.RootElement.GetProperty("parts").EnumerateObject())
        {
            views[part.Name] = part.Value.EnumerateArray().Select(view => new PartView(
                view.GetProperty("number").GetInt32(),
                view.GetProperty("turn").GetDouble(),
                view.GetProperty("tilt").GetDouble(),
                view.GetProperty("zoomSteps").GetInt32(),
                view.GetProperty("reason").GetString() ?? string.Empty,
                view.GetProperty("features").EnumerateArray().Select(feature => feature.GetInt32()).ToArray(),
                view.GetProperty("showsRear").GetBoolean())).ToArray();
        }

        return views;
    }

    private static string[] ReadmeSection(PartRow row)
    {
        var lines = File.ReadAllLines(Path.Combine(Root(), row.Readme));
        var start = Array.FindIndex(lines, line => line == FeaturesHeading);
        Assert.True(start >= 0, $"{row.Id}: the README has no '{FeaturesHeading}' section");
        return lines.Skip(start + 1).TakeWhile(line => !line.StartsWith(SectionStart, StringComparison.Ordinal)).ToArray();
    }

    private static List<Feature> ReadmeFeatures(PartRow row)
    {
        var features = new List<Feature>();
        foreach (var line in ReadmeSection(row).Where(line => char.IsDigit(line.FirstOrDefault())))
        {
            var match = Regex.Match(line, @"^(?<number>\d+)\. (?<text>.+) \((?<views>.+)\)$");
            Assert.True(match.Success, $"{row.Id}: the feature line has no view or '{NotVisible}': {line}");
            var cited = match.Groups["views"].Value.Split(',', StringSplitOptions.TrimEntries);
            features.Add(new Feature(int.Parse(match.Groups["number"].Value, System.Globalization.CultureInfo.InvariantCulture), match.Groups["text"].Value, cited, cited.Contains(NotVisible)));
        }

        return features;
    }

    [Fact]
    public void The_views_file_has_four_views_for_each_part_with_numbers_one_to_four()
    {
        var views = LoadViews();

        Assert.Equal(PartIds.Order(), views.Keys.Order());
        foreach (var (id, partViews) in views)
        {
            Assert.Equal(ViewsPerPart, partViews.Length);
            Assert.Equal(Enumerable.Range(1, ViewsPerPart), partViews.Select(view => view.Number).Order());
        }
    }

    [Fact]
    public void Each_readme_feature_cites_existing_views_or_is_not_visible_and_agrees_with_the_views_file()
    {
        var views = LoadViews();
        foreach (var row in LoadTable())
        {
            var features = ReadmeFeatures(row);
            Assert.NotEmpty(features);
            Assert.Equal(Enumerable.Range(1, features.Count), features.Select(feature => feature.Number));
            foreach (var feature in features)
            {
                var shown = views[row.Id].Where(view => view.Features.Contains(feature.Number)).Select(view => $"view_{view.Number}").Order().ToArray();
                if (feature.IsNotVisible)
                {
                    // AC5b: a feature that is not visible is in no view's list, so it is never counted
                    Assert.True(shown.Length == 0, $"{row.Id}: feature {feature.Number} is not visible but view {string.Join(", ", shown)} lists it");
                    continue;
                }

                Assert.Equal(feature.Views.Order(), shown);
            }

            var all = features.Select(feature => feature.Number).ToHashSet();
            Assert.All(views[row.Id].SelectMany(view => view.Features), number => Assert.Contains(number, all));
        }
    }

    [Fact]
    public void Each_view_has_a_reason_and_the_hard_disk_has_a_rear_view()
    {
        var views = LoadViews();

        Assert.All(views.Values.SelectMany(partViews => partViews), view => Assert.False(string.IsNullOrWhiteSpace(view.Reason)));
        Assert.Contains(views[HardDiskId], view => view.ShowsRear);
    }

    [Fact]
    public void Each_part_has_a_rear_view_or_its_readme_says_it_has_no_features_there()
    {
        var views = LoadViews();
        foreach (var row in LoadTable())
        {
            var hasRearView = views[row.Id].Any(view => view.ShowsRear);
            var saysNone = ReadmeSection(row).Contains(NoRearFeatures);
            Assert.True(hasRearView != saysNone, $"{row.Id}: it needs exactly one of a rear view and the README line '{NoRearFeatures}' (rear view: {hasRearView})");
        }
    }

    [Fact]
    public void Every_view_is_inside_the_cases_view_limits_with_no_limit_on_the_turn()
    {
        using var body = GlbModel.OpenPart(CasePart);
        var parsed = ModelData.ParseView(body.Extras(CaseFile));
        Assert.True(parsed.IsValid, parsed.Error);
        var limits = parsed.Value;
        foreach (var (id, partViews) in LoadViews())
        {
            foreach (var view in partViews)
            {
                var orbit = new OrbitView(limits);
                var start = orbit.Distance;
                orbit.Turn(view.Turn);
                orbit.Tilt(view.Tilt);
                for (var step = 0; step < view.ZoomSteps; step++)
                {
                    orbit.ZoomStep(true);
                }

                var where = $"{id} view_{view.Number}";
                Assert.True(Math.Abs(orbit.Yaw - view.Turn) < Tolerance, $"{where}: the turn was changed");
                Assert.True(Math.Abs(orbit.Elevation - (limits.ElevationStart + view.Tilt)) < Tolerance, $"{where}: the tilt is clamped by the limits");
                Assert.True(Math.Abs(orbit.Distance - (start * Math.Pow(1 - OrbitView.ZoomPerStep, view.ZoomSteps))) < Tolerance, $"{where}: the zoom is clamped by the limits");
                Assert.True(orbit.Distance >= limits.ZoomIn && orbit.Distance <= limits.ZoomOut, $"{where}: the zoom is outside the limits");
            }
        }
    }

    // The re-check folders (AC2 to AC14): everything a check was given and said, read from what is committed.
    private const string ChangeFolder = "changes/0030-recognisable-parts";
    private const string ControlFolder = "control";
    private const string PromptFile = "prompt.md";
    private const string AnswerFile = "answer.md";
    private const string MappingFile = "mapping.txt";
    private const string ResultFile = "result.md";
    private const string ControlFile = "control.md";
    private const string NotesFile = "notes.md";
    private const string PicturesHeading = "Picture files:";
    private const string PairsHeading = "## Pairs that cannot pass";
    private const string FailedHeading = "## Failed parts";
    private const string OrderHeading = "## Parts checked, in the order checked";
    private const string CannotPass = "cannot pass";
    private const string Pass = "pass";
    private const string Fail = "fail";
    private const string Sure = "sure";
    private const int RequiredViews = 3;
    private const int FirstChecked = 2; // the drive cage and the hard disk come before the other six

    private static readonly string[] FirstCheckedIds = ["drive_cage", "hard_disk"];

    public enum Kind { Right, Forbidden, Other }

    private sealed record ViewAnswer(int Number, string Best, bool IsSure);

    private sealed record Result(int Views, int RightViews, bool ConfidentOther, int ControlFailures, string Verdict, string Text);

    private static string CheckPath(string id, params string[] more) =>
        Path.Combine([Root(), .. ChangeFolder.Split('/'), "checks", id, .. more]);

    private static string ReadCheck(string id, params string[] more) => File.ReadAllText(CheckPath(id, more));

    private static string ReadNotes() => File.ReadAllText(Path.Combine(Root(), ChangeFolder, NotesFile));

    private static string[] NotesSection(string heading) =>
        ReadNotes().Split('\n').SkipWhile(line => line.TrimEnd() != heading).Skip(1)
            .TakeWhile(line => !line.StartsWith(SectionStart, StringComparison.Ordinal)).ToArray();

    private static List<ViewAnswer> ReadAnswers(string id, params string[] folder)
    {
        var answers = new List<ViewAnswer>();
        foreach (var line in File.ReadAllLines(CheckPath(id, [.. folder, AnswerFile])))
        {
            var match = Regex.Match(line.Trim(), @"^view_(?<n>\d+): best=(?<best>.+); (?<sure>sure|unsure)$");
            if (match.Success)
            {
                answers.Add(new ViewAnswer(
                    int.Parse(match.Groups["n"].Value, System.Globalization.CultureInfo.InvariantCulture),
                    match.Groups["best"].Value.Trim().ToLowerInvariant(),
                    match.Groups["sure"].Value == Sure));
            }
        }

        return answers;
    }

    private static bool StartsAtWordBoundary(string text, string phrase) =>
        text.StartsWith(phrase, StringComparison.Ordinal) && (text.Length == phrase.Length || !char.IsLetterOrDigit(text[phrase.Length]));

    /// <summary>The longest listed phrase the best answer begins with decides: a kind or synonym of the part, a forbidden near-synonym, or another kind.</summary>
    private static Kind Classify(string best, PartRow row)
    {
        var candidates = row.Kinds.Select(kind => (Phrase: kind, Kind: Kind.Right))
            .Concat(row.Forbidden.Select(phrase => (Phrase: phrase, Kind: Kind.Forbidden)))
            .Where(candidate => StartsAtWordBoundary(best, candidate.Phrase))
            .OrderByDescending(candidate => candidate.Phrase.Length)
            .ToArray();
        return candidates.Length == 0 ? Kind.Other : candidates[0].Kind;
    }

    private static Result ReadResult(string id)
    {
        var text = ReadCheck(id, ResultFile);
        int Number(string pattern) => int.Parse(Regex.Match(text, pattern).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        return new Result(
            Number(@"- Views: (\d+)"),
            Number(@"- Views naming the right kind: (\d+)"),
            Regex.Match(text, @"- Confident other kind: (yes|no)").Groups[1].Value == "yes",
            Number(@"control views naming the tested part's kind: (\d+)"),
            Regex.Match(text, @"- Verdict: (\w+)").Groups[1].Value,
            text);
    }

    private static string NormalisedPrompt(string id, params string[] folder) =>
        string.Join('\n', File.ReadAllLines(CheckPath(id, [.. folder, PromptFile])).Select(line => Regex.IsMatch(line, @"view_\d+\.png$") ? "<picture>" : line));

    [Fact]
    public void Each_part_folder_holds_the_files_the_document_names()
    {
        foreach (var row in LoadTable())
        {
            foreach (var number in Enumerable.Range(1, ViewsPerPart))
            {
                Assert.True(File.Exists(CheckPath(row.Id, $"view_{number}.png")), $"{row.Id}: view_{number}.png is missing");
            }

            foreach (var file in new[] { MappingFile, PromptFile, AnswerFile, ResultFile })
            {
                Assert.True(File.Exists(CheckPath(row.Id, file)), $"{row.Id}: {file} is missing");
            }

            Assert.True(File.Exists(CheckPath(row.Id, ControlFolder, ControlFile)), $"{row.Id}: {ControlFolder}/{ControlFile} is missing");
        }
    }

    [Fact]
    public void Each_prompt_names_no_part_no_list_of_kinds_and_no_pc_or_computer()
    {
        var rows = LoadTable();
        var forbiddenWords = rows.SelectMany(row => row.Kinds).Concat(rows.Select(row => row.Id)).Concat(["pc", "computer"]).ToArray();
        foreach (var row in rows)
        {
            foreach (var folder in new[] { Array.Empty<string>(), [ControlFolder] })
            {
                var prompt = File.ReadAllText(CheckPath(row.Id, [.. folder, PromptFile])).ToLowerInvariant();
                var text = Regex.Replace(prompt, @"[^a-z0-9.\-/ ]", " ");
                foreach (var word in forbiddenWords)
                {
                    Assert.False(ContainsWords(text, word), $"{row.Id}/{string.Join('/', folder)}: the prompt contains '{word}'");
                }
            }
        }
    }

    [Fact]
    public void Each_answer_file_holds_one_line_per_view()
    {
        foreach (var row in LoadTable())
        {
            foreach (var folder in new[] { Array.Empty<string>(), [ControlFolder] })
            {
                var answers = ReadAnswers(row.Id, folder);
                Assert.Equal(Enumerable.Range(1, ViewsPerPart), answers.Select(answer => answer.Number).Order());
            }
        }
    }

    [Fact]
    public void Every_prompt_is_the_same_text_except_for_the_lines_naming_the_picture_files()
    {
        var rows = LoadTable();
        var reference = NormalisedPrompt(rows[0].Id);
        foreach (var row in rows)
        {
            foreach (var folder in new[] { Array.Empty<string>(), [ControlFolder] })
            {
                Assert.Equal(reference, NormalisedPrompt(row.Id, folder));
                var lines = File.ReadAllLines(CheckPath(row.Id, [.. folder, PromptFile]));
                var pictures = lines.SkipWhile(line => line != PicturesHeading).Skip(1).Where(line => line.Trim().Length > 0).ToArray();
                Assert.Equal(ViewsPerPart, pictures.Length);
                for (var number = 1; number <= ViewsPerPart; number++)
                {
                    Assert.EndsWith($"view_{number}.png", pictures[number - 1], StringComparison.Ordinal);
                }
            }
        }
    }

    [Fact]
    public void Each_control_folder_has_pictures_that_differ_from_the_part_and_names_the_table_control()
    {
        foreach (var row in LoadTable())
        {
            var named = ReadCheck(row.Id, ControlFolder, ControlFile);
            Assert.True(named.Contains(row.Control, StringComparison.Ordinal), $"{row.Id}: {ControlFile} does not name the table control {row.Control}");
            foreach (var file in new[] { MappingFile, PromptFile, AnswerFile })
            {
                Assert.True(File.Exists(CheckPath(row.Id, ControlFolder, file)), $"{row.Id}: {ControlFolder}/{file} is missing");
            }

            foreach (var number in Enumerable.Range(1, ViewsPerPart))
            {
                var own = File.ReadAllBytes(CheckPath(row.Id, $"view_{number}.png"));
                var control = File.ReadAllBytes(CheckPath(row.Id, ControlFolder, $"view_{number}.png"));
                Assert.False(own.AsSpan().SequenceEqual(control), $"{row.Id}: control view_{number}.png is the same picture as the part's own");
            }
        }
    }

    [Fact]
    public void Each_result_is_what_the_answers_and_the_table_give()
    {
        foreach (var row in LoadTable())
        {
            var result = ReadResult(row.Id);
            var answers = ReadAnswers(row.Id);
            var kinds = answers.Select(answer => (Answer: answer, Kind: Classify(answer.Best, row))).ToArray();
            var right = kinds.Count(entry => entry.Kind == Kind.Right);
            var confidentOther = kinds.Any(entry => entry.Kind == Kind.Other && entry.Answer.IsSure);
            var controlFailures = ReadAnswers(row.Id, ControlFolder).Count(answer => Classify(answer.Best, row) == Kind.Right);
            var verdict = right >= RequiredViews && !confidentOther && controlFailures == 0 ? Pass : Fail;

            Assert.Equal(ViewsPerPart, result.Views);
            Assert.True(result.Views == answers.Count, $"{row.Id}: the answer has {answers.Count} views");
            Assert.True(result.RightViews == right, $"{row.Id}: result says {result.RightViews} right views, the answers give {right}");
            Assert.True(result.ConfidentOther == confidentOther, $"{row.Id}: result says confident other kind {result.ConfidentOther}, the answers give {confidentOther}");
            Assert.True(result.ControlFailures == controlFailures, $"{row.Id}: result says {result.ControlFailures} control failures, the answers give {controlFailures}");
            Assert.True(result.Verdict == verdict, $"{row.Id}: result says {result.Verdict}, the answers give {verdict}");
        }
    }

    [Theory]
    [InlineData("hard disk drive in its mounting cage", "hard_disk", Kind.Right)]
    [InlineData("hard disk drive in a mounting cage", "drive_cage", Kind.Other)]
    [InlineData("disk drive", "hard_disk", Kind.Forbidden)]
    [InlineData("drive", "hard_disk", Kind.Forbidden)]
    [InlineData("memory chip", "memory", Kind.Forbidden)]
    [InlineData("memory module", "memory", Kind.Right)]
    [InlineData("rams", "memory", Kind.Other)]
    [InlineData("floppy disk drive (the box)", "floppy_drive", Kind.Right)]
    public void The_answer_rule_reads_the_longest_listed_phrase_at_a_word_boundary(string best, string id, Kind expected)
    {
        Assert.Equal(expected, Classify(best, LoadTable().Single(row => row.Id == id)));
    }

    [Fact]
    public void Each_notes_entry_follows_the_order_and_verdict_of_its_result_with_the_cage_and_disk_first()
    {
        var entries = NotesSection(OrderHeading).Select(line => Regex.Match(line, @"^\d+\. (?<id>\w+): (?<verdict>pass|fail)")).Where(match => match.Success).ToArray();

        Assert.Equal(PartIds.Order(), entries.Select(match => match.Groups["id"].Value).Order());
        Assert.Equal(FirstCheckedIds.Order(), entries.Take(FirstChecked).Select(match => match.Groups["id"].Value).Order());
        foreach (var entry in entries)
        {
            var id = entry.Groups["id"].Value;
            Assert.True(ReadResult(id).Verdict == entry.Groups["verdict"].Value, $"{id}: notes.md and its result.md give different verdicts");
        }
    }

    [Fact]
    public void Notes_list_every_failed_part_and_no_other()
    {
        var listed = NotesSection(FailedHeading).SelectMany(line => PartIds.Where(id => Regex.IsMatch(line, $@"\b{id}\b"))).ToHashSet();
        var failed = PartIds.Where(id => ReadResult(id).Verdict == Fail).ToHashSet();

        Assert.Equal(failed.Order(), listed.Order());
    }

    [Fact]
    public void A_pair_is_cannot_pass_only_where_both_results_say_the_marks_overlap_and_notes_say_so()
    {
        var pairs = new HashSet<string>();
        foreach (var id in PartIds)
        {
            foreach (Match match in Regex.Matches(ReadResult(id).Text, @"- Pair (?<a>\w+) and (?<b>\w+): the marked regions overlap .*?(?<pixels>\d+) pixels"))
            {
                Assert.True(match.Groups["a"].Value == id, $"{id}: a pair line of its result does not start with its own id");
                Assert.True(int.Parse(match.Groups["pixels"].Value, System.Globalization.CultureInfo.InvariantCulture) > 0, $"{id}: the overlap is no pixels");
                pairs.Add(string.Join('+', new[] { id, match.Groups["b"].Value }.Order()));
            }
        }

        Assert.NotEmpty(pairs);
        var notes = string.Join('\n', NotesSection(PairsHeading));
        foreach (var pair in pairs)
        {
            var ids = pair.Split('+');
            foreach (var id in ids)
            {
                Assert.True(Regex.IsMatch(ReadResult(id).Text, $@"- Pair {id} and {ids.Single(other => other != id)}: the marked regions overlap"), $"{id}: its result does not state the pair {pair}");
            }

            Assert.True(ids.All(id => Regex.IsMatch(notes, $@"\b{id}\b")), $"notes.md does not name the pair {pair} as one that cannot pass");
        }

        var claimed = PartIds.Where(id => Regex.IsMatch(notes, $@"\b{id}\b")).ToArray();
        Assert.Equal(pairs.SelectMany(pair => pair.Split('+')).Distinct().Order(), claimed.Order());
        foreach (var entry in NotesSection(OrderHeading).Where(line => line.Contains(CannotPass, StringComparison.Ordinal)))
        {
            var id = Regex.Match(entry, @"^\d+\. (\w+):").Groups[1].Value;
            Assert.Contains(id, claimed);
        }

        Assert.Contains(CannotPass, ReadNotes(), StringComparison.Ordinal);
    }
}
