using KDesktop.Core.Assistant;
using KDesktop.Core.Model;

namespace KDesktop.Core.Tests;

/// <summary>
/// The simplification: one assistant (K-Desktop's), its prompt as the only thing of its own, one voice that speaks or
/// does not, and the settings of before moved over when they load.
/// </summary>
public class SimplificationTests
{
    [Fact]
    public void ANewInstallSpeaksEnglishWithParadee()
    {
        var settings = new AppSettings();
        Assert.Equal("paradee", settings.AssistantVoiceEngine);
        Assert.Equal("en", settings.AssistantLanguage);
        Assert.False(settings.AssistantVoiceOffered);
    }

    [Theory]
    [InlineData("auto")]
    [InlineData("windows")]
    [InlineData("beeps")]
    public void TheVoicesThatAreGoneBecomeNoneWithoutModels(string engine)
    {
        // The tests' data folder has no models: nothing natural to move to.
        var config = Json.Deserialize<AppConfig>($$"""{ "schemaVersion": 3, "settings": { "assistantVoiceEngine": "{{engine}}", "assistantLanguage": "es" } }""")!;
        Assert.True(config.Upgrade());
        Assert.Equal("off", config.Settings.AssistantVoiceEngine);
        // Once moved, it stays.
        Assert.False(Json.Deserialize<AppConfig>(Json.Serialize(config))!.Upgrade());
    }

    /// <summary>The voices turned off before (5.0.479) count when moving «auto», and their switches go.</summary>
    [Fact]
    public void TheVoicesTurnedOffBeforeAreNotChosenAndTheirSwitchesGo()
    {
        var config = Json.Deserialize<AppConfig>("""
            { "schemaVersion": 3, "settings": { "assistantVoiceEngine": "auto", "assistantLanguage": "en",
              "assistantParadeeOn": false, "assistantKokoroOn": false, "assistantPiperOn": false } }
            """)!;
        Assert.False(config.Settings.AssistantKokoroOn);
        Assert.True(config.Upgrade());
        Assert.Equal("off", config.Settings.AssistantVoiceEngine);
        var saved = Json.Serialize(config);
        Assert.DoesNotContain("ParadeeOn", saved, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("KokoroOn", saved, StringComparison.OrdinalIgnoreCase);

        // A voice already chosen stays, and its switches go too.
        var kept = Json.Deserialize<AppConfig>("""{ "schemaVersion": 3, "settings": { "assistantVoiceEngine": "kokoro", "assistantKokoroOn": true } }""")!;
        Assert.True(kept.Upgrade());
        Assert.Equal("kokoro", kept.Settings.AssistantVoiceEngine);
        Assert.Null(kept.Settings.AssistantKokoroOn);
    }

    /// <summary>Spanish and English only: French, German and Italian become English.</summary>
    [Fact]
    public void TheLanguagesThatAreGoneBecomeEnglish()
    {
        Assert.Equal(["en", "es"], Localization.Loc.Available().Select(l => l.Code).Order());
        var config = Json.Deserialize<AppConfig>("""{ "schemaVersion": 3, "settings": { "language": "fr", "assistantLanguage": "it" } }""")!;
        Assert.True(config.Upgrade());
        Assert.Equal("en", config.Settings.Language);
        Assert.Equal("en", config.Settings.AssistantLanguage);
        var spanish = Json.Deserialize<AppConfig>("""{ "schemaVersion": 3, "settings": { "language": "es", "assistantLanguage": "es" } }""")!;
        spanish.Upgrade();
        Assert.Equal("es", spanish.Settings.Language);
    }

    [Fact]
    public void PocketBecomesKokoroAndTheOthersStay()
    {
        var config = Json.Deserialize<AppConfig>("""{ "schemaVersion": 3, "settings": { "assistantVoiceEngine": "pocket" } }""")!;
        config.Upgrade();
        Assert.Equal("kokoro", config.Settings.AssistantVoiceEngine);
        foreach (var kept in new[] { "paradee", "kokoro", "piper", "off" })
        {
            var again = Json.Deserialize<AppConfig>($$"""{ "schemaVersion": 3, "settings": { "assistantVoiceEngine": "{{kept}}" } }""")!;
            again.Upgrade();
            Assert.Equal(kept, again.Settings.AssistantVoiceEngine);
        }
    }

    [Fact]
    public void TheExtrasOfTheAssistantsGoFromTheCommands()
    {
        var config = Json.Deserialize<AppConfig>("""
            {
              "schemaVersion": 3,
              "commands": [
                { "id": "a", "name": "Modo manual", "actions": [ { "type": "assistantExtra", "assistant": "lander", "extra": "lander.manual" } ] },
                { "id": "b", "name": "Música", "actions": [
                    { "type": "assistantExtra", "assistant": "dot", "extra": "@show" },
                    { "type": "assistantSay", "assistant": "kdesktop", "text": "Hola", "catchEye": true } ] }
              ]
            }
            """)!;
        Assert.True(config.Upgrade());
        // A command with nothing else goes; one with more keeps the rest.
        Assert.Null(config.FindCommand("a"));
        var music = config.FindCommand("b")!;
        Assert.IsType<AssistantSayAction>(Assert.Single(music.Actions));
        Assert.DoesNotContain("assistantExtra", Json.Serialize(config), StringComparison.Ordinal);
    }

    [Fact]
    public void ThereIsOneAssistant()
    {
        Assert.True(AssistantTargeting.IsSystem(AssistantTargeting.KDesktop));
        Assert.DoesNotContain(ActionCatalog.All, a => a.Kind == ActionKind.AssistantExtra);
    }
}
