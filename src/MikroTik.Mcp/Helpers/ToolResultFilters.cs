using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Helpers;

/// <summary>
/// Request filters applied to every tool call.
/// </summary>
public static class ToolResultFilters
{
    /// <summary>Prefix the tools use for every failure message (see <see cref="ResponseFormatter.FormatError"/>).</summary>
    public const string ErrorPrefix = "Error:";

    /// <summary>
    /// The tools report failures as plain text starting with <c>Error:</c>. This filter marks such results with
    /// <c>isError = true</c> so MCP clients (and models) can detect failure without parsing the text.
    /// </summary>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> FlagErrors(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (context, cancellationToken) =>
        {
            var result = await next(context, cancellationToken).ConfigureAwait(false);
            if (IsErrorText(result))
            {
                result.IsError = true;
            }

            return result;
        };

    /// <summary>True when the first text block of a successful-looking result is an error message.</summary>
    public static bool IsErrorText(CallToolResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsError == true)
        {
            return false; // already flagged
        }

        var text = result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
        return text is not null && text.StartsWith(ErrorPrefix, StringComparison.Ordinal);
    }
}
