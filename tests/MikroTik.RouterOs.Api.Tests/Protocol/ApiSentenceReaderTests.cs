using AwesomeAssertions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Protocol;

public class ApiSentenceReaderTests
{
    [Fact]
    public async Task ReadSentenceAsync_DoneReply_ParsesCorrectly()
    {
        // Simulate "!done" + terminator
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);
        await writer.WriteSentenceAsync(new ApiSentence("!done"));

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);
        var sentence = await reader.ReadSentenceAsync();

        sentence.Should().NotBeNull();
        sentence!.Count.Should().Be(1);
        sentence.FirstWord.Should().Be("!done");
    }

    [Fact]
    public async Task ReadSentenceAsync_ReplyWithAttributes_ParsesCorrectly()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);
        await writer.WriteSentenceAsync(new ApiSentence("!re", "=name=ether1", "=type=ether", "=running=true"));

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);
        var sentence = await reader.ReadSentenceAsync();

        sentence.Should().NotBeNull();
        sentence!.FirstWord.Should().Be("!re");

        var attrs = sentence.GetAttributes();
        attrs["name"].Should().Be("ether1");
        attrs["type"].Should().Be("ether");
        attrs["running"].Should().Be("true");
    }

    [Fact]
    public async Task ReadSentenceAsync_TrapReply_ParsesCorrectly()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);
        await writer.WriteSentenceAsync(new ApiSentence("!trap", "=category=2", "=message=something went wrong"));

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);
        var sentence = await reader.ReadSentenceAsync();

        sentence.Should().NotBeNull();
        sentence!.FirstWord.Should().Be("!trap");
        var attrs = sentence.GetAttributes();
        attrs["category"].Should().Be("2");
        attrs["message"].Should().Be("something went wrong");
    }

    [Fact]
    public async Task ReadSentenceAsync_WithTag_ParsesTagCorrectly()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);
        await writer.WriteSentenceAsync(new ApiSentence("!done", ".tag=42"));

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);
        var sentence = await reader.ReadSentenceAsync();

        sentence.Should().NotBeNull();
        sentence!.Tag.Should().Be("42");
    }

    [Fact]
    public async Task ReadSentenceAsync_ClosedStream_ReturnsNull()
    {
        using var stream = new MemoryStream([]);
        var reader = new ApiSentenceReader(stream);

        var sentence = await reader.ReadSentenceAsync();
        sentence.Should().BeNull();
    }

    [Fact]
    public async Task ReadSentencesAsync_MultipleReplies_YieldsAll()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);
        await writer.WriteSentenceAsync(new ApiSentence("!re", "=name=ether1"));
        await writer.WriteSentenceAsync(new ApiSentence("!re", "=name=ether2"));
        await writer.WriteSentenceAsync(new ApiSentence("!done"));

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);

        var sentences = new List<ApiSentence>();
        await foreach (var sentence in reader.ReadSentencesAsync())
        {
            sentences.Add(sentence);
        }

        sentences.Count.Should().Be(3);
        sentences[0].FirstWord.Should().Be("!re");
        sentences[1].FirstWord.Should().Be("!re");
        sentences[2].FirstWord.Should().Be("!done");
    }

    [Fact]
    public async Task ReadSentenceAsync_DoneWithRet_ParsesRetValue()
    {
        using var stream = new MemoryStream();
        var writer = new ApiSentenceWriter(stream);
        await writer.WriteSentenceAsync(new ApiSentence("!done", "=ret=*15"));

        stream.Position = 0;
        var reader = new ApiSentenceReader(stream);
        var sentence = await reader.ReadSentenceAsync();

        sentence.Should().NotBeNull();
        sentence!.FirstWord.Should().Be("!done");
        var attrs = sentence.GetAttributes();
        attrs["ret"].Should().Be("*15");
    }
}
