using System;
using System.Linq;
using System.Text.Json;
using PcShop.Core.Audio;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Tools;

/// <summary>
/// The fixed test sequence <c>make audio</c> plays (AC22): one beep code, then the click. The audio driver plays it and
/// the AudioJudge command looks for it in the recording, both from the same file (tests/InEngine/Audio/audio_sequence.json).
/// </summary>
/// <param name="Pattern">The beep code's long and short tones (<see cref="BeepCode"/>).</param>
/// <param name="Timings">How long the tones and the gaps last.</param>
/// <param name="BeepSound">The sound id the beep code is played as; its log line names it.</param>
/// <param name="ClickSound">The sound id of the click; its log line follows the beep's.</param>
/// <param name="LeadSeconds">The quiet before the first sound, so the recording is running and the device is streaming.</param>
/// <param name="ToleranceMs">How far a recorded tone's length may be from the fixture's: the device's mix buffer.</param>
public sealed record AudioSequence(
    string Pattern,
    BeepTimings Timings,
    string BeepSound,
    string ClickSound,
    double LeadSeconds,
    int ToleranceMs)
{
    /// <summary>Reads the sequence's JSON, or says which key is wrong.</summary>
    public static ModelDataResult<AudioSequence> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = ShopJson.Root(document.RootElement);
            var pattern = root.Text("pattern");
            if (!BeepCode.IsValidPattern(pattern))
            {
                throw new ShopDataException($"'pattern' must be made of '{BeepCode.LongSymbol}' (long) and '{BeepCode.ShortSymbol}' (short)");
            }

            var timings = root.Object("timings");
            var tones = new BeepTimings(timings.PositiveWholeNumber("longMs"), timings.PositiveWholeNumber("shortMs"), timings.PositiveWholeNumber("gapMs"));
            timings.End();
            var sequence = new AudioSequence(
                pattern,
                tones,
                KnownSound(root, "beepSound"),
                KnownSound(root, "clickSound"),
                root.PositiveNumber("leadSeconds"),
                root.PositiveWholeNumber("toleranceMs"));
            root.End();
            return ModelDataResult<AudioSequence>.Ok(sequence);
        }
        catch (ShopDataException e)
        {
            return ModelDataResult<AudioSequence>.Fail(e.Message);
        }
        catch (JsonException e)
        {
            return ModelDataResult<AudioSequence>.Fail($"the sequence is not valid JSON: {e.Message}");
        }
    }

    private static string KnownSound(ShopJson root, string key)
    {
        var id = root.Text(key);
        return SoundIds.All.Contains(id) ? id : throw new ShopDataException($"'{key}' names the sound '{id}', which the game does not know");
    }
}
