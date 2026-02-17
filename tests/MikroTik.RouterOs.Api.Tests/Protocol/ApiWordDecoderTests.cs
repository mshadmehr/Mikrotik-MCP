using AwesomeAssertions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Protocol;

public class ApiWordDecoderTests
{
    [Fact]
    public async Task ReadWordAsync_ReadsOneByteLengthWord()
    {
        // "/login" = 6 bytes
        var data = new byte[] { 0x06, 0x2F, 0x6C, 0x6F, 0x67, 0x69, 0x6E };
        using var stream = new MemoryStream(data);

        var word = await ApiWordDecoder.ReadWordAsync(stream);
        word.Should().Be("/login");
    }

    [Fact]
    public async Task ReadWordAsync_ZeroLength_ReturnsNull()
    {
        var data = new byte[] { 0x00 };
        using var stream = new MemoryStream(data);

        var word = await ApiWordDecoder.ReadWordAsync(stream);
        word.Should().BeNull();
    }

    [Fact]
    public async Task ReadWordAsync_TwoByteLengthWord()
    {
        var content = new string('X', 200);
        var contentBytes = System.Text.Encoding.UTF8.GetBytes(content);
        // 200 = 0xC8, two-byte encoding: 0x80|0x00, 0xC8
        var data = new byte[2 + 200];
        data[0] = 0x80;
        data[1] = 0xC8;
        Array.Copy(contentBytes, 0, data, 2, 200);

        using var stream = new MemoryStream(data);
        var word = await ApiWordDecoder.ReadWordAsync(stream);

        word.Should().NotBeNull();
        word!.Length.Should().Be(200);
    }

    [Theory]
    [InlineData(new byte[] { 0x00 }, 0)]
    [InlineData(new byte[] { 0x01 }, 1)]
    [InlineData(new byte[] { 0x7F }, 127)]
    public async Task ReadLengthAsync_OneByteLength(byte[] data, int expected)
    {
        using var stream = new MemoryStream(data);
        var length = await ApiWordDecoder.ReadLengthAsync(stream);
        length.Should().Be(expected);
    }

    [Theory]
    [InlineData(new byte[] { 0x80, 0x80 }, 0x80)]
    [InlineData(new byte[] { 0xBF, 0xFF }, 0x3FFF)]
    public async Task ReadLengthAsync_TwoByteLength(byte[] data, int expected)
    {
        using var stream = new MemoryStream(data);
        var length = await ApiWordDecoder.ReadLengthAsync(stream);
        length.Should().Be(expected);
    }

    [Theory]
    [InlineData(new byte[] { 0xC0, 0x40, 0x00 }, 0x4000)]
    [InlineData(new byte[] { 0xDF, 0xFF, 0xFF }, 0x1FFFFF)]
    public async Task ReadLengthAsync_ThreeByteLength(byte[] data, int expected)
    {
        using var stream = new MemoryStream(data);
        var length = await ApiWordDecoder.ReadLengthAsync(stream);
        length.Should().Be(expected);
    }

    [Theory]
    [InlineData(new byte[] { 0xE0, 0x20, 0x00, 0x00 }, 0x200000)]
    [InlineData(new byte[] { 0xEF, 0xFF, 0xFF, 0xFF }, 0x0FFFFFFF)]
    public async Task ReadLengthAsync_FourByteLength(byte[] data, int expected)
    {
        using var stream = new MemoryStream(data);
        var length = await ApiWordDecoder.ReadLengthAsync(stream);
        length.Should().Be(expected);
    }

    [Fact]
    public async Task ReadLengthAsync_FiveByteLength()
    {
        var data = new byte[] { 0xF0, 0x10, 0x00, 0x00, 0x00 };
        using var stream = new MemoryStream(data);
        var length = await ApiWordDecoder.ReadLengthAsync(stream);
        length.Should().Be(0x10000000);
    }

    [Fact]
    public async Task ReadWordAsync_EndOfStream_ThrowsEndOfStreamException()
    {
        using var stream = new MemoryStream([]);

        var act = async () => await ApiWordDecoder.ReadWordAsync(stream);
        await act.Should().ThrowAsync<EndOfStreamException>();
    }

    [Fact]
    public async Task ReadWordAsync_TruncatedContent_ThrowsEndOfStreamException()
    {
        // Length says 6 bytes but only 3 are available
        var data = new byte[] { 0x06, 0x2F, 0x6C, 0x6F };
        using var stream = new MemoryStream(data);

        var act = async () => await ApiWordDecoder.ReadWordAsync(stream);
        await act.Should().ThrowAsync<EndOfStreamException>();
    }

    [Fact]
    public async Task RoundTrip_EncodeAndDecode_AllLengthRanges()
    {
        var testLengths = new[] { 0, 1, 127, 128, 16383, 16384, 100000 };

        foreach (var len in testLengths)
        {
            var word = new string('A', len);

            using var writeStream = new MemoryStream();
            await ApiWordEncoder.WriteWordAsync(writeStream, word);

            writeStream.Position = 0;
            var decoded = await ApiWordDecoder.ReadWordAsync(writeStream);

            if (len == 0)
            {
                decoded.Should().BeNull($"zero-length word should return null");
            }
            else
            {
                decoded.Should().NotBeNull();
                decoded!.Length.Should().Be(len, $"round-trip for length {len} should match");
            }
        }
    }
}
