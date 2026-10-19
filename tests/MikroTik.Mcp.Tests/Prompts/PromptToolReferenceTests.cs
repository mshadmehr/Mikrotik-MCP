using System.Reflection;
using System.Text.RegularExpressions;
using MikroTik.Mcp.Prompts;
using MikroTik.Mcp.Tools;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tests.Prompts;

/// <summary>E2E finding F-024: prompts must refer to tools by their real (snake_case) names.</summary>
public partial class PromptToolReferenceTests
{
    private static readonly HashSet<string> ToolNames = typeof(ConnectionTools).Assembly.GetTypes()
        .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() is not null)
        .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
        .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() is not null)
        .Select(m => ToSnakeCase(m.Name))
        .ToHashSet();

    private static string ToSnakeCase(string pascal) =>
        Regex.Replace(pascal, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();

    [GeneratedRegex(@"\b[a-z]+(?:_[a-z]+)+\b")]
    private static partial Regex SnakeCaseWord();

    public static IEnumerable<object[]> AllPromptTexts() =>
    [
        ["connectivity", DiagnosticPrompts.DiagnoseConnectivity("198.51.100.1")],
        ["audit", DiagnosticPrompts.SecurityAudit()],
        ["firewall", DiagnosticPrompts.ConfigureBasicFirewall("ether1", "192.168.88.0/24")],
        ["bgp", DiagnosticPrompts.DiagnoseRouting("bgp")],
        ["ospf", DiagnosticPrompts.DiagnoseRouting("ospf")],
    ];

    [Theory]
    [MemberData(nameof(AllPromptTexts))]
    public void Tool_Names_Mentioned_In_Prompts_Exist(string label, string text)
    {
        var mentioned = SnakeCaseWord().Matches(text).Select(m => m.Value).Distinct();
        var unknown = mentioned.Where(w => !ToolNames.Contains(w)).ToList();

        Assert.True(unknown.Count == 0, $"{label}: unknown tool names {string.Join(", ", unknown)}");
        Assert.DoesNotContain("ExecuteCommand", text);
    }

    [Fact]
    public void SecurityAudit_Points_To_The_Real_Raw_Command_Tool()
    {
        Assert.Contains("execute_command", DiagnosticPrompts.SecurityAudit());
        Assert.Contains("execute_command", ToolNames);
    }
}
