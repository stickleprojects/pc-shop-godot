using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using PcShop.Core.Jobs;

namespace PcShop.Core.Config;

/// <summary>
/// Fills a <see cref="MachineConfig"/> from a job file's <c>machine</c> object with <see cref="JsonSerializer"/> and checks what the types cannot say. Every refusal names
/// the key. What the parts allow (which part goes in which slot) is checked where the tree is mapped to the machine (<see cref="ShopData"/>).
/// </summary>
internal static partial class MachineConfigReader
{
    private const string Root = "machine";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>The checked config of the <c>machine</c> object <paramref name="machine"/>.</summary>
    public static MachineConfig Read(JsonElement machine)
    {
        MachineConfig? config;
        try
        {
            config = machine.Deserialize<MachineConfig>(Options);
        }
        catch (JsonException e)
        {
            throw new ShopDataException($"'{PathOf(e.Path)}': {e.Message}");
        }

        // a JSON null gets past 'required', so each text and object is checked here
        NotBlank(config!.Name, $"{Root}.name");
        if (config.Year <= 0)
        {
            throw new ShopDataException($"'{Root}.year' must be more than 0");
        }

        if (!double.IsFinite(config.StartUpSeconds) || config.StartUpSeconds < 0)
        {
            throw new ShopDataException($"'{Root}.startUpSeconds' must be a number, 0 or more");
        }

        foreach (var (id, index) in (config.Unplugged ?? []).Select((id, index) => (id, index)))
        {
            NotBlank(id, $"{Root}.unplugged[{index}]");
        }

        Check(config.Build, $"{Root}.build");
        RefuseRepeatedSlots(machine.GetProperty("build"), $"{Root}.build");
        return config;
    }

    // The serialiser writes a key that holds a dot as ['slot.fan']; the other errors write it plain, as here.
    private static string PathOf(string? jsonPath) => Root + BracketedKey().Replace((jsonPath ?? "$")[1..], ".$1");

    [GeneratedRegex(@"\['([^']*)'\]")]
    private static partial Regex BracketedKey();

    private static void NotBlank(string? text, string path)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ShopDataException($"'{path}' must not be empty");
        }
    }

    private static void Check(FittedPartConfig? entry, string path)
    {
        if (entry is null)
        {
            throw new ShopDataException($"'{path}' must be an object");
        }

        NotBlank(entry.Part, $"{path}.part");
        foreach (var (fault, index) in (entry.Faults ?? []).Select((fault, index) => (fault, index)))
        {
            NotBlank(fault, $"{path}.faults[{index}]");
        }

        if (entry.Slots is null)
        {
            throw new ShopDataException($"'{path}.slots' must be an object");
        }

        foreach (var (slot, child) in entry.Slots)
        {
            Check(child, $"{path}.slots.{slot}");
        }
    }

    // A slot named twice: the serialiser keeps the last silently, so the file's own object is read for it.
    private static void RefuseRepeatedSlots(JsonElement entry, string path)
    {
        if (!entry.TryGetProperty("slots", out var slots) || slots.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var named = new HashSet<string>(StringComparer.Ordinal);
        foreach (var slot in slots.EnumerateObject())
        {
            var slotPath = $"{path}.slots.{slot.Name}";
            if (!named.Add(slot.Name))
            {
                throw new ShopDataException($"{slot.Value.GetProperty("part").GetString()}: '{slotPath}' names '{slot.Name}', which another part already fills");
            }

            RefuseRepeatedSlots(slot.Value, slotPath);
        }
    }
}
