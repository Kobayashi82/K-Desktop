using KDesktop.Core;
using KDesktop.Core.Assistant;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Localization;
using KDesktop.Services;

namespace KDesktop;

/// <summary>
/// The assistant module from K-Desktop's side. Off (the default) there is nothing: no pipe, no process, no thread.
/// On, an <see cref="AssistantSupervisor"/> runs the assistant process and keeps it alive. There is one assistant,
/// K-Desktop (<see cref="AssistantTargeting.KDesktop"/>), without a body: it is active while the module is on.
/// </summary>
public partial class App
{
    private AssistantSupervisor? _assistant;

    private (string? Language, bool Dark) _assistantLook;

    /// <summary>Answers the process's <c>embed</c> with the voice's EmbeddingGemma (stage 3.5).</summary>
    private AssistantMeaning? _assistantMeaning;

    /// <summary>The supervisor while the module is on (null when off).</summary>
    public AssistantSupervisor? Assistant => _assistant;

    /// <summary>Raised (UI thread) when the module is turned on or off, its process changes state, or its settings change.</summary>
    public event Action? AssistantChanged;

    /// <summary>The voice of an answer for the phone that asked (<see cref="SpeechAudioMessage"/>, <see cref="SpeechEndMessage"/>; any thread).</summary>
    internal event Action<PipeMessage>? AssistantSpeech;

    /// <summary>
    /// Where the answers to the orders from the phone sound (<see cref="HeardMessage.Speak"/>): set by the web
    /// app just before it sends the order (written or said).
    /// </summary>
    internal volatile string? PhoneSpeak;

    /// <summary>Starts or stops the module after a settings change (and at start-up).</summary>
    private void ApplyAssistant()
    {
        var s = Config.Settings;
        // The user's own Piper voices (looked at only when a voice is needed, and again when the folders change).
        Core.Assistant.Voice.PiperModels.UseFolders(s.AssistantPiperFolders);
        Core.Assistant.Voice.KokoroModels.UseFolders(s.AssistantKokoroFolders);
        if (s.AssistantEnabled && _assistant is null)
        {
            var supervisor = new AssistantSupervisor(AssistantWelcome);
            supervisor.StateChanged += state => Dispatcher.BeginInvoke(() =>
            {
                if (state != AssistantProcessState.Running)
                {
                    AssistantConnectedAt = null;
                    AssistantStatus = null;
                    ForgetAssistantBrain();
                    ForgetAssistantMemory();
                    ForgetAssistantNotes();
                    ForgetAssistantKnowledge();
                    ForgetAssistantTools();
                    ForgetAssistantBench();
                    ForgetAssistantVoice();
                    AbandonAssistantQuestions();
                    ForgetReplies();
                    // A process that fell cannot ask to let the keys go.
                    if (_assistant == supervisor) ResetAssistantInput();
                }
                AssistantChanged?.Invoke();
            });
            supervisor.Connected += () => OnAssistantConnected(supervisor);
            supervisor.Received += message =>
            {
                // Vectors of meaning take a moment and need no window: on the pool.
                if (message is EmbedMessage embed)
                {
                    _assistantMeaning ??= new AssistantMeaning(Voice.Semantic.Embedder);
                    var meaning = _assistantMeaning;
                    _ = Task.Run(() => supervisor.Send(meaning.Answer(embed)));
                    return;
                }
                if (OnAssistantCommandRequest(supervisor, message)) return;
                // The voice of an answer for the phone: straight to the web server, without the UI thread (or a voice note for Telegram).
                if (message is SpeechAudioMessage or SpeechEndMessage)
                {
                    if (!OnTelegramVoice(message)) AssistantSpeech?.Invoke(message);
                    return;
                }
                Dispatcher.BeginInvoke(() => OnAssistantMessage(message));
            };
            _assistant = supervisor;
            _assistantLook = (AssistantLanguage, ThemeService.IsDark);
            Log.Info("Asistente: módulo activado");
            supervisor.Start();
            UpdateAssistantInput();
            AssistantChanged?.Invoke();
            Dispatcher.BeginInvoke(() => _ = OfferVoiceDownloadAsync());
        }
        else if (!s.AssistantEnabled && _assistant is { } running)
        {
            _assistant = null;
            AssistantStatus = null;
            AssistantConnectedAt = null;
            _pendingOrders.Clear();
            ForgetReplies();
            ForgetAssistantBrain();
            ForgetAssistantMemory();
            ForgetAssistantNotes();
            ForgetAssistantKnowledge();
            ForgetAssistantTools();
            ForgetAssistantBench();
            ForgetAssistantVoice();
            AbandonAssistantQuestions();
            CloseReadingSheets();
            Log.Info("Asistente: módulo desactivado");
            ResetAssistantInput();
            _ = running.DisposeAsync().AsTask();
            AssistantChanged?.Invoke();
        }
        else if (_assistant is { } current && _assistantLook != (AssistantLanguage, ThemeService.IsDark))
        {
            // Language and theme reach the assistant in its welcome: a new process takes them.
            _assistantLook = (AssistantLanguage, ThemeService.IsDark);
            current.Restart();
        }
        if (_assistant is { IsRunning: true })
        {
            SendAssistantGeneral();
            SendAssistantBrainConfig();
            SendAssistantToolsConfig();
            SendAssistantVoiceConfig();
            SendAssistantPersonalConfig();
        }
    }

    /// <summary>
    /// The language the assistant speaks in: the one of its voice (Options → Assistant → Voz), or K-Desktop's. The assistant
    /// process runs in it (its answers, its voice), whatever the user speaks in.
    /// </summary>
    public string AssistantLanguage =>
        Config.Settings.AssistantLanguage is { Length: > 0 } chosen && Loc.Available().Any(l => l.Code == chosen) ? chosen : Loc.Instance.Language;

    private WelcomeMessage AssistantWelcome()
    {
        var brain = AssistantBrainConfig();
        _assistantBrainSent = brain.ToJsonString();
        var tools = AssistantToolsConfig();
        _assistantToolsSent = tools.ToJsonString();
        var voice = AssistantVoiceConfig();
        _assistantVoiceSent = voice.ToJsonString();
        return new(AssistantLanguage, ThemeService.IsDark ? "dark" : "light", Config.Settings.Paused,
            new() { ["general"] = AssistantGeneral(), ["brain"] = brain, ["tools"] = tools, ["voice"] = voice, ["personal"] = AssistantPersonalWelcome() });
    }

    /// <summary>A new assistant process said hello (pool thread): what waited for it goes now.</summary>
    private void OnAssistantConnected(AssistantSupervisor supervisor)
    {
        Dispatcher.BeginInvoke(() =>
        {
            AssistantConnectedAt = DateTime.Now;
            AssistantStatus = null;
            ResetAssistantInput();
            SendPendingOrders();
            if (Config.Settings.AssistantDisabled) FreeDisabledModels();
            // Which voice speaks: it was forgotten when the process went (a new language restarts it).
            AskAssistantVoice("state");
        });
    }

    /// <summary>A message from the assistant process (UI thread).</summary>
    private void OnAssistantMessage(PipeMessage message)
    {
        switch (message)
        {
            case StatusMessage status:
                AssistantStatus = status;
                if (status.LastError is { Length: > 0 } error) SetAssistantError(error);
                AssistantChanged?.Invoke();
                break;
            case NotifyMessage notify:
                Ui.ShowOsd(notify.Title.Length > 0 ? $"{notify.Title}: {notify.Text}" : notify.Text, Core.Engine.OsdKind.Info, TimeSpan.FromSeconds(5));
                break;
            case ListenMessage listen:
                OnAssistantListen(listen);
                break;
            case DictateMessage:
                OnAssistantDictate();
                break;
            case RepliedMessage replied:
                OnAssistantReplied(replied);
                break;
            case ChatLineMessage line:
                OnAssistantChat(line);
                break;
            case MemoryStateMessage memory:
                OnAssistantMemory(memory);
                break;
            case NotesStateMessage notes:
                OnAssistantNotes(notes);
                break;
            case KnowledgeStateMessage knowledge:
                OnAssistantKnowledge(knowledge);
                break;
            case KnowledgeFilesMessage files:
                AssistantKnowledgeFiles?.Invoke(files);
                break;
            case KnowledgeFoundMessage found:
                AssistantKnowledgeFound?.Invoke(found);
                break;
            case ToolsStateMessage tools:
                OnAssistantTools(tools);
                break;
            case ToolTestMessage test:
                OnAssistantToolTest(test);
                break;
            case BenchStateMessage bench:
                OnAssistantBench(bench);
                break;
            case BrainStateMessage brain:
                OnAssistantBrainState(brain);
                break;
            case VoiceStateMessage voiceState:
                OnAssistantVoiceState(voiceState);
                break;
            case AskMessage ask:
                OnAssistantAsk(ask);
                break;
            case LogMessage log:
                OnAssistantLog(log);
                break;
        }
    }

    // ── what Panel → Assistant shows ─────────────────────────────────────

    /// <summary>The last status of the assistant process itself (null until it sends one).</summary>
    public StatusMessage? AssistantStatus { get; private set; }

    /// <summary>When the process connected the last time (null while it is not running).</summary>
    public DateTime? AssistantConnectedAt { get; private set; }

    /// <summary>The last thing that went wrong with the module, and when.</summary>
    public (string Text, DateTime At)? AssistantError { get; private set; }

    private void SetAssistantError(string text) => AssistantError = (text, DateTime.Now);

    /// <summary>The name of the assistant.</summary>
    public static string AssistantName => Loc.T("assistant.persona.name");

    /// <summary>The assistant listens and answers now: the module is on and it is not disabled.</summary>
    public bool AssistantActive => Config.Settings.AssistantActive;

    /// <summary>
    /// Disables the assistant (Panel → Assistant) without turning the module off, or enables it again: disabled, it neither
    /// listens nor answers, what it was saying stops, and its models (the brain's and the voice's) leave the memory and the
    /// graphics card; they load again when it is enabled and talked to.
    /// </summary>
    public void SetAssistantDisabled(bool disabled)
    {
        if (Config.Settings.AssistantDisabled == disabled) return;
        Config.Settings.AssistantDisabled = disabled;
        Log.Info(disabled ? "Asistente: deshabilitado (el módulo sigue activo; se liberan el cerebro y la voz)" : "Asistente: habilitado");
        if (disabled)
        {
            CancelAssistant();
            FreeDisabledModels();
        }
        RebuildIndex();
        AssistantChanged?.Invoke();
    }

    /// <summary>The key to talk to the assistant (5.0.113), or empty.</summary>
    public string AssistantTalkHotkey => Config.Settings.AssistantTalkHotkey ?? string.Empty;

    /// <summary>
    /// Gives the assistant its key to talk (empty: none). Refused, with who has it, when a command for every program or
    /// K-Desktop itself already answers it.
    /// </summary>
    public IReadOnlyList<string> SetTalkHotkey(string hotkey)
    {
        var key = Core.Input.Hotkey.Normalize(hotkey);
        if (key.Length > 0 && Config.HotkeyUsers(key, exceptAssistant: true) is { Count: > 0 } users) return users;
        Config.Settings.AssistantTalkHotkey = key.Length > 0 ? key : null;
        Log.Info($"Asistente: tecla para hablarle: {(key.Length > 0 ? key : "ninguna")}");
        AssistantChanged?.Invoke();
        return [];
    }

    /// <summary>Gives the assistant its wake word (taken from K-Desktop's commands), or none.</summary>
    public void SetAssistantWakeWord(string? wakeWordId)
    {
        Config.Settings.AssistantWakeWord = wakeWordId;
        // A word has one owner (5.0.109): given to an assistant, it no longer calls K-Desktop's commands.
        if (wakeWordId is not null && Config.Settings.KDesktopWakeWords?.Contains(wakeWordId) == true)
            Config.Settings.KDesktopWakeWords = [.. Config.Settings.KDesktopWakeWords.Where(id => id != wakeWordId)];
        Log.Info($"Asistente: palabra de activación: {wakeWordId ?? "ninguna"}");
        AssistantChanged?.Invoke();
    }

    /// <summary>
    /// The tray's «Assistant» submenu, only while the module is on: freeing the brain and the way to the panel.
    /// </summary>
    private void FillAssistantTrayMenu(System.Windows.Controls.MenuItem menu)
    {
        menu.Items.Clear();
        menu.Visibility = _assistant is null ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;
        if (_assistant is null) return;
        // The models out of the graphics card (before a game, say); only when there is something in it
        var freeBrain = new System.Windows.Controls.MenuItem { Header = Loc.T("assistantMenu.freeBrain"), IsEnabled = AssistantBrainInMemory };
        freeBrain.Click += (_, _) => FreeAssistantBrain();
        menu.Items.Add(freeBrain);
        var panel = new System.Windows.Controls.MenuItem { Header = Loc.T("assistantMenu.panel") };
        panel.Click += (_, _) => ShowMainWindow(w => w.Navigate("assistant"));
        menu.Items.Add(panel);
    }

    /// <summary>Disabled: the brain's models and the voice leave the memory and the graphics card (quietly, no OSD).</summary>
    private void FreeDisabledModels()
    {
        if (_assistant is not { IsRunning: true }) return;
        if (!AssistantBrainOff) AskAssistantBrain("unload");
        AskAssistantVoice("unload");
    }

    /// <summary>Closes the assistant process and starts a new one (Panel → Assistant).</summary>
    public void RestartAssistantProcess()
    {
        if (_assistant is not { } supervisor) return;
        Log.Info("Asistente: reinicio pedido desde el panel");
        supervisor.Restart();
    }

    /// <summary>Closes the assistant process with its goodbye (on exit).</summary>
    private void StopAssistant()
    {
        if (_assistant is not { } running) return;
        _assistant = null;
        try { Task.Run(() => running.DisposeAsync().AsTask()).Wait(TimeSpan.FromSeconds(4)); }
        catch (Exception ex) { Log.Error("Asistente: error al cerrarlo", ex); }
    }
}
