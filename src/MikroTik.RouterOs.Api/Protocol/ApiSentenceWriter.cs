namespace MikroTik.RouterOs.Api.Protocol;

/// <summary>
/// Writes API sentences to a stream using the RouterOS wire protocol format.
/// Each word is length-prefixed, and the sentence is terminated by a zero-length word.
/// </summary>
public sealed class ApiSentenceWriter : IDisposable
{
    private readonly Stream _stream;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public ApiSentenceWriter(Stream stream)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
    }

    /// <summary>
    /// Writes a complete sentence to the stream (all words + terminator), then flushes.
    /// Thread-safe via internal lock.
    /// </summary>
    public async Task WriteSentenceAsync(ApiSentence sentence, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        if (sentence.Count == 0)
        {
            throw new ArgumentException("Cannot write an empty sentence.", nameof(sentence));
        }

        await _writeLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            foreach (var word in sentence)
            {
                await ApiWordEncoder.WriteWordAsync(_stream, word, ct).ConfigureAwait(false);
            }
            await ApiWordEncoder.WriteTerminatorAsync(_stream, ct).ConfigureAwait(false);
            await _stream.FlushAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>
    /// Writes a sentence from individual word strings.
    /// </summary>
    public Task WriteSentenceAsync(IEnumerable<string> words, CancellationToken ct = default)
        => WriteSentenceAsync(new ApiSentence(words), ct);

    public void Dispose() => _writeLock.Dispose();
}
