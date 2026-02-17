namespace MikroTik.RouterOs.Api.Protocol;

/// <summary>
/// Constants for the RouterOS API protocol.
/// </summary>
public static class ApiConstants
{
    /// <summary>Default RouterOS API port (plain TCP).</summary>
    public const int DefaultApiPort = 8728;

    /// <summary>Default RouterOS API-SSL port (TLS).</summary>
    public const int DefaultApiSslPort = 8729;

    /// <summary>Sentence terminator: a zero-length word.</summary>
    public const byte SentenceTerminator = 0x00;

    /// <summary>Maximum length for a single word (4 GB theoretical, practical limit much lower).</summary>
    public const long MaxWordLength = 0x0FFFFFFF;

    // Length encoding thresholds
    internal const int OneByteLengthMax = 0x7F;           // 127
    internal const int TwoByteLengthMax = 0x3FFF;         // 16383
    internal const int ThreeByteLengthMax = 0x1FFFFF;     // 2097151
    internal const int FourByteLengthMax = 0x0FFFFFFF;    // 268435455

    // Length encoding prefix masks
    internal const byte TwoBytePrefix = 0x80;             // 10xxxxxx
    internal const byte ThreeBytePrefix = 0xC0;           // 110xxxxx
    internal const byte FourBytePrefix = 0xE0;            // 1110xxxx
    internal const byte FiveBytePrefix = 0xF0;            // 11110000

    // Length decoding masks
    internal const byte OneByteMask = 0x80;               // bit 7
    internal const byte TwoByteMask = 0xC0;               // bits 7-6
    internal const byte ThreeByteMask = 0xE0;             // bits 7-5
    internal const byte FourByteMask = 0xF0;              // bits 7-4
}
