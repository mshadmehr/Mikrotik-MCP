using AwesomeAssertions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Protocol;

public class ApiSentenceWriterTests
{
    [Fact]
    public async Task WriteSentenceAsync_SingleWord_WritesWordAndTerminator()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);

        var sentence = new ApiSentence("/login");
        await writer.WriteSentenceAsync(sentence);

        stream.Position = 0;
        var bytes = stream.ToArray();

        // "/login" = 6 bytes: length(1) + content(6) + terminator(1) = 8 bytes
        bytes.Length.Should().Be(8);
        bytes[0].Should().Be(0x06); // length of "/login"
        bytes[7].Should().Be(0x00); // sentence terminator
    }

    [Fact]
    public async Task WriteSentenceAsync_LoginSentence_MatchesWireFormat()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);

        var sentence = new ApiSentence("/login", "=name=admin", "=password=");
        await writer.WriteSentenceAsync(sentence);

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);
        var result = await reader.ReadSentenceAsync();

        result.Should().NotBeNull();
        result!.Count.Should().Be(3);
        result[0].Should().Be("/login");
        result[1].Should().Be("=name=admin");
        result[2].Should().Be("=password=");
    }

    [Fact]
    public async Task WriteSentenceAsync_MultipleWords_AllWrittenWithTerminator()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);

        var sentence = new ApiSentence("/interface/print", ".proplist=name,type", ".tag=1");
        await writer.WriteSentenceAsync(sentence);

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);
        var result = await reader.ReadSentenceAsync();

        result.Should().NotBeNull();
        result!.Count.Should().Be(3);
        result[0].Should().Be("/interface/print");
        result[1].Should().Be(".proplist=name,type");
        result[2].Should().Be(".tag=1");
    }

    [Fact]
    public async Task WriteSentenceAsync_EmptySentence_ThrowsArgumentException()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);

        var act = async () => await writer.WriteSentenceAsync(new ApiSentence());
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task WriteSentenceAsync_MultipleSentences_CanBeReadSequentially()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);

        await writer.WriteSentenceAsync(new ApiSentence("/first/command"));
        await writer.WriteSentenceAsync(new ApiSentence("/second/command", "=key=value"));

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);

        var first = await reader.ReadSentenceAsync();
        first.Should().NotBeNull();
        first!.Count.Should().Be(1);
        first[0].Should().Be("/first/command");

        var second = await reader.ReadSentenceAsync();
        second.Should().NotBeNull();
        second!.Count.Should().Be(2);
        second[0].Should().Be("/second/command");
        second[1].Should().Be("=key=value");
    }
}
