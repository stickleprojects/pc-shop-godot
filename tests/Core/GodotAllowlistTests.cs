using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// ADR 0001, Amendment 1: the core runs without the engine, and uses only Godot's value types, from the GodotSharp
/// package. Reads the assembly's type references (no loading, so no Godot runtime) and fails on any Godot type
/// outside the allowlist. PCS0005 stops the same thing at compile time; this checks what was compiled.
/// </summary>
public class GodotAllowlistTests
{
    private const string GodotNamespace = "Godot";
    private const string GodotAssemblyPrefix = "GodotSharp";

    /// <summary>The types R20 allows; src/Analyzers' GodotAllowlistAnalyzer holds the same list (a test there pins its length).</summary>
    private static readonly string[] Allowed =
    [
        "Vector2", "Vector2I", "Vector3", "Vector3I", "Vector4", "Basis", "Quaternion", "Transform2D", "Transform3D",
        "Aabb", "Rect2", "Rect2I", "Plane", "Color", "Colors", "Mathf",
    ];

    // How many types R20 allows: the list above must hold exactly that many, each once.
    private const int AllowedCount = 16;

    [Fact]
    public void The_allowlist_has_the_types_R20_allows_each_once()
    {
        Assert.Equal(AllowedCount, Allowed.Distinct().Count());
    }

    [Fact]
    public void Core_uses_no_godot_type_outside_the_allowlist()
    {
        var outside = GodotTypesUsed(typeof(ModelNames).Assembly.Location).Except(Allowed);
        Assert.Empty(outside);
    }

    [Fact]
    public void An_assembly_using_every_allowed_type_passes()
    {
        var used = GodotTypesUsed(FixturePath("AllowedTypes"));
        Assert.Empty(used.Except(Allowed));
        Assert.Equal(Allowed.OrderBy(n => n), used.OrderBy(n => n));
    }

    [Fact]
    public void An_assembly_using_node_fails_naming_it()
    {
        var outside = GodotTypesUsed(FixturePath("OutsideAllowlist")).Except(Allowed).ToList();
        Assert.Equal(["Node"], outside);
    }

    private static string FixturePath(string name) => Path.Combine(AppContext.BaseDirectory, name + ".dll");

    /// <summary>The names of the Godot types an assembly refers to, each once: types from a GodotSharp assembly or in the Godot namespace.</summary>
    private static List<string> GodotTypesUsed(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var handle in reader.TypeReferences)
        {
            var reference = reader.GetTypeReference(handle);
            var outermost = reference;
            while (outermost.ResolutionScope.Kind == HandleKind.TypeReference)
            {
                outermost = reader.GetTypeReference((TypeReferenceHandle)outermost.ResolutionScope);
            }

            var inGodotAssembly = outermost.ResolutionScope.Kind == HandleKind.AssemblyReference
                && reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)outermost.ResolutionScope).Name)
                    .StartsWith(GodotAssemblyPrefix, StringComparison.Ordinal);
            var inGodotNamespace = reader.GetString(outermost.Namespace)
                .StartsWith(GodotNamespace, StringComparison.Ordinal);
            if (inGodotAssembly || inGodotNamespace)
            {
                names.Add(reader.GetString(outermost.Name));
            }
        }

        return names.ToList();
    }
}
