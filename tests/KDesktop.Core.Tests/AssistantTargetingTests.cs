using KDesktop.Core.Model;

namespace KDesktop.Core.Tests;

/// <summary>The assistant's wake word, key to talk and prompt (5.0.113), and what was kept by assistant id until 5.0.484.</summary>
public class AssistantTargetingTests
{
    /// <summary>Until 5.0.484 the word, the key and the prompt were kept by assistant id: K-Desktop's become its own values.</summary>
    [Fact]
    public void WhatWasKeptByIdBecomesKDesktopsOwn()
    {
        var config = Json.Deserialize<AppConfig>("""
            { "schemaVersion": 3, "settings": { "assistantEnabled": true,
              "assistantWakeWords": { "lander": "w1", "kdesktop": "w2" }, "assistantTalkHotkeys": { "lander": "Pause", "kdesktop": "F8" },
              "assistantPersonal": { "lander": { "prompt": "Soy Lander" }, "kdesktop": { "prompt": " Eres Zorg. ", "language": "en" } } } }
            """)!;
        Assert.True(config.Upgrade());
        Assert.Equal(["w2"], config.Settings.AssistantWakeWordIds);
        Assert.Null(config.Settings.AssistantWakeWord);
        Assert.Equal("F8", config.Settings.AssistantTalkHotkey);
        Assert.Equal("Eres Zorg.", config.Settings.AssistantPrompt);
        var saved = Json.Serialize(config);
        Assert.DoesNotContain("assistantWakeWords", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("assistantTalkHotkeys", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("assistantPersonal", saved, StringComparison.Ordinal);
        Assert.False(Json.Deserialize<AppConfig>(saved)!.Upgrade());

        // In 5.0.111 K-Desktop's own things went under the empty key.
        var older = Json.Deserialize<AppConfig>("""{ "schemaVersion": 3, "settings": { "assistantPersonal": { "": { "prompt": "Hola" } } } }""")!;
        Assert.True(older.Upgrade());
        Assert.Equal("Hola", older.Settings.AssistantPrompt);
    }

    /// <summary>5.0.113: a key to talk is not one a command or K-Desktop already answers.</summary>
    [Fact]
    public void KeysToTalkSayWhoHasThem()
    {
        var config = new AppConfig();
        config.Settings.AssistantEnabled = true;
        config.Settings.AssistantTalkHotkey = "Pause";
        config.Commands.Add(new Command { Name = "Mío", Hotkeys = ["F8"] });
        Assert.Equal(["K-Desktop"], config.HotkeyUsers("Pause"));
        Assert.Empty(config.HotkeyUsers("Pause", exceptAssistant: true));
        Assert.Equal(["Mío"], config.HotkeyUsers("F8", exceptAssistant: true));
        Assert.Contains("Pause", config.Settings.OwnHotkeys);
        config.Settings.AssistantEnabled = false;
        Assert.DoesNotContain("Pause", config.Settings.OwnHotkeys);
    }

    [Fact]
    public void TheWordKeyAndPromptAreSaved()
    {
        var config = new AppConfig();
        config.Settings.AssistantWakeWordIds = ["w1", "w3"];
        config.Settings.AssistantTalkHotkey = "F9";
        config.Settings.AssistantPrompt = "Eres Zorg.";
        var back = Json.Deserialize<AppConfig>(Json.Serialize(config))!;
        Assert.Equal(["w1", "w3"], back.Settings.AssistantWakeWordIds);
        Assert.Equal("F9", back.Settings.AssistantTalkHotkey);
        Assert.Equal("Eres Zorg.", back.Settings.AssistantPrompt);
    }

    /// <summary>Until 5.0.485 the assistant had one word: it becomes the first of its list.</summary>
    [Fact]
    public void TheOneWordOfBeforeBecomesAList()
    {
        var config = Json.Deserialize<AppConfig>("""{ "schemaVersion": 3, "settings": { "assistantWakeWord": "w1" } }""")!;
        Assert.True(config.Upgrade());
        Assert.Equal(["w1"], config.Settings.AssistantWakeWordIds);
        var saved = Json.Serialize(config);
        Assert.DoesNotContain("\"assistantWakeWord\"", saved, StringComparison.Ordinal);
        Assert.False(Json.Deserialize<AppConfig>(saved)!.Upgrade());
    }
}
