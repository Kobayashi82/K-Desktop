using System.Windows;
using System.Windows.Controls;
using KDesktop.Core.Assistant;
using KDesktop.Core.Engine;
using KDesktop.Core.Localization;
using KDesktop.Core.Voice;

namespace KDesktop.Views.Assistant;

/// <summary>
/// Options → Assistant → how it is called: its wake word (a word has one owner: choosing one of K-Desktop's commands takes
/// it) and its key to talk (refused while a command or K-Desktop answers it).
/// </summary>
public partial class AssistantGeneralView : UserControl
{
    private readonly App _app = App.Current;
    private readonly string _id = AssistantTargeting.KDesktop;
    private bool _filling;
    private string? _capturing;
    /// <summary>The key last refused, with who has it (shown until another one is chosen).</summary>
    private string? _refused;

    public AssistantGeneralView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _app.AssistantChanged += Refresh;
            Refresh();
        };
        Unloaded += (_, _) => _app.AssistantChanged -= Refresh;
    }

    private string WhoName => App.AssistantName(_id);

    /// <summary>What it shows, to make it again only when that changes (a list made again closes when it is open).</summary>
    private string? _shown;

    private string Shown()
    {
        var s = _app.Config.Settings;
        return string.Join('|', string.Join(',', _app.Voice.WakeWords.Words.Select(w => $"{w.Id}:{w.Name}:{_app.WakeOwnerOf(w.Id)}")),
            s.AssistantWakeWords.GetValueOrDefault(_id), _app.TalkHotkeyOf(_id));
    }

    private void Refresh()
    {
        if (!IsLoaded) return;
        var shown = Shown();
        if (shown == _shown) return;
        _shown = shown;
        _filling = true;
        CallIntro.Text = Loc.T("assistantGeneral.callIntro", WhoName);
        FillWake();
        ShowTalkKey();
        _filling = false;
    }

    // ── its word ─────────────────────────────────────────────────────────

    private void FillWake()
    {
        List<WakeOption> options = [new(null, Loc.T("assistantOptions.wakeNone"))];
        foreach (var word in _app.Voice.WakeWords.Words)
        {
            // A word of another owner says whose it is: choosing it here takes it from that one.
            var owner = _app.WakeOwnerOf(word.Id);
            options.Add(new(word.Id, owner is null || owner == _id ? word.Name
                : Loc.T("assistantOptions.wakeOfKDesktop", word.Name)));
        }
        WakeBox.ItemsSource = options;
        var mine = _app.Config.Settings.AssistantWakeWords.GetValueOrDefault(_id);
        WakeBox.SelectedItem = options.FirstOrDefault(o => o.Id == mine) ?? options[0];
    }

    private void OnWakeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_filling || WakeBox.SelectedItem is not WakeOption option || option.Id == _app.Config.Settings.AssistantWakeWords.GetValueOrDefault(_id)) return;
        // After this event: the box is filled again when it changes.
        var id = _id;
        Dispatcher.BeginInvoke(() =>
        {
            if (option.Id is null) _app.SetAssistantWakeWord(id, null);
            else _app.SetWakeOwner(option.Id, id);
        });
    }

    /// <summary>Records a new wake word (with the name the assistant suggests) and gives it to this one.</summary>
    private void OnRecordWake(object sender, RoutedEventArgs e)
    {
        if (!VoiceModels.AllInstalled || _app.Voice.Models.IsDownloading)
        {
            _app.Ui.ShowNotice(Loc.T("wake.needModels"), OsdKind.Info);
            return;
        }
        if (Dialogs.WakeWordDialog.Record(Window.GetWindow(this), suggestedName: WhoName) is { } recorded)
            _app.SetAssistantWakeWord(_id, recorded.Id);
    }

    // ── its key to talk ──────────────────────────────────────────────────

    private void ShowTalkKey()
    {
        var hotkey = _app.TalkHotkeyOf(_id);
        TalkKeyButton.Content = _capturing ?? (hotkey.Length == 0 ? Loc.T("settings.voiceNoHotkey") : hotkey);
        TalkKeyClear.Visibility = hotkey.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        TalkHint.Text = _refused ?? Loc.T("assistantGeneral.talkKeyHint", WhoName);
        TalkHint.SetResourceReference(TextBlock.ForegroundProperty, _refused is null ? "TextFillColorSecondaryBrush" : "Kd.Danger");
    }

    private void OnCaptureTalkKey(object sender, RoutedEventArgs e)
    {
        _capturing = Loc.T("commands.pressHotkey");
        ShowTalkKey();
        HotkeyCapture.Start(
            preview =>
            {
                _capturing = preview.Length > 0 ? preview + "…" : Loc.T("commands.pressHotkey");
                ShowTalkKey();
            },
            hotkey =>
            {
                _capturing = null;
                if (hotkey is not null && Core.Input.Hotkey.Normalize(hotkey) is { Length: > 0 } key)
                    _refused = _app.SetTalkHotkey(_id, key) is { Count: > 0 } users ? Loc.T("assistantGeneral.talkKeyTaken", key, string.Join(", ", users)) : null;
                _shown = null;
                ShowTalkKey();
            },
            Window.GetWindow(this));
    }

    private void OnClearTalkKey(object sender, RoutedEventArgs e)
    {
        _refused = null;
        _app.SetTalkHotkey(_id, string.Empty);
        ShowTalkKey();
    }
}
