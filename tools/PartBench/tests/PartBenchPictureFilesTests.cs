using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PcShop.Core.Tests;
using Xunit;

namespace PcShop.Tools.Tests;

/// <summary>
/// The pictures of the committed reports (0028, AC3 alone half, AC4, AC12; 0034, R9): every PNG in every report folder is a PNG with something in it and stays small, every link
/// resolves, and the hard disk's report links each angle.
/// </summary>
public sealed class PartBenchPictureFilesTests
{
    private const string ReportsFolder = "changes/0028-part-test-bench/reports";

    // Chosen, not derived: the largest a picture may be in the repository (spec AC12), in bytes.
    private const int LargestPicture = 200 * 1024;

    // Chosen, not derived: a PNG's first bytes, and the width and height of the pictures (the game's own picture size).
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private const int PictureWidth = 640;
    private const int PictureHeight = 480;
    private const int WidthOffset = 16;
    private const int HeightOffset = 20;
    private const int HeaderLength = 24;

    // Chosen, not derived: a picture with this many bytes or fewer has nothing in it (a flat fill compresses to almost nothing).
    private const int BlankPictureBytes = 2000;

    private static string ReportFolder() => Path.Combine(PartBenchRepo.Root(), ReportsFolder, PartBenchRepo.HardDiskId.Replace('/', '-'));

    private static string[] LinkedPictures(string report) =>
        Regex.Matches(report, @"!\[[^\]]*\]\(([^)]+)\)").Select(match => match.Groups[1].Value).ToArray();

    [Fact]
    public void The_committed_report_links_every_angle_of_the_part_alone_once()
    {
        var links = LinkedPictures(File.ReadAllText(Path.Combine(ReportFolder(), "report.md")));

        Assert.Equal(PartReportText.AlonePictures, UniqueNames.Of(links.Where(link => link.StartsWith("alone_", StringComparison.Ordinal)).ToArray()));
    }

    [Fact]
    public void The_committed_report_links_every_angle_of_the_part_in_place_once()
    {
        var links = LinkedPictures(File.ReadAllText(Path.Combine(ReportFolder(), "report.md")));
        var expected = UniqueNames.Of(InPlacePictures.Files.Select(file => $"{InPlacePictures.Folder}/{file}").ToArray());

        Assert.Equal(expected, UniqueNames.Of(links.Where(link => link.StartsWith($"{InPlacePictures.Folder}/", StringComparison.Ordinal)).ToArray()));
    }

    [Fact]
    public void A_name_given_twice_is_refused()
    {
        var refused = Assert.Throws<ArgumentException>(() => UniqueNames.Of("a.png", "b.png", "a.png"));

        Assert.Contains("a.png", refused.Message, StringComparison.Ordinal);
    }

    // What is wrong with the pictures of the report folders under the root: a link that leads nowhere, a PNG anywhere in a report folder that is not one, is blank or is too big,
    // and a linked picture that is not the game's picture size.
    private static List<string> PictureProblems(string root)
    {
        var problems = new List<string>();
        foreach (var folder in PartBenchRepo.ReportFolders(root))
        {
            var report = File.ReadAllText(Path.Combine(folder, "report.md"));
            problems.AddRange(Regex.Matches(report, @"\]\(([^)]+)\)").Select(match => match.Groups[1].Value)
                .Where(link => !File.Exists(Path.Combine(folder, link)))
                .Select(link => $"{link} is linked in the report and is not there"));
            var linked = LinkedPictures(report).Select(link => Path.GetFullPath(Path.Combine(folder, link))).ToList();
            foreach (var file in Directory.EnumerateFiles(folder, "*.png", SearchOption.AllDirectories))
            {
                if (ProblemOf(File.ReadAllBytes(file), linked.Contains(Path.GetFullPath(file))) is { } problem)
                {
                    problems.Add($"{Path.GetRelativePath(root, file)} {problem}");
                }
            }
        }

        return problems;
    }

    private static string? ProblemOf(byte[] bytes, bool linked)
    {
        if (!bytes.Take(PngSignature.Length).SequenceEqual(PngSignature))
        {
            return "is not a PNG";
        }

        if (bytes.Length > LargestPicture)
        {
            return $"is {bytes.Length} bytes";
        }

        if (bytes.Length <= BlankPictureBytes)
        {
            return $"is blank ({bytes.Length} bytes)";
        }

        return linked && (ReadInt(bytes, WidthOffset) != PictureWidth || ReadInt(bytes, HeightOffset) != PictureHeight) ? "is not 640 by 480" : null;
    }

    // A PNG of the size given in bytes, with the game's picture size in its header.
    private static byte[] Png(int length, int width = PictureWidth)
    {
        var bytes = new byte[length];
        PngSignature.CopyTo(bytes, 0);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(WidthOffset), width);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(HeightOffset), PictureHeight);
        return bytes;
    }

    [Fact]
    public void Every_committed_report_has_sound_pictures_and_links()
    {
        var root = PartBenchRepo.Root();

        Assert.Contains(ReportFolder(), PartBenchRepo.ReportFolders(root));
        Assert.Empty(PictureProblems(root));
    }

    [Fact]
    public void A_missing_blank_oversized_wrong_sized_or_false_picture_in_any_report_is_found()
    {
        const string Folder = "changes/9999-new/reports/some-part";
        using var tree = new TempSources().With($"{Folder}/report.md", "![a](missing.png) ![b](small.png) ![c](wide.png) ![d](good.png)");
        var folder = Path.Combine(tree.Root, Folder);
        File.WriteAllBytes(Path.Combine(folder, "good.png"), Png(BlankPictureBytes + 1));
        File.WriteAllBytes(Path.Combine(folder, "small.png"), Png(BlankPictureBytes));
        File.WriteAllBytes(Path.Combine(folder, "wide.png"), Png(BlankPictureBytes + 1, PictureWidth + 1));
        Directory.CreateDirectory(Path.Combine(folder, "look"));
        File.WriteAllBytes(Path.Combine(folder, "look", "big.png"), Png(LargestPicture + 1));
        File.WriteAllBytes(Path.Combine(folder, "look", "text.png"), new byte[BlankPictureBytes + 1]);

        var problems = PictureProblems(tree.Root);

        string[] bad = ["missing.png", "big.png", "text.png", "small.png", "wide.png"];
        Assert.Equal(bad.Length, problems.Count);
        Assert.All(bad, name => Assert.Contains(problems, problem => problem.Contains(name, StringComparison.Ordinal)));
    }

    [Fact]
    public void The_report_without_pictures_has_no_pictures_section_and_with_them_links_each()
    {
        var plain = PartBenchRepo.ReportText(PartBenchRepo.HardDiskId);
        var report = PartBenchRepo.ReportText(PartBenchRepo.HardDiskId, PartReportText.AlonePictures);

        Assert.DoesNotContain("![", plain, StringComparison.Ordinal);
        foreach (var file in PartReportText.AlonePictures)
        {
            Assert.Contains($"]({file})", report, StringComparison.Ordinal);
        }
    }

    private static int ReadInt(byte[] bytes, int at) => System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(at));
}
