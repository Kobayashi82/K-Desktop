using System.Runtime.InteropServices;
using KDesktop.Core.Engine;
using KDesktop.Core.Localization;
using KDesktop.Core.Model;
using KDesktop.Core.Speech;
using KDesktop.Core.Storage;
using KDesktop.Core.Voice;
using NAudio.Wave;

namespace KDesktop.Core.Tests;

/// <summary>
/// K-Desktop's own voice (5.1.0): «Decir en voz alta» with Paradee, the text in sentences, and the old «Asistente: decir»
/// read as the new action. Paradee and Parakeet are the real ones, hard-linked into the tests' data folder; without them
/// there is nothing to try out loud.
/// </summary>
public partial class SpeechTests
{
    private static readonly string RealModels = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "K-Desktop 5", "Models");

    [Fact]
    public async Task SwitchedOffItSaysSoInsteadOfSpeaking()
    {
        var store = new ConfigStore();
        store.Config.Settings.SpeechEnabled = false;
        var ui = new FakeUi();
        var engine = new CommandEngine(store, ui);
        var command = new Command { Name = "aviso" };
        command.Actions.Add(new SayAction { Text = "Hello." });
        store.Config.Commands.Add(command);

        await engine.RunAsync(command, TriggerSource.Manual);

        var (text, kind) = Assert.Single(ui.Osd);
        Assert.Equal(Loc.T("osd.sayOff"), text);
        Assert.Equal(OsdKind.Warning, kind);
    }

    [Fact]
    public void AConfigFromBeforeTheSwitchKeepsTheVoiceOn() =>
        Assert.True(Json.Deserialize<AppConfig>("""{ "settings": { "speechVolume": 80 } }""")!.Settings.SpeechEnabled);

    [Fact]
    public void TheTextGoesInSentencesThatCanBeSaid()
    {
        Assert.Equal(["Hello there.", "It costs 3.5 euros!", "Done?!"], Speaker.Sentences("Hello there. It costs 3.5 euros! Done?! 🎉"));
        Assert.Equal(["First line", "Second line"], Speaker.Sentences("First line\nSecond line"));
        Assert.Empty(Speaker.Sentences("  🎉 ✓ "));
    }

    [Fact]
    public void TheSoundStartsAtTheVoiceAndFollowsTheVolume()
    {
        var audio = new float[ParadeeVoice.SampleRate];
        for (var i = ParadeeVoice.SampleRate / 2; i < audio.Length; i++) audio[i] = 0.25f * MathF.Sin(i / 10f);
        var loud = Speaker.Shape(audio, 100);
        var soft = Speaker.Shape(audio, 50);
        // The silence before goes, but for a little.
        Assert.InRange(loud.Length, audio.Length / 2, audio.Length / 2 + ParadeeVoice.SampleRate / 10);
        Assert.True(Math.Abs((int)soft.Max()) < Math.Abs((int)loud.Max()));
        Assert.Empty(Speaker.Shape(new float[100], 100));
    }

    [Fact]
    public void AnOldAssistantSayIsReadAsSayOutLoud()
    {
        const string json = """
            { "commands": [ { "name": "Aviso", "actions": [ { "type": "assistantSay", "text": "Backup done." }, { "type": "showMessage", "text": "Hola" } ] } ] }
            """;
        var config = Json.Deserialize<AppConfig>(LegacyJson.Clean(json))!;
        var actions = config.Commands.Single().Actions;
        Assert.Equal("Backup done.", Assert.IsType<SayAction>(actions[0]).Text);
        Assert.IsType<ShowMessageAction>(actions[1]);
        // Nothing to change: the same text.
        Assert.Equal("""{"a":1}""", LegacyJson.Clean("""{"a":1}"""));
        Assert.Equal("not json", LegacyJson.Clean("not json"));
    }

    [Fact]
    public async Task ParadeeSaysWhatItIsGiven()
    {
        if (!LinkModels()) return;
        Assert.True(ParadeeVoice.Available);
        using var voice = new ParadeeVoice();
        var audio = await voice.SayAsync("Good morning. The backup has finished.", "am_puck", 1, CancellationToken.None);
        Assert.InRange(audio.Length / (double)ParadeeVoice.SampleRate, 1.0, 8.0);
        voice.Release();

        // Parakeet hears it.
        if (!VoiceModels.Ready) return;
        var dir = Directory.CreateTempSubdirectory("kd-speech-").FullName;
        try
        {
            var wav = Path.Combine(dir, "said.wav");
            var samples = Speaker.Shape(audio, 100);
            using (var writer = new WaveFileWriter(wav, new WaveFormat(ParadeeVoice.SampleRate, 16, 1)))
            {
                var silence = new byte[ParadeeVoice.SampleRate];
                writer.Write(silence, 0, silence.Length);
                var bytes = new byte[samples.Length * 2];
                Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
                writer.Write(bytes, 0, bytes.Length);
                writer.Write(silence, 0, silence.Length);
            }
            using var speech = new SpeechToText();
            var text = await AudioTranscriber.TranscribeAsync(speech, wav, CancellationToken.None);
            Assert.Contains("backup", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("finished", text, StringComparison.OrdinalIgnoreCase);
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>Links the real Paradee, espeak-ng and Parakeet into the tests' folder; false without Paradee.</summary>
    private static bool LinkModels()
    {
        var folders = new[] { ParadeeModels.Root, EspeakFiles.Folder };
        foreach (var folder in folders)
        {
            var real = Path.Combine(RealModels, Path.GetRelativePath(AppPaths.ModelsDir, folder));
            if (!Directory.Exists(real)) return false;
            foreach (var file in Directory.EnumerateFiles(real, "*", SearchOption.AllDirectories))
                Link(Path.Combine(folder, Path.GetRelativePath(real, file)), file);
        }
        foreach (var file in new[] { VoiceModels.VadFile, VoiceModels.ParakeetEncoder, VoiceModels.ParakeetDecoder, VoiceModels.ParakeetJoiner, VoiceModels.ParakeetTokens })
        {
            var real = Path.Combine(RealModels, Path.GetRelativePath(AppPaths.ModelsDir, file));
            if (File.Exists(real)) Link(file, real);
        }
        return ParadeeModels.Installed;
    }

    private static void Link(string link, string existing)
    {
        if (File.Exists(link)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        if (!CreateHardLink(link, existing, IntPtr.Zero)) File.Copy(existing, link);
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateHardLinkW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateHardLink(string link, string existing, IntPtr security);
}
