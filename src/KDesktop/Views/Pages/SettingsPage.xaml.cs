using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KDesktop.Core;
using KDesktop.Core.Engine;
using KDesktop.Core.Input;
using KDesktop.Core.Localization;
using KDesktop.Core.Model;
using KDesktop.Core.Platform;
using KDesktop.Core.Remote.Web;
using KDesktop.Core.Storage;
using KDesktop.Core.Updates;
using KDesktop.Core.Voice;
using KDesktop.Services;
using Microsoft.Win32;

namespace KDesktop.Views.Pages;

public partial class SettingsPage : UserControl
{
    private sealed record LanguageOption(string? Code, string Name);

    private readonly App _app = App.Current;

    public SettingsPage()
    {
        InitializeComponent();
        DataContext = _app.Config.Settings;

        LoadLanguages();
        FillLanguagesInfo();
        Loc.Instance.Changed += () => Dispatcher.BeginInvoke(FillLanguagesInfo);
        BuildNav();
        StartupToggle.IsChecked = StartupTask.IsRegistered();
        DataPathText.Text = AppPaths.DataDir;
        BackupFolderBox.PlaceholderText = AppPaths.BackupDir;
        ShowBackupStatus();
        UpdateTrayImage();
        UdpKeyBox.Password = _app.UdpKey ?? string.Empty;
        UdpKeyBox.LostFocus += (_, _) => SaveUdpKey(UdpKeyBox.Password);
        UpdateUdpScopeHint();
        FillUdpHelpDocs();
        Loc.Instance.Changed += () => Dispatcher.BeginInvoke(FillUdpHelpDocs);

        // Pages are kept while the window lives: follow the server only while this one is shown.
        void OnUdpState() => Dispatcher.BeginInvoke(UpdateUdpState);
        void OnSetting(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(AppSettings.UdpScope) or nameof(AppSettings.UdpKey)) UpdateUdpScopeHint();
            // Trying the magnifier: a new zoom shows at once (shape and size come with the settings being applied).
            if (e.PropertyName is nameof(AppSettings.ZoomLevel) && _zoomTesting && _app.Engine.Magnifier.IsOn)
                _app.Engine.Magnifier.On(_app.Config.Settings.ZoomLevel);
            if (e.PropertyName is nameof(AppSettings.ZoomMode) or nameof(AppSettings.ZoomLensSize) or nameof(AppSettings.ZoomBorder)
                or nameof(AppSettings.ZoomColors) or nameof(AppSettings.CaptureFormat) or nameof(AppSettings.RecordFormat))
                SelectZoomTiles();
            if (e.PropertyName is nameof(AppSettings.CaptureName) or nameof(AppSettings.CaptureFormat) or nameof(AppSettings.CaptureDelay)
                or nameof(AppSettings.RecordName) or nameof(AppSettings.VideoName) or nameof(AppSettings.RecordFormat)
                or nameof(AppSettings.RecordSplitMinutes) or nameof(AppSettings.ZoomAutoOff) or nameof(AppSettings.ZoomBorderColor))
                UpdateCaptureTexts();
        }
        void OnMagnifier() => Dispatcher.BeginInvoke(UpdateZoomTest);
        void OnWebState() => Dispatcher.BeginInvoke(UpdateWebState);
        void OnDevices() => Dispatcher.BeginInvoke(LoadDevices);
        void OnVoiceModels() => Dispatcher.BeginInvoke(UpdateVoiceModels);
        void OnUpdates() => Dispatcher.BeginInvoke(UpdateUpdates);
        void OnAssistantUpdates()
        {
            UpdateUpdates();
            UpdateAssistantUpdates();
        }
        LoadVoice();
        LoadMedia();
        LoadLauncher();
        Loaded += (_, _) =>
        {
            SelectOsdSpot();
            UpdateUdpState();
            UpdateWebState();
            LoadDevices();
            UpdateVoiceModels();
            UpdateUpdates();
            UpdateAssistantUpdates();
            FillAndroid();
            _app.Updates.Changed += OnUpdates;
            _app.AssistantUpdatesChanged += OnAssistantUpdates;
            _app.Udp.StateChanged += OnUdpState;
            _app.Config.Settings.PropertyChanged += OnSetting;
            UpdateUdpScopeHint();
            _app.Web.StateChanged += OnWebState;
            _app.Web.Devices.Changed += OnDevices;
            _app.Voice.Models.Changed += OnVoiceModels;
            _app.Engine.Magnifier.Changed += OnMagnifier;
            UpdateZoomTest();
            SelectZoomTiles();
            UpdateCaptureTexts();
        };
        Loc.Instance.Changed += () => Dispatcher.BeginInvoke(UpdateCaptureTexts);
        Unloaded += (_, _) =>
        {
            _app.Updates.Changed -= OnUpdates;
            _app.AssistantUpdatesChanged -= OnAssistantUpdates;
            _app.Udp.StateChanged -= OnUdpState;
            _app.Config.Settings.PropertyChanged -= OnSetting;
            _app.Web.StateChanged -= OnWebState;
            _app.Web.Devices.Changed -= OnDevices;
            _app.Voice.Models.Changed -= OnVoiceModels;
            _app.Engine.Magnifier.Changed -= OnMagnifier;
            // The try doesn't outlive the page.
            StopZoomTest();
        };
    }

    // ── sections (the tree is in SettingsPage.Nav.cs) ───────────────────────

    private static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };

    /// <summary>
    /// Opens a section by its key ("web", "remote"…), e.g. from the status icons. «assistants/&lt;id&gt;» opens that
    /// assistant's own settings, «assistants/&lt;id&gt;/personal», «/voice», «/try» or «/general»
    /// that page of them.
    /// </summary>
    public void ShowSection(string key)
    {
        if (key.StartsWith("assistants/", StringComparison.Ordinal) && key.Split('/') is [_, { Length: > 0 } id, "personal" or "voice" or "try" or "general"] parts)
        {
            ShowSection("assistants/" + id);
            AssistantsSection.ShowPage(parts[2]);
            return;
        }
        if (SearchBox.Text.Length > 0) SearchBox.Text = string.Empty;
        // Until 5.0.111 K-Desktop's own was a section of its own; since 5.0.112 it is an assistant.
        if (key == "bodiless") key = "assistants/" + Core.Assistant.AssistantTargeting.KDesktop;
        if (Find(key) is not { } item)
        {
            // An assistant that is not installed: the list.
            if (!key.StartsWith("assistants/", StringComparison.Ordinal) || Find("assistants") is not { } list) return;
            item = list;
        }
        Reveal(item);
        Select(item);
    }

    /// <summary>Shows only that section's cards (each card's Tag names its section).</summary>
    private void ShowCard(string key, bool animate)
    {
        foreach (var card in Sections.Children.OfType<FrameworkElement>())
            card.Visibility = card.Tag as string == key ? Visibility.Visible : Visibility.Collapsed;
        if (!animate) return;
        SectionScroll.ScrollToTop();
        Sections.BeginAnimation(OpacityProperty, new DoubleAnimation(0.4, 1, TimeSpan.FromMilliseconds(180)));
        SectionShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = EaseOut });
    }

    /// <summary>The sections take the room there is, up to 980 (on load, on resize and when the scroll bar comes or goes).</summary>
    private void OnSectionViewport(object sender, EventArgs e)
    {
        var room = SectionScroll.ViewportWidth > 0 ? SectionScroll.ViewportWidth : SectionScroll.ActualWidth - SectionScroll.Padding.Right;
        var width = Math.Min(980, room);
        if (width > 0 && (double.IsNaN(Sections.Width) || Math.Abs(Sections.Width - width) > 0.5)) Sections.Width = width;
    }

    // ── multimedia ───────────────────────────────────────────────────────

    private sealed record StepOption(int Value, string Name);
    private sealed record HandlerOption(MusicHandler Value, string Name);

    private static readonly int[] MediaSteps = [2, 5, 10, 15, 20, 25];
    private static readonly int[] VoiceUnloadMinutes = [1, 5, 10, 30, 60, 0];
    private static readonly int[] VoiceDuckPercents = [0, 10, 20, 35, 50, 80];

    private void LoadMedia()
    {
        MediaStepBox.ItemsSource = MediaSteps.Select(p => new StepOption(p, $"{p} %")).ToList();
        MusicOnBox.ItemsSource = Enum.GetValues<MusicHandler>().Select(h => new HandlerOption(h, Loc.T($"settings.musicOn.{h}"))).ToList();
        MusicOffBox.ItemsSource = Enum.GetValues<MusicHandler>().Select(h => new HandlerOption(h, Loc.T($"settings.musicOff.{h}"))).ToList();
    }

    private void OnBrowseMusicProgram(object sender, RoutedEventArgs e)
    {
        var s = _app.Config.Settings;
        var dlg = new OpenFileDialog
        {
            Title = Loc.T("editor.chooseFile"),
            Filter = Loc.T("editor.filterPrograms") + "|*.exe;*.lnk|" + Loc.T("editor.filterAll") + "|*.*",
            DereferenceLinks = false,
        };
        if (Path.GetDirectoryName(s.VoiceMusicOnProgram.Trim()) is { Length: > 0 } dir && Directory.Exists(dir)) dlg.InitialDirectory = dir;
        if (dlg.ShowDialog(Window.GetWindow(this)) == true) s.VoiceMusicOnProgram = dlg.FileName;
    }

    private void OnMusicProcessDropDown(object sender, EventArgs e)
    {
        if (sender is ComboBox box) box.ItemsSource = Lookups.RunningProcesses();
    }

    // ── voice ────────────────────────────────────────────────────────────

    private sealed record MicOption(string? Id, string Name);
    private sealed record MinutesOption(int Value, string Name);

    private bool _loadingVoice;

    private void LoadVoice()
    {
        _loadingVoice = true;
        var mics = new List<MicOption> { new(null, Loc.T("settings.voiceMicDefault")) };
        mics.AddRange(MicCapture.Devices().Select(d => new MicOption(d.Id, d.Name)));
        var chosen = _app.Config.Settings.VoiceMicId;
        // A microphone that is unplugged now stays chosen (it is used again when it comes back).
        if (chosen is not null && mics.All(m => m.Id != chosen)) mics.Add(new MicOption(chosen, Loc.T("settings.voiceMicMissing")));
        VoiceMicBox.ItemsSource = mics;
        VoiceMicBox.SelectedItem = mics.First(m => m.Id == chosen);
        UpdateOptionalHotkeys();
        UpdateWakeWords();
        VoiceUnloadBox.ItemsSource = VoiceUnloadMinutes
            .Select(m => new MinutesOption(m, m == 0 ? Loc.T("settings.voiceUnloadNever") : Loc.T("settings.voiceUnloadMinutes", m))).ToList();
        VoiceDuckBox.ItemsSource = VoiceDuckPercents.Select(p => new MinutesOption(p, $"{p} %")).ToList();
        _loadingVoice = false;
    }

    private void OnVoiceMicChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loadingVoice && VoiceMicBox.SelectedItem is MicOption mic) _app.Config.Settings.VoiceMicId = mic.Id;
    }

    private static string Megabytes(long bytes) => (bytes / 1048576.0).ToString("N0", Loc.Instance.Culture) + " MB";

    private void UpdateVoiceModels()
    {
        var download = _app.Voice.Models;
        var ready = VoiceModels.AllInstalled;
        // The meaning model is optional (the rest works without it) but it is offered with the others.
        var complete = VoiceModels.Complete;
        var installed = ModelDownloader.InstalledSize();
        VoiceModelsText.Text = download.IsDownloading
            ? Loc.T("settings.voiceDownloading", Megabytes(download.Done), Megabytes(ModelDownloader.TotalSize))
            : complete ? Loc.T("settings.voiceInstalled", Megabytes(installed))
            // Some already there (e.g. after an update adds a model): only the rest is downloaded.
            : (installed > 0 ? Loc.T("settings.voicePartial", Megabytes(Math.Max(1048576, ModelDownloader.TotalSize - installed)))
                             : Loc.T("settings.voiceMissing", Megabytes(ModelDownloader.TotalSize))) +
              (download.Error is { } error ? " " + Loc.T("settings.voiceLastError", error) : "");
        VoiceProgress.Visibility = download.IsDownloading ? Visibility.Visible : Visibility.Collapsed;
        VoiceProgress.Value = (double)download.Done / ModelDownloader.TotalSize;
        VoiceDownloadButton.Visibility = !download.IsDownloading && !complete ? Visibility.Visible : Visibility.Collapsed;
        VoiceCancelButton.Visibility = download.IsDownloading ? Visibility.Visible : Visibility.Collapsed;
        VoiceDeleteButton.Visibility = !download.IsDownloading && installed > 0 ? Visibility.Visible : Visibility.Collapsed;
        // Recording a wake word needs the models (silence detection and transcription).
        WakeAddButton.IsEnabled = ready && !download.IsDownloading;
        WakeAddButton.ToolTip = ready ? null : Loc.T("wake.needModels");
    }

    // ── wake words ───────────────────────────────────────────────────────

    /// <summary>Who a word can be for (5.0.109): K-Desktop, each installed assistant, any assistant or nobody.</summary>
    public sealed record WakeOwnerOption(string? Owner, string Name)
    {
        public override string ToString() => Name;
    }

    /// <summary>A recorded word of the pool, with whose it is.</summary>
    public sealed class WakeRow(WakeWord word, IReadOnlyList<WakeOwnerOption> owners, WakeOwnerOption owner)
    {
        public WakeWord Word { get; } = word;
        public IReadOnlyList<WakeOwnerOption> Owners { get; } = owners;
        public WakeOwnerOption Owner { get; } = owner;
        public override string ToString() => Word.Name;
    }

    private bool _fillingWake;

    private void UpdateWakeWords()
    {
        _fillingWake = true;
        List<WakeOwnerOption> owners =
        [
            new(WakeOwners.Commands, Loc.T("settings.wakeOwnerKDesktop")),
            new(Core.Assistant.AssistantTargeting.KDesktop, Loc.T("settings.wakeOwnerKDesktopAssistant")),
            .. Core.Assistant.Packages.AssistantPackages.Installed().Select(a => new WakeOwnerOption(a.Id, a.Manifest.Name)),
            new(null, Loc.T("settings.wakeOwnerNone")),
        ];
        WakeList.ItemsSource = _app.Voice.WakeWords.Words.Select(w =>
        {
            var owner = _app.WakeOwnerOf(w.Id);
            // An assistant that is no longer installed still has it until it is given to someone else.
            if (owners.FirstOrDefault(o => o.Owner == owner) is { } known) return new WakeRow(w, owners, known);
            var gone = new WakeOwnerOption(owner, App.AssistantName(owner!));
            return new WakeRow(w, [.. owners.SkipLast(1), gone, owners[^1]], gone);
        }).ToList();
        WakeNone.Visibility = _app.Voice.WakeWords.Words.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _fillingWake = false;
    }

    /// <summary>A word recorded here calls K-Desktop's commands.</summary>
    private void OnAddWakeWord(object sender, RoutedEventArgs e)
    {
        if (Dialogs.WakeWordDialog.Record(Window.GetWindow(this)) is not { } word) return;
        _app.SetWakeOwner(word.Id, WakeOwners.Commands);
        UpdateWakeWords();
    }

    private void OnWakeOwnerChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_fillingWake || sender is not ComboBox { DataContext: WakeRow row, SelectedItem: WakeOwnerOption option } || option == row.Owner) return;
        // After this event: the list is made again with the new owners.
        Dispatcher.BeginInvoke(() =>
        {
            _app.SetWakeOwner(row.Word.Id, option.Owner);
            UpdateWakeWords();
        });
    }

    private void OnTestWakeWord(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: WakeRow row }) Dialogs.WakeWordDialog.Test(Window.GetWindow(this), row.Word);
    }

    private void OnRerecordWakeWord(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: WakeRow row } && Dialogs.WakeWordDialog.Record(Window.GetWindow(this), row.Word) is not null)
            UpdateWakeWords();
    }

    private async void OnDeleteWakeWord(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: WakeRow { Word: var word } }) return;
        if (!await Confirm(Loc.T("settings.wakeDeleteConfirm", word.Name))) return;
        _app.ForgetWakeWord(word.Id);
        _app.Voice.WakeWords.Delete(word);
        UpdateWakeWords();
    }

    private void OnVoiceDownload(object sender, RoutedEventArgs e) => _app.Voice.Models.Start();

    private void OnVoiceCancel(object sender, RoutedEventArgs e) => _app.Voice.Models.Cancel();

    private async void OnVoiceDelete(object sender, RoutedEventArgs e)
    {
        if (!await Confirm(Loc.T("settings.voiceDeleteConfirm"))) return;
        _app.Voice.DeleteModels();
        UpdateVoiceModels();
    }

    private void UpdateOptionalHotkeys()
    {
        ShowOptionalHotkey(ShowHotkeyButton, ShowHotkeyClear, _app.Config.Settings.ShowWindowHotkey);
        ShowOptionalHotkey(ExitHotkeyButton, ExitHotkeyClear, _app.Config.Settings.ExitHotkey);
        ShowOptionalHotkey(VoiceHotkeyButton, VoiceHotkeyClear, _app.Config.Settings.VoiceHotkey);
        ShowOptionalHotkey(DictationHotkeyButton, DictationHotkeyClear, _app.Config.Settings.DictationHotkey);
        ShowOptionalHotkey(DisabledInHotkeyButton, DisabledInHotkeyClear, _app.Config.Settings.DisabledInHotkey);
        ShowOptionalHotkey(LauncherHotkeyButton, LauncherHotkeyClear, _app.Config.Settings.LauncherHotkey);
        ShowOptionalHotkey(ClipboardHotkeyButton, ClipboardHotkeyClear, _app.Config.Settings.ClipboardHotkey);
        ShowOptionalHotkey(PauseHotkeyButton, PauseHotkeyClear, _app.Config.Settings.PauseHotkey);
    }

    /// <summary>A hotkey that may be unset: «Sin atajo» and no clear button then.</summary>
    private static void ShowOptionalHotkey(Wpf.Ui.Controls.Button button, Wpf.Ui.Controls.Button clear, string hotkey)
    {
        var none = string.IsNullOrWhiteSpace(hotkey);
        button.Content = none ? Loc.T("settings.voiceNoHotkey") : hotkey;
        clear.Visibility = none ? Visibility.Collapsed : Visibility.Visible;
    }

    private void CaptureOptionalHotkey(Wpf.Ui.Controls.Button button, Action<string> set)
    {
        button.Content = Loc.T("commands.pressHotkey");
        HotkeyCapture.Start(
            preview => button.Content = preview + "…",
            hotkey =>
            {
                if (hotkey is not null) set(Hotkey.Normalize(hotkey));
                UpdateOptionalHotkeys();
            },
            Window.GetWindow(this));
    }

    private void OnCaptureVoiceHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(VoiceHotkeyButton, hk => _app.Config.Settings.VoiceHotkey = hk);

    private void OnClearVoiceHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.VoiceHotkey = string.Empty;
        UpdateOptionalHotkeys();
    }

    private void OnCaptureDictationHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(DictationHotkeyButton, hk => _app.Config.Settings.DictationHotkey = hk);

    private void OnClearDictationHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.DictationHotkey = string.Empty;
        UpdateOptionalHotkeys();
    }

    private void OnCaptureDisabledInHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(DisabledInHotkeyButton, hk => _app.Config.Settings.DisabledInHotkey = hk);

    private void OnClearDisabledInHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.DisabledInHotkey = string.Empty;
        UpdateOptionalHotkeys();
    }

    // ── launcher ─────────────────────────────────────────────────────────

    private sealed record EngineOption(string Id, string Name);

    private void LoadLauncher()
    {
        LauncherEngineBox.ItemsSource = KDesktop.Launcher.SearchEngines.All.Select(e => new EngineOption(e.Id, e.Name))
            .Append(new EngineOption("custom", Loc.T("settings.launcherEngineCustom"))).ToList();
        LauncherEngineBox.SelectionChanged += (_, _) => UpdateLauncherUrl();
        UpdateLauncherUrl();
    }

    /// <summary>The address box and what {0} means are only for «Otro».</summary>
    private void UpdateLauncherUrl() =>
        LauncherUrlBox.Visibility = LauncherUrlHint.Visibility = _app.Config.Settings.LauncherSearchEngine == "custom" ? Visibility.Visible : Visibility.Collapsed;

    private void OnCaptureLauncherHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(LauncherHotkeyButton, hk => _app.Config.Settings.LauncherHotkey = hk);

    private void OnClearLauncherHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.LauncherHotkey = string.Empty;
        UpdateOptionalHotkeys();
    }

    private void OnResetLauncherPlace(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.LauncherPosition = string.Empty;
        _app.Ui.ShowNotice(Loc.T("settings.launcherPlaceReset"), OsdKind.Success);
    }

    private void OnForgetLauncherUsage(object sender, RoutedEventArgs e)
    {
        _app.Launcher.ClearUsage();
        _app.Ui.ShowNotice(Loc.T("settings.launcherForgotten"), OsdKind.Success);
    }

    // ── clipboard history ────────────────────────────────────────────────

    private void OnCaptureClipboardHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(ClipboardHotkeyButton, hk => _app.Config.Settings.ClipboardHotkey = hk);

    private void OnClearClipboardHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.ClipboardHotkey = string.Empty;
        ShowOptionalHotkey(ClipboardHotkeyButton, ClipboardHotkeyClear, string.Empty);
    }

    private void OnOpenClipboardHistory(object sender, RoutedEventArgs e) => _app.ClipboardUi.Show(ForegroundWindow.None);

    /// <summary>Everything but the pinned entries (as «Olvidar lo más usado» of the launcher: done at once, and said).</summary>
    private void OnClearClipboardHistory(object sender, RoutedEventArgs e)
    {
        _app.ClipboardUi.History.Clear();
        _app.Ui.ShowNotice(Loc.T("settings.clipboardCleared"), OsdKind.Success);
    }

    private void OnAddClipboardExcluded(object sender, RoutedEventArgs e) => ProcessCombo.AddTyped(ClipboardExcludedBox, _app.Config.Settings.ClipboardExcluded);

    private void OnPickClipboardExcluded(object sender, RoutedEventArgs e) => PickInto(sender, _app.Config.Settings.ClipboardExcluded);

    // ── web ──────────────────────────────────────────────────────────────

    private sealed record DeviceRow(string Id, string Name, string Detail, Wpf.Ui.Controls.SymbolRegular Icon);

    private void LoadDevices()
    {
        var rows = _app.Web.Devices.List()
            .Select(d => new DeviceRow(d.Id, d.Name, Loc.T("settings.webDeviceDetail", d.LastSeen.ToString("g", Loc.Instance.Culture), ShownIp(d.LastIp)),
                d.ThisPc ? Wpf.Ui.Controls.SymbolRegular.Desktop24 : Wpf.Ui.Controls.SymbolRegular.Phone24))
            .ToList();
        DevicesList.ItemsSource = rows;
        NoDevicesText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>This PC as "localhost" (the browser may come in through ::1 or 127.0.0.1); any other address as is.</summary>
    private static string ShownIp(string? ip) =>
        ip is null ? "?" : System.Net.IPAddress.TryParse(ip, out var address) && System.Net.IPAddress.IsLoopback(address) ? "localhost" : ip;

    /// <summary>The address the phone must open: the configured one, the one seen through the proxy, or this PC's.</summary>
    private string PairingBaseUrl()
    {
        var s = _app.Config.Settings;
        if (_app.Web.PublicAddress is { } address) return address;
        return WebServer.LocalUrls(s.WebPort) is [var first, ..] ? first : $"http://localhost:{s.WebPort}/";
    }

    private void OnPairWeb(object sender, RoutedEventArgs e)
    {
        if (!_app.Web.IsRunning)
        {
            _app.Ui.ShowNotice(Loc.T("settings.webNotRunning"), OsdKind.Warning);
            return;
        }
        if (Dialogs.WebPairDialog.Show(Window.GetWindow(this), _app.Web.Devices, PairingBaseUrl()) is { } device)
            _app.Ui.ShowNotice(Loc.T("settings.webPaired", device.Name), OsdKind.Success);
    }

    private async void OnRevokeDevice(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string id, DataContext: DeviceRow row }) return;
        if (!await Confirm(Loc.T("settings.webRevokeConfirm", row.Name))) return;
        _app.Web.Devices.Revoke(id);
    }

    // ── UDP ──────────────────────────────────────────────────────────────

    private void UpdateUdpState()
    {
        var running = _app.Udp.IsRunning;
        UdpStateIcon.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        UdpStateInfo.ToolTip = running ? string.Join(Environment.NewLine, NetworkInfo.LocalIPv4()) : null;
        UdpStateText.Text = running ? Loc.T("settings.udpAddresses")
            : _app.Udp.Failed ? Loc.T("settings.webError")
            : !_app.UdpAllowed ? Loc.T("settings.udpDisabledArg")
            : Loc.T("settings.webStopped");
    }

    private void UpdateUdpScopeHint()
    {
        var s = _app.Config.Settings;
        UdpScopeHint.Text = s.UdpScope == Core.Remote.RemoteScope.Internet && s.UdpKey is null
            ? Loc.T("settings.udpInternetNeedsKey")
            : Loc.T("settings.udpScopeHint");
        UdpScopeHint.SetResourceReference(ForegroundProperty,
            s.UdpScope == Core.Remote.RemoteScope.Internet && s.UdpKey is null ? "Kd.Warning" : "TextFillColorSecondaryBrush");
        // From the internet the key is not optional.
        UdpKeyHint.Text = Loc.T(s.UdpScope == Core.Remote.RemoteScope.Internet ? "settings.udpKeyHint" : "settings.udpKeyHintOptional");
    }

    /// <summary>«For more, see Remote control in the documentation», with «Remote control» linking to its UDP part.</summary>
    private void FillUdpHelpDocs()
    {
        var url = Loc.Instance.Language == "es"
            ? "https://kobayashi82.github.io/K-Desktop/es/k-desktop/remote.html#udp"
            : "https://kobayashi82.github.io/K-Desktop/en/k-desktop/remote.html#udp";
        var parts = Loc.T("settings.udpHelpDocs").Split("{0}");
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(Loc.T("settings.remote"))) { ToolTip = url };
        link.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Kd.AccentText");
        link.Click += (_, _) => ProcessLauncher.Launch(new LaunchSpec(url), asAdmin: false);
        UdpHelpDocs.Inlines.Clear();
        UdpHelpDocs.Inlines.Add(parts[0]);
        UdpHelpDocs.Inlines.Add(link);
        if (parts.Length > 1) UdpHelpDocs.Inlines.Add(parts[1]);
    }

    /// <summary>Saves the key (spaces out: the text form separates the key from the order with one); empty removes it.</summary>
    private void SaveUdpKey(string key)
    {
        key = string.Concat(key.Where(c => !char.IsWhiteSpace(c)));
        if (UdpKeyBox.Password != key) UdpKeyBox.Password = key;
        if (key == (_app.UdpKey ?? string.Empty)) return;
        _app.Config.Settings.UdpKey = key.Length == 0 ? null : Secrets.Protect(key);
    }

    private async void OnNewUdpKey(object sender, RoutedEventArgs e)
    {
        if (_app.UdpKey is not null && !await Confirm(Loc.T("settings.udpKeyNewConfirm"))) return;
        var key = Core.Assistant.Sharing.McpShare.NewKey();
        SaveUdpKey(key);
        try
        {
            Clipboard.SetText(key);
            _app.Ui.ShowNotice(Loc.T("settings.udpKeyCopied"), OsdKind.Success);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or System.Runtime.InteropServices.ExternalException)
        {
            _app.Ui.ShowNotice(ex.Message, OsdKind.Warning);
        }
    }

    private void UpdateWebState()
    {
        var s = _app.Config.Settings;
        var running = _app.Web.State == WebServerState.Running;
        WebStateIcon.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        WebStateInfo.ToolTip = running ? string.Join(Environment.NewLine, WebServer.LocalUrls(s.WebPort)) : null;
        WebStateText.Text = _app.Web.State switch
        {
            WebServerState.Running => Loc.T("settings.udpAddresses"),
            WebServerState.LocalOnly => Loc.T("settings.webLocalOnly"),
            WebServerState.Error => Loc.T("settings.webError"),
            _ => !_app.WebAllowed ? Loc.T("settings.webDisabledArg") : Loc.T("settings.webStopped"),
        };
    }

    private void OnOpenWeb(object sender, RoutedEventArgs e)
    {
        // With pairing on this PC too, it opens already paired (a one-time code that only works from here).
        var s = _app.Config.Settings;
        var url = $"http://localhost:{s.WebPort}/";
        if (s.WebLocalPairing) url += "#link=" + _app.Web.Devices.NewOpenCode(Loc.T("settings.webThisPc"));
        ProcessLauncher.Launch(new LaunchSpec(url), asAdmin: false);
    }

    /// <summary>
    /// «Comprobar»: whether a card of this PC may wake it (Windows' wake_armed list) and whether the fast start-up is on
    /// (from «Apagar» many cards don't wake it then). The answer replaces the hint under the title.
    /// </summary>
    private async void OnCheckWake(object sender, RoutedEventArgs e)
    {
        WakeCheckButton.IsEnabled = false;
        try
        {
            var (adapters, armed, fast) = await Task.Run(() => (WakeSetup.Adapters(), WakeSetup.WakeArmed(), WakeSetup.FastStartup()));
            var lines = new List<string>();
            var ready = adapters.Where(a => WakeSetup.IsArmed(a, armed)).ToList();
            if (adapters.Count == 0) lines.Add(Loc.T("settings.webWakeNoCard"));
            else if (ready.Count == 0) lines.Add(Loc.T("settings.webWakeNotArmed", adapters[0].Name));
            else
            {
                lines.Add(Loc.T("settings.webWakeArmed", ready[0].Name, ready[0].Mac));
                if (!ready[0].Wired) lines.Add(Loc.T("settings.webWakeWifi"));
            }
            if (fast) lines.Add(Loc.T("settings.webWakeFastStartup"));
            WakeCheckText.Text = string.Join("\n", lines);
        }
        finally { WakeCheckButton.IsEnabled = true; }
    }

    // ── Android app ──────────────────────────────────────────────────────

    /// <summary>The Android app this build carries: its version, and the button to save a copy.</summary>
    private void FillAndroid()
    {
        if (AndroidApp.Current is not { } apk)
        {
            AndroidVersionText.Text = Loc.T("settings.androidNone");
            AndroidInfoText.Text = Loc.T("settings.androidNoneHint");
            AndroidSaveButton.IsEnabled = false;
            return;
        }
        AndroidVersionText.Text = Loc.T("settings.androidVersion", apk.Version);
        AndroidInfoText.Text = Loc.T("settings.androidInfo", AppPaths.FullVersion, Math.Max(1, apk.Bytes.Length / 1024));
        AndroidSaveButton.IsEnabled = true;
    }

    private void OnSaveApk(object sender, RoutedEventArgs e)
    {
        if (AndroidApp.Current is not { } apk) return;
        var dlg = new SaveFileDialog
        {
            Title = Loc.T("settings.androidSave"),
            Filter = Loc.T("settings.androidFilter") + "|*.apk",
            FileName = $"KDesktop-{apk.Version}.apk",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            File.WriteAllBytes(dlg.FileName, apk.Bytes);
            _app.Ui.ShowNotice(Loc.T("settings.androidSaved", Path.GetFileName(dlg.FileName)), OsdKind.Success);
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo guardar la APK", ex);
            _app.Ui.ShowNotice(ex.Message, OsdKind.Warning);
        }
    }

    private void LoadLanguages() =>
        LanguageBox.ItemsSource = new[] { new LanguageOption(null, Loc.T("settings.languageSystem")) }
            .Concat(Loc.Available().Select(l => new LanguageOption(l.Code, l.Name))).ToList();

    /// <summary>Looks for new language files and reads the chosen one again (after editing a translation).</summary>
    private void OnReloadLanguages(object sender, RoutedEventArgs e)
    {
        _app.ReloadLanguage();
        LoadLanguages();
        LanguageBox.SelectedValue = _app.Config.Settings.Language;
        _app.Ui.ShowNotice(Loc.T("settings.languagesReloaded"), OsdKind.Success);
    }

    // ── updates ──────────────────────────────────────────────────────────

    private void UpdateUpdates()
    {
        var u = _app.Updates;
        UpdateCurrentText.Text = Loc.T("updates.current", UpdateService.CurrentVersion.ToString(3));
        UpdateStatusText.Text = u.State switch
        {
            UpdateState.Checking => Loc.T("updates.checking"),
            UpdateState.UpToDate => Loc.T("updates.upToDate"),
            UpdateState.Error => Loc.T("updates.error", u.Error ?? "?"),
            UpdateState.Available or UpdateState.Downloading or UpdateState.Ready when u.Available is { } a => Loc.T("updates.available", a.Version.ToString(3)),
            _ => string.Empty,
        };
        UpdateStatusText.Visibility = UpdateStatusText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        // On a line of its own; from the last run too (the check is remembered).
        var checkedAt = u.State == UpdateState.Checking ? null : u.LastCheck ?? _app.Config.Settings.UpdateLastCheck;
        UpdateLastCheckText.Text = checkedAt is { } at ? Loc.T("updates.lastCheck", at.ToString("g", Loc.Instance.Culture)) : string.Empty;
        UpdateLastCheckText.Visibility = checkedAt is null ? Visibility.Collapsed : Visibility.Visible;
        UpdateCheckButton.IsEnabled = u.State is not (UpdateState.Checking or UpdateState.Downloading) && !_app.CheckingAssistantUpdates;

        var info = u.Available;
        UpdatePanel.Visibility = info is not null && u.State is UpdateState.Available or UpdateState.Downloading or UpdateState.Ready
            ? Visibility.Visible : Visibility.Collapsed;
        if (info is null) return;
        UpdateTitleText.Text = info.Date is { } date
            ? Loc.T("updates.availableDate", info.Version.ToString(3), date.ToString("d", Loc.Instance.Culture))
            : Loc.T("updates.available", info.Version.ToString(3));
        UpdateNotesText.Text = info.Notes ?? string.Empty;
        UpdateNotesText.Visibility = string.IsNullOrWhiteSpace(info.Notes) ? Visibility.Collapsed : Visibility.Visible;
        var downloading = u.State == UpdateState.Downloading;
        UpdateProgress.Visibility = downloading ? Visibility.Visible : Visibility.Collapsed;
        UpdateProgress.Value = u.Progress;
        UpdateCancelButton.Visibility = downloading ? Visibility.Visible : Visibility.Collapsed;
        UpdatePortableText.Visibility = UpdateService.CanInstall ? Visibility.Collapsed : Visibility.Visible;
        UpdateInstallButton.IsEnabled = !downloading;
        UpdateInstallButton.Content = !UpdateService.CanInstall ? Loc.T("updates.openDownload")
            : downloading ? Loc.T("updates.downloading", u.Progress.ToString("P0", Loc.Instance.Culture))
            : Loc.T("updates.install");
    }

    private void OnCheckUpdates(object sender, RoutedEventArgs e) => _ = _app.CheckForUpdatesAsync(manual: true);

    private void OnInstallUpdate(object sender, RoutedEventArgs e) => _ = _app.InstallUpdateAsync();

    private void OnCancelUpdate(object sender, RoutedEventArgs e) => _app.Updates.CancelDownload();

    private void OnResetUpdateUrl(object sender, RoutedEventArgs e) => _app.Config.Settings.UpdateUrl = AppSettings.DefaultUpdateUrl;

    private void UpdateTrayImage()
    {
        var custom = _app.Config.Settings.TrayIcon;
        TrayImagePreview.Source = (string.IsNullOrEmpty(custom) ? null : IconProvider.FromConfigIcon(custom, adaptToTheme: false))
            ?? TrayIcons.Default();
        TrayImageReset.IsEnabled = !string.IsNullOrEmpty(custom);
    }

    private void OnChangeTrayImage(object sender, RoutedEventArgs e)
    {
        // "" = the picker's "Automatic", which here means K-Desktop's own icon.
        if (Dialogs.IconPicker.Pick(Window.GetWindow(this), _app.Config.Settings.TrayIcon, "tray") is not { } choice) return;
        _app.Config.Settings.TrayIcon = choice.Length == 0 ? null : choice;
        UpdateTrayImage();
    }

    private void OnResetTrayImage(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.TrayIcon = null;
        UpdateTrayImage();
    }

    private void OnRefreshFavicons(object sender, RoutedEventArgs e)
    {
        Favicons.Clear();
        IconProvider.BumpRevision(); // back to the generic icons until the new ones arrive
        Favicons.Prefetch(_app.Config.Commands.SelectMany(c => c.Actions));
        _app.Ui.ShowNotice(Loc.T("settings.faviconsRefreshing"), OsdKind.Info);
    }

    /// <summary>Saves the texts of the language in use as the starting point of a new translation.</summary>
    private void OnExportLanguageTemplate(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(AppPaths.LanguagesDir);
        var dlg = new SaveFileDialog
        {
            Title = Loc.T("settings.exportTemplateTitle"),
            Filter = "JSON|*.json",
            InitialDirectory = AppPaths.LanguagesDir,
            FileName = "xx.json",
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            File.WriteAllText(dlg.FileName, Loc.Template(Path.GetFileNameWithoutExtension(dlg.FileName)));
            LoadLanguages();
            _app.Ui.ShowNotice(Loc.T("settings.templateExported"), OsdKind.Success);
        }
        catch (Exception ex)
        {
            Log.Error("Error exportando la plantilla de idioma", ex);
            _app.Ui.ShowNotice(Loc.T("settings.templateError"), OsdKind.Warning);
        }
    }

    /// <summary>«Los idiomas son archivos JSON en {0}.», with the folder as a link that opens it.</summary>
    private void FillLanguagesInfo()
    {
        var parts = Loc.T("settings.languagesInfo").Split("{0}", 2);
        LanguagesInfoText.Inlines.Clear();
        LanguagesInfoText.Inlines.Add(new System.Windows.Documents.Run(parts[0]));
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(@"%APPDATA%\K-Desktop 5\Languages"))
        {
            Foreground = (Brush)FindResource("Kd.AccentText"),
            ToolTip = AppPaths.LanguagesDir,
        };
        link.Click += (_, _) =>
        {
            Directory.CreateDirectory(AppPaths.LanguagesDir);
            ProcessLauncher.Launch(new LaunchSpec(AppPaths.LanguagesDir), asAdmin: false);
        };
        LanguagesInfoText.Inlines.Add(link);
        if (parts.Length > 1) LanguagesInfoText.Inlines.Add(new System.Windows.Documents.Run(parts[1]));
    }

    private void OnPauseToggle(object sender, RoutedEventArgs e) => _app.SetPaused(PauseToggle.IsChecked == true);

    private void OnCapturePauseHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(PauseHotkeyButton, hk => _app.Config.Settings.PauseHotkey = hk);

    private void OnClearPauseHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.PauseHotkey = string.Empty;
        UpdateOptionalHotkeys();
    }

    private void OnStartupToggle(object sender, RoutedEventArgs e)
    {
        var enable = StartupToggle.IsChecked == true;
        StartupTask.Apply(enable);
        _app.Config.Settings.StartWithWindows = enable;
        StartupToggle.IsChecked = StartupTask.IsRegistered();
    }

    private void OnCaptureShowHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(ShowHotkeyButton, hk => _app.Config.Settings.ShowWindowHotkey = hk);

    private void OnClearShowHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.ShowWindowHotkey = string.Empty;
        UpdateOptionalHotkeys();
    }

    private void OnCaptureExitHotkey(object sender, RoutedEventArgs e) =>
        CaptureOptionalHotkey(ExitHotkeyButton, hk => _app.Config.Settings.ExitHotkey = hk);

    private void OnClearExitHotkey(object sender, RoutedEventArgs e)
    {
        _app.Config.Settings.ExitHotkey = string.Empty;
        UpdateOptionalHotkeys();
    }

    /// <summary>The kinds one after another (they stack): a message, a level, one that went well and a warning.</summary>
    private void OnTestRing(object sender, RoutedEventArgs e) => _app.Ui.PreviewRing(Loc.T("settings.osdRingSample"));

    private async void OnTestOsd(object sender, RoutedEventArgs e)
    {
        var samples = new (string Text, OsdKind Kind, OsdLook Look)[]
        {
            (Loc.T("settings.osdSample"), OsdKind.Info, OsdLook.Of("Chat24")),
            (Loc.T("osd.volume", 60), OsdKind.Info, OsdLook.Bar("Speaker224", 60)),
            (Loc.T("settings.osdSampleOk"), OsdKind.Success, OsdLook.Of("CheckmarkCircle24")),
            (Loc.T("settings.osdSampleWarning"), OsdKind.Warning, OsdLook.Of("Warning24")),
        };
        // Pressed again: the test running stops, its messages go, and it starts over.
        var test = ++_osdTest;
        _app.Ui.ClearOsdPreview();
        await Task.Delay(200);
        foreach (var (text, kind, look) in samples)
        {
            if (test != _osdTest) return;
            _app.Ui.PreviewOsd(text, kind, look);
            await Task.Delay(700);
        }
    }

    /// <summary>Counts the OSD tests: one that sees another number was replaced by a newer one (or a sample) and stops.</summary>
    private int _osdTest;

    private bool _osdSpotsReady;

    /// <summary>Marks the saved places on the little screens of the OSD and the notifications (without showing anything).</summary>
    private void SelectOsdSpot()
    {
        _osdSpotsReady = false;
        var osd = _app.Config.Settings.OsdPosition.ToString();
        foreach (var spot in FindSpots(OsdScreen)) spot.IsChecked = (string)spot.Tag == osd;
        var corner = _app.Config.Settings.NotifyCorner.ToString();
        foreach (var spot in FindSpots(NotifyScreenBox)) spot.IsChecked = (string)spot.Tag == corner;
        var size = _app.Config.Settings.OsdSize.ToString();
        foreach (var tile in FindSpots(OsdSizePicker)) tile.IsChecked = (string)tile.Tag == size;
        _osdSpotsReady = true;
    }

    private static IEnumerable<RadioButton> FindSpots(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is RadioButton spot) yield return spot;
            foreach (var inner in FindSpots(child)) yield return inner;
        }
    }

    /// <summary>A spot of the little screen: the OSD goes there and shows itself in its new place.</summary>
    private void OnOsdSpot(object sender, RoutedEventArgs e)
    {
        if (!_osdSpotsReady || sender is not RadioButton { Tag: string tag } || !Enum.TryParse<OsdPosition>(tag, out var position)) return;
        _app.Config.Settings.OsdPosition = position;
        ReplaceOsdPreview(Loc.T("settings.osdHere"));
    }

    /// <summary>A sample after changing a setting: it replaces the test or the sample still on show.</summary>
    private void ReplaceOsdPreview(string text)
    {
        _osdTest++;
        _app.Ui.ClearOsdPreview();
        _app.Ui.PreviewOsd(text, OsdKind.Info, OsdLook.Of("Chat24"));
    }

    /// <summary>A size tile: the OSD takes that size and shows a sample.</summary>
    private void OnOsdSize(object sender, RoutedEventArgs e)
    {
        if (!_osdSpotsReady || sender is not RadioButton { Tag: string tag } || !Enum.TryParse<OsdSize>(tag, out var size)) return;
        _app.Config.Settings.OsdSize = size;
        ReplaceOsdPreview(Loc.T("settings.osdSample"));
    }

    /// <summary>A sample card, where and for as long as the notifications will come.</summary>
    private void OnTestNotify(object sender, RoutedEventArgs e) => _app.Notifier.Preview();

    /// <summary>A corner of the little screen: the notifications go there, and a sample card shows it.</summary>
    private void OnNotifySpot(object sender, RoutedEventArgs e)
    {
        if (!_osdSpotsReady || sender is not RadioButton { Tag: string tag } || !Enum.TryParse<NotifyCorner>(tag, out var corner)) return;
        _app.Config.Settings.NotifyCorner = corner;
        _app.Notifier.Preview();
    }

    // ── process lists ────────────────────────────────────────────────────

    /// <summary>The list a process combo adds to.</summary>
    private ObservableCollection<string>? ListOf(object? box) =>
        ReferenceEquals(box, DisabledInBox) ? _app.Config.Settings.DisabledIn
        : ReferenceEquals(box, SideButtonsBox) ? _app.Config.Settings.BlockSideButtonsIn
        : ReferenceEquals(box, ClipboardExcludedBox) ? _app.Config.Settings.ClipboardExcluded
        : ReferenceEquals(box, GesturesOffBox) ? _app.Config.Settings.GesturesOffIn : null;

    private void OnProcessDropDown(object? sender, EventArgs e)
    {
        if (sender is ComboBox box) ProcessCombo.Fill(box, ListOf(box));
    }

    private void OnProcessPicked(object? sender, EventArgs e)
    {
        if (sender is ComboBox box) ProcessCombo.AddPicked(box, ListOf(box));
    }

    private void OnProcessKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter || sender is not ComboBox box) return;
        ProcessCombo.AddTyped(box, ListOf(box));
        e.Handled = true;
    }

    private void OnAddDisabledIn(object sender, RoutedEventArgs e) => ProcessCombo.AddTyped(DisabledInBox, _app.Config.Settings.DisabledIn);

    private void OnAddSideButtons(object sender, RoutedEventArgs e) => ProcessCombo.AddTyped(SideButtonsBox, _app.Config.Settings.BlockSideButtonsIn);

    private void OnAddGesturesOff(object sender, RoutedEventArgs e) => ProcessCombo.AddTyped(GesturesOffBox, _app.Config.Settings.GesturesOffIn);

    private void OnPickGesturesOff(object sender, RoutedEventArgs e) => PickInto(sender, _app.Config.Settings.GesturesOffIn);

    private void OnGestureButton(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<Core.Input.MouseButton>(tag, out var button)) _app.Config.Settings.GestureButton = button;
    }

    private void OnPickDisabledIn(object sender, RoutedEventArgs e) => PickInto(sender, _app.Config.Settings.DisabledIn);

    private void OnPickSideButtons(object sender, RoutedEventArgs e) => PickInto(sender, _app.Config.Settings.BlockSideButtonsIn);

    private static void PickInto(object sender, ObservableCollection<string> list) =>
        WindowPicker.Pick(sender, name =>
        {
            if (!list.Contains(name)) list.Add(name);
        });

    private void OnRemoveChip(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ObservableCollection<string> list, DataContext: string item }) list.Remove(item);
    }

    // ── data ─────────────────────────────────────────────────────────────

    private void OnOpenData(object sender, RoutedEventArgs e)
    {
        _app.Achievements.Unlock("curious");
        ShellTools.OpenSpecial("KDesktopData");
    }

    /// <summary>«Última copia: …» under the automatic backup switch.</summary>
    private void ShowBackupStatus()
    {
        var list = AutoBackup.List(AutoBackup.FolderOf(_app.Config.Settings));
        var last = list.Count > 0 ? list[0] : default;
        AutoBackupStatus.Text = last.Path is null
            ? Loc.T("settings.autoBackupNone")
            : Loc.T("settings.autoBackupLast", last.Time.ToString("g", System.Globalization.CultureInfo.CurrentCulture));
    }

    /// <summary>The magnifier was turned on from «Probar» (and is turned off when leaving the page).</summary>
    private bool _zoomTesting;

    private void OnZoomTest(object sender, RoutedEventArgs e)
    {
        var magnifier = _app.Engine.Magnifier;
        if (magnifier.IsOn) magnifier.Off();
        else
        {
            var s = _app.Config.Settings;
            magnifier.Configure(_app.Engine.MagnifierOptions);
            magnifier.On(s.ZoomLevel);
            _zoomTesting = true;
        }
    }

    /// <summary>Turns the magnifier off if «Probar» turned it on (leaving the page or its section).</summary>
    private void StopZoomTest()
    {
        if (_zoomTesting) _app.Engine.Magnifier.Off();
        _zoomTesting = false;
    }

    /// <summary>A shape tile: the magnifier takes that shape.</summary>
    private void OnZoomMode(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<ZoomMode>(tag, out var mode)) _app.Config.Settings.ZoomMode = mode;
    }

    /// <summary>A size tile: the lens takes that size.</summary>
    private void OnZoomSize(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<ZoomLensSize>(tag, out var size)) _app.Config.Settings.ZoomLensSize = size;
    }

    /// <summary>A border tile: the lens gets that border (0: none).</summary>
    private void OnZoomBorder(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, System.Globalization.CultureInfo.InvariantCulture, out var border)) _app.Config.Settings.ZoomBorder = border;
    }

    private void OnZoomColors(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<ZoomColors>(tag, out var colors)) _app.Config.Settings.ZoomColors = colors;
    }

    private void OnCaptureFormat(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<ImageFileFormat>(tag, out var format)) _app.Config.Settings.CaptureFormat = format;
    }

    private void OnVideoFps(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, System.Globalization.CultureInfo.InvariantCulture, out var fps)) _app.Config.Settings.VideoFps = fps;
    }

    private void OnAnimationWidth(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, System.Globalization.CultureInfo.InvariantCulture, out var width)) _app.Config.Settings.AnimationWidth = width;
    }

    private void OnAnimationFps(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, System.Globalization.CultureInfo.InvariantCulture, out var fps)) _app.Config.Settings.AnimationFps = fps;
    }

    private void OnVideoQuality(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<VideoQuality>(tag, out var quality)) _app.Config.Settings.VideoQuality = quality;
    }

    private void OnRecordFormat(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<AudioFileFormat>(tag, out var format)) _app.Config.Settings.RecordFormat = format;
    }

    /// <summary>The borders of the tiles, in pixels.</summary>
    private static readonly int[] BorderTiles = [0, 3, 6, 10];

    /// <summary>Marks the tiles of the settings (lupa, captures and recordings).</summary>
    private void SelectZoomTiles()
    {
        var s = _app.Config.Settings;
        static void Mark(Panel picker, string value)
        {
            foreach (var tile in picker.Children.OfType<RadioButton>()) tile.IsChecked = (string)tile.Tag == value;
        }
        Mark(ZoomModePicker, s.ZoomMode.ToString());
        Mark(ZoomSizePicker, s.ZoomLensSize.ToString());
        // A border not of a tile (written by hand) marks the nearest one.
        var border = BorderTiles.MinBy(b => Math.Abs(b - s.ZoomBorder));
        Mark(ZoomBorderPicker, border.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Mark(ZoomColorsPicker, s.ZoomColors.ToString());
        Mark(CaptureFormatPicker, s.CaptureFormat.ToString());
        Mark(RecordFormatPicker, s.RecordFormat.ToString());
        Mark(VideoFpsPicker, s.VideoFps >= 60 ? "60" : "30");
        Mark(VideoQualityPicker, s.VideoQuality.ToString());
        Mark(AnimationWidthPicker, s.AnimationWidth is 480 or 800 ? s.AnimationWidth.ToString(System.Globalization.CultureInfo.InvariantCulture) : "0");
        Mark(AnimationFpsPicker, s.AnimationFps is 10 or 20 ? s.AnimationFps.ToString(System.Globalization.CultureInfo.InvariantCulture) : "15");
        Mark(GestureButtonPicker, s.GestureButton.ToString());
    }

    // ── captures, recordings and the lupa's border ───────────────────────

    /// <summary>The colours of the border's drop-down: K-Desktop's gold first, then the palette of the assistants' colours.</summary>
    public static IReadOnlyList<string> BorderColors { get; } = [Magnifier.DefaultBorderColor, .. Assistant.ColorSetting.Presets.Where(c => c != Magnifier.DefaultBorderColor)];

    public static readonly DependencyProperty ZoomBorderBrushProperty =
        DependencyProperty.Register(nameof(ZoomBorderBrush), typeof(Brush), typeof(SettingsPage), new PropertyMetadata(Brushes.Goldenrod));

    /// <summary>The lens's border colour, for the swatch and the border tiles.</summary>
    public Brush ZoomBorderBrush
    {
        get => (Brush)GetValue(ZoomBorderBrushProperty);
        set => SetValue(ZoomBorderBrushProperty, value);
    }

    /// <summary>The texts that depend on the settings: the example name, the seconds and minutes, the border colour.</summary>
    private void UpdateCaptureTexts()
    {
        var s = _app.Config.Settings;
        var culture = Loc.Instance.Culture;
        CaptureNameBox.PlaceholderText = CommandEngine.DefaultCaptureName;
        var example = CommandEngine.CaptureName(s.CaptureName, () => "Google Chrome", () => "YouTube", DateTime.Now) + Core.Imaging.ImageFiles.Extension(s.CaptureFormat);
        CaptureNameExample.Text = Loc.T("settings.captureNameExample", example);
        RecordNameBox.PlaceholderText = CommandEngine.DefaultRecordName;
        RecordNameExample.Text = Loc.T("settings.captureNameExample",
            CommandEngine.FileName(s.RecordName, CommandEngine.DefaultRecordName, () => "Google Chrome", () => "YouTube", DateTime.Now) + Core.Platform.AudioEncoders.Extension(s.RecordFormat));
        VideoNameBox.PlaceholderText = CommandEngine.DefaultVideoName;
        VideoNameExample.Text = Loc.T("settings.captureNameExample",
            CommandEngine.FileName(s.VideoName, CommandEngine.DefaultVideoName, () => "Google Chrome", () => "YouTube", DateTime.Now) + ".mp4");
        CaptureDelayText.Text = s.CaptureDelay > 0 ? Loc.T("settings.seconds", s.CaptureDelay.ToString(culture)) : Loc.T("settings.captureDelayNone");
        RecordSplitText.Text = s.RecordSplitMinutes > 0 ? Loc.T("settings.minutes", s.RecordSplitMinutes.ToString(culture)) : Loc.T("settings.recordSplitNone");
        ZoomAutoOffText.Text = s.ZoomAutoOff > 0 ? Loc.T("settings.seconds", s.ZoomAutoOff.ToString(culture)) : Loc.T("settings.zoomAutoOffNever");
        var rgb = Magnifier.ColorRef(s.ZoomBorderColor);
        var brush = new SolidColorBrush(Color.FromRgb((byte)rgb, (byte)(rgb >> 8), (byte)(rgb >> 16)));
        brush.Freeze();
        ZoomBorderBrush = brush;
        if (!ZoomColorBox.IsKeyboardFocusWithin) ZoomColorBox.Text = s.ZoomBorderColor;
    }

    /// <summary>«+ Fecha», «+ Programa»…: that part of the name goes where the text cursor is (after the usual name if empty).</summary>
    private void OnCaptureNameToken(object sender, RoutedEventArgs e) => AddNameToken(sender, CaptureNameBox, CommandEngine.DefaultCaptureName);

    private void OnRecordNameToken(object sender, RoutedEventArgs e) => AddNameToken(sender, RecordNameBox, CommandEngine.DefaultRecordName);

    private void OnVideoNameToken(object sender, RoutedEventArgs e) => AddNameToken(sender, VideoNameBox, CommandEngine.DefaultVideoName);

    /// <summary>A {date}, {time}, {app} or {title} into a file name, where the text cursor is (empty: from the default name).</summary>
    private static void AddNameToken(object sender, Wpf.Ui.Controls.TextBox box, string fallback)
    {
        if (sender is not FrameworkElement { Tag: string token }) return;
        if (string.IsNullOrEmpty(box.Text))
        {
            box.Text = fallback;
            box.CaretIndex = box.Text.Length;
        }
        var at = box.CaretIndex;
        var before = at > 0 && box.Text[at - 1] != ' ' ? " " : "";
        box.Text = box.Text.Insert(at, before + token);
        box.CaretIndex = at + before.Length + token.Length;
        box.Focus();
    }

    /// <summary>The «#RRGGBB» box: a valid colour is saved at once; anything else waits until it is one.</summary>
    private void OnZoomColorTyped(object sender, TextChangedEventArgs e)
    {
        if (!ZoomColorBox.IsKeyboardFocusWithin) return;
        var text = ZoomColorBox.Text.Trim();
        if (!text.StartsWith('#')) text = "#" + text;
        if (text.Length == 7 && int.TryParse(text.AsSpan(1), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out _))
            _app.Config.Settings.ZoomBorderColor = text.ToUpperInvariant();
    }

    private void OnPickZoomColor(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string hex }) return;
        _app.Config.Settings.ZoomBorderColor = hex;
        ZoomColorBox.Text = hex;
        ZoomColorSwatch.IsChecked = false;
    }

    private void OnOpenCaptureFolder(object sender, RoutedEventArgs e) =>
        OpenFolder(CommandEngine.FolderFor(null, _app.Config.Settings.CaptureFolder, Environment.SpecialFolder.MyPictures));

    private void OnOpenVideoFolder(object sender, RoutedEventArgs e) =>
        OpenFolder(CommandEngine.FolderFor(null, _app.Config.Settings.VideoFolder, Environment.SpecialFolder.MyVideos));

    private void OnBrowseVideoFolder(object sender, RoutedEventArgs e)
    {
        var s = _app.Config.Settings;
        var dlg = new OpenFolderDialog { Title = Loc.T("editor.chooseFolder"), InitialDirectory = CommandEngine.FolderFor(null, s.VideoFolder, Environment.SpecialFolder.MyVideos) };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true) s.VideoFolder = dlg.FolderName;
    }

    private void OnOpenRecordFolder(object sender, RoutedEventArgs e) =>
        OpenFolder(CommandEngine.FolderFor(null, _app.Config.Settings.RecordFolder, Environment.SpecialFolder.MyMusic));

    private static void OpenFolder(string folder)
    {
        Directory.CreateDirectory(folder);
        ProcessLauncher.Launch(new LaunchSpec("explorer.exe", $"\"{folder}\""), asAdmin: false);
    }

    private void UpdateZoomTest()
    {
        var on = _app.Engine.Magnifier.IsOn;
        if (!on) _zoomTesting = false;
        ZoomTestButton.Content = Loc.T(on ? "settings.zoomTestStop" : "settings.zoomTest");
        ZoomTestButton.Icon = new Wpf.Ui.Controls.SymbolIcon(on ? Wpf.Ui.Controls.SymbolRegular.ZoomOut24 : Wpf.Ui.Controls.SymbolRegular.ZoomIn24);
    }

    private void OnBrowseCaptureFolder(object sender, RoutedEventArgs e)
    {
        var s = _app.Config.Settings;
        var dlg = new OpenFolderDialog { Title = Loc.T("editor.chooseFolder"), InitialDirectory = CommandEngine.FolderFor(null, s.CaptureFolder, Environment.SpecialFolder.MyPictures) };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true) s.CaptureFolder = dlg.FolderName;
    }

    private void OnBrowseRecordFolder(object sender, RoutedEventArgs e)
    {
        var s = _app.Config.Settings;
        var dlg = new OpenFolderDialog { Title = Loc.T("editor.chooseFolder"), InitialDirectory = CommandEngine.FolderFor(null, s.RecordFolder, Environment.SpecialFolder.MyMusic) };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true) s.RecordFolder = dlg.FolderName;
    }

    private void OnBrowseBackupFolder(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = Loc.T("editor.chooseFolder"), InitialDirectory = AutoBackup.FolderOf(_app.Config.Settings) };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true)
        {
            _app.Config.Settings.AutoBackupFolder = dlg.FolderName;
            ShowBackupStatus();
        }
    }

    private async void OnBackupNow(object sender, RoutedEventArgs e)
    {
        try
        {
            if (await _app.BackupIfDueAsync(force: true) is { } path)
                _app.Ui.ShowNotice(Loc.T("settings.backupDone", Path.GetFileName(path)), OsdKind.Success);
        }
        catch (Exception ex)
        {
            _app.Ui.ShowNotice(Loc.T("settings.backupError", ex.Message), OsdKind.Warning);
        }
        ShowBackupStatus();
    }

    private void OnOpenBackups(object sender, RoutedEventArgs e)
    {
        var folder = AutoBackup.FolderOf(_app.Config.Settings);
        Directory.CreateDirectory(folder);
        ProcessLauncher.Launch(new LaunchSpec("explorer.exe", $"\"{folder}\""), asAdmin: false);
    }

    private void OnOpenLog(object sender, RoutedEventArgs e)
    {
        var log = Path.Combine(AppPaths.LogDir, "kdesktop.log");
        if (File.Exists(log)) ProcessLauncher.Launch(new LaunchSpec(log), asAdmin: false);
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = Loc.T("settings.archiveFilter") + "|*.zip",
            FileName = $"K-Desktop {DateTime.Now:yyyy-MM-dd}.zip",
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            SaveAll();
            DataArchive.Export(dlg.FileName);
            _app.Ui.ShowNotice(Loc.T("settings.exported"), OsdKind.Success);
            _app.Achievements.Unlock("export");
        }
        catch (Exception ex)
        {
            Log.Error("Error exportando la copia", ex);
            _app.Ui.ShowNotice(Loc.T("settings.exportError"), OsdKind.Warning);
        }
    }

    private void SaveAll()
    {
        _app.Store.SaveNow();
        _app.Achievements.Flush();
    }

    private async void OnImport(object sender, RoutedEventArgs e)
    {
        // A .zip from "Exportar copia", or a bare config.json (older copies).
        var dlg = new OpenFileDialog { Filter = Loc.T("settings.archiveFilter") + "|*.zip;*.json" };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        DataArchive.Contents? archive = null;
        AppConfig config;
        try
        {
            if (Path.GetExtension(dlg.FileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                archive = DataArchive.Read(dlg.FileName);
                config = archive.Config;
            }
            else config = Json.Deserialize<AppConfig>(await File.ReadAllTextAsync(dlg.FileName)) ?? throw new InvalidDataException();
        }
        catch (Exception ex)
        {
            Log.Error("Error leyendo la copia a importar", ex);
            _app.Ui.ShowNotice(Loc.T("settings.importError"), OsdKind.Warning);
            return;
        }
        if (!await Confirm(Loc.T(archive is null ? "settings.importConfirmJson" : "settings.importConfirm"))) return;

        try
        {
            // What is replaced is kept first, in case the copy was not the right one.
            SaveAll();
            Directory.CreateDirectory(AppPaths.BackupDir);
            DataArchive.Export(Path.Combine(AppPaths.BackupDir, $"antes de importar {DateTime.Now:yyyy-MM-dd HHmmss}.zip"));

            if (archive is not null)
            {
                DataArchive.ExtractFiles(archive);
                if (archive.StatsJson is { } stats) _app.Achievements.Replace(stats);
            }
            _app.ReplaceConfig(config);
            _app.ShowMainWindow(w => w.Navigate("commands"));
            _app.Ui.ShowNotice(Loc.T("settings.imported"), OsdKind.Success);
            _app.Achievements.Unlock("import");
            if (archive is not null) await _app.OfferMissingAssistantsAsync(archive.Assistants);
        }
        catch (Exception ex)
        {
            Log.Error("Error importando la copia", ex);
            _app.Ui.ShowNotice(Loc.T("settings.importError"), OsdKind.Warning);
        }
    }

    private async void OnResetAchievements(object sender, RoutedEventArgs e)
    {
        if (!await Confirm(Loc.T("ach.resetConfirm"))) return;
        _app.Achievements.Reset();
        _app.Ui.ShowNotice(Loc.T("ach.resetDone"), OsdKind.Success);
    }

    private static async Task<bool> Confirm(string text)
    {
        var box = new Wpf.Ui.Controls.MessageBox
        {
            Title = "K-Desktop",
            Content = text,
            PrimaryButtonText = Loc.T("common.continue"),
            CloseButtonText = Loc.T("common.cancel"),
        };
        return await box.ShowCenteredAsync() == Wpf.Ui.Controls.MessageBoxResult.Primary;
    }
}
