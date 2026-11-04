using System.Text.Json.Nodes;
using System.Windows.Threading;
using KDesktop.Assistant.Brain;
using KDesktop.Assistant.Host.Engine;
using KDesktop.Assistant.Host.Pipe;
using KDesktop.Assistant.Host.Runtime;
using KDesktop.Core;
using KDesktop.Core.Assistant.Brain;
using KDesktop.Core.Assistant.Pipe;

namespace KDesktop.Assistant.Host;

/// <summary>
/// Everything one run of the assistant process owns: the UI thread, the engine thread its modules post to, and the link
/// with K-Desktop.
/// </summary>
internal sealed class AssistantSession : IDisposable
{
    private int _shuttingDown;

    public AssistantSession(AssistantOptions options, Dispatcher ui)
    {
        Options = options;
        Ui = ui;
        // Launched by K-Desktop: its pipe.
        if (options.Pipe is { } pipe) Link = new KDesktopLink(pipe, optional: false);
        Runtime = new AssistantRuntime(Engine, Link);
        if (Link is null) return;
        // The brain answers Options → Assistant → Brain.
        Brain = new BrainService(World.VideoMemory.Gigabytes);
        Commands = new ModuleCommands(Link);
        Tools = new ModuleTools(Link, Commands, new ModuleSight(), new ModelVision(Brain), new ModelWriter(Brain),
            new ModuleBrowser(Path.Combine(AppPaths.DataDir, "Assistant", "Browser")));
        Voice = new ModuleVoice(Runtime, Personal) { Send = message => Link.Send(message) };
        Talk = new ModuleTalk(Link, Engine, Runtime, Brain, Tools, Commands, Voice, Personal);
        Bench = new ModuleBench(Link, Brain, Tools, Talk.Chooser, Commands);
        Games = new ModuleGames(Brain, Talk.Service);
        // Reading the user's documents waits for games, pauses and answers (stage 19).
        Tools.Builtin.Knowledge.WaitReason = new KnowledgePace(Talk).WaitReason;
    }

    /// <summary>A game on the whole screen frees the graphics card (stage 12; null without K-Desktop).</summary>
    public ModuleGames? Games { get; }

    /// <summary>The user's K-Desktop commands (null without K-Desktop).</summary>
    public ModuleCommands? Commands { get; }

    /// <summary>Options → Brain → Test the model (null without K-Desktop).</summary>
    public ModuleBench? Bench { get; }

    /// <summary>What the assistant has of its own: its personality.</summary>
    public ModulePersonal Personal { get; } = new();

    /// <summary>Their voice (null without K-Desktop).</summary>
    public ModuleVoice? Voice { get; }

    /// <summary>Talking with the assistants: orders, answers and the chat (null without K-Desktop).</summary>
    public ModuleTalk? Talk { get; }

    /// <summary>The tools of all the assistants of the process (null without K-Desktop).</summary>
    public ModuleTools? Tools { get; }

    /// <summary>The AI of all the assistants of the process (null without K-Desktop).</summary>
    public BrainService? Brain { get; }

    public AssistantOptions Options { get; }

    public Dispatcher Ui { get; }

    public EngineLoop Engine { get; } = new();

    public KDesktopLink? Link { get; }

    public AssistantRuntime Runtime { get; }

    public int ExitCode { get; private set; }

    public void Start()
    {
        Engine.Started += OnEngineStarted;
        Engine.Stopping += Runtime.Dispose;
        Engine.Tick = AssistantRuntime.Tick;
        Engine.Schedule = AssistantRuntime.NextTick;
        Engine.Start();

        if (Link is { } link)
        {
            if (Brain is { } brain) brain.Changed += state => link.Send(state);
            link.Connected += welcome =>
            {
                link.Send(new StatusMessage("idle"));
                if (Talk is { } talk) talk.Paused = welcome.Paused;
                if (welcome.Config?["general"] is JsonObject general) ApplyGeneral(general);
                Brain?.Configure(BrainConfig.FromJson(welcome.Config?["brain"] as JsonObject));
                Tools?.Configure(welcome.Config?["tools"] as JsonObject);
                Personal.Configure(welcome.Config?["personal"] as JsonObject);
                Voice?.Configure(welcome.Config?["voice"] as JsonObject);
                // Which voice speaks now, unasked: K-Desktop may still have the one of the process before (another language).
                if (Voice is { } voice) link.Send(voice.State());
                Tools?.Start();
                if (Talk is { } ready) _ = ready.WarmAsync();
            };
            // The brain's requests do not wait for the engine.
            link.Received += message =>
            {
                switch (message)
                {
                    case BrainMessage request when Brain is { } brain:
                        _ = brain.HandleAsync(request);
                        return;
                    case ConfigMessage { Section: "brain" } config when Brain is { } brain:
                        brain.Configure(BrainConfig.FromJson(config.Value as JsonObject));
                        return;
                    case ConfigMessage { Section: "personal" } config:
                        Personal.Configure(config.Value as JsonObject);
                        return;
                    case ConfigMessage { Section: "voice" } config when Voice is { } voice:
                        voice.Configure(config.Value as JsonObject);
                        link.Send(voice.State());
                        return;
                    case VoiceMessage { Op: "unload" } when Voice is { } voice:
                        voice.Speech.Release();
                        return;
                    case VoiceMessage { Op: "state" } when Voice is { } voice:
                        link.Send(voice.State());
                        return;
                    case VoiceMessage { Op: "test", Text: { Length: > 0 } text } when Voice is { } voice:
                        voice.Test(text, (turn, said, stop) => voice.SayAsync(turn, said, stop));
                        return;
                    case VoiceMessage { Op: "stop" } when Voice is { } voice:
                        voice.StopTest();
                        return;
                    case VoiceMessage { Op: "render", Turn: { Length: > 0 } turn } render when Voice is { } voice:
                        voice.Render(turn, render.Text ?? string.Empty);
                        return;
                    case ConfigMessage { Section: "tools" } config when Tools is { } tools:
                        tools.Configure(config.Value as JsonObject);
                        return;
                    case AnswerMessage answer when Tools is { } tools:
                        tools.OnAnswer(answer);
                        return;
                    case UndoMessage undo when Tools is { } tools:
                        _ = tools.UndoAsync(undo);
                        return;
                    case MemoryMessage memory when Tools is { } tools:
                        tools.OnMemory(memory);
                        return;
                    case NotesMessage notes when Tools is { } tools:
                        tools.OnNotes(notes);
                        return;
                    case KnowledgeMessage knowledge when Tools is { } tools:
                        _ = tools.OnKnowledgeAsync(knowledge);
                        return;
                    case ToolsMessage request when Tools is { } tools:
                        _ = tools.OnToolsAsync(request);
                        return;
                    case BenchMessage bench when Bench is { } module:
                        module.OnBench(bench);
                        return;
                    case MatchedMessage matched when Commands is { } commands:
                        commands.OnMatched(matched);
                        return;
                    case TextDoneMessage done when Commands is { } commands:
                        commands.OnTextDone(done);
                        return;
                    case TranscribedMessage transcribed when Commands is { } commands:
                        commands.OnTranscribed(transcribed);
                        return;
                    case EndMessage end when Commands is { } commands:
                        commands.OnEnd(end);
                        return;
                    case DescribedMessage described when Commands is { } commands:
                        commands.OnDescribed(described);
                        return;
                    case PhraseDoneMessage phraseDone when Commands is { } commands:
                        commands.OnPhraseDone(phraseDone);
                        return;
                    case ScheduleDoneMessage scheduleDone when Commands is { } commands:
                        commands.OnScheduleDone(scheduleDone);
                        return;
                    case LogFoundMessage logFound when Commands is { } commands:
                        commands.OnLogFound(logFound);
                        return;
                    case UsageDoneMessage usageDone when Commands is { } commands:
                        commands.OnUsageDone(usageDone);
                        return;
                    case DiagnosedMessage diagnosed when Commands is { } commands:
                        commands.OnDiagnosed(diagnosed);
                        return;
                    case PhoneSentMessage phoneSent when Commands is { } commands:
                        commands.OnPhoneSent(phoneSent);
                        return;
                    case MailDoneMessage mailDone when Commands is { } commands:
                        commands.OnMailDone(mailDone);
                        return;
                    case TelegramDoneMessage telegramDone when Commands is { } commands:
                        commands.OnTelegramDone(telegramDone);
                        return;
                    case CalendarDoneMessage calendarDone when Commands is { } commands:
                        commands.OnCalendarDone(calendarDone);
                        return;
                    case MadeEventMessage madeEvent when Commands is { } commands:
                        commands.OnMadeEvent(madeEvent);
                        return;
                    case HeardMessage heard when Talk is { } talk:
                        talk.OnHeard(heard);
                        return;
                    case ListeningMessage listening when Talk is { } talk:
                        talk.OnListening(listening);
                        return;
                    case CancelMessage cancel when Talk is { } talk:
                        talk.OnCancel(cancel);
                        return;
                    case SayMessage say when Talk is { } talk:
                        talk.OnSay(say);
                        return;
                    case EmbeddedMessage embedded when Talk is { } talk:
                        talk.Meaning.OnEmbedded(embedded);
                        return;
                    case ErrorMessage error when Talk is { } talk && talk.Meaning.OnError(error):
                        return;
                    case PauseMessage pause when Talk is { } talk:
                        Log.Info(pause.Paused ? "Asistente: K-Desktop en pausa" : "Asistente: K-Desktop reanudado");
                        talk.Paused = pause.Paused;
                        return;
                    case ConfigMessage { Section: "general", Value: JsonObject general }:
                        ApplyGeneral(general);
                        return;
                    case ErrorMessage error:
                        Log.Warn($"Asistente: K-Desktop responde con un error ({error.Code}: {error.Message})");
                        return;
                }
            };
            link.Ended += reason => Shutdown(reason);
            link.Start();
        }
    }

    private void OnEngineStarted() => Log.Info("Asistente: motor en marcha");

    /// <summary>The module's settings of Options → Assistant that the process uses (the sound).</summary>
    private void ApplyGeneral(JsonObject general)
    {
        var sound = general["sound"] is JsonValue on && on.TryGetValue<bool>(out var b) ? b : true;
        var volume = general["volume"] is JsonValue v && v.TryGetValue<double>(out var d) ? d : 1;
        Runtime.Audio.Apply(sound, volume);
    }

    /// <summary>
    /// Closes the process: the engine stops and the UI thread ends. Any thread but the engine's; only the first call counts.
    /// </summary>
    public void Shutdown(string reason, int exitCode = 0)
    {
        if (Interlocked.Exchange(ref _shuttingDown, 1) != 0) return;
        Log.Info($"Asistente: cerrando ({reason})");
        ExitCode = exitCode;
        Engine.Stop(TimeSpan.FromSeconds(3));
        Ui.BeginInvokeShutdown(DispatcherPriority.Normal);
    }

    public void Dispose()
    {
        Shutdown("fin");
        if (Link is { } link)
        {
            // Not on the UI thread's context: it has already stopped.
            try { Task.Run(async () => await link.DisposeAsync()).Wait(TimeSpan.FromSeconds(2)); } catch { /* closing anyway */ }
        }
        Voice?.Dispose();
        Tools?.Dispose();
        Brain?.Dispose();
        Engine.Dispose();
    }
}
