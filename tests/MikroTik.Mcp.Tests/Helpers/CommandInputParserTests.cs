using MikroTik.Mcp.Helpers;

namespace MikroTik.Mcp.Tests.Helpers;

public class CommandInputParserTests
{
    private static List<(string Key, string Value)> Attrs(string? input)
    {
        Assert.True(CommandInputParser.TryParseAttributes(input, out var attrs, out var error), error);
        return attrs;
    }

    [Fact]
    public void Simple_Attributes_Are_Split_On_Commas()
    {
        Assert.Equal(
            [("address", "192.168.1.1/24"), ("interface", "ether1")],
            Attrs("address=192.168.1.1/24,interface=ether1"));
    }

    [Fact]
    public void Comma_Inside_A_Value_Is_Kept_When_No_New_Name_Follows()
    {
        // E2E F-015: dst-port=80,443 used to become dst-port=80
        Assert.Equal(
            [("chain", "forward"), ("dst-port", "80,443"), ("comment", "a,b")],
            Attrs("chain=forward,dst-port=80,443,comment=a,b"));
    }

    [Fact]
    public void Value_Containing_An_Equals_Sign_Keeps_It()
    {
        Assert.Equal([("comment", "k=v")], Attrs("comment=k=v"));
    }

    [Fact]
    public void Newlines_Separate_Attributes()
    {
        Assert.Equal(
            [("list", "mcptest"), ("comment", "a,b")],
            Attrs("list=mcptest\ncomment=a,b"));
    }

    [Fact]
    public void A_Bare_Fragment_After_A_Comma_Belongs_To_The_Previous_Value()
    {
        // Visible in the result instead of being dropped (it used to vanish silently).
        Assert.Equal([("list", "a"), ("address", "1.1.1.1,comment")], Attrs("list=a,address=1.1.1.1,comment"));
    }

    [Fact]
    public void Escaped_Comma_Is_Literal()
    {
        Assert.Equal([("comment", "a,b=c"), ("list", "x")], Attrs(@"comment=a\,b=c,list=x"));
    }

    [Fact]
    public void Empty_Value_Flag_Is_Allowed()
    {
        Assert.Equal([("follow", "")], Attrs("follow="));
        Assert.Equal([("once", ""), ("interface", "ether1")], Attrs("once=,interface=ether1"));
    }

    [Theory]
    [InlineData("comment")]
    [InlineData("=novalue")]
    [InlineData("name=a\nbare")]
    public void Item_Without_Name_Equals_Is_An_Error_Not_Silently_Dropped(string input)
    {
        Assert.False(CommandInputParser.TryParseAttributes(input, out _, out var error));
        Assert.Contains("name=value", error);
    }

    [Fact]
    public void Null_Or_Blank_Input_Yields_Nothing()
    {
        Assert.Empty(Attrs(null));
        Assert.Empty(Attrs("  "));
    }

    [Fact]
    public void Queries_Split_On_Comma_Question_Mark()
    {
        Assert.True(CommandInputParser.TryParseQueries("?type=ether,?disabled=false", out var q, out _));
        Assert.Equal(["?type=ether", "?disabled=false"], q);
    }

    [Fact]
    public void Query_Value_With_Commas_Is_Kept()
    {
        Assert.True(CommandInputParser.TryParseQueries("?topics=system,info", out var q, out _));
        Assert.Equal(["?topics=system,info"], q);
    }

    [Fact]
    public void Query_Without_Question_Mark_Is_An_Error()
    {
        Assert.False(CommandInputParser.TryParseQueries("garbage", out _, out var error));
        Assert.Contains("'?'", error);
    }

    [Fact]
    public void PropList_Is_Split_And_Trimmed()
    {
        Assert.Equal(["name", "type", "status"], CommandInputParser.ParsePropList("name, type ,status"));
        Assert.Empty(CommandInputParser.ParsePropList(null));
    }
}
