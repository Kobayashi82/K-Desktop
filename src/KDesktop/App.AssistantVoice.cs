using KDesktop.Core;
using KDesktop.Core.Assistant;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Localization;
using KDesktop.Core.Voice;
using KDesktop.Views.Assistant;

namespace KDesktop;

/// <summary>
/// The voice of the assistant, from K-Desktop's side (phase 5). K-Desktop keeps the one microphone and the one Parakeet:
/// the words of its commands run them as always, and the assistant's own word sends what follows to it as <c>heard</c>
/// (stage 5.1). With the module off it is not listened to.
/// </summary>
public partial class App
{
    /// <summary>
    /// Which recorded words are listened to now (UI thread; called when the words, their owners or the assistant change),
    /// 5.0.109: those of K-Desktop's commands always; the assistant's while it is active; nobody's never.
    /// </summary>
    private void UpdateSleepingWakeWords()
    {
        var s = Config.Settings;
        var words = Voice.WakeWords.Words.Select(w => w.Id).ToList();
        // Until 5.0.108 every word no assistant had was K-Desktop's.
        if (s.KDesktopWakeWords is null)
        {
            s.KDesktopWakeWords = WakeOwners.Migrated(words, AssistantWakeWords);
            Log.Info($"Voz: palabras de K-Desktop: {string.Join(", ", Voice.WakeWords.Words.Where(w => s.KDesktopWakeWords.Contains(w.Id)).Select(w => $"«{w.Name}»"))}");
        }
        Voice.WakeWords.Asleep = WakeOwners.Asleep(words, AssistantWakeWords, s.KDesktopWakeWords, AssistantActive);
    }

    /// <summary>Whose a recorded word is.</summary>
    public WakeOwner WakeOwnerOf(string wordId) => WakeOwners.Of(wordId, AssistantWakeWords, Config.Settings.KDesktopWakeWords);

    /// <summary>
    /// Gives a recorded word to K-Desktop's commands, the assistant or nobody; it stops being anyone else's (given to the
    /// assistant, it no longer calls the commands, and the other way round).
    /// </summary>
    public void SetWakeOwner(string wordId, WakeOwner owner)
    {
        var s = Config.Settings;
        var assistant = AssistantWakeWords.Where(id => id != wordId).ToList();
        if (owner == WakeOwner.Assistant) assistant.Add(wordId);
        s.AssistantWakeWordIds = assistant;
        var kdesktop = (s.KDesktopWakeWords ?? []).Where(id => id != wordId).ToList();
        if (owner == WakeOwner.Commands) kdesktop.Add(wordId);
        s.KDesktopWakeWords = kdesktop;
        Log.Info($"Voz: la palabra {wordId} es ahora {owner switch { WakeOwner.Nobody => "de nadie", WakeOwner.Assistant => "del asistente", _ => "de los comandos" }}");
        AssistantChanged?.Invoke();
    }

    /// <summary>A word was deleted: it is nobody's any more.</summary>
    public void ForgetWakeWord(string wordId)
    {
        var s = Config.Settings;
        if (s.KDesktopWakeWords?.Contains(wordId) == true) s.KDesktopWakeWords = [.. s.KDesktopWakeWords.Where(id => id != wordId)];
        if (AssistantWakeWords.Contains(wordId)) s.AssistantWakeWordIds = [.. AssistantWakeWords.Where(id => id != wordId)];
    }

    /// <summary>
    /// Who an order called with a wake word is for (any thread): one of the assistant's words, the assistant (only listened
    /// to while it is active: <see cref="UpdateSleepingWakeWords"/>). Null: it is K-Desktop's commands.
    /// </summary>
    private VoiceAddressee? VoiceAddresseeOf(string wakeWordId) =>
        Config.Settings.AssistantEnabled && AssistantWakeWords.Contains(wakeWordId) ? AddresseeFor() : null;

    /// <summary>
    /// The assistant as the one an order is for: it gets the text and shows that it listens; the other programs stay turned
    /// down while it answers.
    /// </summary>
    internal VoiceAddressee AddresseeFor() =>
        new(AssistantName, (text, source) => Dispatcher.Invoke(() => SendToAssistant(text, source)), SendListening,
            () => Dispatcher.Invoke(() => _assistant is { IsRunning: true } && IsAssistantThinking()));

    /// <summary><c>listening</c> (stage 5.2): K-Desktop listens to the user for it.</summary>
    private void SendListening(bool active)
    {
        if (_assistant is not { IsRunning: true } supervisor) return;
        supervisor.Send(new ListeningMessage(active));
        if (active) WarmAssistantCommands();
    }

    /// <summary>
    /// While the order is said, a search of the commands gets everything ready (stage 5.7): the first one of a session
    /// took a few hundred milliseconds more.
    /// </summary>
    private void WarmAssistantCommands() => Task.Run(() =>
    {
        try { AssistantCommands.Match(new MatchMessage("warm", "abre"), AssistantCommands.Available(Config), Config.Settings.VoiceMedia, Voice.Semantic); }
        catch (Exception ex) { Log.Warn($"Asistente: no se ha podido preparar la búsqueda de comandos: {ex.Message}"); }
    });

    /// <summary>
    /// The assistant's key to talk (5.0.113, UI thread): while it is held, what is said goes to it. Only while it is active.
    /// </summary>
    private void TalkToAssistant(Func<bool> held)
    {
        if (_assistant is null || !AssistantActive) return;
        _ = Voice.ListenAsync(held, AddresseeFor());
    }

    /// <summary>
    /// <c>listen</c> (stage 5.3, UI thread): the assistant asked something back to an order said aloud; a few seconds
    /// without the wake word for its answer, which goes to it as usual.
    /// </summary>
    private void OnAssistantListen(ListenMessage listen)
    {
        if (_assistant is null || Config.Settings.Paused || !Voice.Ready) return;
        var seconds = Math.Clamp(listen.Seconds, 1, ListenMessage.MaxSeconds);
        Log.Info($"Asistente: espera respuesta: se escucha {seconds} s sin palabra");
        _ = Voice.ListenForAsync(AddresseeFor(), TimeSpan.FromSeconds(seconds));
    }

    /// <summary><c>dictate</c> (stage 10.5, UI thread): «escribe lo que te diga»: what is said now is written where the cursor is.</summary>
    private async void OnAssistantDictate()
    {
        if (_assistant is not { } supervisor || Config.Settings.Paused) return;
        Log.Info("Asistente: pide dictado");
        try
        {
            var dictation = Voice.DictateAsync(held: null);
            // Another one was going on (this one ends it) or a voice order: nothing to show.
            if (dictation.IsCompleted) return;
            // Its character listens while K-Desktop writes (stage 13.4).
            supervisor.Send(new ListeningMessage(true, ListeningMessage.Dictation));
            try { await dictation; }
            finally { supervisor.Send(new ListeningMessage(false, ListeningMessage.Dictation)); }
        }
        catch (Exception ex)
        {
            Log.Warn($"Asistente: el dictado ha fallado: {ex.Message}");
        }
    }

    /// <summary>Whether the last order to the assistant was said aloud: its questions may be answered aloud.</summary>
    private bool TalkedByVoice() => Voice.Ready && _chatSource == "voice";

    /// <summary>
    /// The little window asks for permission and the order came by voice (stage 5.3): K-Desktop listens meanwhile, without
    /// the wake word, and «sí», «no» or «sí, y no vuelvas a preguntar» answer it (twice at most, until it closes).
    /// </summary>
    private async void ListenForAnswer(AskWindow window, string who, bool canTrust, TimeSpan time)
    {
        // Not disposed: the window may be answered (and cancel it) after this is over.
        var stop = new CancellationTokenSource();
        _ = window.Answer.ContinueWith(_ => stop.Cancel(), TaskScheduler.Default);
        window.ShowListening();
        var until = DateTime.Now + time;
        for (var attempt = 0; attempt < 2 && !window.Answer.IsCompleted; attempt++)
        {
            var left = until - DateTime.Now - TimeSpan.FromSeconds(1);
            if (left < TimeSpan.FromSeconds(2)) break;
            var understood = false;
            var to = new VoiceAddressee(who, (text, _) =>
            {
                if (SpokenReply.Of(text) is not { } reply)
                {
                    Log.Info($"Asistente: «{text}» no es ni sí ni no");
                    Ui.ShowOsd(Loc.T("assistantAsk.sayYesNo", text), Core.Engine.OsdKind.Warning);
                    return false;
                }
                understood = true;
                var choice = reply switch
                {
                    SpokenReplyKind.Yes => "yes",
                    SpokenReplyKind.Always => canTrust ? "always" : "yes",
                    _ => "no",
                };
                Log.Info($"Asistente: «{text}» → {choice} (por voz)");
                Dispatcher.Invoke(() => window.Choose(choice));
                return true;
            });
            try
            {
                await Voice.ListenForAsync(to, left < TimeSpan.FromSeconds(ListenMessage.MaxSeconds) ? left : TimeSpan.FromSeconds(ListenMessage.MaxSeconds), stop.Token);
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            if (understood) break;
        }
    }
}
