using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Engine;
using KDesktop.Core.Model;
using KDesktop.Core.Storage;

namespace KDesktop.Core.Tests;

/// <summary>D1 (5.0.370): «Asistente: preguntar» waits for the answer and does something with it.</summary>
public class AssistantAnswerTests
{
    private static AssistantAskAction Ask(AssistantAnswer answer, string text = "resume esto", string? saveAs = null) =>
        new() { Text = text, Answer = answer, SaveAs = saveAs };

    private static AssistantSayAction Say(string text) => new() { Text = text };

    private static (CommandEngine Engine, FakeUi Ui, Command Command) Make(params CommandAction[] actions)
    {
        var store = new ConfigStore();
        var ui = new FakeUi();
        var command = new Command { Name = "a" };
        foreach (var a in actions) command.Actions.Add(a);
        store.Config.Commands.Add(command);
        return (new CommandEngine(store, ui), ui, command);
    }

    [Fact]
    public async Task TheAnswerIsLeftForTheNextActions()
    {
        var (engine, ui, command) = Make(Ask(AssistantAnswer.Keep, "traduce: hola", "traduccion"), Say("{resultado} / {traduccion}"));
        ui.Reply = text => new RepliedMessage("r", true, text == "traduce: hola" ? "hello" : "?");

        await engine.RunAsync(command, TriggerSource.Manual);

        Assert.Equal(["traduce: hola"], ui.Asked);
        Assert.Equal("hello / hello", Assert.Single(ui.Said));
        Assert.Empty(ui.Copied);
        Assert.Empty(ui.Sheets);
    }

    [Fact]
    public async Task ALongAnswerGivesItsWholeText()
    {
        var (engine, ui, command) = Make(Ask(AssistantAnswer.Sheet), Say("{resultado}"));
        ui.Reply = _ => new RepliedMessage("r", true, "El resumen.", "# Todo\n\nEl texto entero.");

        await engine.RunAsync(command, TriggerSource.Manual);

        Assert.Equal("# Todo\n\nEl texto entero.", Assert.Single(ui.Sheets));
        Assert.Equal("# Todo\n\nEl texto entero.", Assert.Single(ui.Said));
    }

    [Fact]
    public async Task CopyLeavesItCopied()
    {
        var (engine, ui, command) = Make(Ask(AssistantAnswer.Copy));
        ui.Reply = _ => new RepliedMessage("r", true, "corto");

        await engine.RunAsync(command, TriggerSource.Manual);

        Assert.Equal(["corto"], ui.Copied);
    }

    [Fact]
    public async Task WithoutAnAnswerTheRestIsNotRun()
    {
        var (engine, ui, command) = Make(Ask(AssistantAnswer.Keep), Say("después"));

        await engine.RunAsync(command, TriggerSource.Manual);

        Assert.Empty(ui.Said);
        Assert.Equal(RunOutcome.Cancelled, Assert.Single(engine.History.Entries).Outcome);
    }

    [Fact]
    public async Task AFailedAnswerIsShownAndNotUsed()
    {
        var (engine, ui, command) = Make(Ask(AssistantAnswer.Copy), Say("después"));
        ui.Reply = _ => new RepliedMessage("r", false, "No tengo cerebro ahora.");

        await engine.RunAsync(command, TriggerSource.Manual);

        Assert.Empty(ui.Copied);
        Assert.Empty(ui.Said);
        Assert.Contains(ui.Osd, o => o.Text == "No tengo cerebro ahora.");
    }

    [Fact]
    public async Task SayingItDoesNotWait()
    {
        var (engine, ui, command) = Make(Ask(AssistantAnswer.Say, "hola"), Say("[{resultado}]"));
        ui.Reply = _ => throw new InvalidOperationException("no debería esperar la respuesta");

        await engine.RunAsync(command, TriggerSource.Manual);

        Assert.Equal(["hola"], ui.Asked);
        Assert.Equal("[]", Assert.Single(ui.Said));
    }

    [Fact]
    public void TheAnswerIsSaved()
    {
        var ask = Ask(AssistantAnswer.Paste);
        var back = Assert.IsType<AssistantAskAction>(Json.Deserialize<CommandAction>(Json.Serialize<CommandAction>(ask)));
        Assert.Equal(AssistantAnswer.Paste, back.Answer);
        Assert.True(back.GivesResult);
        Assert.Contains("«resume esto»", back.Summary, StringComparison.Ordinal);

        // From before 5.0.370: said («bringOut», of when there were assistants on the desktop, is ignored).
        var old = Assert.IsType<AssistantAskAction>(Json.Deserialize<CommandAction>("""{"type":"assistantAsk","assistant":"lander","text":"hola","bringOut":false}"""));
        Assert.Equal(AssistantAnswer.Say, old.Answer);
        Assert.False(old.GivesResult);
    }
}
