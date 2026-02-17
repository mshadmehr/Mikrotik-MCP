using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class RawCommandTools
{
    [McpServerTool, Description("Execute an arbitrary RouterOS API command. Use this for any operation not covered by the specific tools.")]
    public static async Task<string> ExecuteCommand(
        IRouterManager routerManager,
        [Description("API command path (e.g., '/ip/service/print', '/system/package/print')")] string command,
        [Description("Comma-separated key=value attributes (e.g., 'address=1.2.3.4,interface=ether1')")] string? attributes = null,
        [Description("Comma-separated query filters (e.g., '?name=ether1,?type=ether')")] string? query = null,
        [Description("Comma-separated properties to return (e.g., 'name,type,status')")] string? proplist = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var cmd = new ApiCommand(command);

            if (attributes is not null)
            {
                foreach (var attr in attributes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    var eqIdx = attr.IndexOf('=');
                    if (eqIdx > 0)
                    {
                        cmd.Attribute(attr[..eqIdx], attr[(eqIdx + 1)..]);
                    }
                }
            }

            if (query is not null)
            {
                foreach (var q in query.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    cmd.Query(q);
                }
            }

            if (proplist is not null)
            {
                cmd.PropList(proplist.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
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
