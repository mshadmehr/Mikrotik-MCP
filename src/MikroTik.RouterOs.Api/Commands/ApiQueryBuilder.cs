namespace MikroTik.RouterOs.Api.Commands;

/// <summary>
/// Builder for constructing RouterOS API query filters using stack-based (RPN) logic.
/// </summary>
public sealed class ApiQueryBuilder
{
    private readonly List<string> _queryWords = [];

    /// <summary>Property equals value.</summary>
    public ApiQueryBuilder Equals(string property, string value)
    {
        _queryWords.Add($"?{property}={value}");
        return this;
    }

    /// <summary>Property greater than value.</summary>
    public ApiQueryBuilder GreaterThan(string property, string value)
    {
        _queryWords.Add($"?>{property}={value}");
        return this;
    }

    /// <summary>Property less than value.</summary>
    public ApiQueryBuilder LessThan(string property, string value)
    {
        _queryWords.Add($"?<{property}={value}");
        return this;
    }

    /// <summary>Property exists (is set).</summary>
    public ApiQueryBuilder Exists(string property)
    {
        _queryWords.Add($"?{property}");
        return this;
    }

    /// <summary>Property does not exist.</summary>
    public ApiQueryBuilder NotExists(string property)
    {
        _queryWords.Add($"?-{property}");
        return this;
    }

    /// <summary>Logical NOT (negate top of stack).</summary>
    public ApiQueryBuilder Not()
    {
        _queryWords.Add("?#!");
        return this;
    }

    /// <summary>Logical AND (combine top two on stack).</summary>
    public ApiQueryBuilder And()
    {
        _queryWords.Add("?#&");
        return this;
    }

    /// <summary>Logical OR (combine top two on stack).</summary>
    public ApiQueryBuilder Or()
    {
        _queryWords.Add("?#|");
        return this;
    }

    /// <summary>Get the list of query words to add to a command.</summary>
    public IReadOnlyList<string> Build() => _queryWords.AsReadOnly();

    /// <summary>Apply this query to an ApiCommand.</summary>
    public void ApplyTo(ApiCommand command)
    {
        foreach (var queryWord in _queryWords)
        {
            command.Query(queryWord);
        }
    }
}
