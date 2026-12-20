using System;
using System.IO;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0032 (R17, AC20; R16, AC19): the README and docs/pc-architecture.md give each owner what it holds, name the three steps, the mains-in-data setting and the
/// rules the owners answer, and give POST to the motherboard.
/// </summary>
public class DocumentedOwnershipTests
{
    private static string Read(string file) => File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), file));

    [Theory]
    [InlineData("README.md")]
    [InlineData("docs/pc-architecture.md")]
    public void The_ownership_table_names_every_owner_and_what_it_holds(string file)
    {
        var text = Read(file);

        Assert.Contains("Who owns what", text, StringComparison.Ordinal);
        Assert.Contains("| The cover, ", text, StringComparison.Ordinal);
        Assert.Contains("| The on-switch and the power supply |", text, StringComparison.Ordinal);
        Assert.Contains("| The hard disks, the floppy drives and the motherboard |", text, StringComparison.Ordinal);
        Assert.Contains("| The mains inlet, ", text, StringComparison.Ordinal);
        Assert.Contains("| Motherboard", text, StringComparison.Ordinal);
        Assert.Contains("| ISA card", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("docs/pc-architecture.md")]
    public void The_three_steps_and_the_mains_setting_are_described(string file)
    {
        var text = Read(file);

        Assert.Contains("the chassis owns the cover and its screws", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("the power supply supplies power, switched from the chassis", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("the motherboard owns the ISA connectors and POST", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("machine.mainsPluggedIn", text, StringComparison.Ordinal);
        Assert.DoesNotContain("(still to come)", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("docs/pc-architecture.md")]
    public void The_four_rules_of_the_owners_are_stated(string file)
    {
        var text = Read(file);

        Assert.Contains("the cover is locked while", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("the inside is reached only with the cover off", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("that's not screwed in", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no power without mains", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_architecture_gives_POST_to_the_motherboard()
    {
        var text = Read("docs/pc-architecture.md");

        Assert.Contains("the motherboard runs it", text, StringComparison.Ordinal);
        Assert.Contains("POST belongs to the motherboard", text, StringComparison.Ordinal);
        Assert.Contains("| Motherboard (`Motherboard`, `IMotherboard`) | CPU and memory sockets, ISA connectors with the card on each, POST and its start-up delay | 3 | Yes |", text, StringComparison.Ordinal);
    }
}
