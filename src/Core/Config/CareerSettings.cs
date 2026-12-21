using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using PcShop.Core.Parts;

namespace PcShop.Core.Config;

/// <summary>
/// The settings of one career, a playthrough (change 0036, R20): for now the hint level, from 1 to 10 where 10 is the most help. It is the typed shape of <c>data/career_settings.json</c>
/// (ADR 0006: <c>System.Text.Json</c> reads and writes it, nothing is parsed by hand). The level will be chosen at New game and kept with the career when saving arrives; until then the file holds it.
/// </summary>
public sealed record CareerSettings
{
    /// <summary>The file's name, in the folder that holds the shop's other data files.</summary>
    public const string FileName = "career_settings.json";

    /// <summary>The key the hint level has in the file, which a refusal names.</summary>
    public const string HintLevelKey = "hintLevel";

    /// <summary>The lowest hint level: no hint at all (a refusal's reason still shows).</summary>
    public const int LowestHintLevel = 1;

    /// <summary>The highest hint level: every hint.</summary>
    public const int HighestHintLevel = 10;

    /// <summary>The level a file that names none gets, until the player chooses one at New game.</summary>
    public const int DefaultHintLevel = HighestHintLevel;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true,
    };

    /// <summary>What the file is for, for whoever opens it.</summary>
    [JsonPropertyName("_about")]
    public string? About { get; init; }

    /// <summary>How much help the player gets, from <see cref="LowestHintLevel"/> to <see cref="HighestHintLevel"/>.</summary>
    [JsonPropertyName(HintLevelKey)]
    public int HintLevel { get; init; } = DefaultHintLevel;

    /// <summary>Reads and checks the file's text: a level outside the range, a level that is not a whole number or a key the record does not have is refused, naming the key.</summary>
    public static ModelDataResult<CareerSettings> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        CareerSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize<CareerSettings>(json, Options);
        }
        catch (JsonException e)
        {
            return ModelDataResult<CareerSettings>.Fail($"the career settings are not valid: {e.Message}");
        }

        if (settings is null)
        {
            return ModelDataResult<CareerSettings>.Fail("the career settings are empty");
        }

        return settings.HintLevel is < LowestHintLevel or > HighestHintLevel
            ? ModelDataResult<CareerSettings>.Fail($"'{HintLevelKey}' must be from {LowestHintLevel} to {HighestHintLevel}, not {settings.HintLevel}")
            : ModelDataResult<CareerSettings>.Ok(settings);
    }

    /// <summary>The file's text for these settings: what <see cref="Parse"/> reads back as an equal record.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Options);
}
