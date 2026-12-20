using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PcShop.Core.Audio;
using Xunit;

namespace PcShop.Core.Tests;

public class WavFileTests
{
    // A WAV file's own layout, written out by the test independently of the reader.
    private const int Rate = 8000;
    private const int PcmTag = 1;
    private const int FloatTag = 3;
    private const int SampleBits = 16;
    private const int WideBits = 32;
    private const int Mono = 1;
    private const int Stereo = 2;
    private const int WordBytes = 2;
    private const int LongBytes = 4;
    private const int ListChunkLength = 3; // odd, so the chunk is padded

    private static readonly short[] Left = [100, -200, 300];
    private static readonly short[] Right = [7, 8, 9];

    private static byte[] Le(long value, int bytes) => [.. BitConverter.GetBytes(value)[..bytes]];

    private static byte[] Chunk(string id, byte[] body, long? declared = null) =>
        [.. Encoding.ASCII.GetBytes(id), .. Le(declared ?? body.Length, LongBytes), .. body, .. (body.Length % WordBytes == 1 ? new byte[1] : [])];

    private static byte[] Format(int tag, int channels, int bits) =>
        Chunk("fmt ", [.. Le(tag, WordBytes), .. Le(channels, WordBytes), .. Le(Rate, LongBytes), .. Le(0, LongBytes), .. Le(0, WordBytes), .. Le(bits, WordBytes)]);

    private static byte[] File(params byte[][] chunks)
    {
        var body = new List<byte>(Encoding.ASCII.GetBytes("WAVE"));
        foreach (var chunk in chunks)
        {
            body.AddRange(chunk);
        }

        return [.. Encoding.ASCII.GetBytes("RIFF"), .. Le(body.Count, LongBytes), .. body];
    }

    private static byte[] Interleaved() => Pcm16.ToBytes([.. Left.Zip(Right, (l, r) => new[] { l, r }).SelectMany(pair => pair)]);

    [Fact]
    public void A_mono_file_gives_its_rate_and_samples()
    {
        var result = WavFile.Parse(File(Format(PcmTag, Mono, SampleBits), Chunk("data", Pcm16.ToBytes(Left))));
        Assert.True(result.IsValid);
        Assert.Equal(Rate, result.Value.SampleRate);
        Assert.Equal(Left, result.Value.Samples);
    }

    [Fact]
    public void A_stereo_file_gives_its_first_channel()
    {
        var result = WavFile.Parse(File(Format(PcmTag, Stereo, SampleBits), Chunk("data", Interleaved())));
        Assert.Equal(Left, result.Value.Samples);
    }

    [Fact]
    public void Other_chunks_are_skipped_even_odd_sized_ones()
    {
        var other = Chunk("LIST", new byte[ListChunkLength]);
        var result = WavFile.Parse(File(other, Format(PcmTag, Mono, SampleBits), Chunk("data", Pcm16.ToBytes(Left))));
        Assert.Equal(Left, result.Value.Samples);
    }

    [Fact]
    public void A_data_chunk_that_claims_more_than_the_file_holds_is_read_to_the_end()
    {
        var result = WavFile.Parse(File(Format(PcmTag, Mono, SampleBits), Chunk("data", Pcm16.ToBytes(Left), declared: uint.MaxValue)));
        Assert.Equal(Left, result.Value.Samples);
    }

    [Fact]
    public void Files_it_cannot_read_are_refused_with_a_reason()
    {
        Assert.Contains("RIFF", WavFile.Parse(new byte[Mono]).Error, StringComparison.Ordinal);
        Assert.Contains("RIFF", WavFile.Parse(Encoding.ASCII.GetBytes("RIFX....WAVE")).Error, StringComparison.Ordinal);
        Assert.Contains("16-bit PCM", WavFile.Parse(File(Format(FloatTag, Mono, WideBits), Chunk("data", []))).Error, StringComparison.Ordinal);
        Assert.Contains("too short", WavFile.Parse(File(Chunk("fmt ", new byte[Mono]))).Error, StringComparison.Ordinal);
        Assert.Contains("no channels", WavFile.Parse(File(Format(PcmTag, 0, SampleBits), Chunk("data", []))).Error, StringComparison.Ordinal);
        Assert.Contains("before the format", WavFile.Parse(File(Chunk("data", Pcm16.ToBytes(Left)), Format(PcmTag, Mono, SampleBits))).Error, StringComparison.Ordinal);
        Assert.Contains("no data chunk", WavFile.Parse(File(Format(PcmTag, Mono, SampleBits))).Error, StringComparison.Ordinal);
    }
}
