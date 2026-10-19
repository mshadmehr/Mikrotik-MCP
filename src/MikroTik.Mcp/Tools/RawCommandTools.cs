using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class RawCommandTools
{
    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = false), Description("Execute an arbitrary RouterOS API command. Use this for any operation not covered by the specific tools.")]
    public static async Task<string> ExecuteCommand(
        IRouterManager routerManager,
        [Description("API command path (e.g., '/ip/service/print', '/system/package/print')")] string command,
        [Description("key=value attributes separated by newlines or commas (e.g., 'address=1.2.3.4,interface=ether1'). Commas inside a value are kept when the text after them is not another name= (dst-port=80,443); escape a comma as \\, when ambiguous.")] string? attributes = null,
        [Description("Query words starting with '?', separated by newlines or commas (e.g., '?type=ether,?disabled=false')")] string? query = null,
        [Description("Comma-separated properties to return (e.g., 'name,type,status')")] string? proplist = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var inputError = InputValidator.ValidateApiCommandPath(command, nameof(command));
        if (inputError is not null)
        {
            return ResponseFormatter.FormatError(inputError);
        }

        if (!CommandInputParser.TryParseAttributes(attributes, out var parsedAttributes, out var attributeError))
        {
            return ResponseFormatter.FormatError(attributeError!);
        }

        if (!CommandInputParser.TryParseQueries(query, out var parsedQueries, out var queryError))
        {
            return ResponseFormatter.FormatError(queryError!);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var cmd = new ApiCommand(command);

            foreach (var (key, value) in parsedAttributes)
            {
                cmd.Attribute(key, value);
            }

            foreach (var q in parsedQueries)
            {
                cmd.Query(q);
            }

            var propList = CommandInputParser.ParsePropList(proplist);
            if (propList.Length > 0)
            {
                cmd.PropList(propList);
            }

            var result = await client.ExecuteAsync(cmd).ConfigureAwait(false);

            if (result.Count == 0)
            {
                return result.ReturnValue is not null
                    ? $"Command completed. Return value: {result.ReturnValue}"
                    : "Command completed successfully (no data returned).";
            }

            if (result.Count == 1)
            {
                return ResponseFormatter.FormatSingle(result[0], $"Result of {command}");
            }

            return ResponseFormatter.FormatTable(result.ToList(), $"Results of {command}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
