namespace MikroTik.RouterOs.Api.Protocol;

/// <summary>
/// Reads API sentences from a stream using the RouterOS wire protocol format.
/// Reads length-prefixed words until a zero-length word (sentence terminator) is encountered.
/// </summary>
public sealed class ApiSentenceReader
{
    private readonly Stream _stream;

    public ApiSentenceReader(Stream stream)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
    }

    /// <summary>
    /// Reads a complete sentence from the stream.
    /// Blocks until all words of the sentence (up to and including the terminator) are read.
    /// </summary>
    /// <returns>The sentence read, or null if the stream is closed.</returns>
    public async Task<ApiSentence?> ReadSentenceAsync(CancellationToken ct = default)
    {
        var sentence = new ApiSentence();

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            string? word;
            try
            {
                word = await ApiWordDecoder.ReadWordAsync(_stream, ct).ConfigureAwait(false);
            }
            catch (EndOfStreamException)
            {
                // If we haven't read any words yet, the connection was closed cleanly
                if (sentence.Count == 0)
                {
                    return null;
                }
                throw;
            }

            // Null means zero-length word (sentence terminator)
            if (word is null)
            {
                break;
            }

            sentence.Add(word);
        }

        return sentence.Count > 0 ? sentence : null;
    }

    /// <summary>
    /// Reads sentences continuously as an async enumerable.
    /// Yields each complete sentence as it arrives. Stops when the stream closes.
    /// </summary>
    public async IAsyncEnumerable<ApiSentence> ReadSentencesAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            var sentence = await ReadSentenceAsync(ct).ConfigureAwait(false);
            if (sentence is null)
            {
                yield break;
            }
            yield return sentence;
        }
    }
}
