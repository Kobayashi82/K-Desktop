using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using KDesktop.Core;
using KDesktop.Core.Assistant;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Localization;
using KDesktop.Core.Voice;
using KDesktop.Native;
using KDesktop.Views;
using KDesktop.Views.Assistant;

namespace KDesktop;

/// <summary>One line of a conversation with an assistant (Panel → Assistant → chat).</summary>
public sealed partial class ChatItem(string role, string turn, DateTime at) : ObservableObject
{
    /// <summary><c>user</c> or <c>assistant</c>.</summary>
    public string Role { get; } = role;

    public string Turn { get; } = turn;

    public DateTime At { get; } = at;

    public bool IsUser => Role == "user";

    [ObservableProperty] private string _text = string.Empty;

    /// <summary>A long answer's whole text in Markdown (stage 14.2; null: none): <see cref="Text"/> is its summary.</summary>
    [ObservableProperty] private string? _written;

    /// <summary>False while the answer is still being written.</summary>
    [ObservableProperty] private bool _final;

    /// <summary>Its pictures (full paths): the ones given with the order, or the ones of the answer. Empty: none.</summary>
    [ObservableProperty] private IReadOnlyList<string> _images = [];

    /// <summary>The names of the other files given with an order (from the phone, 5.0.455). Empty: none.</summary>
    public IReadOnlyList<string> Files { get; set; } = [];

    public override string ToString() => Text;
}

/// <summary>
/// The inputs of the assistant (stage 3.6): the chat of Panel → Assistant, the box to write to it (a hotkey, «Asistente:
/// preguntar» without text) and «Asistente: preguntar». All of them send the same <c>heard</c> as the voice; the answer
/// comes back as <c>chat</c> lines, kept here and in <c>Assistant\chats.json</c>, so they are there after a restart. An
/// answer to something not written in the panel's chat comes as K-Desktop's OSD too. With the module off nothing is sent.
/// Everything here runs on the UI thread.
/// </summary>
public partial class App
{
    /// <summary>Lines of the conversation kept.</summary>
    private const int KeptChat = 100;

    private List<ChatItem>? _chat;

    /// <summary>Where the last order came from (<c>panel</c>, <c>bubble</c>, <c>command</c>, <c>voice</c>…).</summary>
    private string? _chatSource;
    private AssistantWriteWindow? _writeWindow;

    /// <summary>The conversation changed.</summary>
    public event Action? AssistantChatChanged;

    /// <summary>The lines of the conversation with the assistant, oldest first.</summary>
    public IReadOnlyList<ChatItem> AssistantChat => Chat();

    private static string ChatsFile => Path.Combine(AppPaths.DataDir, "Assistant", "chats.json");

    private static readonly JsonSerializerOptions ChatsJson = new(JsonSerializerDefaults.Web);

    private sealed record SavedChatLine(string Role, string Turn, DateTime At, string Text, string? Written, IReadOnlyList<string>? Images = null,
        IReadOnlyList<string>? Files = null);

    /// <summary>The names of the files (not pictures) given with the last order: its line in the chat gets them.</summary>
    private IReadOnlyList<string>? _givenFiles;

    /// <summary>The conversation of before (once, the first time it is asked for).</summary>
    private List<ChatItem> Chat()
    {
        if (_chat is not null) return _chat;
        _chat = [];
        try
        {
            if (!File.Exists(ChatsFile)) return _chat;
            using var document = JsonDocument.Parse(File.ReadAllText(ChatsFile));
            // Until 5.0.484 one conversation per assistant id: K-Desktop's is the one kept.
            var root = document.RootElement;
            var lines = root.ValueKind == JsonValueKind.Array ? root
                : root.ValueKind == JsonValueKind.Object && (root.TryGetProperty(AssistantTargeting.KDesktop, out var own) || root.TryGetProperty(string.Empty, out own)) ? own
                : default;
            if (lines.ValueKind != JsonValueKind.Array) return _chat;
            var saved = lines.Deserialize<List<SavedChatLine>>(ChatsJson) ?? [];
            _chat = [.. saved.TakeLast(KeptChat).Select(l => new ChatItem(l.Role, l.Turn, l.At) { Text = l.Text, Written = l.Written, Final = true, Images = l.Images ?? [], Files = l.Files ?? [] })];
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Asistente: no se ha podido leer la conversación: {ex.Message}");
        }
        return _chat;
    }

    /// <summary>Written when a line is complete (not while an answer is being written): small, and not often.</summary>
    private void SaveChat()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ChatsFile)!);
            var lines = Chat().Where(l => l.Final || l.IsUser)
                .Select(l => new SavedChatLine(l.Role, l.Turn, l.At, l.Text, l.Written, l.Images.Count > 0 ? l.Images : null, l.Files.Count > 0 ? l.Files : null)).ToList();
            File.WriteAllText(ChatsFile, JsonSerializer.Serialize(lines, ChatsJson));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Asistente: no se ha podido guardar la conversación: {ex.Message}");
        }
    }

    /// <summary>A line of the conversation: a new one, or more of the answer being written (same turn).</summary>
    private void OnAssistantChat(ChatLineMessage line)
    {
        var chat = Chat();
        var item = chat.LastOrDefault(c => c.Turn == line.Turn && c.Role == line.Role);
        if (item is null)
        {
            item = new ChatItem(line.Role, line.Turn, DateTime.Now);
            if (line.Role == "user" && _givenFiles is { } given)
            {
                item.Files = given;
                _givenFiles = null;
            }
            chat.Add(item);
            if (chat.Count > KeptChat) chat.RemoveRange(0, chat.Count - KeptChat);
        }
        item.Text = line.Text;
        item.Written = line.Written;
        item.Final = line.Final;
        if (line.Images is { Count: > 0 } images) item.Images = images;
        if (line.Role == "assistant") OnLongAnswer(line);
        // Said aloud: heard back through the microphone it is not an order (stage 5.7).
        if (line.Role == "assistant") Voice.OwnVoices.Said(line.Turn, line.Text, DateTime.Now);
        AssistantChatChanged?.Invoke();
        if (line.Final || line.Role == "user") SaveChat();
        if (line is { Role: "assistant", Final: true }) ShowUnseenAnswer(line.Text);
    }

    /// <summary>
    /// An answer: K-Desktop shows it on the OSD, unless it was asked in the panel's chat, where it is already seen. As long
    /// as it takes to read it.
    /// </summary>
    private void ShowUnseenAnswer(string text)
    {
        if (text.Length == 0) return;
        // In the panel's chat it is already seen; asked from the phone, the phone shows it.
        if (_chatSource is "panel" or "phone" or ReplySource) return;
        var seconds = Math.Clamp(2 + text.Length * 0.06, 4, 15);
        Ui.ShowOsd($"{AssistantName}: {text}", Core.Engine.OsdKind.Info, TimeSpan.FromSeconds(seconds));
    }

    /// <summary>Whether the assistant is working on an answer now.</summary>
    public bool IsAssistantThinking() =>
        AssistantStatus is { State: "thinking" or "thinkingHard" or "loadingBrain" or "noBrain" or "speaking" or "busy" or "awaitingConfirmation" };

    /// <summary>
    /// Sends an order to the assistant, as if said to it: <paramref name="source"/> <c>panel</c>, <c>bubble</c>,
    /// <c>command</c>, <c>voice</c>… False (and an OSD) when it cannot answer now.
    /// </summary>
    /// <param name="files">Files given with it (from the phone, Telegram…); <paramref name="act"/>: what to do with them without the AI.</param>
    /// <param name="permit">An order the assistant programmed (source <c>scheduled</c>): what was approved for it then.</param>
    /// <param name="reply">«Asistente: preguntar» with an answer (D1): answered quietly, and it comes back as <c>replied</c> with this id.</param>
    /// <param name="origin">An order from another channel (telegram, phase 4.1): who wrote it and what they may use.</param>
    public bool SendToAssistant(string text, string source, IReadOnlyList<string>? files = null, string? act = null, ScheduledPermit? permit = null,
        string? reply = null, HeardOrigin? origin = null)
    {
        text = text.Trim();
        if (text.Length == 0) return false;
        if (_assistant is null)
        {
            Ui.ShowOsd(Loc.T("assistantExtra.moduleOff"), Core.Engine.OsdKind.Warning);
            return false;
        }
        if (Config.Settings.AssistantDisabled)
        {
            Ui.ShowOsd(Loc.T("assistantState.disabled", AssistantName), Core.Engine.OsdKind.Warning);
            return false;
        }
        // The process starting (K-Desktop just started, the module just switched on, it fell and comes back): the order
        // waits for it instead of being lost («Asistente: preguntar» at startup).
        if (_assistant.State is AssistantProcessState.Starting or AssistantProcessState.Restarting)
        {
            _pendingOrders.RemoveAll(o => DateTime.UtcNow - o.At > PendingOrderTime);
            _pendingOrders.Add(new PendingOrder(text, source, DateTime.UtcNow, files, act, permit, reply, Origin: origin));
            Log.Info($"Asistente: orden por {source} en espera de que esté listo");
            return true;
        }
        // The pictures show in its line by themselves; the other files, by their names.
        var others = files?.Where(f => !Core.Assistant.ChatImages.IsPicture(f)).Select(Path.GetFileName).OfType<string>().ToList();
        _givenFiles = others is { Count: > 0 } ? others : null;
        var heard = new HeardMessage(text, source, files is { Count: > 0 } ? files : null, act,
            permit?.Key, permit is null ? null : [.. permit.Tools.Order(StringComparer.Ordinal)], reply,
            source == "phone" ? PhoneSpeak : null, origin);
        if (!_assistant.IsRunning || !_assistant.Send(heard))
        {
            Ui.ShowOsd(Loc.T("assistantChat.notRunning"), Core.Engine.OsdKind.Warning);
            return false;
        }
        // Answered quietly: neither its sheet nor the OSD show it (what the command does with it does).
        _chatSource = reply is null ? source : ReplySource;
        Log.Info($"Asistente: orden por {source}");
        return true;
    }

    /// <summary>How long an order waits for the process (it starts in ~1 s).</summary>
    private static readonly TimeSpan PendingOrderTime = TimeSpan.FromSeconds(30);

    private sealed record PendingOrder(string Text, string Source, DateTime At, IReadOnlyList<string>? Files = null, string? Act = null,
        ScheduledPermit? Permit = null, string? Reply = null, HeardOrigin? Origin = null);

    private readonly List<PendingOrder> _pendingOrders = [];

    /// <summary>The orders that waited for the process go now, in order (<paramref name="ok"/> false: they are dropped).</summary>
    private void SendPendingOrders(bool ok = true)
    {
        if (_pendingOrders.Count == 0) return;
        var waiting = _pendingOrders.ToList();
        _pendingOrders.Clear();
        foreach (var order in waiting)
        {
            if (!ok || DateTime.UtcNow - order.At > PendingOrderTime)
            {
                Log.Info($"Asistente: la orden por {order.Source} no se manda ({(ok ? "llegó tarde" : "no está")})");
                if (order.Reply is { } dropped) EndReply(dropped, null);
                continue;
            }
            if (!SendToAssistant(order.Text, order.Source, order.Files, order.Act, order.Permit, order.Reply, order.Origin) && order.Reply is { } failed) EndReply(failed, null);
        }
    }

    /// <summary>Stops what the assistant is answering (the chat's stop button, Escape…).</summary>
    public void CancelAssistant() => _assistant?.Send(new CancelMessage("panel"));

    /// <summary>Forgets the conversation (the chat's clear button).</summary>
    public void ClearAssistantChat()
    {
        Chat().Clear();
        SaveChat();
        AssistantChatChanged?.Invoke();
    }

    /// <summary>«Asistente: preguntar»: the order to the assistant; without text, the box to write it.</summary>
    private void AskAssistantFromCommand(string text)
    {
        if (!CanCommandAssistant()) return;
        if (text.Trim().Length == 0) ShowAssistantWriteBox(null, order => SendToAssistant(order, "bubble"));
        else SendToAssistant(text, "command");
    }

    /// <summary>Whether an action of a command may go to the assistant: the module on. Otherwise it is not run, and the OSD says why.</summary>
    private bool CanCommandAssistant()
    {
        var why = _assistant is null ? Loc.T("assistantExtra.moduleOff")
            : Config.Settings.AssistantDisabled ? Loc.T("assistantState.disabled", AssistantName)
            : null;
        if (why is null) return true;
        Log.Info($"Asistente: acción que no se ejecuta: {why}");
        Ui.ShowOsd(why, Core.Engine.OsdKind.Warning);
        return false;
    }

    /// <summary>The longest text «Asistente: decir» sends (what is selected may be a whole book; a message has 1 MB at most).</summary>
    private const int SayChars = 100_000;

    /// <summary>
    /// «Asistente: decir»: the assistant says it, with its voice and in its chat (the OSD shows it: the chat line that comes
    /// back); a long one (D4, the selection), read whole with its reading sheet.
    /// </summary>
    private void SayFromCommand(string text)
    {
        text = text.Trim();
        if (text.Length == 0 || !CanCommandAssistant()) return;
        if (text.Length > SayChars)
        {
            Log.Info($"Asistente: «decir» con {text.Length} letras: se dicen las {SayChars} primeras");
            text = text[..SayChars];
        }
        _chatSource = "command";
        if (!_assistant!.IsRunning || !_assistant.Send(new SayMessage(text)))
            Ui.ShowOsd(text, Core.Engine.OsdKind.Info, TimeSpan.FromSeconds(Math.Clamp(2 + text.Length * 0.06, 4, 15)));
    }

    /// <summary>
    /// The box to write to the assistant, above <paramref name="at"/> (screen pixels) or at the bottom of the monitor with the
    /// mouse.
    /// </summary>
    /// <param name="send">What is done with what is written (null: sent to it as usual); <paramref name="closed"/>, when it closes.</param>
    internal void ShowAssistantWriteBox(UiNative.POINT? at, Action<string>? send = null, Action? closed = null)
    {
        _writeWindow?.Leave();
        var window = new AssistantWriteWindow(Loc.T("assistantWrite.placeholder", AssistantName), AssistantLook.SystemIcon,
            send ?? (text => SendToAssistant(text, "bubble")), at);
        window.Closed += (_, _) =>
        {
            if (_writeWindow == window) _writeWindow = null;
            closed?.Invoke();
        };
        _writeWindow = window;
        window.Show();
    }
}
