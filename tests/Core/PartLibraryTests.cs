using System;
using System.IO;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Change 0034: <see cref="PartLibrary"/>, the one loader of parts and models.</summary>
public sealed class PartLibraryTests : IDisposable
{
    private const string Id = "test/fan/f1";
    private const string Data = """{ "name": "Fan", "fits": "fan", "volumeDb": 1 }""";

    private readonly string _temp = Directory.CreateTempSubdirectory("part-library").FullName;

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    private string Root(string name) => Path.Combine(_temp, name);

    private void Add(string root, string id, string file, string text)
    {
        var folder = Path.Combine(Root(root), id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, file), text);
    }

    [Fact]
    public void A_part_is_read_from_whichever_folder_has_it_and_the_ids_of_all_are_listed()
    {
        Add("one", Id, PartLibrary.PartFile, Data);
        Add("two", "test/fan/b0", PartLibrary.PartFile, Data);
        Add("two", "test/fan/too/deep", PartLibrary.PartFile, Data);
        var library = PartLibrary.FromFolders([Root("one"), Root("two"), Root("none")]);
        Assert.Equal("Fan", library.Catalogue.Find(Id).Value.Name);
        Assert.Equal(["test/fan/b0", Id], library.Ids);
        Assert.Null(library.Data("test/fan/nope"));
        Assert.Null(library.Model(Id));
        Assert.Null(library.Model("test/fan/nope"));
    }

    [Fact]
    public void A_part_in_two_folders_is_refused_naming_both()
    {
        Add("one", Id, PartLibrary.PartFile, Data);
        Add("two", Id, PartLibrary.PartFile, Data);
        var library = PartLibrary.FromFolders([Root("one"), Root("two")]);
        var error = Assert.Throws<InvalidDataException>(() => library.Catalogue.Find(Id));
        Assert.Contains(Path.Combine(Root("one"), "test"), error.Message, StringComparison.Ordinal);
        Assert.Contains(Path.Combine(Root("two"), "test"), error.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidDataException>(() => library.Model(Id));
        Assert.Equal([Id], library.Ids);
    }

    [Fact]
    public void The_same_folder_given_twice_holds_one_part()
    {
        Add("one", Id, PartLibrary.PartFile, Data);
        Assert.Equal(Data, PartLibrary.FromFolders([Root("one"), Root("one") + Path.DirectorySeparatorChar]).Data(Id));
    }

    [Fact]
    public void A_model_is_read_and_one_that_cannot_be_is_refused()
    {
        Add("one", Id, PartLibrary.PartFile, Data);
        File.WriteAllBytes(Path.Combine(Root("one"), Id, PartLibrary.ModelFile), MachineTestData.Model(1, 1, 1));
        var library = PartLibrary.FromFolders([Root("one")]);
        Assert.NotNull(library.Model(Id));
        Add("one", Id, PartLibrary.ModelFile, "not a model");
        Assert.Contains(Id, Assert.Throws<InvalidDataException>(() => library.Model(Id)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_library_can_read_through_functions_and_then_cannot_list_its_parts()
    {
        var library = new PartLibrary((id, file) => id == Id && file == PartLibrary.PartFile ? Data : null, (_, _) => null);
        Assert.Equal("Fan", library.Catalogue.Find(Id).Value.Name);
        Assert.Throws<InvalidOperationException>(() => library.Ids);
    }

    [Fact]
    public void Null_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => new PartLibrary(null!, (_, _) => null));
        Assert.Throws<ArgumentNullException>(() => new PartLibrary((_, _) => null, null!));
        Assert.Throws<ArgumentNullException>(() => PartLibrary.FromFolders(null!));
    }
}
