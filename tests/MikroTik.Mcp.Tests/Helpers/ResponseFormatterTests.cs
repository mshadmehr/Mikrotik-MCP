using MikroTik.Mcp.Helpers;

namespace MikroTik.Mcp.Tests.Helpers;

public class ResponseFormatterTests
{
    [Fact]
    public void FormatSingle_Formats_Key_Value_Pairs()
    {
        var data = new Dictionary<string, string>
        {
            ["name"] = "Router1",
            ["version"] = "7.21",
            ["uptime"] = "3d12h"
        };

        var result = ResponseFormatter.FormatSingle(data, "Test");

        Assert.Contains("Test", result);
        Assert.Contains("name", result);
        Assert.Contains("Router1", result);
        Assert.Contains("version", result);
        Assert.Contains("7.21", result);
    }

    [Fact]
    public void FormatSingle_With_KeyFilter_Shows_Only_Selected_Keys()
    {
        var data = new Dictionary<string, string>
        {
            ["name"] = "Router1",
            ["version"] = "7.21",
            ["secret"] = "hidden"
        };

        var result = ResponseFormatter.FormatSingle(data, "Test", ["name", "version"]);

        Assert.Contains("name", result);
        Assert.Contains("Router1", result);
        Assert.DoesNotContain("secret", result);
        Assert.DoesNotContain("hidden", result);
    }

    [Fact]
    public void FormatTable_Formats_Multiple_Rows()
    {
        var rows = new List<Dictionary<string, string>>
        {
            new() { ["name"] = "ether1", ["type"] = "ether" },
            new() { ["name"] = "ether2", ["type"] = "ether" },
        };

        var result = ResponseFormatter.FormatTable(rows, "Interfaces", ["name", "type"]);

        Assert.Contains("Interfaces", result);
        Assert.Contains("ether1", result);
        Assert.Contains("ether2", result);
    }

    [Fact]
    public void FormatTable_Empty_List_Shows_No_Entries()
    {
        var result = ResponseFormatter.FormatTable([], "Empty");

        Assert.Contains("none", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FormatConfirmation_Includes_Message()
    {
        var result = ResponseFormatter.FormatConfirmation("Done!");

        Assert.Contains("Done!", result);
    }

    [Fact]
    public void FormatConfirmation_With_ReturnValue_Includes_Id()
    {
        var result = ResponseFormatter.FormatConfirmation("Added", "*1");

        Assert.Contains("Added", result);
        Assert.Contains("*1", result);
    }

    [Fact]
    public void FormatError_Includes_Error_Prefix()
    {
        var result = ResponseFormatter.FormatError("something failed");

        Assert.Contains("Error", result);
        Assert.Contains("something failed", result);
    }
}
