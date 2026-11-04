using System.Windows;
using System.Windows.Controls;
using KDesktop.Core.Assistant;
using KDesktop.Core.Engine;
using KDesktop.Core.Localization;
using KDesktop.Core.Voice;

namespace KDesktop.Views.Assistant;

/// <summary>
/// Options → Assistant → how it is called: its wake words (5.0.486: several; a word has one owner: adding one of K-Desktop's
/// commands takes it) and its key to talk (refused while a command or K-Desktop answers it).
/// </summary>
public partial class AssistantGeneralView : UserControl
{
    private readonly App _app = App.Current;
    private string? _capturing;
    /// <summary>The key last refused, with who has it (shown until another one is chosen).</summary>
    private string? _refused;

    public AssistantGeneralView()
    {
        InitializeComponent();
        void OnWords() => Dispatcher.BeginInvoke(Refresh);
        void OnSetting(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(Core.Model.AppSettings.VoiceWakeListen) or nameof(Core.Model.AppSettings.AssistantWakeWordIds)
                or nameof(Core.Model.AppSettings.KDesktopWakeWords))
                Dispatcher.BeginInvoke(Refresh);
        }
        Loaded += (_, _) =>
        {
            _app.AssistantChanged += Refresh;
            _app.Voice.WakeWords.Changed += OnWords;
            _app.Config.Settings.PropertyChanged += OnSetting;
            Refresh();
        };
        Unloaded += (_, _) =>
        {
            _app.AssistantChanged -= Refresh;
            _app.Voice.WakeWords.Changed -= OnWords;
            _app.Config.Settings.PropertyChanged -= OnSetting;
        };
    }

    private static string WhoName => App.AssistantName;

    /// <summary>What it shows, to make it again only when that changes (a list made again closes when it is open).</summary>
    private string? _shown;

    private string Shown()
    {
        var s = _app.Config.Settings;
        return string.Join('|', string.Join(',', _app.Voice.WakeWords.Words.Select(w => $"{w.Id}:{w.Name}:{w.Enabled}:{_app.WakeOwnerOf(w.Id)}")),
            string.Join(',', _app.AssistantWakeWords), s.VoiceWakeListen, _app.AssistantTalkHotkey);
    }

    private void Refresh()
    {
        if (!IsLoaded) return;
        var shown = Shown();
        if (shown == _shown) return;
        _shown = shown;
        CallIntro.Text = Loc.T("assistantGeneral.callIntro", WhoName);
        FillWake();
        ShowTalkKey();
    }

    // ── its words ────────────────────────────────────────────────────────

    private void FillWake()
    {
        var words = _app.Voice.WakeWords.Words;
        var mine = _app.AssistantWakeWords.Select(id => words.FirstOrDefault(w => w.Id == id)).OfType<WakeWord>().ToList();
        WakeChips.ItemsSource = mine.Select(w => new WakeChip(w.Id, w.Name, Loc.T("assistantGeneral.wakeRemove", w.Name))).ToList();
        WakeNoneText.Visibility = mine.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // The others: a word of the commands says so (adding it here takes it from them).
        var before = (WakeBox.SelectedItem as WakeOption)?.Id;
        List<WakeOption> options = [.. words.Where(w => !mine.Contains(w)).Select(w =>
            new WakeOption(w.Id, _app.WakeOwnerOf(w.Id) == WakeOwner.Commands ? Loc.T("assistantOptions.wakeOfKDesktop", w.Name) : w.Name))];
        WakeBox.ItemsSource = options;
        WakeBox.SelectedItem = options.FirstOrDefault(o => o.Id == before) ?? options.FirstOrDefault();
        WakeBox.Visibility = WakeAddButton.Visibility = options.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        RecordWakeButton.Margin = new Thickness(options.Count > 0 ? 8 : 0, 0, 0, 0);

        // Why one of its words would not be heard.
        List<string> warnings = [];
        if (mine.Count > 0 && !_app.Config.Settings.VoiceWakeListen) warnings.Add(Loc.T("assistantGeneral.wakeListenOff"));
        warnings.AddRange(mine.Where(w => !w.Enabled).Select(w => Loc.T("assistantGeneral.wakeOff", w.Name)));
        WakeWarning.Text = string.Join("\n", warnings);
        WakeWarning.Visibility = warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnAddWake(object sender, RoutedEventArgs e)
    {
        if (WakeBox.SelectedItem is not WakeOption { Id: { } id }) return;
        _app.SetWakeOwner(id, WakeOwner.Assistant);
    }

    /// <summary>✕ on one of its words: it becomes nobody's (Options → Wake words gives it to the commands).</summary>
    private void OnRemoveWake(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string id }) _app.SetWakeOwner(id, WakeOwner.Nobody);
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
            _app.SetWakeOwner(recorded.Id, WakeOwner.Assistant);
    }

    // ── its key to talk ──────────────────────────────────────────────────

    private void ShowTalkKey()
    {
        var hotkey = _app.AssistantTalkHotkey;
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
                    _refused = _app.SetTalkHotkey(key) is { Count: > 0 } users ? Loc.T("assistantGeneral.talkKeyTaken", key, string.Join(", ", users)) : null;
                _shown = null;
                ShowTalkKey();
            },
            Window.GetWindow(this));
    }

    private void OnClearTalkKey(object sender, RoutedEventArgs e)
    {
        _refused = null;
        _app.SetTalkHotkey(string.Empty);
        ShowTalkKey();
    }
}
