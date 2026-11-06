using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using KDesktop.Core.Localization;

namespace KDesktop.Core.Model;

public enum ActionKind
{
    RunApp, OpenFolder, OpenUrl, AppControl, RunScript,
    SendInput, Volume, PlaySound,
    TopMost, HiddenFiles, ToggleDisabledIn, ShowMessage, Power,
    OpenQuickMenu, CommandControl, Wait,
    PlayMacro, AudioOutput, KBoard, Launcher, HttpRequest,
    Window, Clipboard, WakeOnLan, Display, PowerPlan, WindowsTheme, Radio, Condition,
    Screenshot, AudioRecord, Magnifier, Dictate, ScreenText,
    AssistantExtra, AssistantAsk, AssistantSay, AssistantBrain,
    ShowNotification, Files, AudioInput, Media, KeepAwake, SendToPhone, AssistantChat, Arrangement, ColorPicker, Ruler,
    VideoRecord, AssistantTool, CalendarAdd, CalendarJoin, MailSend, TelegramSend, Panel, Say,
}

public enum WindowMode { Normal, Minimized, Maximized, Hidden }
public enum ProcessPriorityLevel { Idle, BelowNormal, Normal, AboveNormal, High, RealTime }
public enum AppControlMode { Activate, Close, WaitFor, TopMost }

/// <summary>«Siempre visible» of «Controlar aplicación»: switch it, or put it on or off.</summary>
public enum TopMostChange { Toggle, On, Off }
public enum WaitCondition { Activated, Opened, Closed }
public enum SendInputMode { Keys, Text, MouseMoveTo, MouseMoveBy }
public enum VolumeMode { Set, Up, Down, ToggleMute, Mute, Unmute }

/// <summary>What «Volumen» changes: the speakers, the microphone, one program, or the program in front.</summary>
public enum VolumeTarget { System, Microphone, App, ForegroundApp }
public enum PowerMode { Shutdown, Restart, LogOff, SwitchUser, Lock, Sleep, Hibernate }
public enum CommandControlMode { Run, Enable, Disable, Toggle }

/// <summary>What «Comandos» acts on: a command or an event.</summary>
public enum CommandControlTarget { Command, Event }
public enum ScriptShell { Cmd, PowerShell, VBScript }

/// <summary>Base class of every action a command can perform.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RunAppAction), "runApp")]
[JsonDerivedType(typeof(OpenFolderAction), "openFolder")]
[JsonDerivedType(typeof(OpenUrlAction), "openUrl")]
[JsonDerivedType(typeof(AppControlAction), "appControl")]
[JsonDerivedType(typeof(RunScriptAction), "runScript")]
[JsonDerivedType(typeof(SendInputAction), "sendInput")]
[JsonDerivedType(typeof(VolumeAction), "volume")]
[JsonDerivedType(typeof(PlaySoundAction), "playSound")]
[JsonDerivedType(typeof(SayAction), "say")]
[JsonDerivedType(typeof(TopMostAction), "topMost")]
[JsonDerivedType(typeof(HiddenFilesAction), "hiddenFiles")]
[JsonDerivedType(typeof(ToggleDisabledInAction), "toggleDisabledIn")]
[JsonDerivedType(typeof(ShowMessageAction), "showMessage")]
[JsonDerivedType(typeof(ShowNotificationAction), "showNotification")]
[JsonDerivedType(typeof(CalendarAddAction), "calendarAdd")]
[JsonDerivedType(typeof(CalendarJoinAction), "calendarJoin")]
[JsonDerivedType(typeof(MailSendAction), "mailSend")]
[JsonDerivedType(typeof(TelegramSendAction), "telegramSend")]
[JsonDerivedType(typeof(FilesAction), "files")]
[JsonDerivedType(typeof(PowerAction), "power")]
[JsonDerivedType(typeof(OpenQuickMenuAction), "quickMenu")]
[JsonDerivedType(typeof(CommandControlAction), "commandControl")]
[JsonDerivedType(typeof(WaitAction), "wait")]
[JsonDerivedType(typeof(PlayMacroAction), "playMacro")]
[JsonDerivedType(typeof(AudioOutputAction), "audioOutput")]
[JsonDerivedType(typeof(AudioInputAction), "audioInput")]
[JsonDerivedType(typeof(KBoardAction), "kboard")]
[JsonDerivedType(typeof(LauncherAction), "launcher")]
[JsonDerivedType(typeof(HttpRequestAction), "httpRequest")]
[JsonDerivedType(typeof(WindowAction), "window")]
[JsonDerivedType(typeof(ClipboardAction), "clipboard")]
[JsonDerivedType(typeof(WakeOnLanAction), "wakeOnLan")]
[JsonDerivedType(typeof(DisplayAction), "display")]
[JsonDerivedType(typeof(PowerPlanAction), "powerPlan")]
[JsonDerivedType(typeof(WindowsThemeAction), "windowsTheme")]
[JsonDerivedType(typeof(RadioAction), "radio")]
[JsonDerivedType(typeof(MediaAction), "media")]
[JsonDerivedType(typeof(KeepAwakeAction), "keepAwake")]
[JsonDerivedType(typeof(SendToPhoneAction), "sendToPhone")]
[JsonDerivedType(typeof(ConditionAction), "condition")]
[JsonDerivedType(typeof(ScreenshotAction), "screenshot")]
[JsonDerivedType(typeof(AudioRecordAction), "audioRecord")]
[JsonDerivedType(typeof(VideoRecordAction), "videoRecord")]
[JsonDerivedType(typeof(MagnifierAction), "magnifier")]
[JsonDerivedType(typeof(DictateAction), "dictate")]
[JsonDerivedType(typeof(ScreenTextAction), "screenText")]
[JsonDerivedType(typeof(ColorPickerAction), "colorPicker")]
[JsonDerivedType(typeof(RulerAction), "ruler")]
[JsonDerivedType(typeof(AssistantExtraAction), "assistantExtra")]
[JsonDerivedType(typeof(AssistantAskAction), "assistantAsk")]
[JsonDerivedType(typeof(AssistantSayAction), "assistantSay")]
[JsonDerivedType(typeof(AssistantBrainAction), "assistantBrain")]
[JsonDerivedType(typeof(AssistantChatAction), "assistantChat")]
[JsonDerivedType(typeof(AssistantToolAction), "assistantTool")]
[JsonDerivedType(typeof(ArrangementAction), "arrangement")]
[JsonDerivedType(typeof(PanelAction), "panel")]
public abstract partial class CommandAction : ObservableObject
{
    [ObservableProperty] private bool _enabled = true;

    /// <summary>How far in the editor shows it: inside the block of a «Si…» (see <see cref="Command.Indent"/>).</summary>
    [ObservableProperty]
    [property: JsonIgnore] private int _indent;

    /// <summary>
    /// «Guardar en variable»: the name under which what it gives is kept for the rest of the command ({name}); null: only
    /// in {resultado}. Only for the actions that give something (<see cref="GivesResult"/>).
    /// </summary>
    [ObservableProperty] private string? _saveAs;

    /// <summary>Whether it gives something to the next actions ({resultado}): the text read, a web answer, a file…</summary>
    [JsonIgnore] public virtual bool GivesResult => false;

    [JsonIgnore] public abstract ActionKind Kind { get; }

    [JsonIgnore] public ActionInfo Info => ActionCatalog.Get(Kind);

    /// <summary>One-line, human readable description of what the action does (localised).</summary>
    [JsonIgnore] public abstract string Summary { get; }

    /// <summary>
    /// The name of what a summary points to (command, event, menu): «…» while none is chosen, and <paramref name="goneKey"/>
    /// when the one chosen was deleted (its id means nothing to anyone).
    /// </summary>
    internal static string Shown(string id, string? name, string goneKey) =>
        !string.IsNullOrWhiteSpace(name) ? name : string.IsNullOrWhiteSpace(id) ? "…" : Loc.T(goneKey);

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is not nameof(Summary)) base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(Summary)));
    }

    /// <summary>Re-evaluates <see cref="Summary"/> (after a language change).</summary>
    public void RefreshSummary() => base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(Summary)));

    /// <summary>A display-only property (not a change to save).</summary>
    public virtual bool IsTransient(string? property) => property is nameof(Summary) or nameof(Indent) or nameof(GivesResult);

    public CommandAction Clone() => Json.Clone(this);

    protected static string Or(string? value, string fallbackKey) => string.IsNullOrWhiteSpace(value) ? Loc.T(fallbackKey) : value;
}

// ── Applications ──────────────────────────────────────────────────────────

public partial class RunAppAction : CommandAction
{
    [ObservableProperty] private string _path = string.Empty;
    [ObservableProperty] private string _arguments = string.Empty;
    [ObservableProperty] private string _workingDirectory = string.Empty;
    [ObservableProperty] private WindowMode _windowMode = WindowMode.Normal;
    [ObservableProperty] private ProcessPriorityLevel _priority = ProcessPriorityLevel.Normal;
    [ObservableProperty] private bool _topMost;
    [ObservableProperty] private bool _runAsAdmin;

    public override ActionKind Kind => ActionKind.RunApp;
    public override string Summary =>
        (RunAsAdmin ? "🛡 " : "") + Or(System.IO.Path.GetFileName(Path.TrimEnd('\\')), "summary.noPath") +
        (string.IsNullOrWhiteSpace(Arguments) ? "" : "  " + Arguments);
}

public partial class OpenFolderAction : CommandAction
{
    /// <summary>Key of a <see cref="SpecialFolders"/> entry; when null <see cref="Path"/> is used.</summary>
    [ObservableProperty] private string? _special;
    [ObservableProperty] private string _path = string.Empty;

    public override ActionKind Kind => ActionKind.OpenFolder;
    public override string Summary => Special is not null ? SpecialFolders.DisplayName(Special) : Or(Path, "summary.noFolder");
}

public partial class OpenUrlAction : CommandAction
{
    [ObservableProperty] private string _url = string.Empty;

    /// <summary>Browser id (see <see cref="Browsers"/>); empty = default browser.</summary>
    [ObservableProperty] private string _browser = string.Empty;
    [ObservableProperty] private bool _newWindow;
    [ObservableProperty] private bool _incognito;

    public override ActionKind Kind => ActionKind.OpenUrl;
    public override string Summary => Or(Url, "summary.noUrl") +
        (Browsers.Get(Browser) is { } b ? $"  ·  {b.Name}" : "") +
        (Incognito ? "  ·  " + Loc.T("summary.incognito") : "");
}

public partial class AppControlAction : CommandAction
{
    [ObservableProperty] private AppControlMode _mode = AppControlMode.Activate;
    [ObservableProperty] private string _processName = string.Empty;

    /// <summary>Close: kill instead of asking politely. Activate: wait until it is in the foreground.</summary>
    [ObservableProperty] private bool _force;
    [ObservableProperty] private WaitCondition _waitFor = WaitCondition.Opened;
    [ObservableProperty] private TopMostChange _topMost;

    /// <summary>Maximum time to wait, in seconds (0 = forever).</summary>
    [ObservableProperty] private int _timeoutSeconds;

    /// <summary>
    /// Close with <see cref="Force"/>: ask it to close first and kill only what is left after a moment (an assistant's
    /// «end_process»). Not saved: only commands made for the occasion use it.
    /// </summary>
    [JsonIgnore] public bool AskFirst { get; set; }

    public override ActionKind Kind => ActionKind.AppControl;
    public override string Summary
    {
        get
        {
            var name = string.IsNullOrWhiteSpace(ProcessName) ? "?" : ProcessName;
            return Mode switch
            {
                AppControlMode.Activate => Loc.T("summary.activate", name),
                AppControlMode.Close => Loc.T(Force ? "summary.kill" : "summary.close", name),
                AppControlMode.TopMost => Loc.T($"summary.topMost.{TopMost}", name),
                _ => Loc.T($"summary.waitFor.{WaitFor}", name),
            };
        }
    }
}

public partial class RunScriptAction : CommandAction
{
    [ObservableProperty] private ScriptShell _shell = ScriptShell.Cmd;
    [ObservableProperty] private string _script = string.Empty;
    [ObservableProperty] private WindowMode _windowMode = WindowMode.Hidden;
    [ObservableProperty] private bool _runAsAdmin;
    [ObservableProperty] private bool _waitForExit;

    /// <summary>What it writes, when it is waited for and runs hidden (Windows Script Host has no console).</summary>
    public override bool GivesResult => WaitForExit && WindowMode == WindowMode.Hidden && Shell != ScriptShell.VBScript;

    partial void OnShellChanged(ScriptShell value) => OnPropertyChanged(nameof(GivesResult));
    partial void OnWindowModeChanged(WindowMode value) => OnPropertyChanged(nameof(GivesResult));
    partial void OnWaitForExitChanged(bool value) => OnPropertyChanged(nameof(GivesResult));

    public override ActionKind Kind => ActionKind.RunScript;
    public override string Summary
    {
        get
        {
            var first = Script.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
            return $"{Loc.T($"enum.shell.{Shell}")}: {Or(first, "summary.empty")}";
        }
    }
}

// ── Input and sound ──────────────────────────────────────────────────────

public partial class SendInputAction : CommandAction
{
    [ObservableProperty] private SendInputMode _mode = SendInputMode.Keys;

    /// <summary>Keys: "CTRL + C". Text: literal text. Mouse: "x,y".</summary>
    [ObservableProperty] private string _value = string.Empty;

    /// <summary>What each mode had while switching between them in the editor: keys, text and a position are not the same thing.</summary>
    private readonly Dictionary<SendInputMode, string> _valueByMode = [];

    partial void OnModeChanged(SendInputMode oldValue, SendInputMode newValue)
    {
        _valueByMode[oldValue] = Value;
        Value = _valueByMode.GetValueOrDefault(newValue, string.Empty);
    }

    partial void OnValueChanged(string value)
    {
        OnPropertyChanged(nameof(MouseX));
        OnPropertyChanged(nameof(MouseY));
    }

    /// <summary>The mouse modes' «x,y», one number at a time (the editor's two boxes).</summary>
    [JsonIgnore]
    public int MouseX
    {
        get => Coordinate(0);
        set => Value = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{value},{MouseY}");
    }

    [JsonIgnore]
    public int MouseY
    {
        get => Coordinate(1);
        set => Value = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{MouseX},{value}");
    }

    private int Coordinate(int index)
    {
        var parts = Value.Split(',');
        return parts.Length == 2 && int.TryParse(parts[index].Trim(), System.Globalization.NumberStyles.AllowLeadingSign,
            System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0;
    }

    public override bool IsTransient(string? property) => property is nameof(MouseX) or nameof(MouseY) || base.IsTransient(property);

    public override ActionKind Kind => ActionKind.SendInput;
    public override string Summary => Loc.T($"summary.send.{Mode}", string.IsNullOrEmpty(Value) ? "?" : Value);
}

public partial class VolumeAction : CommandAction
{
    [ObservableProperty] private VolumeTarget _target = VolumeTarget.System;

    /// <summary>The program, for <see cref="VolumeTarget.App"/>.</summary>
    [ObservableProperty] private string _processName = string.Empty;

    /// <summary>
    /// Speakers or microphone: that device (its Windows id) instead of the default one; empty = the default. Declared
    /// after <see cref="Target"/>: changing the target forgets it (a speaker is not a microphone), also while loading.
    /// </summary>
    [ObservableProperty] private string _device = string.Empty;

    /// <summary>The device's name when it was chosen, to show it while it is not connected.</summary>
    [ObservableProperty] private string _deviceName = string.Empty;

    partial void OnTargetChanged(VolumeTarget value)
    {
        Device = string.Empty;
        DeviceName = string.Empty;
    }

    [ObservableProperty] private VolumeMode _mode = VolumeMode.Set;

    /// <summary>Set: target level (0-100). Up/Down: step in % (0 = use the media keys; other targets: 5).</summary>
    [ObservableProperty] private int _value = 50;
    [ObservableProperty] private bool _showOsd = true;

    /// <summary>Up/Down of anything but the speakers have no media keys: 0 means this step.</summary>
    public const int DefaultStep = 5;

    public override ActionKind Kind => ActionKind.Volume;
    public override string Summary
    {
        get
        {
            // A chosen device: its name after the rest («Volumen al 50 %  ·  Auriculares»).
            var device = Device.Length > 0 && Target is VolumeTarget.System or VolumeTarget.Microphone
                ? "  ·  " + (DeviceName.Length > 0 ? DeviceName : "?") : "";
            if (Target == VolumeTarget.System)
                return (Device.Length > 0 && Mode is VolumeMode.Up or VolumeMode.Down && Value <= 0 ? Mode switch
                {
                    VolumeMode.Up => Loc.T("summary.volume.upBy", DefaultStep),
                    _ => Loc.T("summary.volume.downBy", DefaultStep),
                } : Mode switch
                {
                    VolumeMode.Set => Loc.T("summary.volume.set", Value),
                    VolumeMode.Up => Value > 0 ? Loc.T("summary.volume.upBy", Value) : Loc.T("summary.volume.up"),
                    VolumeMode.Down => Value > 0 ? Loc.T("summary.volume.downBy", Value) : Loc.T("summary.volume.down"),
                    VolumeMode.Mute => Loc.T("summary.volume.muteOn"),
                    VolumeMode.Unmute => Loc.T("summary.volume.muteOff"),
                    _ => Loc.T("summary.volume.mute"),
                }) + device;
            var step = Value > 0 ? Value : DefaultStep;
            var what = Mode switch
            {
                VolumeMode.Set => Loc.T("summary.level.set", Value),
                VolumeMode.Up => Loc.T("summary.level.up", step),
                VolumeMode.Down => Loc.T("summary.level.down", step),
                VolumeMode.Mute => Loc.T("summary.level.mute"),
                VolumeMode.Unmute => Loc.T("summary.level.unmute"),
                _ => Loc.T("summary.level.toggleMute"),
            };
            var who = Target switch
            {
                VolumeTarget.Microphone => Loc.T("enum.volumeTarget.Microphone"),
                VolumeTarget.ForegroundApp => Loc.T("enum.volumeTarget.ForegroundApp"),
                _ => string.IsNullOrWhiteSpace(ProcessName) ? "?" : ProcessName.Trim(),
            };
            return $"{who}: {what}{device}";
        }
    }
}

/// <summary>A playback device chosen in "Audio output" (the name is kept to show it while it is disconnected).</summary>
public sealed class AudioDeviceRef
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public partial class AudioOutputAction : CommandAction
{
    /// <summary>Devices to rotate through, in order. Empty = every connected device.</summary>
    public ObservableCollection<AudioDeviceRef> Devices
    {
        get;
        set
        {
            if (field is not null) field.CollectionChanged -= OnDevicesChanged;
            field = value ?? [];
            field.CollectionChanged += OnDevicesChanged;
        }
    } = [];

    /// <summary>Also make it the default communications device (calls, Teams, Discord…).</summary>
    [ObservableProperty] private bool _communications = true;
    [ObservableProperty] private bool _showOsd = true;

    /// <summary>Sound played on the new device right after switching (empty = none).</summary>
    [ObservableProperty] private string? _sound;

    public AudioOutputAction() => Devices.CollectionChanged += OnDevicesChanged;

    private void OnDevicesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(Devices));

    /// <summary>The microphones instead of the speakers («Entrada de audio»).</summary>
    [JsonIgnore] public virtual bool IsInput => false;

    public override ActionKind Kind => ActionKind.AudioOutput;
    public override string Summary => Devices.Count switch
    {
        0 => Loc.T(IsInput ? "summary.audioIn.all" : "summary.audio.all"),
        1 => Loc.T("summary.audio.one", Devices[0].Name),
        _ => string.Join("  →  ", Devices.Select(d => d.Name)),
    };
}

/// <summary>«Entrada de audio»: the same as the output, with the recording devices (microphones).</summary>
public sealed class AudioInputAction : AudioOutputAction
{
    public override bool IsInput => true;
    public override ActionKind Kind => ActionKind.AudioInput;
}

public partial class PlaySoundAction : CommandAction
{
    [ObservableProperty] private string _sound = string.Empty;
    [ObservableProperty] private bool _wait;

    public override ActionKind Kind => ActionKind.PlaySound;
    public override string Summary => Or(System.IO.Path.GetFileNameWithoutExtension(Sound), "summary.noSound") +
        (Wait ? "  ·  " + Loc.T("summary.wait") : "");
}

/// <summary>
/// «Decir en voz alta» (5.1.0): K-Desktop says a text with Paradee (English only), variables expanded: an event («the copy
/// finished»), a reminder in a command, or what is selected ({seleccion}). Without Paradee downloaded it says nothing.
/// </summary>
public partial class SayAction : CommandAction
{
    [ObservableProperty] private string _text = string.Empty;

    /// <summary>A Paradee voice (af_heart…); empty: the one of Options › Voz para hablar.</summary>
    [ObservableProperty] private string _voice = string.Empty;

    /// <summary>The command waits until it has been said.</summary>
    [ObservableProperty] private bool _wait;

    public override ActionKind Kind => ActionKind.Say;

    public override string Summary => (Text.Trim().Length == 0 ? Loc.T("summary.sayEmpty") : $"«{Text.Trim()}»") +
        (Wait ? "  ·  " + Loc.T("summary.wait") : "");
}

// ── Windows and system ───────────────────────────────────────────────────

public partial class TopMostAction : CommandAction
{
    [ObservableProperty] private bool _showOsd = true;
    public override ActionKind Kind => ActionKind.TopMost;
    public override string Summary => Loc.T("action.TopMost.desc");
}

public partial class HiddenFilesAction : CommandAction
{
    [ObservableProperty] private bool _showOsd = true;
    public override ActionKind Kind => ActionKind.HiddenFiles;
    public override string Summary => Loc.T("action.HiddenFiles.desc");
}

/// <summary>
/// Only read from configurations of older versions: it is now a hotkey of its own (Settings › Desactivar en), and
/// <see cref="AppConfig.Upgrade"/> turns it into that hotkey.
/// </summary>
public partial class ToggleDisabledInAction : CommandAction
{
    [ObservableProperty] private bool _showOsd = true;
    public override ActionKind Kind => ActionKind.ToggleDisabledIn;
    public override string Summary => Loc.T("action.ToggleDisabledIn.desc");
}

public partial class ShowMessageAction : CommandAction
{
    [ObservableProperty] private string _text = string.Empty;
    [ObservableProperty] private double _seconds = 3;
    [ObservableProperty] private bool _countdown;
    [ObservableProperty] private bool _wait;

    public override ActionKind Kind => ActionKind.ShowMessage;
    public override string Summary => $"\"{(string.IsNullOrWhiteSpace(Text) ? "…" : Text)}\"  ·  {Seconds:0.#} s";
}

/// <summary>The colour of a notification card.</summary>
public enum NotifyColor { Gold, Blue, Green, Red, Purple }

/// <summary>Where «Mostrar notificación» goes: the corner of Options, or one of its own.</summary>
public enum NotifyPlace { Settings, BottomRight, TopRight, BottomLeft, TopLeft }

/// <summary>What clicking a notification does.</summary>
public enum NotifyClick { Nothing, Open, RunCommand }

/// <summary>
/// «Mostrar notificación»: a card like the achievements', with your title, text, icon, colour and sound, in a corner;
/// clicking it can open something or run a command. While something is full screen it follows Options (show, wait, hide).
/// </summary>
public partial class ShowNotificationAction : CommandAction
{
    /// <summary>The sound of Options › OSD › Notificaciones (the one all notifications share).</summary>
    public const string GlobalSound = "@global";

    /// <summary>Default sound: the global one (empty: none).</summary>
    public const string DefaultSound = GlobalSound;

    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _text = string.Empty;

    /// <summary>Icon as in the commands («kd:Symbol:colour», a library icon or an image); null: a bell.</summary>
    [ObservableProperty] private string? _icon;
    [ObservableProperty] private NotifyColor _color = NotifyColor.Gold;
    [ObservableProperty] private string? _sound = DefaultSound;

    /// <summary>Seconds on screen; 0: the ones of Options.</summary>
    [ObservableProperty] private double _seconds;
    [ObservableProperty] private NotifyPlace _place = NotifyPlace.Settings;
    [ObservableProperty] private NotifyClick _onClick = NotifyClick.Nothing;

    /// <summary>What «Open» opens: a file, a folder or a web address.</summary>
    [ObservableProperty] private string _target = string.Empty;
    [ObservableProperty] private string _commandId = string.Empty;

    /// <summary>The next action waits until the card is gone.</summary>
    [ObservableProperty] private bool _wait;

    public override ActionKind Kind => ActionKind.ShowNotification;
    public override string Summary =>
        $"\"{(string.IsNullOrWhiteSpace(Title) ? "…" : Title)}\"" + (Seconds > 0 ? $"  ·  {Seconds:0.#} s" : "");
}

public partial class PowerAction : CommandAction
{
    [ObservableProperty] private PowerMode _mode = PowerMode.Shutdown;
    [ObservableProperty] private int _delaySeconds = 10;
    [ObservableProperty] private bool _showOsd = true;

    public override ActionKind Kind => ActionKind.Power;
    public override string Summary => PowerNames.Of(Mode) + (DelaySeconds > 0 ? "  ·  " + Loc.T("summary.powerDelay", DelaySeconds) : "");
}

// ── K-Desktop ─────────────────────────────────────────────────────────────

public partial class OpenQuickMenuAction : CommandAction
{
    [ObservableProperty] private string _menuId = string.Empty;

    /// <summary>Display-only cache of the menu name (resolved by the UI).</summary>
    [ObservableProperty]
    [property: JsonIgnore] private string? _menuName;

    public override ActionKind Kind => ActionKind.OpenQuickMenu;
    public override string Summary => Loc.T("summary.openMenu", CommandAction.Shown(MenuId, MenuName, "summary.gone"));
}

/// <summary>
/// Only read from configurations of older versions: the launcher has its own hotkey and options now (Settings ›
/// Lanzador), and <see cref="AppConfig.Upgrade"/> moves it there.
/// </summary>
public partial class LauncherAction : CommandAction
{
    [ObservableProperty] private bool _includeApps = true;
    [ObservableProperty] private bool _webSearch = true;

    public override ActionKind Kind => ActionKind.Launcher;
    public override string Summary => Loc.T("settings.launcher");
}

public partial class CommandControlAction : CommandAction
{
    [ObservableProperty] private CommandControlMode _mode = CommandControlMode.Run;
    [ObservableProperty] private CommandControlTarget _target = CommandControlTarget.Command;
    [ObservableProperty] private string _commandId = string.Empty;

    /// <summary>The event, when <see cref="Target"/> is <see cref="CommandControlTarget.Event"/>.</summary>
    [ObservableProperty] private string _eventId = string.Empty;

    [ObservableProperty]
    [property: JsonIgnore] private string? _commandName;

    [ObservableProperty]
    [property: JsonIgnore] private string? _eventName;

    public override ActionKind Kind => ActionKind.CommandControl;
    public override string Summary => Target == CommandControlTarget.Event
        ? Loc.T($"summary.event.{Mode}", Shown(EventId, EventName, "summary.gone"))
        : Loc.T($"summary.command.{Mode}", Shown(CommandId, CommandName, "summary.commandGone"));
}

public partial class WaitAction : CommandAction
{
    [ObservableProperty] private double _seconds = 1;
    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty] private bool _countdown;

    public override ActionKind Kind => ActionKind.Wait;
    public override string Summary => Loc.T("summary.waitSeconds", Seconds) + (string.IsNullOrWhiteSpace(Message) ? "" : $"  ·  \"{Message}\"");
}

public partial class PlayMacroAction : CommandAction
{
    [ObservableProperty] private string _macroId = string.Empty;

    /// <summary>How many times the macro is played.</summary>
    [ObservableProperty] private int _repeat = 1;

    /// <summary>Repeats until SHIFT + Escape is pressed (ignores <see cref="Repeat"/>).</summary>
    [ObservableProperty] private bool _untilStopped;

    /// <summary>Playback speed (1 = as recorded, 2 = twice as fast…).</summary>
    [ObservableProperty] private double _speed = 1;

    /// <summary>Pause between repetitions, in milliseconds.</summary>
    [ObservableProperty] private int _repeatDelay;

    [ObservableProperty] private bool _showOsd = true;

    [ObservableProperty]
    [property: JsonIgnore] private string? _macroName;

    public override ActionKind Kind => ActionKind.PlayMacro;
    public override string Summary =>
        Loc.T("summary.playMacro", string.IsNullOrWhiteSpace(MacroName) ? "?" : MacroName) +
        (UntilStopped ? "  ·  ∞" : Repeat > 1 ? $"  ·  ×{Repeat}" : "") +
        (Math.Abs(Speed - 1) > 0.001 ? $"  ·  {Speed:0.##}x" : "");
}

/// <summary>«Disposición de ventanas» (E1, 5.0.375): puts the windows as a disposición of the page «Disposiciones» says.</summary>
public partial class ArrangementAction : CommandAction
{
    [ObservableProperty] private string _arrangementId = string.Empty;

    [ObservableProperty] private bool _showOsd = true;

    [ObservableProperty]
    [property: JsonIgnore] private string? _arrangementName;

    public override ActionKind Kind => ActionKind.Arrangement;

    public override string Summary => string.IsNullOrWhiteSpace(ArrangementName) ? Loc.T("summary.arrangementNone") : $"«{ArrangementName}»";
}

public static class PowerNames
{
    public static string Of(PowerMode mode) => Loc.T($"power.{mode}");
}
