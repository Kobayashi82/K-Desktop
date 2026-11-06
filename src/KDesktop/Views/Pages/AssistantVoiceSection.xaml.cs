using KDesktop.Core.Speech;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KDesktop.Core.Assistant.Voice;
using KDesktop.Core.Localization;
using KDesktop.Core.Voice;

namespace KDesktop.Views.Pages;

/// <summary>
/// Options → Assistant → Voz: the language the assistant speaks in, who says it aloud (nobody, Paradee, Kokoro or Piper:
/// those that speak the language), its model (downloaded or deleted here; Kokoro and Piper need espeak-ng for some
/// languages, Paradee always), its voice, the test, the speed and the volume. An engine that cannot speak now (not
/// downloaded) does not speak: the panel says so. What really speaks comes from the assistant process (<c>voiceState</c>).
/// </summary>
public partial class AssistantVoiceSection : UserControl
{
    private sealed record Option(string Value, string Name)
    {
        public override string ToString() => Name;
    }

    private readonly App _app = App.Current;
    private bool _filling;

    public AssistantVoiceSection()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _app.AssistantVoiceChanged += Refresh;
            _app.AssistantChanged += Refresh;
            _app.AskAssistantVoice("state");
            Refresh();
        };
        Unloaded += (_, _) =>
        {
            _app.AssistantVoiceChanged -= Refresh;
            _app.AssistantChanged -= Refresh;
        };
        IsVisibleChanged += (_, _) => Refresh();
    }

    private bool _refreshQueued;

    /// <summary>
    /// Fills the page again, once for however many changes came meanwhile and only while it shows: a download says how it
    /// goes ten times a second.
    /// </summary>
    private void Refresh()
    {
        if (_refreshQueued) return;
        _refreshQueued = true;
        Dispatcher.BeginInvoke(() =>
        {
            _refreshQueued = false;
            if (IsVisible) Fill();
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private string Engine => _app.Config.Settings.AssistantVoiceEngine;

    private void Fill()
    {
        _filling = true;
        var language = _app.AssistantLanguage;
        var languageName = CultureInfo.GetCultureInfo(language).NativeName;

        List<Option> languages = [.. Loc.Available().Select(l => new Option(l.Code, l.Name))];
        LanguageBox.ItemsSource = languages;
        LanguageBox.SelectedItem = languages.FirstOrDefault(o => o.Value == language) ?? languages[0];

        // The engines that speak the language; the one chosen stays even if it does not (it says so).
        List<Option> engines = [new("off", Loc.T("assistantVoice.engineOff"))];
        if (ParadeeModels.Supports(language) || Engine == "paradee") engines.Add(new("paradee", EngineName("paradee", ParadeeModels.Supports(language))));
        if (KokoroModels.Supports(language) || Engine == "kokoro") engines.Add(new("kokoro", EngineName("kokoro", KokoroModels.Supports(language))));
        if (PiperModels.Supports(language) || Engine == "piper") engines.Add(new("piper", EngineName("piper", PiperModels.Supports(language))));
        EngineBox.ItemsSource = engines;
        EngineBox.SelectedItem = engines.FirstOrDefault(e => e.Value == Engine) ?? engines[0];

        var speaks = Engine != "off";
        SpeakingPanel.Visibility = speaks ? Visibility.Visible : Visibility.Collapsed;
        if (speaks)
        {
            FillModel(language, languageName);
            FillVoices(language);
        }
        ShowState(languageName);

        var running = _app.Assistant is { IsRunning: true };
        // «Probar» only when the voice chosen can speak now (downloaded and of the language); «Parar» whenever it runs.
        TestButton.IsEnabled = running && Engine != "off" && _app.AssistantVoice?.Engine == Engine;
        StopButton.IsEnabled = running;
        // Empty or still the sentence it had (another language): the one for now.
        if (TestBox.Text.Length == 0 || TestBox.Text == _testDefault)
            TestBox.Text = _testDefault = App.TestSentence(language, App.AssistantName);
        _filling = false;
    }

    /// <summary>The test sentence last put in the box (it is replaced while the user has not written another).</summary>
    private string? _testDefault;

    /// <summary>«Paradee (ligera, solo inglés)»…, with «no habla este idioma» for the one chosen that does not.</summary>
    private static string EngineName(string engine, bool speaksLanguage)
    {
        var name = Loc.T("assistantVoice.engine" + char.ToUpperInvariant(engine[0]) + engine[1..]);
        return speaksLanguage ? name : Loc.T("assistantVoice.engineWrongLanguage", name);
    }

    /// <summary>The download of the engine chosen.</summary>
    private ModelDownloader? Download => Engine switch
    {
        "paradee" => _app.ParadeeDownload,
        "kokoro" => _app.KokoroDownload,
        "piper" => _app.PiperDownload,
        _ => null,
    };

    /// <summary>What it still needs to download, and what it has on disk (bytes).</summary>
    private (long Missing, long Size) ModelState(string language) => Engine switch
    {
        "paradee" => (ParadeeModels.Missing(), ParadeeModels.InstalledSize()),
        "kokoro" => (KokoroModels.Supports(language) ? KokoroModels.Missing(language, _app.KokoroVoice) : 0, KokoroModels.InstalledSize()),
        "piper" => (_app.PiperMissing ? PiperModels.Missing(_app.PiperVoice) : 0, PiperModels.InstalledSize()),
        _ => (0, 0),
    };

    /// <summary>Its model: downloaded (and how much it takes), downloading, or what is still missing; with «Descargar» or «Borrar».</summary>
    private void FillModel(string language, string languageName)
    {
        var download = Download!;
        var (missing, size) = ModelState(language);
        ModelText.Text = download.IsDownloading ? Loc.T("assistantVoice.downloading", Mb(download.Done), Mb(download.Total))
            : missing == 0 ? Loc.T("assistantVoice.downloadedSize", Mb(size))
            : Loc.T("assistantVoice.modelMissing", Mb(missing));
        EspeakText.Text = Engine switch
        {
            "kokoro" when KokoroModels.NeedsEspeak(language) && !EspeakFiles.Installed => Loc.T("assistantVoice.espeakNote", languageName),
            "piper" or "paradee" when !EspeakFiles.Installed => Loc.T("assistantVoice.espeakAlways"),
            _ => string.Empty,
        };
        EspeakText.Visibility = EspeakText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        DownloadButton.Content = Loc.T("assistantVoice.download", Mb(missing));
        DownloadButton.Visibility = !download.IsDownloading && missing > 0 ? Visibility.Visible : Visibility.Collapsed;
        CancelButton.Visibility = download.IsDownloading ? Visibility.Visible : Visibility.Collapsed;
        DeleteButton.Visibility = !download.IsDownloading && size > 0 ? Visibility.Visible : Visibility.Collapsed;
        DeleteButton.Margin = new Thickness(DownloadButton.Visibility == Visibility.Visible ? 8 : 0, 0, 0, 0);
        DownloadBar.Visibility = download.IsDownloading ? Visibility.Visible : Visibility.Collapsed;
        DownloadBar.Value = download.Total > 0 ? download.Done / (double)download.Total : 0;
    }

    /// <summary>The voices of the engine for the language (and, for a Piper voice of several, who speaks).</summary>
    private void FillVoices(string language)
    {
        List<Option> voices;
        string? chosen;
        SpeakerRow.Visibility = Visibility.Collapsed;
        switch (Engine)
        {
            case "paradee":
                voices = [.. ParadeeModels.Voices.Select(v => new Option(v, VoiceTitle(v, ParadeeModels.Language)))];
                chosen = _app.ParadeeVoice;
                break;
            case "kokoro":
                var installed = KokoroModels.InstalledVoices(language);
                voices = [.. KokoroModels.Voices(language).Select(v => new Option(v, KokoroModels.IsInFolders(v) ? Loc.T("assistantVoice.voiceOwn", VoiceTitle(v))
                    : installed.Contains(v) ? VoiceTitle(v) : Loc.T("assistantVoice.voiceMissing", VoiceTitle(v))))];
                chosen = KokoroModels.Parts(_app.KokoroVoice) is [var first, ..] ? first.Name : KokoroModels.DefaultVoice(language);
                break;
            default:
                var spec = _app.PiperVoice;
                voices = [.. PiperModels.Voices(language).Where(v => Shown(v, spec)).Select(v => new Option(v.Key, PiperOption(v)))];
                chosen = PiperModels.KeyOf(spec);
                var speakers = PiperModels.Find(spec)?.Speakers ?? [];
                SpeakerRow.Visibility = speakers.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                List<Option> who = [.. speakers.Select(name => new Option(name, SpeakerName(name, alone: true)))];
                SpeakerBox.ItemsSource = who;
                SpeakerBox.SelectedItem = who.FirstOrDefault(o => o.Value == PiperModels.SpeakerOf(spec)) ?? who.FirstOrDefault();
                break;
        }
        VoiceBox.ItemsSource = voices;
        VoiceBox.SelectedItem = voices.FirstOrDefault(v => v.Value == chosen) ?? voices.FirstOrDefault();
    }

    /// <summary>Whether it speaks now, and with which voice; when it cannot, why (and that it does not speak).</summary>
    private void ShowState(string languageName)
    {
        var speaking = _app.AssistantVoice?.Engine;
        string text;
        if (Engine == "off") text = Loc.T("assistantVoice.stateOff");
        else if (_app.Assistant is not { IsRunning: true }) text = Loc.T("assistantVoice.stateUnknown");
        else if (speaking == Engine) text = Engine switch
        {
            "paradee" => Loc.T("assistantVoice.stateParadee", VoiceTitle(_app.ParadeeVoice, ParadeeModels.Language)),
            "kokoro" => Loc.T("assistantVoice.stateKokoro", VoiceTitle(_app.KokoroVoice)),
            _ => Loc.T("assistantVoice.statePiper", PiperTitle(_app.PiperVoice)),
        };
        else if (!SpeaksLanguage(Engine, _app.AssistantLanguage)) text = Loc.T("assistantVoice.stateWrongLanguage", languageName);
        else text = Loc.T("assistantVoice.stateNotDownloaded");
        StateText.Text = text;
        var silent = Engine != "off" && _app.Assistant is { IsRunning: true } && speaking != Engine;
        StateIcon.Symbol = silent ? Wpf.Ui.Controls.SymbolRegular.Warning24 : Wpf.Ui.Controls.SymbolRegular.PersonVoice24;
        StateIcon.SetResourceReference(ForegroundProperty, silent ? "Kd.Warning" : "Kd.AccentText");
    }

    private static bool SpeaksLanguage(string engine, string language) => engine switch
    {
        "paradee" => ParadeeModels.Supports(language),
        "kokoro" => KokoroModels.Supports(language),
        "piper" => PiperModels.Supports(language),
        _ => false,
    };

    /// <summary>
    /// The voices offered: not the low quality ones (they sound bad), unless it is the one in use or one of the user's.
    /// </summary>
    internal static bool Shown(PiperVoice voice, string? inUse) =>
        voice.Quality is not ("low" or "x_low") || voice.Key == PiperModels.KeyOf(inUse) || PiperModels.IsInFolders(voice.Key);

    /// <summary>
    /// «Davefx (España, calidad media)», «sin descargar» when it is not on disk and «tuya» when it is in one of the user's
    /// folders (a country or a quality K-Desktop has no name for is said as it comes).
    /// </summary>
    internal static string PiperOption(PiperVoice voice)
    {
        static string Named(string key, string code) => Loc.T(key) is var text && text != key ? text : code;
        var region = Named("assistantVoice.region." + voice.Region, voice.Region);
        var quality = Named("assistantVoice.quality." + voice.Quality, voice.Quality);
        // What it takes only matters while it is not downloaded.
        if (PiperModels.IsInFolders(voice.Key)) return Loc.T("assistantVoice.voiceOwn", Loc.T("assistantVoice.piperTitleShort", voice.Name, region, quality));
        return PiperModels.IsDownloaded(voice.Key) ? Loc.T("assistantVoice.piperTitleShort", voice.Name, region, quality)
            : Loc.T("assistantVoice.voiceMissing", Loc.T("assistantVoice.piperTitle", voice.Name, region, quality, Mb(voice.Size)));
    }

    /// <summary>«Sharvard (mujer)» for a voice and one of its speakers; «Davefx» for a voice of one.</summary>
    internal static string PiperTitle(string spec)
    {
        if (PiperModels.Find(spec) is not { } voice) return spec;
        return PiperModels.SpeakerOf(spec) is { } speaker ? $"{voice.Name} ({SpeakerName(speaker)})" : voice.Name;
    }

    /// <summary>
    /// A speaker of a Piper voice: «M»/«F» as man/woman (as in «Dora (mujer)»; with <paramref name="alone"/>, «Mujer»), the
    /// rest as they come, capitalised («Angry», «Jessica»).
    /// </summary>
    internal static string SpeakerName(string speaker, bool alone = false)
    {
        var name = speaker switch
        {
            "M" => Loc.T("assistantVoice.male"),
            "F" => Loc.T("assistantVoice.female"),
            _ => speaker,
        };
        return alone || name == speaker ? char.ToUpper(name[0], Loc.Instance.Culture) + name[1..] : name;
    }

    /// <summary>«ef_dora» → «Dora (mujer)»; a mix → «Dora + Alex» (for English, also British or American).</summary>
    internal static string VoiceTitle(string spec, string? language = null)
    {
        var names = KokoroModels.Names(spec);
        if (names.Count != 1) return string.Join(" + ", names.Select(KokoroModels.DisplayName));
        var voice = names[0];
        var who = Loc.T(KokoroModels.IsFemale(voice) ? "assistantVoice.female" : "assistantVoice.male");
        if ((language ?? App.Current.KokoroLanguage) == "en") who += ", " + Loc.T(KokoroModels.IsBritish(voice) ? "assistantVoice.british" : "assistantVoice.american");
        return $"{KokoroModels.DisplayName(voice)} ({who})";
    }

    private static string Mb(long bytes) => (bytes / 1048576.0).ToString("0", Loc.Instance.Culture);

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        // A new language: the assistant process starts again with it.
        if (_filling || LanguageBox.SelectedItem is not Option option || option.Value == _app.AssistantLanguage) return;
        _app.Config.Settings.AssistantLanguage = option.Value;
        Refresh();
    }

    private void OnEngineChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_filling || EngineBox.SelectedItem is not Option option || option.Value == Engine) return;
        _app.Config.Settings.AssistantVoiceEngine = option.Value;
        Refresh();
    }

    /// <summary>Another voice of the engine (for Piper, another speaker of it: a new voice starts with its first one).</summary>
    private void OnVoiceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_filling || VoiceBox.SelectedItem is not Option voice) return;
        switch (Engine)
        {
            case "paradee":
                if (voice.Value != _app.ParadeeVoice) _app.Config.Settings.AssistantVoiceParadee = voice.Value;
                break;
            case "kokoro":
                if (voice.Value != _app.KokoroVoice) Dispatcher.BeginInvoke(() => _app.ChooseKokoroVoice(voice.Value));
                break;
            case "piper":
                var speakers = PiperModels.Find(voice.Value)?.Speakers ?? [];
                var speaker = ReferenceEquals(sender, SpeakerBox) && SpeakerBox.SelectedItem is Option chosen ? chosen.Value
                    : speakers.Count > 0 && PiperModels.KeyOf(_app.PiperVoice) == voice.Value ? PiperModels.SpeakerOf(_app.PiperVoice) : null;
                var spec = PiperModels.Spec(voice.Value, speaker);
                if (spec != _app.PiperVoice) Dispatcher.BeginInvoke(() => _app.ChoosePiperVoice(spec));
                break;
        }
        Refresh();
    }

    private void OnDownload(object sender, RoutedEventArgs e)
    {
        Download?.Start();
        Refresh();
    }

    private void OnCancelDownload(object sender, RoutedEventArgs e) => Download?.Cancel();

    private async void OnDelete(object sender, RoutedEventArgs e)
    {
        DeleteButton.IsEnabled = false;
        try
        {
            switch (Engine)
            {
                case "paradee": await _app.DeleteParadeeAsync(); break;
                case "kokoro": await _app.DeleteKokoroAsync(); break;
                case "piper": await _app.DeletePiperAsync(onlyUnused: false); break;
            }
        }
        finally { DeleteButton.IsEnabled = true; }
        Refresh();
    }

    private void OnTest(object sender, RoutedEventArgs e) => _app.TestAssistantVoice(TestBox.Text);

    private void OnStopTest(object sender, RoutedEventArgs e) => _app.StopAssistantVoiceTest();

    private void OnTestKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        _app.TestAssistantVoice(TestBox.Text);
    }
}
