using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Finding a part among several parts folders: one holds it, none does, or two do and that is an error that names the part.</summary>
public class PartFoldersTests
{
    private const string Id = "test/fan/f1";
    private const string Shipped = "res://assets/parts";
    private const string Extra = "res://tests/Fixtures/parts";

    private static ModelDataResult<string?> Find(IEnumerable<string> roots, params string[] holding) => PartFolders.Find(Id, roots, folder => holding.Contains(folder));

    [Fact]
    public void The_folder_that_holds_the_part_is_its_root_and_its_id()
    {
        Assert.Equal($"{Extra}/{Id}", Find([Shipped, Extra], $"{Extra}/{Id}").Value);
    }

    [Fact]
    public void No_folder_holding_it_is_no_folder_and_not_an_error()
    {
        var found = Find([Shipped, Extra]);
        Assert.True(found.IsValid);
        Assert.Null(found.Value);
    }

    [Fact]
    public void A_part_in_two_folders_is_an_error_that_names_the_part_and_both()
    {
        var found = Find([Shipped, Extra], $"{Shipped}/{Id}", $"{Extra}/{Id}");
        Assert.False(found.IsValid);
        Assert.StartsWith($"{Id}:", found.Error, StringComparison.Ordinal);
        Assert.Contains($"{Shipped}/{Id}", found.Error, StringComparison.Ordinal);
        Assert.Contains($"{Extra}/{Id}", found.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_same_folder_listed_twice_is_one_folder()
    {
        Assert.Equal($"{Shipped}/{Id}", Find([Shipped, Shipped + "/"], $"{Shipped}/{Id}").Value);
    }

    [Fact]
    public void Nothing_missing_is_accepted()
    {
        Assert.Throws<ArgumentNullException>(() => PartFolders.Find(null!, [], _ => true));
        Assert.Throws<ArgumentNullException>(() => PartFolders.Find(Id, null!, _ => true));
        Assert.Throws<ArgumentNullException>(() => PartFolders.Find(Id, [], null!));
    }
}
