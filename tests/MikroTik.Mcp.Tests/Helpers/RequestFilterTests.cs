using MikroTik.Mcp.Helpers;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tests.Helpers;

/// <summary>E2E findings F-023 (isError) and F-016 (opaque resource/prompt errors).</summary>
public class RequestFilterTests
{
    private static CallToolResult Text(string text, bool? isError = null) =>
        new() { Content = [new TextContentBlock { Text = text }], IsError = isError };

    [Theory]
    [InlineData("Error: no such item (4)", true)]
    [InlineData("Error: No router found with identifier 'x'.", true)]
    [InlineData("Success: IP address removed (ID: *2)", false)]
    [InlineData("Interfaces (5 total):", false)]
    [InlineData("No active router connections.", false)]
    [InlineData("Reboot cancelled. Set confirm=true to proceed with reboot.", false)]
    [InlineData("An error occurred invoking 'x'. Error: not a prefix", false)]
    public void IsErrorText_Recognises_Tool_Error_Results(string text, bool expected)
    {
        Assert.Equal(expected, ToolResultFilters.IsErrorText(Text(text)));
    }

    [Fact]
    public void Already_Flagged_Results_Are_Left_Alone()
    {
        Assert.False(ToolResultFilters.IsErrorText(Text("Error: x", isError: true)));
    }

    [Fact]
    public async Task FlagErrors_Marks_Error_Results_And_Leaves_Others()
    {
        var failing = ToolResultFilters.FlagErrors((_, _) => ValueTask.FromResult(Text("Error: nope")));
        var ok = ToolResultFilters.FlagErrors((_, _) => ValueTask.FromResult(Text("Router identity: R1")));

        Assert.True((await failing(null!, CancellationToken.None)).IsError);
        Assert.NotEqual(true, (await ok(null!, CancellationToken.None)).IsError);
    }

    [Fact]
    public async Task Resource_Handler_Failures_Carry_The_Cause()
    {
        var handler = RequestErrorFilters.ExplainResourceErrors(
            (_, _) => throw new KeyNotFoundException("No router found with identifier 'nope'."));

        var ex = await Assert.ThrowsAsync<McpProtocolException>(async () => await handler(null!, CancellationToken.None));

        Assert.Contains("No router found with identifier 'nope'.", ex.Message);
    }

    [Fact]
    public async Task Protocol_Errors_Pass_Through_Unchanged()
    {
        var original = new McpProtocolException("Unknown resource URI: 'x'", McpErrorCode.ResourceNotFound);
        var handler = RequestErrorFilters.ExplainResourceErrors((_, _) => throw original);

        var thrown = await Assert.ThrowsAsync<McpProtocolException>(async () => await handler(null!, CancellationToken.None));

        Assert.Same(original, thrown);
    }

    [Fact]
    public async Task Cancellation_Is_Not_Translated()
    {
        var handler = RequestErrorFilters.ExplainResourceErrors((_, _) => throw new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await handler(null!, CancellationToken.None));
    }

    [Fact]
    public async Task Prompt_Handler_Failures_Carry_The_Cause()
    {
        var handler = RequestErrorFilters.ExplainPromptErrors(
            (_, _) => throw new ArgumentException("Missing required argument 'protocol'."));

        var ex = await Assert.ThrowsAsync<McpProtocolException>(async () => await handler(null!, CancellationToken.None));

        Assert.Contains("Missing required argument 'protocol'.", ex.Message);
    }
}
