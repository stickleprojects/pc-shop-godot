using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0031, AC30: the layers point towards the domain (docs/project-structure.md). Reads the project files: the domain
/// references no project of ours, the core only the domain, and the controller and presentation only the domain and core.
/// </summary>
public class ReferenceDirectionTests
{
    private const string Domain = "PcShop.Domain";
    private const string Core = "PcShop.Core";
    private const string Controller = "PcShop.Controller";
    private const string Presentation = "PcShop.Presentation";
    private const string Game = "PcShop";

    /// <summary>For each layer, the projects of ours it may reference.</summary>
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        [Domain] = [],
        [Core] = [Domain],
        [Controller] = [Domain, Core],
        [Presentation] = [Domain, Core],
    };

    [Theory]
    [InlineData(Domain, "src/Domain")]
    [InlineData(Core, "src/Core")]
    [InlineData(Controller, "src/Controller")]
    [InlineData(Presentation, "src/Presentation")]
    public void A_layer_references_only_the_layers_below_it(string layer, string folder)
    {
        var project = File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), folder, layer + ".csproj"));
        Assert.Empty(Forbidden(layer, project));
    }

    [Theory]
    [InlineData(Domain, "../Core/PcShop.Core.csproj", Core)]
    [InlineData(Domain, "..\\Game\\PcShop.csproj", Game)]
    [InlineData(Core, "../Controller/PcShop.Controller.csproj", Controller)]
    [InlineData(Core, "../Presentation/PcShop.Presentation.csproj", Presentation)]
    [InlineData(Core, "../Game/PcShop.csproj", Game)]
    [InlineData(Controller, "../Game/PcShop.csproj", Game)]
    [InlineData(Controller, "../Presentation/PcShop.Presentation.csproj", Presentation)]
    [InlineData(Presentation, "../Game/PcShop.csproj", Game)]
    [InlineData(Presentation, "../../tests/InEngine/PcShop.Game.Tests.csproj", "PcShop.Game.Tests")]
    public void A_reference_against_the_direction_is_named(string layer, string reference, string named)
    {
        var project = $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <ProjectReference Include="{reference}" />
              </ItemGroup>
            </Project>
            """;
        Assert.Equal([named], Forbidden(layer, project));
    }

    /// <summary>The names of the projects <paramref name="project"/> references that <paramref name="layer"/> may not.</summary>
    private static List<string> Forbidden(string layer, string project) =>
        XDocument.Parse(project)
            .Descendants("ProjectReference")
            .Select(reference => (string?)reference.Attribute("Include") ?? throw new InvalidOperationException("a ProjectReference with no Include"))
            .Select(path => Path.GetFileNameWithoutExtension(path.Replace('\\', '/')))
            .Except(Allowed[layer], StringComparer.Ordinal)
            .ToList();
}
