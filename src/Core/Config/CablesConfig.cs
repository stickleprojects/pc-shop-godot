using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using PcShop.Core.Cables;
using PcShop.Core.Parts;
using PcShop.Domain.Cables;

namespace PcShop.Core.Config;

/// <summary>One type of cable as <c>data/cables.json</c> holds it.</summary>
public sealed record CableTypeConfig
{
    /// <summary>The type's id.</summary>
    public required string Id { get; init; }

    /// <summary>What the player sees under the pointer.</summary>
    public required string Name { get; init; }

    /// <summary>The kind of connector every plug fits.</summary>
    public required string PlugKind { get; init; }

    /// <summary>How many plugs the longest cable has.</summary>
    public required int Plugs { get; init; }

    /// <summary>How wide the cable is, in metres.</summary>
    public required double Width { get; init; }

    /// <summary>How thick the cable is, in metres.</summary>
    public required double Thickness { get; init; }

    /// <summary>The kinds of the plugs after the source end when they differ from <c>plugKind</c>: as many as the cable has plugs, less one.</summary>
    public List<string>? FarPlugKinds { get; init; }

    /// <summary>The cable's colour as <c>#rrggbb</c>; left out, the game draws it in its default.</summary>
    public string? Colour { get; init; }

    /// <summary>How wide the block of a plug is drawn, in metres; left out, the game works it out from <c>width</c>.</summary>
    public double? PlugWidth { get; init; }
}

/// <summary>What <c>data/cables.json</c> holds: the types of cable the machine can have (change 0038), in the order their cables are made.</summary>
public sealed partial record CablesConfig
{
    /// <summary>The file's name, in the folder that holds the machine rules too.</summary>
    public const string FileName = "cables.json";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    /// <summary>The types of cable.</summary>
    public required List<CableTypeConfig> Cables { get; init; }

    /// <summary>Reads and checks the file's text: a missing or unknown key, an id used twice, a count of plugs outside 2 to 3 or a width of 0 or less is refused, naming the key.</summary>
    public static ModelDataResult<IReadOnlyList<CableType>> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        CablesConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<CablesConfig>(json, Options);
        }
        catch (JsonException e)
        {
            return ModelDataResult<IReadOnlyList<CableType>>.Fail($"the cables file is not valid: {e.Message}");
        }

        return config?.Cables is null ? ModelDataResult<IReadOnlyList<CableType>>.Fail("the cables file has no 'cables'") : config.ToModel();
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColourPattern();

    private ModelDataResult<IReadOnlyList<CableType>> ToModel()
    {
        var types = new List<CableType>();
        foreach (var (entry, index) in Cables.Select((entry, index) => (entry, index)))
        {
            var where = $"cables[{index}]";
            if (entry is null || string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Name) || string.IsNullOrWhiteSpace(entry.PlugKind))
            {
                return Fail($"'{where}' needs an id, a name and a plugKind that are not empty");
            }

            if (types.Any(type => type.Id == entry.Id))
            {
                return Fail($"'{where}.id' names '{entry.Id}' twice");
            }

            if (entry.Plugs is < Cable.MinPlugs or > Cable.MaxPlugs)
            {
                return Fail($"'{where}.plugs' must be {Cable.MinPlugs} or {Cable.MaxPlugs}");
            }

            if (!(entry.Width > 0) || !double.IsFinite(entry.Width))
            {
                return Fail($"'{where}.width' must be more than 0");
            }

            if (!(entry.Thickness > 0) || !double.IsFinite(entry.Thickness))
            {
                return Fail($"'{where}.thickness' must be more than 0");
            }

            if (entry.PlugWidth is { } plug && (!(plug > 0) || !double.IsFinite(plug)))
            {
                return Fail($"'{where}.plugWidth' must be more than 0");
            }

            if (entry.Colour is not null && !ColourPattern().IsMatch(entry.Colour))
            {
                return Fail($"'{where}.colour' must be a colour as #rrggbb");
            }

            if (entry.FarPlugKinds is not null && (entry.FarPlugKinds.Count != entry.Plugs - 1 || entry.FarPlugKinds.Any(string.IsNullOrWhiteSpace)))
            {
                return Fail($"'{where}.farPlugKinds' must name a kind for each plug after the source end: {entry.Plugs - 1}");
            }

            types.Add(new CableType(entry.Id, entry.Name, entry.PlugKind, entry.Plugs, entry.Width, entry.Thickness, entry.Colour, entry.FarPlugKinds, entry.PlugWidth));
        }

        return types.Count > 0 ? ModelDataResult<IReadOnlyList<CableType>>.Ok(types) : Fail("'cables' must hold at least one type");
    }

    private static ModelDataResult<IReadOnlyList<CableType>> Fail(string error) => ModelDataResult<IReadOnlyList<CableType>>.Fail(error);
}
