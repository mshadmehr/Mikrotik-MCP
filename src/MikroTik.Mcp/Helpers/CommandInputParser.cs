using System.Text;
using System.Text.RegularExpressions;

namespace MikroTik.Mcp.Helpers;

/// <summary>
/// Parses the free-text <c>attributes</c>, <c>query</c> and <c>proplist</c> arguments of the raw command tool.
/// </summary>
/// <remarks>
/// Items are separated by a newline, or by a comma that is followed by something that looks like the start of a
/// new item (<c>name=</c> for attributes, <c>?</c> for queries). Any other comma is part of the value, so
/// <c>dst-port=80,443,comment=a,b</c> yields the two attributes <c>dst-port=80,443</c> and <c>comment=a,b</c>.
/// A comma can always be kept literal with <c>\,</c>. Items that cannot be understood are reported as errors
/// instead of being dropped silently.
/// </remarks>
public static partial class CommandInputParser
{
    public static bool TryParseAttributes(
        string? input, out List<(string Key, string Value)> attributes, out string? error)
    {
        attributes = [];
        error = null;

        foreach (var item in Split(input, AttributeStart))
        {
            var eq = item.IndexOf('=', StringComparison.Ordinal);
            if (eq <= 0)
            {
                error = $"Attribute '{item}' must be written name=value (use name= for a flag). " +
                        "Separate attributes with a newline, or with a comma followed by the next name=.";
                return false;
            }

            attributes.Add((item[..eq].Trim(), item[(eq + 1)..]));
        }

        return true;
    }

    public static bool TryParseQueries(string? input, out List<string> queries, out string? error)
    {
        queries = [];
        error = null;

        foreach (var item in Split(input, QueryStart))
        {
            if (!item.StartsWith('?'))
            {
                error = $"Query word '{item}' must start with '?' (for example ?type=ether or ?>mtu=1500). " +
                        "Separate several query words with a newline, or with a comma followed by '?'.";
                return false;
            }

            queries.Add(item);
        }

        return true;
    }

    public static string[] ParsePropList(string? input) =>
        string.IsNullOrWhiteSpace(input)
            ? []
            : input.Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static List<string> Split(string? input, Regex nextItemStart)
    {
        var items = new List<string>();
        if (string.IsNullOrWhiteSpace(input))
        {
            return items;
        }

        var current = new StringBuilder();

        void Flush()
        {
            var text = current.ToString().Trim();
            if (text.Length > 0)
            {
                items.Add(text);
            }

            current.Clear();
        }

        for (var i = 0; i < input.Length; i++)
        {
            var c = input[i];

            if (c == '\\' && i + 1 < input.Length && input[i + 1] == ',')
            {
                current.Append(',');
                i++;
            }
            else if (c is '\n' or '\r')
            {
                Flush();
            }
            else if (c == ',' && nextItemStart.IsMatch(input.AsSpan(i + 1)))
            {
                Flush();
            }
            else
            {
                current.Append(c);
            }
        }

        Flush();
        return items;
    }

    private static readonly Regex AttributeStart = AttributeStartRegex();
    private static readonly Regex QueryStart = QueryStartRegex();

    [GeneratedRegex(@"^\s*[A-Za-z0-9_.\-]+=")]
    private static partial Regex AttributeStartRegex();

    [GeneratedRegex(@"^\s*\?")]
    private static partial Regex QueryStartRegex();
}
