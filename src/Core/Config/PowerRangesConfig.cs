using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using PcShop.Core.Checks;
using PcShop.Core.Parts;

namespace PcShop.Core.Config;

/// <summary>One typical range as the file holds it.</summary>
public sealed record PowerRangeConfig
{
    /// <summary>The lowest believable current, in amperes.</summary>
    public required double Min { get; init; }

    /// <summary>The highest believable current, in amperes.</summary>
    public required double Max { get; init; }

    /// <summary>Where the range comes from.</summary>
    public required string Source { get; init; }
}

/// <summary>The ranges of one kind of part, by direction and then by rail.</summary>
public sealed record KindRangesConfig
{
    /// <summary>The ranges for what the kind draws, by rail; null when none is recorded.</summary>
    public Dictionary<string, PowerRangeConfig>? Draws { get; init; }

    /// <summary>The ranges for what the kind supplies, by rail; null when none is recorded.</summary>
    public Dictionary<string, PowerRangeConfig>? Supplies { get; init; }
}

/// <summary>What <c>data/typical_power.json</c> holds: the typical ranges of the parts' power figures, by kind of part (change 0034).</summary>
public sealed record PowerRangesConfig
{
    /// <summary>The file's name, in the folder that holds the machine rules too.</summary>
    public const string FileName = "typical_power.json";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    /// <summary>What the file is for, for whoever opens it.</summary>
    [JsonPropertyName("_about")]
    public required string About { get; init; }

    /// <summary>The ranges, by kind of part.</summary>
    public required Dictionary<string, KindRangesConfig> Kinds { get; init; }

    /// <summary>Reads and checks the file's text: a missing or unknown key, a range with no source or a minimum above its maximum is refused, naming it.</summary>
    public static ModelDataResult<TypicalPower> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        PowerRangesConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<PowerRangesConfig>(json, Options);
        }
        catch (JsonException e)
        {
            return ModelDataResult<TypicalPower>.Fail($"the typical ranges are not valid: {e.Message}");
        }

        return config?.Kinds is null ? ModelDataResult<TypicalPower>.Fail("the typical ranges have no 'kinds'") : config.ToModel();
    }

    // The checked ranges, or the first that is wrong.
    private ModelDataResult<TypicalPower> ToModel()
    {
        var ranges = new Dictionary<PowerRangeKey, PowerRange>();
        var entries = Kinds.SelectMany(kind =>
            Rails(kind.Key, PowerDirection.Draws, kind.Value?.Draws).Concat(Rails(kind.Key, PowerDirection.Supplies, kind.Value?.Supplies)));
        foreach (var (key, range) in entries)
        {
            var where = $"{key.Kind} {key.Direction} {key.Rail}";
            if (string.IsNullOrWhiteSpace(range?.Source))
            {
                return ModelDataResult<TypicalPower>.Fail($"the typical range for {where} has no source");
            }

            if (range.Min > range.Max)
            {
                return ModelDataResult<TypicalPower>.Fail($"the typical range for {where} has a min above its max");
            }

            ranges[key] = new PowerRange(range.Min, range.Max, range.Source);
        }

        return ModelDataResult<TypicalPower>.Ok(new TypicalPower(ranges));
    }

    private static IEnumerable<(PowerRangeKey Key, PowerRangeConfig? Range)> Rails(string kind, PowerDirection direction, Dictionary<string, PowerRangeConfig>? rails) =>
        (rails ?? []).Select(rail => (new PowerRangeKey(kind, direction, rail.Key), (PowerRangeConfig?)rail.Value));
}
