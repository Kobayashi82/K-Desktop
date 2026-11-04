using KDesktop.Core.Assistant;
using KDesktop.Core.Remote.Web;
using KDesktop.Core.Voice;
using KDesktop.Views;

namespace KDesktop.Services;

/// <summary>
/// The assistant for the web app (phase 12): the same conversation as Panel → Assistant, and orders from the phone (source
/// <c>phone</c>: its answer is not shown again on the PC's OSD, the phone shows it). The web's protocol still names it by
/// an id (<see cref="Id"/>); whatever id the phone sends, it is this one. UI thread.
/// </summary>
internal sealed class WebAssistants : IWebAssistants
{
    /// <summary>How the phone names it.</summary>
    private const string Id = AssistantTargeting.KDesktop;

    private readonly App _app;

    /// <summary>The phone that sent the last order, where the voice of its answer goes (any thread).</summary>
    private volatile string? _device;

    private WebIcon? _icon;
    private bool _iconMade;

    public WebAssistants(App app)
    {
        _app = app;
        app.AssistantChanged += () => Changed?.Invoke();
        app.AssistantChatChanged += () => Line?.Invoke(Id, app.AssistantChat is { Count: > 0 } chat ? LineOf(chat[^1]) : null);
        app.AssistantSpeech += OnSpeech;
        app.AssistantDid += item =>
        {
            if (DidOf(item) is { } did) Did?.Invoke(Id, did);
        };
    }

    public event Action<string, WebDid>? Did;

    /// <summary>Its last 60 lines of activity, oldest first.</summary>
    public IReadOnlyList<WebDid> Activity(string id) => [.. _app.AssistantActivity.Take(60).Select(DidOf).OfType<WebDid>().Reverse()];

    private static WebDid? DidOf(ActivityItem item) =>
        string.IsNullOrWhiteSpace(item.Entry.Did) ? null : new WebDid(item.Entry.Did.Trim(), item.Entry.Ok, item.Entry.At);

    public event Action<WebSpeech>? Speech;

    private void OnSpeech(Core.Assistant.Pipe.PipeMessage message)
    {
        if (_device is not { } device) return;
        if (message is Core.Assistant.Pipe.SpeechAudioMessage piece)
        {
            byte[] pcm;
            try { pcm = Convert.FromBase64String(piece.Pcm); }
            catch (FormatException) { return; }
            Speech?.Invoke(new WebSpeech(device, Id, piece.Turn, piece.Index, piece.Rate, pcm));
        }
        else if (message is Core.Assistant.Pipe.SpeechEndMessage over)
        {
            Speech?.Invoke(new WebSpeech(device, Id, over.Turn, 0, 0, null, End: true, Stopped: over.Stopped));
        }
    }

    /// <summary>The next order comes from <paramref name="device"/>: where its answer sounds.</summary>
    private void FromPhone(string? device, string? speak)
    {
        _app.PhoneSpeak = device is null ? null : speak;
        if (device is not null && speak is not null) _device = device;
    }

    public event Action? Changed;

    public event Action<string, WebChatLine?>? Line;

    public bool Enabled => _app.Assistant is not null;

    public IReadOnlyList<WebAssistantInfo> List() =>
        _app.AssistantActive ? [new WebAssistantInfo(Id, App.AssistantName, _app.IsAssistantThinking(), Icon())] : [];

    public IReadOnlyList<WebChatLine> Chat(string id) => _app.AssistantChat.Select(LineOf).ToList();

    public string? Send(string id, string text, string? device = null, string? speak = null, IReadOnlyList<string>? files = null)
    {
        if (!Enabled || !_app.AssistantActive) return "notActive";
        FromPhone(device, speak);
        return _app.SendToAssistant(text, "phone", files) ? null : "notRunning";
    }

    public void Stop(string id)
    {
        if (Enabled) _app.CancelAssistant();
    }

    public Task<RemoteVoiceResult> VoiceAsync(string id, float[] samples, string? device = null, string? speak = null)
    {
        var to = _app.Dispatcher.Invoke(() => Enabled && _app.AssistantActive ? _app.AddresseeFor() : null);
        if (to is not null) FromPhone(device, speak);
        return to is null
            ? Task.FromResult(new RemoteVoiceResult("", Core.Localization.Loc.T("assistantChat.nobody"), Core.Engine.OsdKind.Warning))
            : _app.Voice.RunRemoteAsync(samples, to);
    }

    private static WebChatLine LineOf(ChatItem item) => new(item.Role, item.Turn, item.Text, item.Final, item.At, item.Written,
        item.Images.Count > 0 ? [.. item.Images.Select(KeyOf)] : null, item.Files.Count > 0 ? item.Files : null);

    /// <summary>A picture's key for the phone: the path is never sent.</summary>
    private static string KeyOf(string path) =>
        Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path.ToLowerInvariant())))[..20];

    /// <summary>Only a picture that is in the conversation, by its key.</summary>
    public string? Image(string id, string key) =>
        Enabled && key.Length > 0 ? _app.AssistantChat.SelectMany(i => i.Images).FirstOrDefault(p => KeyOf(p) == key) : null;

    private WebIcon? Icon()
    {
        if (_iconMade) return _icon;
        _iconMade = true;
        return _icon = WebHost.Png(AssistantLook.SystemIcon);
    }
}
