using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;

namespace PcShop.Core.Tests;

/// <summary>
/// The checks that run on any library folder (<c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c>), shared by <c>PartFoldersTests</c> and <c>SlotPointsTests</c>: the shipped library
/// <c>base</c>, the <c>test</c> library of the swap test, and a fixture that is broken on purpose. Each problem found starts with the part's id.
/// </summary>
internal static class LibraryChecks
{
    private const string PartFile = PartLibrary.PartFile;
    private const string ModelFile = PartLibrary.ModelFile;
    private const string BuildFile = "build.py";
    private const int IdDepth = 2;

    // The way each kind of slot faces in its part's own model, written out here: the part comes out of the slot's up axis (docs/parts.md, "Which way a slot faces").
    // A part is drawn facing +Y (up), a drive's front is its +Z, and the power supply's fan comes out of its +X side.
    private static readonly Vector3 Up = Vector3.Up;
    private static readonly Vector3 Front = Vector3.Back;
    private static readonly Vector3 Side = Vector3.Right;
    /// <summary>How close to 1 two unit vectors' dot product must be for them to point the same way.</summary>
    public const float SameDirection = 0.999f;

    private static readonly Dictionary<string, Vector3> Faces = new Dictionary<string, Vector3>
    {
        ["motherboard"] = Up,
        ["power-supply"] = Up,
        ["isa"] = Up,
        ["cpu-socket"] = Up,
        ["memory-30pin"] = Up,
        ["drive-5.25"] = Front,
        ["drive-3.5"] = Front,
        ["fan"] = Side,
    };

    /// <summary>The libraries that ship with or are tested with the game, by name: <c>base</c> in <c>assets/parts</c>, <c>test</c> in the swap test's fixtures.</summary>
    public static IReadOnlyDictionary<string, string> Libraries { get; } = new Dictionary<string, string>
    {
        ["base"] = Path.Combine(ShopTests.RepoRoot(), "src", "Game", "assets", "parts", "base"),
        ["test"] = Path.Combine(ShopTests.RepoRoot(), "tests", "InEngine", "Fixtures", "parts", "test"),
    };

    /// <summary>The library names, for a theory.</summary>
    public static IEnumerable<object[]> Names => Libraries.Keys.Select(name => new object[] { name });

    /// <summary>The ids of the parts in a library folder: every <c>&lt;kind&gt;/&lt;model&gt;</c> folder in it.</summary>
    public static List<string> PartIds(string library)
    {
        var name = Path.GetFileName(library);
        return [.. Directory.GetDirectories(library).SelectMany(kind => Directory.GetDirectories(kind)).Select(model => $"{name}/{Path.GetFileName(Path.GetDirectoryName(model))}/{Path.GetFileName(model)}").Order(StringComparer.Ordinal)];
    }

    /// <summary>A catalogue that reads parts from the folder that holds <paramref name="library"/>.</summary>
    public static PartCatalogue CatalogueOf(string library) => PartLibrary.FromFolders([Path.GetDirectoryName(library)!]).Catalogue;

    /// <summary>What is wrong with the folders and data of the library: a part not at <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c>, a missing file, data that does not load. Empty when it is sound.</summary>
    public static List<string> FolderProblems(string library)
    {
        var name = Path.GetFileName(library);
        var catalogue = CatalogueOf(library);
        var problems = new List<string>();
        var deeper = Directory.GetFiles(library, PartFile, SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(library, Path.GetDirectoryName(file)!))
            .Where(relative => relative.Split(Path.DirectorySeparatorChar).Length != IdDepth);
        problems.AddRange(deeper.Select(relative => $"{name}/{relative.Replace(Path.DirectorySeparatorChar, PartId.Separator)}: a part is at <library>/<kind>/<model>, and this folder is not"));
        foreach (var id in PartIds(library))
        {
            var folder = Path.Combine(Path.GetDirectoryName(library)!, id.Replace(PartId.Separator, Path.DirectorySeparatorChar));
            problems.AddRange(new[] { BuildFile, PartFile, ModelFile }.Where(file => !File.Exists(Path.Combine(folder, file))).Select(file => $"{id}: the folder has no {file}"));
            if (File.Exists(Path.Combine(folder, PartFile)) && catalogue.Find(id) is { IsValid: false } bad)
            {
                problems.Add(bad.Error!);
            }
        }

        return problems;
    }

    /// <summary>What is wrong with the slots of the library's models, read from each part's own <c>.glb</c>: a slot with no point in the model, a point with no slot in the data, and a point whose up axis points the wrong way for its kind of slot.</summary>
    public static List<string> SlotProblems(string library)
    {
        var catalogue = CatalogueOf(library);
        var problems = new List<string>();
        foreach (var id in PartIds(library))
        {
            var model = Path.Combine(Path.GetDirectoryName(library)!, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), ModelFile);
            if (!File.Exists(model) || !catalogue.Find(id).IsValid)
            {
                continue;
            }

            var part = catalogue.Find(id).Value;
            using var glb = GlbModel.OpenFile(model);
            var declared = part.Slots.Select(slot => slot.Point).ToList();
            var points = glb.PointNames().Select(ModelNames.ToGodotName).ToList();
            problems.AddRange(new[] { SlotPoints.MissingFromModel(id, declared, points), SlotPoints.MissingFromData(id, declared, points) }.OfType<string>());
            var connectors = part.Connectors.Select(connector => connector.Point).ToList();
            problems.AddRange(new[] { ConnectorPoints.MissingFromModel(id, connectors, points), ConnectorPoints.MissingFromData(id, connectors, points) }.OfType<string>());
            foreach (var slot in part.Slots.Where(slot => glb.PointNames().Contains(slot.Point)))
            {
                var direction = Direction(id, slot, glb.UpAxis(slot.Point), part.Kind == CaseModel.KindId);
                if (direction is not null)
                {
                    problems.Add(direction);
                }
            }
        }

        return problems;
    }

    /// <summary>The error for a slot whose up axis <paramref name="up"/> is not the way its kind of slot faces, or null when it is. A drive slot of a part other than a case (a drive cage) faces up, the way every part's own frame does.</summary>
    public static string? Direction(string id, PartSlot slot, Vector3 up, bool inACase = true)
    {
        if (!Faces.TryGetValue(slot.Takes, out var expected))
        {
            return $"{id}: the slot '{slot.Point}' takes '{slot.Takes}', which has no direction in the rule (docs/parts.md)";
        }

        // A drive's front is +Z in the case's frame; a part's own frame is drawn facing +Y, so the slot of a drive cage (not a case) points up.
        if (!inACase && expected == Front)
        {
            expected = Up;
        }

        return up.Dot(expected) >= SameDirection ? null : $"{id}: the slot '{slot.Point}' ({slot.Takes}) has its up axis at {up}, but it must point {expected}";
    }
}
