using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using PcShop.Core.Parts;

namespace PcShop.Core.Config;

/// <summary>How cables are routed and drawn: the straight pair or the curved pair (change 0038, milestone 5).</summary>
public enum CableRouting
{
    /// <summary>The grid router and the boxed run.</summary>
    Straight,

    /// <summary>The smoothed router and the tube.</summary>
    Curved,
}

/// <summary>
/// What <c>data/cable_settings.json</c> holds (change 0038, R9): cables are an advanced feature switched by the hint level. The level is the career's (<see cref="CareerSettings.HintLevel"/>,
/// 1 to 10, 10 the most help, change 0036); this file holds the threshold and the routing. At or above the threshold the machine has no cables and a fitted part counts as connected.
/// </summary>
public sealed record CableSettings
{
    /// <summary>The file's name, in the folder that holds the machine rules too.</summary>
    public const string FileName = "cable_settings.json";

    /// <summary>The lowest hint level.</summary>
    public const int LowestLevel = 1;

    /// <summary>The highest hint level, with the most help: today's game.</summary>
    public const int HighestLevel = 10;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    /// <summary>The level from which there are no cables: a machine has them only below it.</summary>
    public required int HintThreshold { get; init; }

    /// <summary>Which routing and drawing the cables have.</summary>
    public required CableRouting Routing { get; init; }

    /// <summary>True when the machine has cables at <paramref name="hintLevel"/> (the career's): the level is below the threshold.</summary>
    public bool CablesPresentAt(int hintLevel) => hintLevel < HintThreshold;

    /// <summary>Settings with the cables switched off, as today's game: the highest hint level.</summary>
    public static CableSettings Off { get; } = new() { HintThreshold = HighestLevel, Routing = CableRouting.Straight };

    /// <summary>Reads and checks the file's text: a missing or unknown key, a level or a threshold outside 1 to 10, or a routing the game does not know is refused, naming the key.</summary>
    public static ModelDataResult<CableSettings> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        CableSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize<CableSettings>(json, Options);
        }
        catch (JsonException e)
        {
            return ModelDataResult<CableSettings>.Fail($"the cable settings are not valid: {e.Message}");
        }

        if (settings is null)
        {
            return ModelDataResult<CableSettings>.Fail("the cable settings are empty");
        }

        return settings.HintThreshold is < LowestLevel or > HighestLevel
            ? ModelDataResult<CableSettings>.Fail($"'hintThreshold' must be from {LowestLevel} to {HighestLevel}")
            : ModelDataResult<CableSettings>.Ok(settings);
    }
}
