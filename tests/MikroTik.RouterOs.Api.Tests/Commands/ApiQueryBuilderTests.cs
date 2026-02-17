using AwesomeAssertions;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.RouterOs.Api.Tests.Commands;

public class ApiQueryBuilderTests
{
    [Fact]
    public void Equals_ProducesCorrectQueryWord()
    {
        var query = new ApiQueryBuilder().Equals("name", "ether1");
        query.Build().Should().ContainSingle().Which.Should().Be("?name=ether1");
    }

    [Fact]
    public void GreaterThan_ProducesCorrectQueryWord()
    {
        var query = new ApiQueryBuilder().GreaterThan("mtu", "1500");
        query.Build().Should().ContainSingle().Which.Should().Be("?>mtu=1500");
    }

    [Fact]
    public void LessThan_ProducesCorrectQueryWord()
    {
        var query = new ApiQueryBuilder().LessThan("mtu", "1500");
        query.Build().Should().ContainSingle().Which.Should().Be("?<mtu=1500");
    }

    [Fact]
    public void Exists_ProducesCorrectQueryWord()
    {
        var query = new ApiQueryBuilder().Exists("comment");
        query.Build().Should().ContainSingle().Which.Should().Be("?comment");
    }

    [Fact]
    public void NotExists_ProducesCorrectQueryWord()
    {
        var query = new ApiQueryBuilder().NotExists("comment");
        query.Build().Should().ContainSingle().Which.Should().Be("?-comment");
    }

    [Fact]
    public void Or_TwoConditions_ProducesStackBasedQuery()
    {
        // Find interfaces named "ether1" OR "ether2"
        var query = new ApiQueryBuilder()
            .Equals("name", "ether1")
            .Equals("name", "ether2")
            .Or();

        var words = query.Build();
        words.Count.Should().Be(3);
        words[0].Should().Be("?name=ether1");
        words[1].Should().Be("?name=ether2");
        words[2].Should().Be("?#|");
    }

    [Fact]
    public void And_TwoConditions_ProducesStackBasedQuery()
    {
        var query = new ApiQueryBuilder()
            .Equals("interface", "ether1")
            .Equals("disabled", "false")
            .And();

        var words = query.Build();
        words.Count.Should().Be(3);
        words[2].Should().Be("?#&");
    }

    [Fact]
    public void Not_NegatesTopOfStack()
    {
        var query = new ApiQueryBuilder()
            .Equals("disabled", "true")
            .Not();

        var words = query.Build();
        words.Count.Should().Be(2);
        words[1].Should().Be("?#!");
    }

    [Fact]
    public void ApplyTo_AddsQueryWordsToCommand()
    {
        var query = new ApiQueryBuilder()
            .Equals("interface", "ether1");

        var command = new ApiCommand("/ip/address/print");
        query.ApplyTo(command);

        var sentence = command.ToSentence();
        sentence.Should().Contain("?interface=ether1");
    }
}
