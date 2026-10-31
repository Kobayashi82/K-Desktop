using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using KDesktop.Core.Engine;
using KDesktop.Core.Model;
using KDesktop.Core.Remote.Web;
using KDesktop.Core.Storage;
using KDesktop.Core.Voice;

namespace KDesktop.Core.Tests;

/// <summary>
/// The web API over real HTTP on localhost (the server falls back to it without administrator rights). Power is never
/// real here: the server only gets a recorder as <see cref="WebServer.RunPower"/> (and PowerTools is off in the tests).
/// </summary>
public sealed class WebServerTests : IDisposable
{
    private sealed class Host(CommandEngine engine) : IWebHost
    {
        public CommandEngine Engine { get; } = engine;
        public T Invoke<T>(Func<T> func) => func();
        public WebIcon? Icon(Command? command, QuickMenuItem? item = null, bool light = false) => null;
        public IReadOnlyDictionary<string, long> Runs() => new Dictionary<string, long>();
        public bool VoiceReady => false;
        public Task<RemoteVoiceResult> VoiceAsync(float[] samples) => throw new NotSupportedException();
        public IWebAssistants? Assistants { get; init; }
    }

    /// <summary>An assistant that only records what the phone asks; its voice comes when the test says.</summary>
    private sealed class FakeAssistants : IWebAssistants
    {
        public List<(string Id, string Text, string? Device, string? Speak)> Sent { get; } = [];
        public List<IReadOnlyList<string>?> SentFiles { get; } = [];
        public bool Enabled => true;
        public IReadOnlyList<WebAssistantInfo> List() => [new WebAssistantInfo("kobii", "Kobii", false, null)];
        public IReadOnlyList<WebChatLine> Chat(string id) => [];

        /// <summary>The one picture of Kobii's conversation (key «pic»).</summary>
        public string? Picture { get; set; }

        public string? Image(string id, string key) => id == "kobii" && key == "pic" ? Picture : null;
        public IReadOnlyList<WebDid> Activity(string id) => [new WebDid("Abrió Spotify", true, DateTimeOffset.Now)];
        public string? Send(string id, string text, string? device = null, string? speak = null, IReadOnlyList<string>? files = null)
        {
            Sent.Add((id, text, device, speak));
            SentFiles.Add(files);
            return null;
        }
        public void Stop(string id) { }
        public Task<RemoteVoiceResult> VoiceAsync(string id, float[] samples, string? device = null, string? speak = null) => throw new NotSupportedException();
        public event Action? Changed;
        public event Action<string, WebChatLine?>? Line;
        public event Action<WebSpeech>? Speech;
        public event Action<string, WebDid>? Did;
        public void Say(WebSpeech speech) => Speech?.Invoke(speech);
        public void Quiet()
        {
            Changed?.Invoke();
            Line?.Invoke("kobii", null);
            Did?.Invoke("kobii", new WebDid("", true, DateTimeOffset.Now));
        }
    }

    private readonly CommandEngine _engine;
    private readonly FakeAssistants _assistants = new();
    private readonly WebServer _server;
    private readonly HttpClient _http;
    private readonly List<(PowerMode Mode, string Device)> _power = [];

    public WebServerTests()
    {
        Assert.True(Platform.PowerTools.Disabled);
        _engine = new CommandEngine(new ConfigStore(), new FakeUi());
        _server = new WebServer(new Host(_engine) { Assistants = _assistants }) { NoMediaWatch = true };
        var port = FreePort();
        _server.Start(new WebServerOptions(port, string.Empty));
        Assert.True(_server.IsRunning);
        _http = new HttpClient { BaseAddress = new Uri($"http://localhost:{port}/"), Timeout = TimeSpan.FromSeconds(10) };
        _http.DefaultRequestHeaders.Add("X-KD", "1");
    }

    public void Dispose()
    {
        _http.Dispose();
        _server.Dispose();
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>The fake that stands for switching off: it only writes down what was asked.</summary>
    private void RecordPower() => _server.RunPower = (mode, device) =>
    {
        lock (_power) _power.Add((mode, device));
        return Task.CompletedTask;
    };

    /// <summary>Pairs a device and returns its token.</summary>
    private async Task<string> PairAsync(string name = "Móvil")
    {
        var code = _server.Devices.NewCode().Code;
        using var answer = await _http.PostAsync("api/pair", Json(new { code, name }));
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        return (await ReadAsync(answer)).GetProperty("token").GetString()!;
    }

    private static StringContent Json(object value) => new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage answer) =>
        JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement.Clone();

    private static HttpRequestMessage Request(HttpMethod method, string path, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = body is null ? null : Json(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<HttpStatusCode> PostPowerAsync(string token, string action)
    {
        using var answer = await _http.SendAsync(Request(HttpMethod.Post, "api/power", token, new { action }));
        return answer.StatusCode;
    }

    [Fact]
    public async Task PingAndSessionSayWhichPcAndApiThisIs()
    {
        var ping = await ReadAsync(await _http.GetAsync("api/ping"));
        Assert.Equal(WebServer.ApiVersion, ping.GetProperty("api").GetInt32());
        var pc = ping.GetProperty("pc").GetString();
        Assert.False(string.IsNullOrEmpty(pc));

        var token = await PairAsync();
        var session = await ReadAsync(await _http.SendAsync(Request(HttpMethod.Get, "api/session", token)));
        Assert.Equal(pc, session.GetProperty("pc").GetString());
        Assert.Equal(WebServer.ApiVersion, session.GetProperty("api").GetInt32());
        Assert.False(session.GetProperty("power").GetBoolean());
        Assert.Equal(JsonValueKind.Array, session.GetProperty("wake").GetProperty("adapters").ValueKind);
        // Without «Energía» nothing of «Encender mediante URL» leaves the PC.
        Assert.False(session.GetProperty("wake").TryGetProperty("url", out _));
    }

    [Fact]
    public async Task TheWakeUrlAndItsHeaderOnlyWithPowerOn()
    {
        var token = await PairAsync();
        var settings = _engine.Config.Settings;
        settings.WebWakeUrl = "https://wol.example.com/wol";
        settings.WebWakeBody = "{\"mac\": \"{mac}\"}";
        settings.WebWakeHeaderValue = "Bearer secreto";

        var off = await ReadAsync(await _http.SendAsync(Request(HttpMethod.Get, "api/session", token)));
        Assert.False(off.GetProperty("wake").TryGetProperty("url", out _));

        _server.PowerAllowed = true;
        var on = await ReadAsync(await _http.SendAsync(Request(HttpMethod.Get, "api/session", token)));
        var url = on.GetProperty("wake").GetProperty("url");
        Assert.Equal("https://wol.example.com/wol", url.GetProperty("url").GetString());
        Assert.Equal("POST", url.GetProperty("method").GetString());
        Assert.Equal("Authorization", url.GetProperty("header").GetString());
        Assert.Equal("Bearer secreto", url.GetProperty("value").GetString());
    }

    [Fact]
    public async Task PowerNeedsItsSettingAndAKnownAction()
    {
        RecordPower();
        var token = await PairAsync("Móvil de pruebas");
        Assert.Equal(HttpStatusCode.Forbidden, await PostPowerAsync(token, "lock"));

        _server.PowerAllowed = true;
        Assert.Equal(HttpStatusCode.BadRequest, await PostPowerAsync(token, "explode"));
        Assert.Equal(HttpStatusCode.OK, await PostPowerAsync(token, "lock"));
        await Task.Delay(800);
        lock (_power) Assert.Equal([(PowerMode.Lock, "Móvil de pruebas")], _power);
    }

    [Fact]
    public async Task WithoutTheApplicationNothingIsSwitchedOff()
    {
        // No RunPower (as in every other test): even allowed, the server has nothing to switch off with.
        var token = await PairAsync();
        _server.PowerAllowed = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await PostPowerAsync(token, "lock"));
    }

    [Fact]
    public async Task WakeNeedsAMac()
    {
        var token = await PairAsync();
        using var bad = await _http.SendAsync(Request(HttpMethod.Post, "api/wake", token, new { mac = "no" }));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task AnEventForOneDeviceOnlyReachesIt()
    {
        var first = await PairAsync("Uno");
        var second = await PairAsync("Dos");
        var firstId = _server.Devices.Authenticate(first, null)!.Id;

        using var a = await OpenEventsAsync(first);
        using var b = await OpenEventsAsync(second);
        await Task.Delay(200);

        _server.SendTo(firstId, "probe", new { n = 1 });
        Assert.Contains("event: probe", await ReadUntilAsync(a, "probe"));
        Assert.DoesNotContain("probe", await ReadUntilAsync(b, "probe", 800));
    }

    [Fact]
    public async Task TheCatalogSaysHotkeysAppsWhatItDoesAndTheEventsByName()
    {
        var config = _engine.Config;
        var command = new Command { Name = "Probar", Hotkeys = ["CTRL + ALT + K"], Processes = ["Chrome.exe", "chrome"] };
        command.Actions.Add(new ShowMessageAction { Text = "hola", Seconds = 1 });
        command.Actions.Add(new ShowMessageAction { Text = "adiós", Seconds = 1 });
        config.Commands.Add(command);
        config.Events.Add(new EventRule { Name = "Timbre", Trigger = new RemoteCallTrigger() });
        config.Events.Add(new EventRule { Name = "Llegada", Trigger = new RemoteCallTrigger { Name = "casa" } });
        config.Events.Add(new EventRule { Name = "Otra casa", Trigger = new RemoteCallTrigger { Name = "Casa" } });
        config.Events.Add(new EventRule { Name = "Apagado", Enabled = false, Trigger = new RemoteCallTrigger() });
        config.Events.Add(new EventRule { Name = "Al arrancar", Trigger = new AppStartTrigger() });

        var token = await PairAsync();
        var catalog = await ReadAsync(await _http.SendAsync(Request(HttpMethod.Get, "api/catalog", token)));
        var probe = catalog.GetProperty("commands").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "Probar");
        Assert.Equal(["CTRL + ALT + K"], probe.GetProperty("hotkeys").EnumerateArray().Select(h => h.GetString()));
        Assert.Single(probe.GetProperty("apps").EnumerateArray());
        Assert.EndsWith("+1", probe.GetProperty("summary").GetString(), StringComparison.Ordinal);
        // Called by its own name or the trigger's, each name once; not the ones switched off or with another trigger.
        Assert.Equal(["casa", "Timbre"], catalog.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task MediaNeedsAProgramAndAKnownOp()
    {
        // Only what does nothing: what plays on this PC is never touched by the tests.
        var token = await PairAsync();
        var state = await ReadAsync(await _http.SendAsync(Request(HttpMethod.Get, "api/media", token)));
        Assert.Equal(JsonValueKind.Array, state.GetProperty("sessions").ValueKind);
        using var noApp = await _http.SendAsync(Request(HttpMethod.Post, "api/media", token, new { op = "toggle" }));
        Assert.Equal(HttpStatusCode.BadRequest, noApp.StatusCode);
        using var badOp = await _http.SendAsync(Request(HttpMethod.Post, "api/media", token, new { app = "nadie.exe", op = "explode" }));
        Assert.Equal(HttpStatusCode.BadRequest, badOp.StatusCode);
        using var noArt = await _http.SendAsync(Request(HttpMethod.Get, "api/media/art?app=nadie.exe", token));
        Assert.Equal(HttpStatusCode.NotFound, noArt.StatusCode);
    }

    [Fact]
    public async Task TheAnswersVoiceGoesOnlyToThePhoneThatAsked()
    {
        var asker = await PairAsync("Uno");
        var other = await PairAsync("Dos");
        var askerId = _server.Devices.Authenticate(asker, null)!.Id;
        using (var said = await _http.SendAsync(Request(HttpMethod.Post, "api/assistants/say", asker, new { id = "kobii", text = "hola", speak = "phone" })))
            Assert.Equal(HttpStatusCode.OK, said.StatusCode);
        Assert.Equal(("kobii", "hola", askerId, "phone"), _assistants.Sent.Single());
        var chat = await ReadAsync(await _http.SendAsync(Request(HttpMethod.Get, "api/assistants/chat?id=kobii", asker)));
        Assert.Equal("Abrió Spotify", chat.GetProperty("did")[0].GetProperty("text").GetString());

        using var events = await OpenEventsAsync(asker);
        await Task.Delay(200);
        _assistants.Say(new WebSpeech(askerId, "kobii", "t1", 0, 24000, [1, 0, 2, 0]));
        Assert.Contains("event: speech", await ReadUntilAsync(events, "speech"));

        using var wav = await _http.SendAsync(Request(HttpMethod.Get, "api/assistants/audio?turn=t1&n=0", asker));
        Assert.Equal(HttpStatusCode.OK, wav.StatusCode);
        var bytes = await wav.Content.ReadAsByteArrayAsync();
        Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal(24000, BitConverter.ToInt32(bytes, 24));
        Assert.Equal(48, bytes.Length);
        // Another phone, or another piece: nothing.
        using var stranger = await _http.SendAsync(Request(HttpMethod.Get, "api/assistants/audio?turn=t1&n=0", other));
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        using var missing = await _http.SendAsync(Request(HttpMethod.Get, "api/assistants/audio?turn=t1&n=1", asker));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        _assistants.Say(new WebSpeech(askerId, "kobii", "t1", 0, 0, null, End: true, Stopped: true));
        var end = await ReadUntilAsync(events, "\"stopped\"");
        Assert.Contains("event: speechEnd", end);
        Assert.Contains("\"stopped\":true", end);
        // Where the PC hears it: anything else than phone or both is the PC.
        using (await _http.SendAsync(Request(HttpMethod.Post, "api/assistants/say", asker, new { id = "kobii", text = "otra", speak = "loud" }))) { }
        Assert.Null(_assistants.Sent[^1].Speak);

        // A picture of the conversation, by its key; nothing else of the PC.
        var picture = Path.Combine(Path.GetTempPath(), "kd-chat-" + Guid.NewGuid().ToString("N")[..8] + ".png");
        await File.WriteAllBytesAsync(picture, [0x89, 0x50, 0x4E, 0x47]);
        try
        {
            _assistants.Picture = picture;
            using (var image = await _http.SendAsync(Request(HttpMethod.Get, "api/assistants/image?id=kobii&k=pic", asker)))
            {
                Assert.Equal(HttpStatusCode.OK, image.StatusCode);
                Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
                Assert.Equal(4, (await image.Content.ReadAsByteArrayAsync()).Length);
            }
            using (var byPath = await _http.SendAsync(Request(HttpMethod.Get, "api/assistants/image?id=kobii&k=" + Uri.EscapeDataString(picture), asker)))
                Assert.Equal(HttpStatusCode.NotFound, byPath.StatusCode);
        }
        finally
        {
            File.Delete(picture);
        }
    }

    [Fact]
    public async Task FilesForTheChatGoWithTheOrderOnlyFromThePhoneThatSentThem()
    {
        var asker = await PairAsync("Uno");
        var other = await PairAsync("Dos");
        var upload = Request(HttpMethod.Post, "api/assistants/file?name=" + Uri.EscapeDataString("nota de prueba.txt"), asker);
        upload.Content = new ByteArrayContent(Encoding.UTF8.GetBytes("hola"));
        var key = (await ReadAsync(await _http.SendAsync(upload))).GetProperty("file").GetString()!;
        try
        {
            // Without text: the assistant is told to look at it; the file keeps its name on the PC.
            using (var said = await _http.SendAsync(Request(HttpMethod.Post, "api/assistants/say", asker, new { id = "kobii", text = "", files = new[] { key } })))
                Assert.Equal(HttpStatusCode.OK, said.StatusCode);
            var path = Assert.Single(_assistants.SentFiles[^1]!);
            Assert.Equal("nota de prueba.txt", Path.GetFileName(path));
            Assert.Equal("hola", await File.ReadAllTextAsync(path));
            Assert.NotEmpty(_assistants.Sent[^1].Text);
            // Another phone cannot send it, and a made-up key is nothing.
            using (await _http.SendAsync(Request(HttpMethod.Post, "api/assistants/say", other, new { id = "kobii", text = "y esto", files = new[] { key, "nada" } }))) { }
            Assert.Null(_assistants.SentFiles[^1]);
            var noName = Request(HttpMethod.Post, "api/assistants/file", asker);
            noName.Content = new ByteArrayContent([1]);
            using (var answer = await _http.SendAsync(noName)) Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        }
        finally
        {
            if (_assistants.SentFiles.FirstOrDefault(f => f is not null)?[0] is { } file) Directory.Delete(Path.GetDirectoryName(file)!, true);
        }
    }

    [Fact]
    public async Task WhatThePhoneSharesReachesTheClipboardAndNeedsAName()
    {
        // Only the clipboard (allowed in the tests): no file reaches Downloads and no link opens.
        var token = await PairAsync();
        var text = "compartido desde el móvil " + Guid.NewGuid().ToString("N")[..6];
        var copied = await ReadAsync(await _http.SendAsync(Request(HttpMethod.Post, "api/share", token, new { text })));
        Assert.Equal("copied", copied.GetProperty("did").GetString());
        Assert.True(copied.GetProperty("ok").GetBoolean());
        using (var empty = await _http.SendAsync(Request(HttpMethod.Post, "api/share", token, new { text = "  " })))
            Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        var noName = Request(HttpMethod.Post, "api/share/file", token);
        noName.Content = new ByteArrayContent([1, 2, 3]);
        using (var answer = await _http.SendAsync(noName)) Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);

        Assert.Equal("foto.jpg", WebServer.SafeName("../../Windows/foto.jpg"));
        Assert.Equal("foto.jpg", WebServer.SafeName(@"C:\Users\x\foto.jpg"));
        Assert.Equal("a_b.txt", WebServer.SafeName("a:b.txt"));
        Assert.Null(WebServer.SafeName(".."));
        Assert.Null(WebServer.SafeName("  "));
    }

    private async Task<StreamReader> OpenEventsAsync(string token)
    {
        var answer = await _http.SendAsync(Request(HttpMethod.Get, "api/events", token), HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        return new StreamReader(await answer.Content.ReadAsStreamAsync());
    }

    /// <summary>What arrives until <paramref name="text"/> shows up or the time runs out.</summary>
    private static async Task<string> ReadUntilAsync(StreamReader reader, string text, int milliseconds = 3000)
    {
        var seen = new StringBuilder();
        using var cts = new CancellationTokenSource(milliseconds);
        try
        {
            while (!seen.ToString().Contains(text, StringComparison.Ordinal))
            {
                var line = await reader.ReadLineAsync(cts.Token);
                if (line is null) break;
                seen.AppendLine(line);
            }
        }
        catch (OperationCanceledException) { }
        return seen.ToString();
    }
}
