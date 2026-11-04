using KDesktop.Core.Voice;

namespace KDesktop.Core.Tests;

/// <summary>5.0.109: the recorded wake words are a pool and each one has one owner; nobody's are not listened to.</summary>
public class WakeOwnersTests
{
    private static readonly List<string> AssistantWord = ["w-assistant", "w-assistant2"];

    [Fact]
    public void EachWordHasOneOwner()
    {
        List<string> kdesktop = ["w-kd"];
        Assert.Equal(WakeOwner.Assistant, WakeOwners.Of("w-assistant", AssistantWord, kdesktop));
        Assert.Equal(WakeOwner.Assistant, WakeOwners.Of("w-assistant2", AssistantWord, kdesktop));
        Assert.Equal(WakeOwner.Commands, WakeOwners.Of("w-kd", AssistantWord, kdesktop));
        Assert.Equal(WakeOwner.Nobody, WakeOwners.Of("w-loose", AssistantWord, kdesktop));
    }

    /// <summary>The assistant's word only while it can answer (the module on and it not disabled); nobody's, never.</summary>
    [Fact]
    public void OnlyWordsOfSomeoneThatCanAnswerAreListenedTo()
    {
        string[] words = ["w-assistant", "w-assistant2", "w-kd", "w-loose"];
        List<string> kdesktop = ["w-kd"];
        Assert.Equal(["w-loose"], WakeOwners.Asleep(words, AssistantWord, kdesktop, assistantActive: true).Order());
        Assert.Equal(["w-assistant", "w-assistant2", "w-loose"], WakeOwners.Asleep(words, AssistantWord, kdesktop, assistantActive: false).Order());
    }

    [Fact]
    public void BeforeEveryWordTheAssistantDidNotHaveWasKDesktops() =>
        Assert.Equal(["w-kd", "w-loose"], WakeOwners.Migrated(["w-assistant", "w-assistant2", "w-kd", "w-loose"], AssistantWord));
}
