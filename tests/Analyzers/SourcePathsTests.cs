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
    [InlineData("tests/InEngine/A.cs", "src/Core", false)]
    public void IsUnder_matches_whole_folders_only(string path, string folder, bool expected)
    {
        Assert.Equal(expected, SourcePaths.IsUnder(path, folder));
    }

    [Theory]
    [InlineData("tests/InEngine/Support/Wait.cs", "tests/InEngine/Support/Wait.cs", true)]
    [InlineData("/repo/tests/InEngine/Support/Wait.cs", "tests/InEngine/Support/Wait.cs", true)]
    [InlineData("C:\\repo\\tests\\InEngine\\Support\\Wait.cs", "tests/InEngine/Support/Wait.cs", true)]
    [InlineData("/repo/tests/InEngine/Support/NotWait.cs", "tests/InEngine/Support/Wait.cs", false)]
    [InlineData("/repo/xtests/InEngine/Support/Wait.cs", "tests/InEngine/Support/Wait.cs", false)]
    public void IsFile_matches_the_path_suffix_on_a_folder_boundary(string path, string file, bool expected)
    {
        Assert.Equal(expected, SourcePaths.IsFile(path, file));
    }
}
