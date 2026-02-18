using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Exceptions;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class ProtocolDiagnosticTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task Sequential_Commands_Do_Not_Mix_Responses()
    {
        var client = fixture.Client;

        // Command 1: identity/print — should return exactly 1 row with "name"
        var cmd1 = new ApiCommand("/system/identity/print");
        var result1 = await client.ExecuteAsync(cmd1);
        var row1 = Assert.Single(result1.ToList());
        Assert.True(row1.ContainsKey("name"), $"Row keys: {string.Join(", ", row1.Keys)}");

        // Command 2: identity/print again — verify no mixing
        var cmd2 = new ApiCommand("/system/identity/print");
        var result2 = await client.ExecuteAsync(cmd2);
        var row2 = Assert.Single(result2.ToList());
        Assert.True(row2.ContainsKey("name"), $"Row keys: {string.Join(", ", row2.Keys)}");
    }

    [Fact]
    public async Task Error_Command_Does_Not_Corrupt_Stream()
    {
        var client = fixture.Client;

        // Command 1: invalid command — should throw
        var cmd1 = new ApiCommand("/nonexistent/command/print");
        await Assert.ThrowsAsync<RouterOsApiException>(() => client.ExecuteAsync(cmd1));

        // Command 2: identity/print — should work normally after error
        var cmd2 = new ApiCommand("/system/identity/print");
        var result2 = await client.ExecuteAsync(cmd2);
        var row2 = Assert.Single(result2.ToList());
        Assert.True(row2.ContainsKey("name"), $"Row keys: {string.Join(", ", row2.Keys)}");
    }

    [Fact]
    public async Task Empty_Result_Does_Not_Corrupt_Stream()
    {
        var client = fixture.Client;

        // Command 1: print with filter that matches nothing — should return 0 rows
        var cmd1 = new ApiCommand("/interface/print").Where("name", "nonexistent999");
        var result1 = await client.ExecuteAsync(cmd1);
        Assert.Empty(result1.ToList());

        // Command 2: identity/print — should work normally
        var cmd2 = new ApiCommand("/system/identity/print");
        var result2 = await client.ExecuteAsync(cmd2);
        var row2 = Assert.Single(result2.ToList());
        Assert.True(row2.ContainsKey("name"), $"Row keys: {string.Join(", ", row2.Keys)}");
    }

    [Fact]
    public async Task Ten_Sequential_Commands_All_Return_Correctly()
    {
        var client = fixture.Client;

        for (var i = 0; i < 10; i++)
        {
            var cmd = new ApiCommand("/system/identity/print");
            var result = await client.ExecuteAsync(cmd);
            var row = Assert.Single(result.ToList());
            Assert.True(row.ContainsKey("name"),
                $"Iteration {i}: Row keys: {string.Join(", ", row.Keys)}");
        }
    }
}
