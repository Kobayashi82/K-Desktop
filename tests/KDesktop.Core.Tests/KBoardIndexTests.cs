using KDesktop.Core.Input;
using KDesktop.Core.Model;

namespace KDesktop.Core.Tests;

public class KBoardIndexTests
{
    private static KBoardProfile Profile(string name, string to, params string[] processes)
    {
        var p = new KBoardProfile { Name = name };
        foreach (var proc in processes) p.Processes.Add(proc);
        p.Remaps.Add(new KeyRemap { From = "F1", To = to });
        return p;
    }

    [Fact]
    public void ProfileOfTheProgramWinsOverTheGeneralOneListedFirst()
    {
        var index = new KBoardIndex([Profile("general", "F2"), Profile("game", "F3", "game.exe")], [], []);
        Assert.Equal("game", index.Resolve(Modifiers.None, "F1", () => "game")?.Profile.Name);
        Assert.Equal("general", index.Resolve(Modifiers.None, "F1", () => "notepad")?.Profile.Name);
    }

    [Fact]
    public void GeneralProfileRespectsDisabledInWithoutAlwaysRun()
    {
        var profile = Profile("general", "F2");
        profile.IgnoreDisabledApps = false;
        var index = new KBoardIndex([profile], [], ["game"]);
        Assert.Null(index.Resolve(Modifiers.None, "F1", () => "game"));
    }

    [Fact]
    public void GeneralProfileWithAlwaysRunWorksInDisabledApps()
    {
        var index = new KBoardIndex([Profile("general", "F2")], [], ["game"]);
        Assert.Equal("general", index.Resolve(Modifiers.None, "F1", () => "game")?.Profile.Name);
    }

    /// <summary>
    /// 5.0.477: with NumLock on, Shift + NumPad 1 reaches the hook as a non-extended End, between a made-up Shift up and
    /// down; the numeric-pad remaps have to catch it all the same.
    /// </summary>
    [Fact]
    public void NumericPadKeysAreKnownWhateverWindowsCallsThem()
    {
        Assert.Equal("NumPad1", KeyNames.FromVk(KeyNames.NumPadOf(0x23, extended: false)));
        Assert.Equal("NumPadDot", KeyNames.FromVk(KeyNames.NumPadOf(0x2E, extended: false)));
        Assert.Equal(0, KeyNames.NumPadOf(0x23, extended: true)); // the End of the arrows block
        Assert.Equal(0, KeyNames.NumPadOf('A', extended: false));

        Assert.True(new KeyboardInput(KeyNames.VK_RSHIFT, false, true, false, 0x236).IsFakeShift);
        Assert.False(new KeyboardInput(KeyNames.VK_RSHIFT, false, true, false, 0x36).IsFakeShift);

        var game = new KBoardProfile { Name = "game" };
        game.Processes.Add("game.exe");
        game.Remaps.Add(new KeyRemap { From = "SHIFT + NumPad1", To = "Space" });
        var index = new KBoardIndex([game], [], []);
        Assert.True(index.RemapsNumPad(() => "game"));
        Assert.False(index.RemapsNumPad(() => "notepad"));
        Assert.Equal("Space", index.Resolve(Modifiers.Shift, "NumPad1", () => "game")?.Remap.To);
        Assert.False(new KBoardIndex([Profile("general", "F2")], [], []).RemapsNumPad(() => "game"));
    }
}
