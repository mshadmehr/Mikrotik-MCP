using AwesomeAssertions;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.RouterOs.Api.Tests.Commands;

public class ApiCommandTests
{
    [Fact]
    public void ToSentence_SimpleCommand_HasCommandWord()
    {
        var command = new ApiCommand("/system/identity/print");
        var sentence = command.ToSentence();

        sentence.Count.Should().Be(1);
        sentence[0].Should().Be("/system/identity/print");
    }

    [Fact]
    public void ToSentence_WithAttributes_IncludesAttributeWords()
    {
        var command = new ApiCommand("/ip/address/add")
            .Attribute("address", "192.168.1.1/24")
            .Attribute("interface", "ether1");

        var sentence = command.ToSentence();

        sentence.Count.Should().Be(3);
        sentence[0].Should().Be("/ip/address/add");
        sentence.Should().Contain("=address=192.168.1.1/24");
        sentence.Should().Contain("=interface=ether1");
    }

    [Fact]
    public void ToSentence_WithId_IncludesIdAttribute()
    {
        var command = new ApiCommand("/interface/set")
            .Id("*1")
            .Attribute("comment", "WAN");

        var sentence = command.ToSentence();

        sentence.Should().Contain("=.id=*1");
        sentence.Should().Contain("=comment=WAN");
    }

    [Fact]
    public void ToSentence_WithPropList_IncludesPropListAttribute()
    {
        var command = new ApiCommand("/interface/print")
            .PropList("name", "type", "running");

        var sentence = command.ToSentence();

        sentence.Should().Contain("=.proplist=name,type,running");
    }

    [Fact]
    public void ToSentence_WithTag_IncludesTagAttribute()
    {
        var command = new ApiCommand("/interface/print")
            .Tag("42");

        var sentence = command.ToSentence();

        sentence.Should().Contain(".tag=42");
    }

    [Fact]
    public void ToSentence_WithQuery_IncludesQueryWords()
    {
        var command = new ApiCommand("/ip/address/print")
            .Where("interface", "ether1");

        var sentence = command.ToSentence();

        sentence.Should().Contain("?interface=ether1");
    }

    [Fact]
    public void Constructor_InvalidCommand_ThrowsArgumentException()
    {
        var act = () => new ApiCommand("no-slash");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_EmptyCommand_ThrowsArgumentException()
    {
        var act = () => new ApiCommand("");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Command_Property_ReturnsOriginalCommand()
    {
        var command = new ApiCommand("/system/reboot");
        command.Command.Should().Be("/system/reboot");
    }
}
