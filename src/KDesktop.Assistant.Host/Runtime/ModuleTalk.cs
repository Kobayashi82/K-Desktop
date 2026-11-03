using System.Collections.Concurrent;
using KDesktop.Assistant.Brain;
using KDesktop.Assistant.Brain.Talk;
using KDesktop.Assistant.Host.Engine;
using KDesktop.Assistant.Host.Pipe;
using KDesktop.Core.Assistant;
using KDesktop.Core;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Assistant.Voice;
using KDesktop.Core.Localization;

namespace KDesktop.Assistant.Host.Runtime;

/// <summary>
/// Talking with the assistants of the process (stage 3.4): K-Desktop's <c>heard</c> and <c>cancel</c> go to the
/// <see cref="TalkService"/> (fixed rules, then the AI with the persona of the one it was said to); its lines go back as
/// <c>chat</c>, its state as <c>status</c>, and the character shows it (thinking, then Communicate while it «says» it).
/// Without a body (no assistant, or one not on the desktop) only the chat gets it. The tools that reach the AI are
/// chosen by meaning, with K-Desktop's vectors (<see cref="Meaning"/>, stage 3.5).
/// </summary>
internal sealed class ModuleTalk : ITalkOutput
{
    private readonly KDesktopLink _link;
    private readonly EngineLoop _engine;
    private readonly AssistantRuntime _runtime;
    private readonly ModuleTools _tools;
    private readonly ModulePersonal _personal;

    public ModuleTalk(KDesktopLink link, EngineLoop engine, AssistantRuntime runtime, BrainService brain, ModuleTools tools, ModuleCommands commands, ModuleVoice voice,
        ModulePersonal personal)
    {
        _link = link;
        _engine = engine;
        _runtime = runtime;
        _tools = tools;
        _personal = personal;
        // What it is doing, with what (stage 13.4): its tools while they ask or run, its model while it loads.
        States = new ModuleStates(link);
        tools.Runner.Using += States.Tool;
        brain.LoadingChanged += States.BrainLoading;
        Voice = voice;
        Meaning = new ModuleMeaning(link);
        tools.Meaning.Inner = Meaning;
        Chooser = new ToolChooser(Meaning);
        Memory = new TalkMemory(tools.Builtin.Memory, tools.Runner, Meaning);
        Service = new TalkService(who => (brain.Client, brain.ModelFor(who)), tools.Runner, PersonaOf, this, chooser: Chooser, memory: Memory, learn: () => tools.Learn, commands: commands, thinker: brain.ThinkerFor,
            recheck: brain.RecheckAsync, freeBrain: brain.UnloadAsync, loadBrain: () => brain.LoadAsync());
        // The AI frees its own brain once its answer is over («descarga el modelo, que voy a jugar»).
        tools.Runner.Registry.Add(new Tools.Builtin.FreeBrainTool(Service.FreeBrainAfter));
        tools.Builtin.Watches.Fired += (item, detail) =>
        {
            _ = AnnounceAsync(item.Assistant, "watch", item.Kind, "tool.notify_when.title", () => Tools.Builtin.WatchStore.Happened(item, detail));
            if (item.Phone) _ = PhoneAsync(commands, item, detail);
        };
        tools.Builtin.Timers.Rang += timer => _ = AnnounceAsync(timer.Assistant, "timer", null, "tool.set_timer.title", () => TimerText(timer));
    }

    /// <summary>A watch told on the phone too (B11): its text, from the assistant that set it.</summary>
    private static async Task PhoneAsync(ModuleCommands commands, Tools.Builtin.WatchItem item, string? detail)
    {
        try
        {
            string text;
            using (Loc.Instance.Use(ModulePersonal.LanguageOf(item.Assistant))) text = Tools.Builtin.WatchStore.Happened(item, detail);
            if (text.Length > 0) text = char.ToUpper(text[0], Loc.Instance.Culture) + text[1..];
            var sent = await commands.SendToPhoneAsync(new SendPhoneMessage(string.Empty, item.Assistant, string.Empty, text), CancellationToken.None).ConfigureAwait(false);
            if (sent is not { Ok: true }) Log.Warn($"Asistente: el aviso no llegó al móvil ({sent?.Reason ?? "sin respuesta"})");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Log.Warn("Asistente: el aviso no llegó al móvil: " + ex.Message);
        }
    }

    /// <summary>What a timer that rang says (in the language in use).</summary>
    private static string TimerText(Tools.Builtin.TimerItem timer)
    {
        var clock = timer.Due.ToLocalTime().ToString("t", Loc.Instance.Culture);
        return timer.Text.Length > 0 ? Loc.T("tool.set_timer.rangFor", clock, timer.Text) : Loc.T("tool.set_timer.rang", clock);
    }

    public TalkService Service { get; }

    /// <summary>What each one shows it is doing (stage 13.4).</summary>
    public ModuleStates States { get; }

    /// <summary>What they answer, said aloud (stage 5.4).</summary>
    public ModuleVoice Voice { get; }

    /// <summary>The vectors of meaning K-Desktop sends (<c>embedded</c>).</summary>
    public ModuleMeaning Meaning { get; }

    public ToolChooser Chooser { get; }

    /// <summary>What comes to mind about the user and what is learned (stage 3.7).</summary>
    public TalkMemory Memory { get; }

    /// <summary>Connected: the example phrases of the tools get their vectors before the first order needs them.</summary>
    public Task WarmAsync() => Chooser.WarmAsync(_tools.Runner.Registry.All, CancellationToken.None);

    /// <summary>K-Desktop is paused: orders are not answered.</summary>
    public bool Paused { get; set; }

    public void OnHeard(HeardMessage heard)
    {
        if (Paused)
        {
            Log.Info("Asistente: orden ignorada (K-Desktop en pausa)");
            if (heard.Reply is { } reply) _link.Send(new RepliedMessage(reply, false, Assistant: heard.Assistant));
            return;
        }
        // Asked from the phone: its answer sounds there (or there too) until it is over.
        if (heard.Reply is null) Voice.Route(heard.Assistant, heard.Speak);
        // In its own language (its answer, its phrases, what it did), whatever the others speak in.
        using (Loc.Instance.Use(ModulePersonal.LanguageOf(heard.Assistant))) _ = Service.HandleAsync(heard);
    }

    public void OnCancel(CancelMessage cancel)
    {
        Service.Cancel(cancel.Assistant);
        Voice.Stop(cancel.Assistant);
    }

    /// <summary>Who K-Desktop is listening to now (its word, its key, a long click on it).</summary>
    private readonly ConcurrentDictionary<string, bool> _listening = new(StringComparer.Ordinal);

    /// <summary>
    /// K-Desktop is listening for an assistant, or no longer is (stage 5.2): the character shows it. When it ends without
    /// an order, back to rest, unless it is still answering the one before.
    /// </summary>
    public void OnListening(ListeningMessage listening)
    {
        // K-Desktop writes what is said for it: it listens, with nothing to get ready (its voice is already over).
        if (listening.For == ListeningMessage.Dictation)
        {
            States.Dictation(listening.Assistant, listening.Active);
            return;
        }
        var key = listening.Assistant ?? string.Empty;
        // You are talking to it: its voice steps back meanwhile and gets ready, and its model stays if it is in memory (stage 5.7).
        Voice.Listening(key, listening.Active);
        if (listening.Active)
        {
            if (!Paused)
            {
                using (Loc.Instance.Use(ModulePersonal.LanguageOf(listening.Assistant))) Service.Prepare(listening.Assistant);
                Voice.Warm(listening.Assistant);
            }
            _listening[key] = true;
            State(listening.Assistant, "listening");
        }
        else if (_listening.TryRemove(key, out _) && !Service.IsAnswering(listening.Assistant)) State(listening.Assistant, "idle");
    }

    /// <summary>The longest a told watch or a timer waits for the assistant to finish what it is answering.</summary>
    private static readonly TimeSpan AnnounceWait = TimeSpan.FromSeconds(45);

    /// <summary>
    /// Something watched happened (avisame_cuando) or a timer rang: the one who set it says it, in its language, when it
    /// is not answering something else (it would cut the answer). In pause, or after too long, K-Desktop shows it instead.
    /// </summary>
    /// <param name="activity">The line of the activity (<c>watch</c>, <c>timer</c>).</param>
    /// <param name="kind">What was watched, for the log.</param>
    /// <param name="titleKey">The title of the notice when it is shown (no assistant).</param>
    private async Task AnnounceAsync(string? assistant, string activity, string? kind, string titleKey, Func<string> say)
    {
        try
        {
            using var _ = Loc.Instance.Use(ModulePersonal.LanguageOf(assistant));
            var text = say();
            // «programa de prueba se ha cerrado.»: the name the user said goes first.
            if (text.Length > 0) text = char.ToUpper(text[0], Loc.Instance.Culture) + text[1..];
            Log.Info(kind is null ? $"Asistente: {activity}: {text}" : $"Asistente: aviso cumplido ({kind}): {text}");
            _tools.Runner.Record(assistant, string.Empty, activity, text, ok: true);
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (Service.IsAnswering(assistant) && waited.Elapsed < AnnounceWait) await Task.Delay(500).ConfigureAwait(false);
            if (Paused || Service.IsAnswering(assistant))
            {
                _link.Send(new NotifyMessage(Loc.T(titleKey), text, assistant));
                return;
            }
            await Service.SayAsync(assistant, text).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Warn($"Asistente: no se ha podido dar el aviso: {ex.Message}");
        }
    }

    /// <summary>«Asistente: decir»: it catches the user's eye (if asked) and says it (not in pause, like the orders).</summary>
    public void OnSay(SayMessage say)
    {
        if (Paused) return;
        using (Loc.Instance.Use(ModulePersonal.LanguageOf(say.Assistant))) _ = SayOnItsOwnAsync(say);
    }

    private async Task SayOnItsOwnAsync(SayMessage say)
    {
        try
        {
            // «Léemela» of the reading sheet (stage 14.2): only its voice.
            if (say.Aloud)
            {
                await Service.ReadAloudAsync(say.Assistant, say.Text).ConfigureAwait(false);
                return;
            }
            await Service.SayAsync(say.Assistant, say.Text).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Warn($"Asistente: no se ha podido decir «{say.Text}»: {ex.Message}");
        }
    }

    /// <summary>An assistant left the desktop: what was talked with it is forgotten, and it stops talking.</summary>
    public void Left(string id)
    {
        Service.Forget(id);
        Voice.Stop(id);
        States.Forget(id);
    }

    /// <summary>The module's persona, or the personality written for it.</summary>
    private AssistantPersona PersonaOf(string? id)
    {
        var module = AssistantPersona.Module();
        return _personal.Of(null)?.Prompt is { } mine ? module with { Prompt = mine.Trim() } : module;
    }

    /// <summary>A line for K-Desktop's chat.</summary>
    public void Chat(ChatLineMessage line) => _link.Send(line);

    public void State(string? assistant, string state)
    {
        if (state == "thinking") Voice.Warm(assistant);
        // The order from the phone is over: what it says later (a timer, a notice) sounds on the PC again.
        if (state == "idle") Voice.Route(assistant, null);
        States.Talk(assistant, state);
    }

    public Task SpeakAsync(string? assistant, string text, CancellationToken cancellationToken) =>
        SpeakTurnAsync(assistant, Guid.NewGuid().ToString("N")[..12], text, cancellationToken);

    public void SpeakAhead(string? assistant, string turn, string textSoFar) => Voice.Ahead(assistant, turn, textSoFar);

    public void Preface(string? assistant, string turn, string phrase) => Voice.Preface(assistant, turn, phrase);

    public void Replied(RepliedMessage reply) => _link.Send(reply);

    /// <summary>Its voice saying it (K-Desktop shows the text): over when the voice is, or when it is cancelled.</summary>
    public Task SpeakTurnAsync(string? assistant, string turn, string text, CancellationToken cancellationToken) =>
        text.Length == 0 ? Task.CompletedTask : Voice.SayAsync(assistant, turn, text, cancellationToken);

    /// <summary>A long text (D4): its voice reading all of it (K-Desktop shows it).</summary>
    public Task SayWholeAsync(string? assistant, string turn, string shown, string text, CancellationToken cancellationToken) =>
        text.Length == 0 ? Task.CompletedTask : Voice.SayAsync(assistant, turn, text, cancellationToken);

    public Task ReadAloudAsync(string? assistant, string turn, string text, CancellationToken cancellationToken) =>
        Voice.SayAsync(assistant, turn, text, cancellationToken);

    public void Listen(string? assistant, int seconds) => _link.Send(new ListenMessage(seconds, Assistant: assistant));

    public void Dictate(string? assistant) => _link.Send(new DictateMessage(assistant));

}
