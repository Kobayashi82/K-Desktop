using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KDesktop.Core.Localization;
using KDesktop.Core.Speech;

namespace KDesktop.Views.Pages;

/// <summary>
/// Options → Voz para hablar (5.1.0): Paradee, downloaded or deleted here (it needs espeak-ng, which comes with it), its
/// four voices, the test, the speed, the volume and how far the rest is turned down while it speaks.
/// </summary>
public partial class SpeechSection : UserControl
{
    private sealed record Option<T>(T Value, string Name)
    {
        public override string ToString() => Name;
    }

    private static readonly int[] DuckPercents = [0, 10, 20, 35, 50, 80];

    private readonly App _app = App.Current;

    public SpeechSection()
    {
        InitializeComponent();
        VoiceBox.ItemsSource = Voices();
        DuckBox.ItemsSource = DuckPercents.Select(p => new Option<int>(p, $"{p} %")).ToList();
        Loaded += (_, _) =>
        {
            _app.SpeechChanged += Refresh;
            if (TestBox.Text.Length == 0) TestBox.Text = Loc.T("speech.testText");
            Refresh();
        };
        Unloaded += (_, _) => _app.SpeechChanged -= Refresh;
        IsVisibleChanged += (_, _) => Refresh();
    }

    /// <summary>The four voices: «Heart (woman, American)»…; with <paramref name="withDefault"/>, first «the one of Options» (empty).</summary>
    private static List<Option<string>> Voices(bool withDefault = false)
    {
        List<Option<string>> voices = [.. ParadeeModels.Voices.Select(v => new Option<string>(v, VoiceName(v)))];
        if (withDefault) voices.Insert(0, new(string.Empty, Loc.T("speech.voiceDefault")));
        return voices;
    }

    /// <summary>The voices for the editor of «Decir en voz alta» (the first one: the one of Options).</summary>
    public static System.Collections.IEnumerable ActionVoices => Voices(withDefault: true);

    /// <summary>«Heart (mujer, americana)»: its name from the key of the voice.</summary>
    internal static string VoiceName(string voice) => Loc.T("speech.voice." + voice);

    private bool _refreshQueued;

    /// <summary>Fills the page again, once for however many changes came (a download says how it goes ten times a second).</summary>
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

    private void Fill()
    {
        var download = _app.SpeechDownload;
        var missing = ParadeeModels.Missing();
        var size = ParadeeModels.InstalledSize() + EspeakFiles.Size();
        ModelText.Text = download.IsDownloading ? Loc.T("speech.downloading", Mb(download.Done), Mb(download.Total))
            : missing == 0 ? Loc.T("speech.downloadedSize", Mb(size))
            : Loc.T("speech.modelMissing", Mb(missing));
        DownloadButton.Content = Loc.T("speech.download", Mb(missing));
        DownloadButton.Visibility = !download.IsDownloading && missing > 0 ? Visibility.Visible : Visibility.Collapsed;
        CancelButton.Visibility = download.IsDownloading ? Visibility.Visible : Visibility.Collapsed;
        DeleteButton.Visibility = !download.IsDownloading && ParadeeModels.InstalledSize() > 0 ? Visibility.Visible : Visibility.Collapsed;
        DeleteButton.Margin = new Thickness(DownloadButton.Visibility == Visibility.Visible ? 8 : 0, 0, 0, 0);
        DownloadBar.Visibility = download.IsDownloading ? Visibility.Visible : Visibility.Collapsed;
        DownloadBar.Value = download.Total > 0 ? download.Done / (double)download.Total : 0;
        SpeakingPanel.Visibility = ParadeeVoice.Available ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string Mb(long bytes) => Math.Max(1, Math.Round(bytes / 1048576.0)).ToString("0", Loc.Instance.Culture);

    private void OnDownload(object sender, RoutedEventArgs e)
    {
        _app.SpeechDownload.Start();
        Refresh();
    }

    private void OnCancelDownload(object sender, RoutedEventArgs e) => _app.SpeechDownload.Cancel();

    private async void OnDelete(object sender, RoutedEventArgs e)
    {
        DeleteButton.IsEnabled = false;
        try { await _app.DeleteSpeechAsync(); }
        finally { DeleteButton.IsEnabled = true; }
        Refresh();
    }

    private void OnTest(object sender, RoutedEventArgs e) => _app.TestSpeech(TestBox.Text);

    private void OnStopTest(object sender, RoutedEventArgs e) => Speaker.Shared.Stop();

    private void OnTestKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        _app.TestSpeech(TestBox.Text);
    }
}
