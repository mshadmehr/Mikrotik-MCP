using System.Collections;

namespace MikroTik.RouterOs.Api.Commands;

/// <summary>
/// The result of executing a RouterOS API command.
/// Contains zero or more result rows (from !re sentences) and the completion status.
/// </summary>
public sealed class ApiCommandResult : IReadOnlyList<Dictionary<string, string>>
{
    private readonly List<Dictionary<string, string>> _rows;

    /// <summary>The value returned by an add command (the new item's internal ID), if any.</summary>
    public string? ReturnValue { get; }

    /// <summary>Whether the command completed successfully (no !trap).</summary>
    public bool IsSuccess { get; }

    /// <summary>Error message if the command failed, null otherwise.</summary>
    public string? ErrorMessage { get; }

    /// <summary>Error category if the command failed, null otherwise.</summary>
    public int? ErrorCategory { get; }

    public ApiCommandResult(
        List<Dictionary<string, string>> rows,
        string? returnValue = null,
        bool isSuccess = true,
        string? errorMessage = null,
        int? errorCategory = null)
    {
        _rows = rows;
        ReturnValue = returnValue;
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
        ErrorCategory = errorCategory;
    }

    /// <summary>Number of result rows.</summary>
    public int Count => _rows.Count;

    public Dictionary<string, string> this[int index] => _rows[index];

    public IEnumerator<Dictionary<string, string>> GetEnumerator() => _rows.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Create a successful empty result.</summary>
    public static ApiCommandResult Success(string? returnValue = null) =>
        new([], returnValue);

    /// <summary>Create a successful result with data rows.</summary>
    public static ApiCommandResult SuccessWithRows(List<Dictionary<string, string>> rows, string? returnValue = null) =>
        new(rows, returnValue);

    /// <summary>Create a failed result.</summary>
    public static ApiCommandResult Failure(string errorMessage, int? errorCategory = null) =>
        new([], errorMessage: errorMessage, errorCategory: errorCategory, isSuccess: false);
}
