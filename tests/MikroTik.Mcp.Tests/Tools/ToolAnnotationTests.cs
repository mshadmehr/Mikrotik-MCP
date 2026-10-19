using System.Reflection;
using MikroTik.Mcp.Tools;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tests.Tools;

/// <summary>E2E finding F-024: tools carry MCP annotations so hosts can tell reads from writes.</summary>
public class ToolAnnotationTests
{
    private static readonly string[] WritePrefixes =
        ["Add", "Remove", "Set", "Enable", "Disable", "Move", "Create", "Reboot", "Import", "Upload", "Delete", "Execute"];

    private sealed record ToolInfo(string Name, IReadOnlyDictionary<string, object?> Hints);

    /// <summary>Reads the annotation values exactly as written in the attribute (named arguments).</summary>
    private static IEnumerable<ToolInfo> Tools() =>
        typeof(ConnectionTools).Assembly.GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() is not null)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Select(m => (m.Name, Data: m.GetCustomAttributesData().FirstOrDefault(d => d.AttributeType == typeof(McpServerToolAttribute))))
            .Where(x => x.Data is not null)
            .Select(x => new ToolInfo(
                x.Name,
                x.Data!.NamedArguments.ToDictionary(a => a.MemberName, a => a.TypedValue.Value)));

    private static bool Is(ToolInfo tool, string hint, bool value) =>
        tool.Hints.TryGetValue(hint, out var v) && v is bool b && b == value;

    [Fact]
    public void Every_Tool_Declares_Whether_It_Is_Read_Only_Or_Destructive()
    {
        var undeclared = Tools()
            .Where(t => !Is(t, "ReadOnly", true) && !t.Hints.ContainsKey("Destructive"))
            .Select(t => t.Name).ToList();

        Assert.Empty(undeclared);
    }

    [Fact]
    public void List_And_Get_Tools_Are_Read_Only()
    {
        var offenders = Tools()
            .Where(t => t.Name.StartsWith("List", StringComparison.Ordinal) || t.Name.StartsWith("Get", StringComparison.Ordinal)
                        || t.Name is "Ping" or "Traceroute")
            .Where(t => !Is(t, "ReadOnly", true))
            .Select(t => t.Name).ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Write_Tools_Are_Never_Marked_Read_Only()
    {
        var offenders = Tools()
            .Where(t => WritePrefixes.Any(p => t.Name.StartsWith(p, StringComparison.Ordinal)))
            .Where(t => Is(t, "ReadOnly", true))
            .Select(t => t.Name).ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Removing_Rebooting_And_Raw_Commands_Are_Destructive()
    {
        var offenders = Tools()
            .Where(t => t.Name.StartsWith("Remove", StringComparison.Ordinal)
                        || t.Name is "RebootRouter" or "ExecuteCommand" or "ImportConfiguration" or "DeleteFtpFile")
            .Where(t => !Is(t, "Destructive", true))
            .Select(t => t.Name).ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Adding_Tools_Are_Declared_Non_Destructive()
    {
        var offenders = Tools()
            .Where(t => t.Name.StartsWith("Add", StringComparison.Ordinal))
            .Where(t => !Is(t, "Destructive", false))
            .Select(t => t.Name).ToList();

        Assert.Empty(offenders);
    }
}
