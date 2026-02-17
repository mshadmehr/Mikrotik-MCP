using System.Text;

namespace MikroTik.RouterOs.Api.Protocol;

/// <summary>
/// Decodes words (length-prefixed UTF-8 strings) from the RouterOS API wire protocol.
/// </summary>
public static class ApiWordDecoder
{
    /// <summary>
    /// Reads a single word from the stream. Returns null if a zero-length word
    /// (sentence terminator) is read.
    /// </summary>
    public static async Task<string?> ReadWordAsync(Stream stream, CancellationToken ct = default)
    {
        var length = await ReadLengthAsync(stream, ct).ConfigureAwait(false);
        if (length == 0)
        {
            return null;
        }

        var buffer = new byte[length];
        var totalRead = 0;
        while (totalRead < length)
        {
            var read = await stream.ReadAsync(
                buffer.AsMemory(totalRead, length - totalRead), ct).ConfigureAwait(false);
            if (read == 0)
            {
                throw new EndOfStreamException(
                    $"Unexpected end of stream while reading word. Expected {length} bytes, got {totalRead}.");
            }
            totalRead += read;
        }

        return Encoding.UTF8.GetString(buffer);
    }

    /// <summary>
    /// Reads the variable-length encoded length from the stream.
    /// </summary>
    public static async Task<int> ReadLengthAsync(Stream stream, CancellationToken ct = default)
    {
        var firstByte = await ReadByteAsync(stream, ct).ConfigureAwait(false);
        return DecodeLengthFromFirstByte(firstByte, stream, ct).Result;
    }

    /// <summary>
    /// Decodes a length value starting from the first byte already read.
    /// Reads additional bytes from the stream as needed.
    /// </summary>
    internal static async Task<int> DecodeLengthFromFirstByte(
        byte firstByte, Stream stream, CancellationToken ct)
    {
        // 0xxxxxxx — 1 byte, value is the byte itself
        if ((firstByte & ApiConstants.OneByteMask) == 0x00)
        {
            return firstByte;
        }

        // 10xxxxxx xxxxxxxx — 2 bytes
        if ((firstByte & ApiConstants.TwoByteMask) == ApiConstants.TwoBytePrefix)
        {
            var b2 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            return ((firstByte & 0x3F) << 8) | b2;
        }

        // 110xxxxx xxxxxxxx xxxxxxxx — 3 bytes
        if ((firstByte & ApiConstants.ThreeByteMask) == ApiConstants.ThreeBytePrefix)
        {
            var b2 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            var b3 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            return ((firstByte & 0x1F) << 16) | (b2 << 8) | b3;
        }

        // 1110xxxx xxxxxxxx xxxxxxxx xxxxxxxx — 4 bytes
        if ((firstByte & ApiConstants.FourByteMask) == ApiConstants.FourBytePrefix)
        {
            var b2 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            var b3 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            var b4 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            return ((firstByte & 0x0F) << 24) | (b2 << 16) | (b3 << 8) | b4;
        }

        // 11110000 xxxxxxxx xxxxxxxx xxxxxxxx xxxxxxxx — 5 bytes
        if (firstByte == ApiConstants.FiveBytePrefix)
        {
            var b2 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            var b3 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            var b4 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            var b5 = await ReadByteAsync(stream, ct).ConfigureAwait(false);
            return (b2 << 24) | (b3 << 16) | (b4 << 8) | b5;
        }

        throw new InvalidDataException($"Invalid length encoding byte: 0x{firstByte:X2}");
    }

    /// <summary>
    /// Reads a single byte from the stream, throwing on end-of-stream.
    /// </summary>
    internal static async Task<byte> ReadByteAsync(Stream stream, CancellationToken ct)
    {
        var buffer = new byte[1];
        var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
        if (read == 0)
        {
            throw new EndOfStreamException("Unexpected end of stream while reading API word length.");
        }
        return buffer[0];
    }
}
