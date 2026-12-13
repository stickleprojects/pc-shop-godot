using System;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>ADR 0001: the core is plain C# and references no Godot assembly.</summary>
public class NoGodotReferenceTests
{
    [Fact]
    public void Core_references_no_godot_assembly()
    {
        var references = typeof(ModelNames).Assembly.GetReferencedAssemblies();
        var godot = references.Where(a => a.Name!.Contains("Godot", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(godot);
    }
}
