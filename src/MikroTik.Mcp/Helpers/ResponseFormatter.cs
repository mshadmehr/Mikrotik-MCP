using System.Globalization;
using System.Text;

namespace MikroTik.Mcp.Helpers;

/// <summary>
/// Formats RouterOS API responses into human-readable text for MCP tool output.
/// </summary>
public static class ResponseFormatter
{
    /// <summary>
    /// Formats a list of result rows as a text table.
    /// </summary>
    public static string FormatTable(
        IReadOnlyList<Dictionary<string, string>> rows,
        string title,
        string[]? columns = null)
    {
        if (rows.Count == 0)
        {
            return $"{title}: (none)";
        }

        // Determine columns from first row if not specified
        columns ??= [.. rows[0].Keys];

        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"{title} ({rows.Count} total):");

        // Calculate column widths
        var widths = new int[columns.Length];
        for (var i = 0; i < columns.Length; i++)
        {
            widths[i] = columns[i].Length;
        }

        foreach (var row in rows)
        {
            for (var i = 0; i < columns.Length; i++)
            {
                if (row.TryGetValue(columns[i], out var value) && value.Length > widths[i])
                {
                    widths[i] = value.Length;
                }
            }
        }

        // Header
        sb.Append("  # |");
        for (var i = 0; i < columns.Length; i++)
        {
            sb.Append(CultureInfo.InvariantCulture, $" {columns[i].PadRight(widths[i])} |");
        }
        sb.AppendLine();

        // Separator
        sb.Append("  --+");
        for (var i = 0; i < columns.Length; i++)
        {
            sb.Append(new string('-', widths[i] + 2));
            sb.Append('+');
        }
        sb.AppendLine();

        // Rows
        for (var r = 0; r < rows.Count; r++)
        {
            sb.Append(CultureInfo.InvariantCulture, $"  {(r + 1).ToString(CultureInfo.InvariantCulture),2} |");
            for (var i = 0; i < columns.Length; i++)
            {
                var value = rows[r].GetValueOrDefault(columns[i], "");
                sb.Append(CultureInfo.InvariantCulture, $" {value.PadRight(widths[i])} |");
            }
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Formats a single result row as key-value pairs.
    /// </summary>
    public static string FormatSingle(
        Dictionary<string, string> row,
        string title,
        string[]? displayKeys = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"{title}:");

        var keys = displayKeys ?? [.. row.Keys];
        var maxKeyLen = keys.Max(k => k.Length);

        foreach (var key in keys)
        {
            if (row.TryGetValue(key, out var value))
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"  {key.PadRight(maxKeyLen)} : {value}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Formats a simple confirmation message.
    /// </summary>
    public static string FormatConfirmation(string action, string? itemId = null)
    {
        return itemId is not null
            ? $"Success: {action} (ID: {itemId})"
            : $"Success: {action}";
    }

    /// <summary>
    /// Formats an error message.
    /// </summary>
    public static string FormatError(string message) => $"Error: {message}";
}
