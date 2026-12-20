using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PcShop.Tools.Tests;

/// <summary>Compares two folders of pictures made by two runs of the same command (change 0028, AC4).</summary>
internal static class PartBenchPictureSets
{
    /// <summary>
    /// The pictures of <paramref name="first"/> that are missing from <paramref name="second"/> or differ from it, by file name. The frame suites accept no differing pixel
    /// (<c>FrameHelpers.Differing</c> must be 0), and files with the same bytes have the same pixels, so a picture that differs in a byte is reported.
    /// </summary>
    /// <param name="first">The folder of one run.</param>
    /// <param name="second">The folder of the other run.</param>
    /// <param name="files">The picture files to compare.</param>
    public static IReadOnlyList<string> Differing(string first, string second, IEnumerable<string> files) =>
        files.Where(file => !File.Exists(Path.Combine(second, file)) || !File.ReadAllBytes(Path.Combine(first, file)).SequenceEqual(File.ReadAllBytes(Path.Combine(second, file)))).ToList();
}
