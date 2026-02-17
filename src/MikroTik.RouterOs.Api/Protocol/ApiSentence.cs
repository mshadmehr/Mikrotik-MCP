using System.Collections;

namespace MikroTik.RouterOs.Api.Protocol;

/// <summary>
/// Represents an API sentence: an ordered sequence of words.
/// A sentence is the fundamental unit of communication in the RouterOS API protocol.
/// </summary>
public sealed class ApiSentence : IReadOnlyList<string>
{
    private readonly List<string> _words;

    public ApiSentence()
    {
        _words = [];
    }

    public ApiSentence(IEnumerable<string> words)
    {
        _words = [.. words];
    }

    public ApiSentence(params string[] words)
    {
        _words = [.. words];
    }

    /// <summary>The first word of the sentence (command or reply word).</summary>
    public string? FirstWord => _words.Count > 0 ? _words[0] : null;

    /// <summary>Number of words in the sentence.</summary>
    public int Count => _words.Count;

    public string this[int index] => _words[index];

    /// <summary>Add a word to the sentence.</summary>
    public void Add(string word) => _words.Add(word);

    /// <summary>
    /// Extracts attribute values from the sentence.
    /// Parses words like "=key=value" into a dictionary.
    /// </summary>
    public Dictionary<string, string> GetAttributes()
    {
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var word in _words)
        {
            if (word.StartsWith('=') && word.Length > 1)
            {
                var equalsIndex = word.IndexOf('=', 1);
                if (equalsIndex > 1)
                {
                    var key = word[1..equalsIndex];
                    var value = word[(equalsIndex + 1)..];
                    attributes[key] = value;
                }
                else if (equalsIndex == -1)
                {
                    // =key with no value (boolean flag)
                    attributes[word[1..]] = string.Empty;
                }
            }
        }
        return attributes;
    }

    /// <summary>
    /// Gets the value of an API attribute (words starting with '.', e.g., ".tag=1").
    /// </summary>
    public string? GetApiAttribute(string name)
    {
        var prefix = $".{name}=";
        foreach (var word in _words)
        {
            if (word.StartsWith(prefix, StringComparison.Ordinal))
            {
                return word[prefix.Length..];
            }
        }
        return null;
    }

    /// <summary>Gets the tag value if present.</summary>
    public string? Tag => GetApiAttribute("tag");

    public IEnumerator<string> GetEnumerator() => _words.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() => string.Join(" | ", _words);
}
