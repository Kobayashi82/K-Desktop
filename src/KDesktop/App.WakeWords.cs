using KDesktop.Core;
using KDesktop.Core.Voice;

namespace KDesktop;

/// <summary>
/// Whose each recorded wake word is (Options › Palabras de activación): K-Desktop's commands or nobody. A word of nobody is
/// not listened to.
/// </summary>
public partial class App
{
    /// <summary>Tells the listener which words to leave asleep (those of nobody); the first time, every word is the commands'.</summary>
    private void UpdateSleepingWakeWords()
    {
        var s = Config.Settings;
        var words = Voice.WakeWords.Words.Select(w => w.Id).ToList();
        if (s.KDesktopWakeWords is null)
        {
            s.KDesktopWakeWords = words;
            Log.Info($"Voz: palabras de K-Desktop: {string.Join(", ", Voice.WakeWords.Words.Select(w => $"«{w.Name}»"))}");
        }
        Voice.WakeWords.Asleep = WakeOwners.Asleep(words, s.KDesktopWakeWords);
    }

    /// <summary>Whose a recorded word is.</summary>
    public WakeOwner WakeOwnerOf(string wordId) => WakeOwners.Of(wordId, Config.Settings.KDesktopWakeWords);

    /// <summary>Gives a recorded word to K-Desktop's commands or to nobody.</summary>
    public void SetWakeOwner(string wordId, WakeOwner owner)
    {
        var s = Config.Settings;
        var kdesktop = (s.KDesktopWakeWords ?? []).Where(id => id != wordId).ToList();
        if (owner == WakeOwner.Commands) kdesktop.Add(wordId);
        s.KDesktopWakeWords = kdesktop;
        Log.Info($"Voz: la palabra {wordId} es ahora {(owner == WakeOwner.Nobody ? "de nadie" : "de los comandos")}");
        UpdateSleepingWakeWords();
    }

    /// <summary>A word was deleted: it is nobody's any more.</summary>
    public void ForgetWakeWord(string wordId)
    {
        var s = Config.Settings;
        if (s.KDesktopWakeWords?.Contains(wordId) == true) s.KDesktopWakeWords = [.. s.KDesktopWakeWords.Where(id => id != wordId)];
    }
}
