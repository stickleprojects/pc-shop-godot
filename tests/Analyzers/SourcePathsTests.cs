using Xunit;

namespace PcShop.Analyzers.Tests;

public class SourcePathsTests
{
    [Theory]
    [InlineData("src/Core/A.cs", "src/Core", true)]
    [InlineData("/work/repo/src/Core/Deep/A.cs", "src/Core/", true)]
    [InlineData("C:\\repo\\src\\Core\\A.cs", "src/Core", true)]
    [InlineData("src/CoreExtra/A.cs", "src/Core", false)]
    [InlineData("/work/xsrc/Core/A.cs", "src/Core", false)]
    [InlineData("tests/Game/A.cs", "src/Core", false)]
    public void IsUnder_matches_whole_folders_only(string path, string folder, bool expected)
    {
        Assert.Equal(expected, SourcePaths.IsUnder(path, folder));
    }

    [Theory]
    [InlineData("tests/Game/Support/Wait.cs", "tests/Game/Support/Wait.cs", true)]
    [InlineData("/repo/tests/Game/Support/Wait.cs", "tests/Game/Support/Wait.cs", true)]
    [InlineData("C:\\repo\\tests\\Game\\Support\\Wait.cs", "tests/Game/Support/Wait.cs", true)]
    [InlineData("/repo/tests/Game/Support/NotWait.cs", "tests/Game/Support/Wait.cs", false)]
    [InlineData("/repo/xtests/Game/Support/Wait.cs", "tests/Game/Support/Wait.cs", false)]
    public void IsFile_matches_the_path_suffix_on_a_folder_boundary(string path, string file, bool expected)
    {
        Assert.Equal(expected, SourcePaths.IsFile(path, file));
    }
}
