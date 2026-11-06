using KDesktop.Core.Voice;

namespace KDesktop.Core.Tests;

/// <summary>5.0.109: the recorded wake words are a pool and each one calls the commands or nobody; nobody's are not listened to.</summary>
public class WakeOwnersTests
{
    [Fact]
    public void EachWordHasOneOwner()
    {
        List<string> kdesktop = ["w-kd"];
        Assert.Equal(WakeOwner.Commands, WakeOwners.Of("w-kd", kdesktop));
        Assert.Equal(WakeOwner.Nobody, WakeOwners.Of("w-loose", kdesktop));
        Assert.Equal(WakeOwner.Nobody, WakeOwners.Of("w-kd", null));
    }

    [Fact]
    public void OnlyTheCommandsWordsAreListenedTo()
    {
        string[] words = ["w-kd", "w-loose", "w-other"];
        Assert.Equal(["w-loose", "w-other"], WakeOwners.Asleep(words, ["w-kd"]).Order());
        Assert.Equal(words.Order(), WakeOwners.Asleep(words, null).Order());
    }
}
