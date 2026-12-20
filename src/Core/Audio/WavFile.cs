using System;
using System.Buffers.Binary;
using System.Text;
using PcShop.Core.Parts;

namespace PcShop.Core.Audio;

/// <summary>The first channel of a PCM WAV file.</summary>
/// <param name="SampleRate">Samples per second.</param>
/// <param name="Samples">The first channel's samples, signed 16-bit.</param>
public sealed record WavAudio(int SampleRate, short[] Samples);

/// <summary>Reads 16-bit PCM WAV files: the game's own sounds, and the recording <c>make audio</c> takes of them (the audio judge, tools/AudioJudge).</summary>
public static class WavFile
{
    private const int TagLength = 4;
    private const int RiffHeaderLength = 12;
    private const int ChunkHeaderLength = 8;
    private const int FormatChunkMinLength = 16;
    private const int ChannelsOffset = 2;
    private const int RateOffset = 4;
    private const int BitsOffset = 14;
    private const ushort PcmTag = 1;
    private const int SampleBits = 16;
    private const int ChunkAlignment = 2;

    /// <summary>
    /// The first channel of the file's 16-bit PCM audio, or why it cannot be read. A data chunk longer than the file (a recording whose
    /// writer was stopped before it could fix the length) is read up to the end of the file.
    /// </summary>
    public static ModelDataResult<WavAudio> Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < RiffHeaderLength || Tag(bytes, 0) != "RIFF" || Tag(bytes, ChunkHeaderLength) != "WAVE")
        {
            return ModelDataResult<WavAudio>.Fail("not a RIFF/WAVE file");
        }

        var channels = 0;
        var rate = 0;
        var at = RiffHeaderLength;
        while (at + ChunkHeaderLength <= bytes.Length)
        {
            var id = Tag(bytes, at);
            var size = (long)BinaryPrimitives.ReadUInt32LittleEndian(bytes[(at + TagLength)..]);
            var body = at + ChunkHeaderLength;
            var length = (int)Math.Min(size, bytes.Length - body);
            if (id == "fmt ")
            {
                var read = ReadFormat(bytes.Slice(body, length));
                if (read.Error is not null)
                {
                    return ModelDataResult<WavAudio>.Fail(read.Error);
                }

                (channels, rate) = (read.Channels, read.Rate);
            }
            else if (id == "data")
            {
                return channels == 0
                    ? ModelDataResult<WavAudio>.Fail("the data chunk comes before the format chunk")
                    : ModelDataResult<WavAudio>.Ok(new WavAudio(rate, FirstChannel(bytes.Slice(body, length), channels)));
            }

            // chunks are padded to an even length
            at = body + length + (length % ChunkAlignment);
        }

        return ModelDataResult<WavAudio>.Fail("the file has no data chunk");
    }

    private static (string? Error, int Channels, int Rate) ReadFormat(ReadOnlySpan<byte> format)
    {
        if (format.Length < FormatChunkMinLength)
        {
            return ("the format chunk is too short", 0, 0);
        }

        var tag = BinaryPrimitives.ReadUInt16LittleEndian(format);
        var channels = BinaryPrimitives.ReadUInt16LittleEndian(format[ChannelsOffset..]);
        var rate = BinaryPrimitives.ReadInt32LittleEndian(format[RateOffset..]);
        var bits = BinaryPrimitives.ReadUInt16LittleEndian(format[BitsOffset..]);
        if (tag != PcmTag || bits != SampleBits)
        {
            return ($"only 16-bit PCM is read, this is format {tag} with {bits} bits", 0, 0);
        }

        return channels == 0 || rate <= 0 ? ("the format has no channels or no sample rate", 0, 0) : (null, channels, rate);
    }

    private static short[] FirstChannel(ReadOnlySpan<byte> data, int channels)
    {
        var frameBytes = channels * Pcm16.BytesPerSample;
        var frames = data.Length / frameBytes;
        var samples = new short[frames];
        for (var i = 0; i < frames; i++)
        {
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(data[(i * frameBytes)..]);
        }

        return samples;
    }

    private static string Tag(ReadOnlySpan<byte> bytes, int at) => Encoding.ASCII.GetString(bytes.Slice(at, TagLength));
}
