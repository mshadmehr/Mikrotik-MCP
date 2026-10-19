using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Commands;

/// <summary>
/// Fluent builder for constructing RouterOS API commands.
/// </summary>
public sealed class ApiCommand
{
    private readonly string _command;
    private readonly Dictionary<string, string> _attributes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _queries = [];
    private string? _propList;
    private string? _tag;

    /// <summary>
    /// Creates a new command with the specified path (e.g., "/interface/print").
    /// </summary>
    public ApiCommand(string command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);
        if (!command.StartsWith('/'))
        {
            throw new ArgumentException("Command must start with '/'.", nameof(command));
        }
        _command = command;
    }

    /// <summary>The command path (e.g., "/interface/print").</summary>
    public string Command => _command;

    /// <summary>Add an attribute (=key=value).</summary>
    public ApiCommand Attribute(string key, string value)
    {
        _attributes[key] = value;
        return this;
    }

    /// <summary>Set the .id attribute for targeting a specific item.</summary>
    public ApiCommand Id(string id)
    {
        _attributes[".id"] = id;
        return this;
    }

    /// <summary>Add a query filter (?key=value).</summary>
    public ApiCommand Query(string queryWord)
    {
        _queries.Add(queryWord);
        return this;
    }

    /// <summary>Add an equals query filter (?key=value).</summary>
    public ApiCommand Where(string key, string value)
    {
        _queries.Add($"?{key}={value}");
        return this;
    }

    /// <summary>Set the .proplist to limit returned properties.</summary>
    public ApiCommand PropList(params string[] properties)
    {
        _propList = string.Join(",", properties);
        return this;
    }

    /// <summary>Set the .tag for concurrent command multiplexing.</summary>
    public ApiCommand Tag(string tag)
    {
        _tag = tag;
        return this;
    }

    /// <summary>
    /// Converts this command to an ApiSentence ready for writing to the wire.
    /// </summary>
    public ApiSentence ToSentence()
    {
        var sentence = new ApiSentence();

        // Command word (must be first)
        sentence.Add(_command);

        // Attribute words
        foreach (var (key, value) in _attributes)
        {
            sentence.Add($"={key}={value}");
        }

        // Query words
        foreach (var query in _queries)
        {
            sentence.Add(query);
        }

        // API attributes
        if (_propList is not null)
        {
            sentence.Add($"=.proplist={_propList}");
        }

        if (_tag is not null)
        {
            sentence.Add($".tag={_tag}");
        }

        return sentence;
    }
}
