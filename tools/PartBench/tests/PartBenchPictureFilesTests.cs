using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using PcShop.Tools;

namespace PcShop.Tools.Tests;

/// <summary>The pictures the committed hard disk report links (0028, AC3 alone half, AC4, AC12): they exist, are PNG pictures with something in them, stay small, and every link resolves.</summary>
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

    [Fact]
    public void Every_link_in_the_committed_report_resolves_to_a_file()
    {
        var folder = ReportFolder();
        var report = File.ReadAllText(Path.Combine(folder, "report.md"));
        var links = Regex.Matches(report, @"\]\(([^)]+)\)").Select(match => match.Groups[1].Value).ToArray();

        Assert.NotEmpty(links);
        foreach (var link in links)
        {
            Assert.True(File.Exists(Path.Combine(folder, link)), $"{link} is linked in the report and is not there");
        }
    }

    [Fact]
    public void Each_linked_picture_is_a_640_by_480_png_with_something_in_it_under_200_kilobytes()
    {
        var folder = ReportFolder();
        foreach (var link in LinkedPictures(File.ReadAllText(Path.Combine(folder, "report.md"))))
        {
            var bytes = File.ReadAllBytes(Path.Combine(folder, link));

            Assert.True(bytes.Take(PngSignature.Length).SequenceEqual(PngSignature), $"{link} is not a PNG");
            Assert.True(bytes.Length <= LargestPicture, $"{link} is {bytes.Length} bytes");
            Assert.True(bytes.Length > BlankPictureBytes, $"{link} is blank ({bytes.Length} bytes)");
            Assert.True(bytes.Length >= HeaderLength);
            Assert.Equal(PictureWidth, ReadInt(bytes, WidthOffset));
            Assert.Equal(PictureHeight, ReadInt(bytes, HeightOffset));
        }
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
