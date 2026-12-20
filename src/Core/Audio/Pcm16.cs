using System;
using System.Collections.Generic;

namespace PcShop.Core.Audio;

/// <summary>Signed 16-bit little-endian PCM, the sample format of every sound the game plays: bytes to samples and back.</summary>
public static class Pcm16
{
    /// <summary>The bytes in one sample.</summary>
    public const int BytesPerSample = 2;

    private const int ByteBits = 8;

    /// <summary>The samples in <paramref name="bytes"/>; an odd length is an error, since a sample is two bytes.</summary>
    public static short[] ToSamples(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length % BytesPerSample != 0)
        {
            throw new ArgumentException($"{bytes.Length} bytes is not a whole number of 16-bit samples", nameof(bytes));
        }

        var samples = new short[bytes.Length / BytesPerSample];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = (short)(bytes[i * BytesPerSample] | (bytes[(i * BytesPerSample) + 1] << ByteBits));
        }

        return samples;
    }

    /// <summary>The bytes of <paramref name="samples"/>, low byte first.</summary>
    public static byte[] ToBytes(IReadOnlyList<short> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var bytes = new byte[samples.Count * BytesPerSample];
        for (var i = 0; i < samples.Count; i++)
        {
            bytes[i * BytesPerSample] = (byte)(samples[i] & byte.MaxValue);
            bytes[(i * BytesPerSample) + 1] = (byte)((samples[i] >> ByteBits) & byte.MaxValue);
        }

        return bytes;
    }
}
