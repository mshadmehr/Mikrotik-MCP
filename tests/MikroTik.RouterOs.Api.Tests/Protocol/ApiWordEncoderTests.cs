using AwesomeAssertions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Protocol;

public class ApiWordEncoderTests
{
    [Theory]
    [InlineData(0, new byte[] { 0x00 })]
    [InlineData(1, new byte[] { 0x01 })]
    [InlineData(0x7F, new byte[] { 0x7F })]
    public void EncodeLength_OneByte_EncodesCorrectly(int length, byte[] expected)
    {
        var result = ApiWordEncoder.EncodeLength(length);
        result.Should().Equal(expected);
    }

    [Theory]
    [InlineData(0x80, new byte[] { 0x80, 0x80 })]
    [InlineData(0xFF, new byte[] { 0x80, 0xFF })]
    [InlineData(0x100, new byte[] { 0x81, 0x00 })]
    [InlineData(0x3FFF, new byte[] { 0xBF, 0xFF })]
    public void EncodeLength_TwoBytes_EncodesCorrectly(int length, byte[] expected)
    {
        var result = ApiWordEncoder.EncodeLength(length);
        result.Should().Equal(expected);
    }

    [Theory]
    [InlineData(0x4000, new byte[] { 0xC0, 0x40, 0x00 })]
    [InlineData(0x1FFFFF, new byte[] { 0xDF, 0xFF, 0xFF })]
    public void EncodeLength_ThreeBytes_EncodesCorrectly(int length, byte[] expected)
    {
        var result = ApiWordEncoder.EncodeLength(length);
        result.Should().Equal(expected);
    }

    [Theory]
    [InlineData(0x200000, new byte[] { 0xE0, 0x20, 0x00, 0x00 })]
    [InlineData(0x0FFFFFFF, new byte[] { 0xEF, 0xFF, 0xFF, 0xFF })]
    public void EncodeLength_FourBytes_EncodesCorrectly(int length, byte[] expected)
    {
        var result = ApiWordEncoder.EncodeLength(length);
        result.Should().Equal(expected);
    }

    [Fact]
    public void EncodeLength_FiveBytes_EncodesCorrectly()
    {
        var result = ApiWordEncoder.EncodeLength(0x10000000);
        result.Should().Equal([0xF0, 0x10, 0x00, 0x00, 0x00]);
    }

    [Fact]
    public void EncodeLength_NegativeLength_ThrowsArgumentOutOfRangeException()
    {
        var act = () => ApiWordEncoder.EncodeLength(-1);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task WriteWordAsync_WritesLengthPrefixedUtf8()
    {
        using var stream = new MemoryStream();
        await ApiWordEncoder.WriteWordAsync(stream, "/login");

        var bytes = stream.ToArray();
        // "/login" is 6 bytes, encoded as single byte length 0x06
        bytes[0].Should().Be(0x06);
        bytes.Length.Should().Be(7); // 1 byte length + 6 bytes content
        bytes.Skip(1).Should().Equal("/login"u8.ToArray());
    }

    [Fact]
    public async Task WriteWordAsync_EmptyString_WritesZeroLength()
    {
        using var stream = new MemoryStream();
        await ApiWordEncoder.WriteWordAsync(stream, "");

        var bytes = stream.ToArray();
        bytes.Should().Equal([0x00]);
    }

    [Fact]
    public async Task WriteTerminatorAsync_WritesZeroByte()
    {
        using var stream = new MemoryStream();
        await ApiWordEncoder.WriteTerminatorAsync(stream);

        var bytes = stream.ToArray();
        bytes.Should().Equal([0x00]);
    }

    [Fact]
    public async Task WriteWordAsync_LongWord_UsesTwoByteLength()
    {
        using var stream = new MemoryStream();
        var word = new string('A', 200); // 200 bytes > 127, needs 2-byte encoding
        await ApiWordEncoder.WriteWordAsync(stream, word);

        var bytes = stream.ToArray();
        // 200 = 0xC8 → encoded as 0x80|0x00, 0xC8
        bytes[0].Should().Be(0x80);
        bytes[1].Should().Be(0xC8);
        bytes.Length.Should().Be(202); // 2 byte length + 200 bytes content
    }
}
