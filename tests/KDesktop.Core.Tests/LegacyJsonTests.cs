using KDesktop.Core.Model;
using KDesktop.Core.Storage;

namespace KDesktop.Core.Tests;

/// <summary>
/// 5.1.0: the assistant, the calendar, the mail and Telegram are gone; a configuration of before still loads whole, without
/// their actions (the commands stay) and without the events that could only be theirs.
/// </summary>
public class LegacyJsonTests
{
    private const string Before = """
        {
          "schemaVersion": 3,
          "commands": [
            { "id": "a", "name": "Modo manual", "actions": [ { "type": "assistantExtra", "assistant": "lander", "extra": "lander.manual" } ] },
            { "id": "b", "name": "Música", "actions": [
                { "type": "assistantExtra", "assistant": "dot", "extra": "@show" },
                { "type": "assistantSay", "assistant": "kdesktop", "text": "Hola", "catchEye": true },
                { "type": "assistantAsk", "text": "¿Qué tiempo hace?" },
                { "type": "mailSend", "to": "a@b.c" },
                { "type": "telegramSend", "text": "hola" },
                { "type": "calendarAdd", "title": "Médico" },
                { "type": "showMessage", "text": "Hecho" } ] }
          ],
          "events": [
            { "id": "e1", "name": "Cita", "trigger": { "type": "calendar" }, "commands": ["b"] },
            { "id": "e2", "name": "Correo", "trigger": { "type": "mail" }, "commands": ["b"] },
            { "id": "e3", "name": "Mensaje", "trigger": { "type": "telegram" }, "commands": ["b"] },
            { "id": "e4", "name": "Al iniciar", "trigger": { "type": "appStart" }, "commands": ["b"],
              "ask": { "text": "Buenos días" }, "createdBy": "kdesktop" }
          ]
        }
        """;

    [Fact]
    public void OnlyTheActionsThatAreGoneLeaveTheirCommands()
    {
        var config = Json.Deserialize<AppConfig>(LegacyJson.Clean(Before))!;
        Assert.Empty(config.FindCommand("a")!.Actions);
        var music = config.FindCommand("b")!;
        Assert.Collection(music.Actions,
            say => Assert.Equal("Hola", Assert.IsType<SayAction>(say).Text),
            message => Assert.Equal("Hecho", Assert.IsType<ShowMessageAction>(message).Text));
    }

    [Fact]
    public void TheEventsOfWhatIsGoneGoAndTheRestStay()
    {
        var config = Json.Deserialize<AppConfig>(LegacyJson.Clean(Before))!;
        var start = Assert.Single(config.Events);
        Assert.Equal("e4", start.Id);
        Assert.IsType<AppStartTrigger>(start.Trigger);
        Assert.Equal(["b"], start.Commands);
        // What the assistant had in it is not kept.
        var saved = Json.Serialize(config);
        Assert.DoesNotContain("Buenos días", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("createdBy", saved, StringComparison.Ordinal);
    }
}
