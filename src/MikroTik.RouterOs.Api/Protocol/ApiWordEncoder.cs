using System.Text;

namespace MikroTik.RouterOs.Api.Protocol;

/// <summary>
/// Encodes words (length-prefixed UTF-8 strings) for the RouterOS API wire protocol.
/// </summary>
public static class ApiWordEncoder
{
    /// <summary>
    /// Writes a single word to the stream: length prefix followed by UTF-8 bytes.
    /// </summary>
    public static async Task WriteWordAsync(Stream stream, string word, CancellationToken ct = default)
    {
        var bytes = Encoding.UTF8.GetBytes(word);
        await WriteLengthAsync(stream, bytes.Length, ct).ConfigureAwait(false);
        if (bytes.Length > 0)
        {
            await stream.WriteAsync(bytes, ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Writes the sentence terminator (zero-length word) to the stream.
    /// </summary>
    public static async Task WriteTerminatorAsync(Stream stream, CancellationToken ct = default)
    {
        await stream.WriteAsync(new byte[] { ApiConstants.SentenceTerminator }, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Encodes the length into the RouterOS variable-length format and writes it to the stream.
    /// </summary>
    public static async Task WriteLengthAsync(Stream stream, int length, CancellationToken ct = default)
    {
        var encoded = EncodeLength(length);
        await stream.WriteAsync(encoded, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Encodes a length value into the RouterOS variable-length byte format.
    /// </summary>
    public static byte[] EncodeLength(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        if (length <= ApiConstants.OneByteLengthMax)
        {
            return [(byte)length];
        }

        if (length <= ApiConstants.TwoByteLengthMax)
        {
            return
            [
                (byte)((length >> 8) | ApiConstants.TwoBytePrefix),
                (byte)(length & 0xFF)
            ];
        }

        if (length <= ApiConstants.ThreeByteLengthMax)
        {
            return
            [
                (byte)((length >> 16) | ApiConstants.ThreeBytePrefix),
                (byte)((length >> 8) & 0xFF),
                (byte)(length & 0xFF)
            ];
        }

        if (length <= ApiConstants.FourByteLengthMax)
        {
            return
            [
                (byte)((length >> 24) | ApiConstants.FourBytePrefix),
                (byte)((length >> 16) & 0xFF),
                (byte)((length >> 8) & 0xFF),
                (byte)(length & 0xFF)
            ];
        }

        return
        [
            ApiConstants.FiveBytePrefix,
            (byte)((length >> 24) & 0xFF),
            (byte)((length >> 16) & 0xFF),
            (byte)((length >> 8) & 0xFF),
            (byte)(length & 0xFF)
        ];
    }
}
