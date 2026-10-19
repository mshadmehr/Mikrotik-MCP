using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Helpers;

/// <summary>
/// Turns unexpected exceptions in resource and prompt handlers into protocol errors that carry the real cause.
/// Without this the SDK answers with the opaque "An error occurred." (tools already report their errors as text).
/// </summary>
public static class RequestErrorFilters
{
    public static McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> ExplainResourceErrors(
        McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> next) =>
        async (context, cancellationToken) =>
        {
            try
            {
                return await next(context, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ShouldTranslate(ex))
            {
                throw new McpProtocolException(
                    $"Cannot read resource '{context?.Params?.Uri}': {ex.Message}", McpErrorCode.InternalError);
            }
        };

    public static McpRequestHandler<GetPromptRequestParams, GetPromptResult> ExplainPromptErrors(
        McpRequestHandler<GetPromptRequestParams, GetPromptResult> next) =>
        async (context, cancellationToken) =>
        {
            try
            {
                return await next(context, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ShouldTranslate(ex))
            {
                throw new McpProtocolException(
                    $"Cannot get prompt '{context?.Params?.Name}': {ex.Message}", McpErrorCode.InvalidParams);
            }
        };

    /// <summary>Protocol errors and cancellations already carry the right information.</summary>
    internal static bool ShouldTranslate(Exception ex) =>
        ex is not (McpProtocolException or OperationCanceledException);
}
