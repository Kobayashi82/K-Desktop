using KDesktop.Core.Assistant;
using KDesktop.Core.Model;

namespace KDesktop.Core.Tests;

/// <summary>The assistant's wake word and key (5.0.113), and what was of the other assistants before the simplification.</summary>
public class AssistantTargetingTests
{
    [Fact]
    public void AWakeWordCallsOneAssistantAtMost()
    {
        var words = AssistantTargeting.Assign(new Dictionary<string, string>(), "dot", "w1");
        words = AssistantTargeting.Assign(words, "lander", "w2");
        Assert.Equal("dot", AssistantTargeting.ForWakeWord(words, "w1"));
        Assert.Equal("lander", AssistantTargeting.ForWakeWord(words, "w2"));
        Assert.Null(AssistantTargeting.ForWakeWord(words, "w3"));

        // Giving Dot's word to the Lander takes it from Dot (and the Lander's old one is free again).
        words = AssistantTargeting.Assign(words, "lander", "w1");
        Assert.Equal(new Dictionary<string, string> { ["lander"] = "w1" }, words);
        words = AssistantTargeting.Assign(words, "lander", null);
        Assert.Empty(words);
    }

    /// <summary>The simplification: the words, keys and own things of the other assistants go, K-Desktop's stay.</summary>
    [Fact]
    public void WhatWasOfOtherAssistantsGoes()
    {
        var config = Json.Deserialize<AppConfig>("""
            { "schemaVersion": 3, "settings": { "assistantEnabled": true,
              "assistantWakeWords": { "lander": "w1", "kdesktop": "w2" }, "assistantTalkHotkeys": { "lander": "Pause", "kdesktop": "F8" },
              "assistantPersonal": { "lander": { "prompt": "Soy Lander" } } } }
            """)!;
        Assert.True(config.Upgrade());
        Assert.Equal(new Dictionary<string, string> { [AssistantTargeting.KDesktop] = "w2" }, config.Settings.AssistantWakeWords);
        Assert.Equal(new Dictionary<string, string> { [AssistantTargeting.KDesktop] = "F8" }, config.Settings.AssistantTalkHotkeys);
        Assert.Empty(config.Settings.AssistantPersonal);
        Assert.False(Json.Deserialize<AppConfig>(Json.Serialize(config))!.Upgrade());
    }

    /// <summary>5.0.113: a key to talk is of one at most, and not one a command or K-Desktop already answers.</summary>
    [Fact]
    public void KeysToTalkSayWhoHasThem()
    {
        var config = new AppConfig();
        config.Settings.AssistantEnabled = true;
        config.Settings.AssistantTalkHotkeys = new() { [AssistantTargeting.KDesktop] = "Pause" };
        config.Commands.Add(new Command { Name = "Mío", Hotkeys = ["F8"] });
        Assert.Equal(["K-Desktop"], config.HotkeyUsers("Pause"));
        Assert.Empty(config.HotkeyUsers("Pause", exceptAssistant: AssistantTargeting.KDesktop));
        Assert.Equal(["Mío"], config.HotkeyUsers("F8", exceptAssistant: AssistantTargeting.KDesktop));
        Assert.Contains("Pause", config.Settings.OwnHotkeys);
    }
    [Fact]
    public void WakeWordsAndKeysOfTheAssistantsAreSaved()
    {
        var config = new AppConfig();
        config.Settings.AssistantWakeWords = AssistantTargeting.Assign(config.Settings.AssistantWakeWords, AssistantTargeting.KDesktop, "w1");
        config.Settings.AssistantTalkHotkeys = new() { [AssistantTargeting.KDesktop] = "F9" };
        var back = Json.Deserialize<AppConfig>(Json.Serialize(config))!;
        Assert.Equal("w1", back.Settings.AssistantWakeWords[AssistantTargeting.KDesktop]);
        Assert.Equal("F9", back.Settings.AssistantTalkHotkeys[AssistantTargeting.KDesktop]);
    }
}
