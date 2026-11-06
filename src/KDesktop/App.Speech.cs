using KDesktop.Core.Localization;
using KDesktop.Core.Speech;
using KDesktop.Core.Voice;

namespace KDesktop;

/// <summary>
/// K-Desktop's own voice (5.1.0, Options › Voz para hablar): the download of Paradee (its model and config and, the first
/// time, espeak-ng, which comes packed and is unpacked here), deleting it and the test.
/// </summary>
public partial class App
{
    private ModelDownloader? _speechDownload;

    /// <summary>Raised (UI thread) when the download of the voice moves or its files change.</summary>
    public event Action? SpeechChanged;

    /// <summary>The download of Paradee.</summary>
    public ModelDownloader SpeechDownload
    {
        get
        {
            if (_speechDownload is not null) return _speechDownload;
            var download = new ModelDownloader(ParadeeModels.Files, "Paradee");
            download.Changed += () =>
            {
                if (!download.IsDownloading && download.Error is null) EspeakFiles.Unpack();
                Dispatcher.BeginInvoke(() =>
                {
                    if (!download.IsDownloading)
                    {
                        if (download.Error is { } error) Ui.ShowOsd(Loc.T("speech.downloadError", error), Core.Engine.OsdKind.Warning, TimeSpan.FromSeconds(6));
                        else if (ParadeeModels.Missing() == 0) Ui.ShowOsd(Loc.T("speech.downloaded"), Core.Engine.OsdKind.Success);
                        _main?.UpdateStatus();
                    }
                    SpeechChanged?.Invoke();
                });
            };
            _speechDownload = download;
            return download;
        }
    }

    private bool _speechOn = true;

    /// <summary>The voice to speak switched off: what it was saying stops and Paradee and espeak-ng leave memory now.</summary>
    private void ApplySpeech(bool on)
    {
        if (_speechOn && !on) Speaker.Shared.Release();
        _speechOn = on;
    }

    /// <summary>Removes Paradee and espeak-ng (let go from memory first).</summary>
    public async Task DeleteSpeechAsync()
    {
        SpeechDownload.Cancel();
        Speaker.Shared.Release();
        await Task.Run(() =>
        {
            ParadeeModels.Delete();
            EspeakFiles.DeleteIfUnused();
        });
        SpeechChanged?.Invoke();
        _main?.UpdateStatus();
    }

    /// <summary>Says the test text with the settings of now (one test at a time: a new one cuts the last).</summary>
    public void TestSpeech(string text)
    {
        if (text.Trim().Length == 0) return;
        Speaker.Shared.Stop();
        _ = Speaker.Shared.SayAsync(text, Core.Engine.CommandEngine.SpeakOptionsFor(Config.Settings));
    }
}
