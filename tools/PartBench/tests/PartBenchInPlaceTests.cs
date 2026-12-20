using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Tools;

namespace PcShop.Tools.Tests;

/// <summary>
/// AC3 (the in-place half and the unchanged picture script), AC4 and AC12 (change 0028): the part in place comes from 0030's picture script called as it is, the node name it takes is read from
/// the part's model and 0030's views file, and two runs give the same pictures.
/// </summary>
public class PartBenchInPlaceTests : IDisposable
{
    // Git blob ids (git rev-parse 3bc5aaf:<path>) of the files as at 0030's merge commit 3bc5aaf (PR #183, recognisable parts): the picture script, its test and the views file the bench calls unchanged. Change 0031 moved the game and its tests, so the script and test are pinned as that move left them (paths, namespace and using lines only).
    private const int GitTimeoutMilliseconds = 30_000;
    private static readonly (string Path, string Blob)[] PictureFilesAtMerge =
    [
        ("tools/part_pictures.sh", "b4ecb37a12b5f211727cf0a5d6b3b47a78b54c38"),
        ("tests/InEngine/Frames/PartPicturesTest.cs", "6a4131bc1f0cd73d1b7ab12d0f952f514795c95a"),
        ("tools/part_views.json", "003a3196bfbed3819fee43f4cad6e02199918f67"),
    ];

    private const string SecondRunVariable = "PART_BENCH_SECOND_RUN";
    // Chosen, not derived: stand-in picture bytes, and the same with the last byte changed.
    private static readonly byte[] Same = "picture"u8.ToArray();
    private static readonly byte[] OneByteOff = "pictura"u8.ToArray();

    private const string NoSuchPart = "base/hard-disk/none";

    private readonly string _temp = Path.Combine(Path.GetTempPath(), "pcshop-inplace-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_temp))
        {
            Directory.Delete(_temp, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    private static string[] ViewNames() => InPlacePictures.ViewNames(File.ReadAllText(Path.Combine(PartBenchRepo.Root(), PartBenchRepo.ViewsFile))).ToArray();

    private static string? NodeOf(string id) => InPlacePictures.NodeName(PartBenchRepo.JobBuild(), id, PartBenchRepo.ModelOf(id), ViewNames());

    [Fact]
    public void The_hard_disk_is_the_hard_disk_node_of_the_first_jobs_machine()
    {
        Assert.Equal("hard_disk", NodeOf(PartBenchRepo.HardDiskId));
    }

    [Fact]
    public void Each_part_with_views_is_one_node_of_one_part_the_first_job_holds()
    {
        var job = PartBenchRepo.JobBuild();
        var held = Held(job).Select(part => part.Part.Id).Distinct().ToList();
        var names = held.Select(NodeOf).Where(name => name is not null).ToList();

        Assert.Equal(ViewNames().OrderBy(name => name, StringComparer.Ordinal), names.OrderBy(name => name, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("test/hard-disk/hd-120")]
    [InlineData(NoSuchPart)]
    public void A_part_the_first_job_does_not_hold_has_no_node(string id)
    {
        Assert.False(InPlacePictures.IsFitted(PartBenchRepo.JobBuild(), id));
        Assert.Null(NodeOf(id));
    }

    [Fact]
    public void A_part_the_job_holds_with_no_views_has_no_node()
    {
        Assert.True(InPlacePictures.IsFitted(PartBenchRepo.JobBuild(), PartBenchRepo.FaultyCardId));
        Assert.Null(NodeOf(PartBenchRepo.FaultyCardId));
    }

    [Fact]
    public void The_report_links_the_in_place_pictures_under_their_folder_and_says_why_when_there_are_none()
    {
        var with = PartBenchRepo.ReportText(PartBenchRepo.HardDiskId, null, new InPlaceSection(InPlacePictures.Files, InPlacePictures.NotInTheJob));
        var without = PartBenchRepo.ReportText(PartBenchRepo.HardDiskId, null, new InPlaceSection([], InPlacePictures.NotInTheJob));

        Assert.Contains("## The part in place", with, StringComparison.Ordinal);
        foreach (var file in InPlacePictures.Files)
        {
            Assert.Contains($"]({InPlacePictures.Folder}/{file})", with, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("![", without, StringComparison.Ordinal);
        Assert.Contains(InPlacePictures.NotInTheJob, without, StringComparison.Ordinal);
        Assert.DoesNotContain("The part in place", PartBenchRepo.ReportText(PartBenchRepo.HardDiskId), StringComparison.Ordinal);
    }

    [Fact]
    public void The_picture_script_and_its_test_are_as_0030_merged_them()
    {
        // AC19 of 0030's spec, and AC3 of this change: "unchanged" means unchanged from 0030's version, the one at its merge commit 3bc5aaf (PR #183). Held as git blob ids, so the
        // check needs no git history (a shallow clone has none).
        foreach (var (path, blob) in PictureFilesAtMerge)
        {
            Assert.Equal(blob, GitBlobId(path));
        }
    }

    // git hash-object reads the file's bytes as they are and needs no history; the blob id is SHA-1 by git's format, which the analyzer rejects in C# (CA5350).
    private static string GitBlobId(string path)
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = PartBenchRepo.Root() };
        start.ArgumentList.Add("hash-object");
        start.ArgumentList.Add("--no-filters");
        start.ArgumentList.Add("--");
        start.ArgumentList.Add(path);

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        Assert.True(process.WaitForExit(GitTimeoutMilliseconds), "git did not finish");
        Assert.Equal(0, process.ExitCode);
        return output.Trim();
    }

    [Fact]
    public void The_command_calls_the_picture_script_and_never_copies_it()
    {
        var script = File.ReadAllText(Path.Combine(PartBenchRepo.Root(), "tools", "part_bench.sh"));

        Assert.Contains("tools/part_pictures.sh \"$node\" \"$out_abs/in_place\"", script, StringComparison.Ordinal);
        Assert.DoesNotContain("PartPicturesTest", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Pictures_that_differ_or_are_missing_are_found_and_the_same_ones_are_not()
    {
        var one = Path.Combine(_temp, "one");
        var two = Path.Combine(_temp, "two");
        Directory.CreateDirectory(one);
        Directory.CreateDirectory(two);
        foreach (var file in new[] { "a.png", "b.png", "c.png" })
        {
            File.WriteAllBytes(Path.Combine(one, file), Same);
        }

        File.WriteAllBytes(Path.Combine(two, "a.png"), Same);
        File.WriteAllBytes(Path.Combine(two, "b.png"), OneByteOff);

        Assert.Equal(["b.png", "c.png"], PartBenchPictureSets.Differing(one, two, ["a.png", "b.png", "c.png"]));
        Assert.Empty(PartBenchPictureSets.Differing(one, one, ["a.png", "b.png", "c.png"]));
    }

    [Fact]
    public void A_second_run_of_the_command_gives_the_same_in_place_pictures_as_the_committed_ones()
    {
        var second = Environment.GetEnvironmentVariable(SecondRunVariable);
        if (string.IsNullOrEmpty(second))
        {
            return; // the second run is made by hand (tools/part_bench.sh into a scratch folder); this test reads it when PART_BENCH_SECOND_RUN names that folder
        }

        var committed = Path.Combine(PartBenchRepo.Root(), "changes/0028-part-test-bench/reports", PartBenchRepo.HardDiskId.Replace('/', '-'));
        var files = InPlacePictures.Files.Select(file => Path.Combine(InPlacePictures.Folder, file)).Concat(PartReportText.AlonePictures).ToList();

        Assert.Empty(PartBenchPictureSets.Differing(committed, second, files));
    }

    private static System.Collections.Generic.IEnumerable<FittedPart> Held(FittedPart part) => part.Parts.SelectMany(Held).Prepend(part);
}
