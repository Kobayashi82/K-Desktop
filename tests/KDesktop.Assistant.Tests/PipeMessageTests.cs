using System.Text.Json;
using System.Text.Json.Nodes;
using KDesktop.Core.Assistant.Pipe;

namespace KDesktop.Assistant.Tests;

/// <summary>Stage 1.2, contract side: the messages this build knows read and write exactly like the examples of 0.1.</summary>
public class PipeMessageTests
{
    private static IEnumerable<string> ExampleFiles() => Directory.GetFiles(Contracts.Examples, "*.json");

    [Fact]
    public void KnownMessagesRoundTripTheirExamples()
    {
        var checkedTypes = new List<string>();
        foreach (var file in ExampleFiles())
        {
            var original = JsonNode.Parse(File.ReadAllText(file))!;
            var line = original.ToJsonString();
            var message = PipeJson.Parse(line);
            if (message is UnknownMessage) continue;

            var written = JsonNode.Parse(PipeJson.Serialize(message))!;
            Assert.True(JsonNode.DeepEquals(original, written), $"{Path.GetFileName(file)}: {written.ToJsonString()}");
            checkedTypes.Add(message.Type);
        }
        Assert.Equal(PipeJson.KnownTypes.Order(), checkedTypes.Order());
    }

    /// <summary>Telegram, phase 4.1: the origin of an order comes back whole, and an order without one has none.</summary>
    [Fact]
    public void TheOriginOfAnOrderComesBack()
    {
        var origin = new KDesktop.Core.Assistant.HeardOrigin("k1", "telegram", "Ana", false, "chosen", ["weather", "run_command"], ["Luces"], true, "telegram:2",
            "pedido por Ana vía Telegram", 345);
        var heard = (HeardMessage)PipeJson.Parse(PipeJson.Serialize(new HeardMessage("hola", HeardMessage.SourceTelegram, "lander", Reply: "r1", Origin: origin)));
        Assert.Equal(PipeJson.Serialize(new HeardMessage("hola", "telegram", "lander", Reply: "r1", Origin: origin)), PipeJson.Serialize(heard));
        Assert.Equal(["weather", "run_command"], heard.Origin!.Tools);
        Assert.True(heard.Origin.Untrusted);
        Assert.Null(((HeardMessage)PipeJson.Parse(PipeJson.Serialize(new HeardMessage("hola", "voice")))).Origin);
        var ask = (AskMessage)PipeJson.Parse(PipeJson.Serialize(new AskMessage("a", "t", "¿?", false, 345, "lander", "k1")));
        Assert.Equal("k1", ask.Origin);
    }

    [Fact]
    public void TheTypeGoesFirstOnOneLine()
    {
        var line = PipeJson.Serialize(new HelloMessage(1, "1.0", 42));
        Assert.Equal("""{"t":"hello","protocol":1,"sdk":"1.0","pid":42}""", line);
    }

    [Fact]
    public void UnknownMessagesAreKeptAsTheyCame()
    {
        var message = Assert.IsType<UnknownMessage>(PipeJson.Parse("""{"t":"fromTheFuture","x":1}"""));
        Assert.Equal("fromTheFuture", message.Type);
        Assert.Equal("""{"t":"fromTheFuture","x":1}""", PipeJson.Serialize(message));
    }

    [Theory]
    [InlineData("""{"t":"hello","protocol":1,"pid":3}""")]           // sdk missing
    [InlineData("""{"t":"hello","protocol":"1","sdk":"1.0","pid":3}""")] // wrong type
    [InlineData("""{"t":"bye","reason":null}""")]
    [InlineData("""{"protocol":1}""")]
    [InlineData("""[1,2]""")]
    public void BadMessagesAreRejected(string line) => Assert.ThrowsAny<JsonException>(() => PipeJson.Parse(line));

    [Fact]
    public void ThePipeNameDependsOnTheDataFolderAndTheSession()
    {
        var a = AssistantPipe.NameFor(@"C:\Users\x\AppData\Roaming\K-Desktop 5", 1);
        Assert.Equal(a, AssistantPipe.NameFor(@"c:\users\x\appdata\roaming\k-desktop 5\", 1));
        Assert.NotEqual(a, AssistantPipe.NameFor(@"C:\pruebas\datos", 1));
        Assert.NotEqual(a, AssistantPipe.NameFor(@"C:\Users\x\AppData\Roaming\K-Desktop 5", 2));
        Assert.Matches(@"^KDesktop\.Assistant\.1\.[0-9a-f]{8}$", a);
    }
}
