using System;
using PcShop.Core.Audio;
using Xunit;

namespace PcShop.Core.Tests;

public class Pcm16Tests
{
    private const int ByteBits = 8;
    private const byte LowByte = 3; // a sample's two bytes differ, so a swap would show
    private const byte HighByte = 1;
    private const short Combined = (HighByte << ByteBits) | LowByte;

    private static readonly short[] Samples = [0, 1, -1, short.MaxValue, short.MinValue, Combined];

    [Fact]
    public void Samples_survive_a_round_trip_through_bytes()
    {
        Assert.Equal(Samples, Pcm16.ToSamples(Pcm16.ToBytes(Samples)));
    }

    [Fact]
    public void A_sample_is_two_bytes_low_byte_first()
    {
        Assert.Equal([LowByte, HighByte], Pcm16.ToBytes([Combined]));
        Assert.Equal([Combined], Pcm16.ToSamples([LowByte, HighByte]));
        Assert.Equal([byte.MaxValue, byte.MaxValue], Pcm16.ToBytes([-1]));
    }

    [Fact]
    public void An_odd_number_of_bytes_is_refused()
    {
        Assert.Throws<ArgumentException>(() => Pcm16.ToSamples(new byte[Pcm16.BytesPerSample + 1]));
    }

    [Fact]
    public void No_samples_is_no_bytes_and_a_null_list_is_a_programming_error()
    {
        Assert.Empty(Pcm16.ToBytes([]));
        Assert.Empty(Pcm16.ToSamples([]));
        Assert.Throws<ArgumentNullException>(() => Pcm16.ToBytes(null!));
    }
}
