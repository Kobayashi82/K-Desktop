using System.Diagnostics;
using System.Windows.Input;
using KDesktop.Core.Localization;
using KDesktop.Core.Model;
using KDesktop.Core.Platform;

namespace KDesktop.Views;

/// <summary>A value with a translated display name, for combo boxes.</summary>
public sealed record Option<T>(T Value, string Key)
{
    public string Name => Loc.T(Key);
    public override string ToString() => Name;
}

/// <summary>What «Asistente: acción» can do with one assistant: come out, hide, or one of its extras (by id).</summary>
public sealed record ExtraChoice(string Id, string Name, string Description, System.Windows.Media.ImageSource? Icon)
{
    public bool HasDescription => Description.Length > 0;

    public override string ToString() => Name;
}

/// <summary>An installed assistant in the editor of «Asistente: preguntar» (empty id: the default one).</summary>
public sealed record AssistantChoice(string Id, string Name, System.Windows.Media.ImageSource? Icon)
{
    public override string ToString() => Name;
}

/// <summary>A value with a name already worked out (calendars, reminders).</summary>
public sealed record NamedChoice<T>(T Value, string Name)
{
    public override string ToString() => Name;
}

/// <summary>A calendar in the editor of «Cita del calendario» (empty value: any).</summary>
public sealed record CalendarChoice(string Value, string Name)
{
    public override string ToString() => Name;
}

/// <summary>Item sources for the editors (all display names are translated).</summary>
public static class Lookups
{
    private static IReadOnlyList<Option<T>> Enum<T>(string prefix) where T : struct, System.Enum =>
        System.Enum.GetValues<T>().Select(v => new Option<T>(v, $"{prefix}.{v}")).ToList();

    public static IReadOnlyList<Option<WindowMode>> WindowModes { get; } = Enum<WindowMode>("enum.window");
    public static IReadOnlyList<Option<ProcessPriorityLevel>> Priorities { get; } = Enum<ProcessPriorityLevel>("enum.priority");
    public static IReadOnlyList<Option<AppControlMode>> AppControlModes { get; } = Enum<AppControlMode>("enum.appControl");
    public static IReadOnlyList<Option<WaitCondition>> WaitConditions { get; } = Enum<WaitCondition>("enum.waitFor");
    public static IReadOnlyList<Option<TopMostChange>> TopMostChanges { get; } = Enum<TopMostChange>("enum.topMostChange");
    public static IReadOnlyList<Option<SendInputMode>> SendInputModes { get; } = Enum<SendInputMode>("enum.sendInput");
    public static IReadOnlyList<Option<VolumeMode>> VolumeModes { get; } = Enum<VolumeMode>("enum.volume");
    public static IReadOnlyList<Option<VolumeTarget>> VolumeTargets { get; } = Enum<VolumeTarget>("enum.volumeTarget");
    public static IReadOnlyList<Option<WindowTarget>> WindowTargets { get; } = Enum<WindowTarget>("enum.windowTarget");
    public static IReadOnlyList<Option<WindowOperation>> WindowOperations { get; } = Enum<WindowOperation>("enum.windowOp");
    public static IReadOnlyList<Option<WindowSnap>> WindowSnaps { get; } = Enum<WindowSnap>("enum.windowSnap");
    public static IReadOnlyList<Option<PanelItemKind>> PanelItemKinds { get; } = Enum<PanelItemKind>("enum.panelItem");
    public static IReadOnlyList<Option<PanelItemLook>> PanelItemLooks { get; } = Enum<PanelItemLook>("enum.panelLook");
    public static IReadOnlyList<Option<MonitorChoice>> MonitorChoices { get; } = Enum<MonitorChoice>("enum.monitorChoice");
    public static IReadOnlyList<Option<ClipboardMode>> ClipboardModes { get; } = Enum<ClipboardMode>("enum.clipboard");
    public static IReadOnlyList<Option<DisplayOperation>> DisplayOperations { get; } = Enum<DisplayOperation>("enum.displayOp");
    public static IReadOnlyList<Option<ProjectionMode>> Projections { get; } = Enum<ProjectionMode>("enum.projection");
    public static IReadOnlyList<Option<LevelChange>> LevelChanges { get; } = Enum<LevelChange>("enum.levelChange");
    public static IReadOnlyList<Option<PowerPlanMode>> PowerPlanModes { get; } = Enum<PowerPlanMode>("enum.powerPlan");
    public static IReadOnlyList<Option<AssistantBrainOp>> AssistantBrainOps { get; } = Enum<AssistantBrainOp>("enum.assistantBrain");
    public static IReadOnlyList<Option<AssistantAnswer>> AssistantAnswers { get; } = Enum<AssistantAnswer>("enum.assistantAnswer");
    public static IReadOnlyList<Option<AssistantChatMode>> AssistantChatModes { get; } = Enum<AssistantChatMode>("enum.assistantChatMode");
    public static IReadOnlyList<Option<ThemeChoice>> ThemeChoices { get; } = Enum<ThemeChoice>("enum.themeChoice");
    public static IReadOnlyList<Option<RadioDevice>> RadioDevices { get; } = Enum<RadioDevice>("enum.radio");
    public static IReadOnlyList<Option<SwitchMode>> SwitchModes { get; } = Enum<SwitchMode>("enum.switchMode");
    public static IReadOnlyList<Option<SwitchMode>> DictateModes { get; } = Enum<SwitchMode>("enum.dictateMode");
    public static IReadOnlyList<Option<MediaControl>> MediaControls { get; } = Enum<MediaControl>("enum.mediaControl");
    public static IReadOnlyList<Option<AwakeFor>> AwakeFors { get; } = Enum<AwakeFor>("enum.awakeFor");
    public static IReadOnlyList<Option<ConditionKind>> ConditionKinds { get; } = Enum<ConditionKind>("enum.condition");
    public static IReadOnlyList<Option<ConditionElse>> ConditionElses { get; } = Enum<ConditionElse>("enum.conditionElse");
    public static IReadOnlyList<Option<VariableTest>> VariableTests { get; } = Enum<VariableTest>("enum.variableTest");
    public static IReadOnlyList<Option<FileChange>> FileChanges { get; } = Enum<FileChange>("enum.fileChange");
    public static IReadOnlyList<Option<SunEvent>> SunEvents { get; } = Enum<SunEvent>("enum.sunEvent");
    public static IReadOnlyList<Option<CalendarMoment>> CalendarMoments { get; } = Enum<CalendarMoment>("enum.calendarMoment");
    public static IReadOnlyList<Option<CalendarWhen>> CalendarWhens { get; } = Enum<CalendarWhen>("enum.calendarWhen");
    public static IReadOnlyList<Option<CalendarJoinWhich>> CalendarJoinWhichs { get; } = Enum<CalendarJoinWhich>("enum.calendarJoin");

    /// <summary>«Calendario por defecto» and the calendars citas can be added to.</summary>
    public static IReadOnlyList<CalendarChoice> WritableCalendars =>
        [new(string.Empty, Loc.T("event.calendarDefault")), .. App.Current.Calendar.Calendars
            .Where(c => !c.ReadOnly && App.Current.Calendar.Source(c.SourceId)?.Capabilities.HasFlag(Core.Calendar.CalendarCapabilities.Write) == true)
            .Select(c => new CalendarChoice(c.SourceId + "/" + c.Id, c.Name))];

    /// <summary>«Cualquier cuenta» (or «la primera» to send) and the mail accounts.</summary>
    public static IReadOnlyList<CalendarChoice> MailAccountsAny =>
        [new(string.Empty, Loc.T("event.mailAnyAccount")), .. App.Current.Mail.Accounts.Select(a => new CalendarChoice(a.Id, a.Display))];

    public static IReadOnlyList<CalendarChoice> MailAccountsSend =>
        [new(string.Empty, Loc.T("editor.mailFirstAccount")), .. App.Current.Mail.Accounts.Select(a => new CalendarChoice(a.Id, a.Display))];

    private static readonly int[] ReminderMinutes = [5, 10, 15, 30, 60, 1440];

    /// <summary>Reminder choices of «Crear cita» (-1: none).</summary>
    public static IReadOnlyList<NamedChoice<int>> ReminderChoices =>
        [new(-1, Loc.T("agenda.reminder.none")), new(0, Loc.T("agenda.reminder.atStart")), .. ReminderMinutes.Select(m => new NamedChoice<int>(m, Loc.T("agenda.reminder.before", CalendarText.Minutes(m))))];

    /// <summary>«Cualquier calendario» and every calendar (read when the editor opens: accounts and subscriptions change).</summary>
    public static IReadOnlyList<CalendarChoice> CalendarChoices =>
        [new(string.Empty, Loc.T("event.calendarAny")), .. App.Current.Calendar.Calendars.Select(c => new CalendarChoice(c.SourceId + "/" + c.Id, c.Name))];
    public static IReadOnlyList<Option<DisplayEvent>> DisplayEvents { get; } = Enum<DisplayEvent>("enum.displayEvent");
    public static IReadOnlyList<Option<LoadResource>> LoadResources { get; } = Enum<LoadResource>("enum.loadResource");
    public static IReadOnlyList<Option<LoadComparison>> LoadComparisons { get; } = Enum<LoadComparison>("enum.loadComparison");
    public static IReadOnlyList<Option<CaptureArea>> CaptureAreas { get; } = Enum<CaptureArea>("enum.captureArea");
    public static IReadOnlyList<Option<ColorFormat>> ColorFormats { get; } = Enum<ColorFormat>("enum.colorFormat");

    /// <summary>«Automático» and the languages with OCR installed in Windows (read when the editor opens: they can be added meanwhile).</summary>
    public static IReadOnlyList<Option<string>> OcrLanguages =>
        [new Option<string>(string.Empty, "editor.screenTextAuto"), .. ScreenText.Languages.Select(l => new Option<string>(l.Tag, $"{l.Name} ({l.Tag})"))];
    public static IReadOnlyList<Option<RecordMode>> RecordModes { get; } = Enum<RecordMode>("enum.recordMode");
    public static IReadOnlyList<Option<AudioSource>> AudioSources { get; } = Enum<AudioSource>("enum.audioSource");

    /// <summary>«Grabar vídeo»: start / stop, without «lo que acaba de sonar»; a region, a window or a monitor (not all at once).</summary>
    public static IReadOnlyList<Option<RecordMode>> VideoModes { get; } = [.. RecordModes.Where(o => o.Value != RecordMode.SaveReplay)];
    public static IReadOnlyList<Option<CaptureArea>> VideoAreas { get; } = [.. CaptureAreas.Where(o => o.Value != CaptureArea.AllMonitors)];
    public static IReadOnlyList<Option<VideoSound>> VideoSounds { get; } = Enum<VideoSound>("enum.videoSound");
    public static IReadOnlyList<Option<VideoFormat>> VideoFormats { get; } = Enum<VideoFormat>("enum.videoFormat");

    /// <summary>Zoom levels of the action «Lupa».</summary>
    private static IReadOnlyList<Option<double>> ZoomLevels { get; } =
        [.. new[] { 1.5, 2, 2.5, 3, 4, 5 }.Select(z => new Option<double>(z, string.Create(System.Globalization.CultureInfo.CurrentCulture, $"×{z:0.#}")))];

    /// <summary>Zoom levels of the action: the first one is «the one in Settings».</summary>
    public static IReadOnlyList<Option<double>> ActionZoomLevels { get; } = [new Option<double>(0, "editor.zoomDefault"), .. ZoomLevels];

    /// <summary>The power plans of this PC (read when the editor opens).</summary>
    public static IReadOnlyList<PowerPlan> PowerPlanList => PowerPlans.All();

    /// <summary>The monitors that are on.</summary>
    public static IReadOnlyList<MonitorInfo> MonitorList => DisplayTools.Monitors();

    /// <summary>Names of the devices connected now (for «Si… está conectado»).</summary>
    public static IReadOnlyList<string> ConnectedGadgetNames =>
        PnpDevices.Present().Select(d => d.Name).Distinct(StringComparer.CurrentCultureIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
    public static IReadOnlyList<Option<PowerMode>> PowerModes { get; } = Enum<PowerMode>("power");
    public static IReadOnlyList<Option<CommandControlMode>> CommandControlModes { get; } = Enum<CommandControlMode>("enum.commandControl");
    public static IReadOnlyList<Option<KBoardActionMode>> KBoardActionModes { get; } = Enum<KBoardActionMode>("enum.kboardMode");
    public static IReadOnlyList<Option<PanelActionMode>> PanelActionModes { get; } = Enum<PanelActionMode>("enum.panelMode");
    public static IReadOnlyList<Option<RemapKind>> RemapKinds { get; } = Enum<RemapKind>("enum.remapKind");
    public static IReadOnlyList<Option<ScriptShell>> ScriptShells { get; } = Enum<ScriptShell>("enum.shell");
    public static IReadOnlyList<Option<HttpVerb>> HttpVerbs { get; } =
        [.. System.Enum.GetValues<HttpVerb>().Select(v => new Option<HttpVerb>(v, v.ToString().ToUpperInvariant()))];
    public static IReadOnlyList<Option<HttpResultDisplay>> HttpResultDisplays { get; } = Enum<HttpResultDisplay>("enum.httpResult");
    public static IReadOnlyList<string> ContentTypes { get; } = ["application/json", "application/x-www-form-urlencoded", "text/plain", "application/xml"];
    /// <summary>The kinds of event in alphabetical order (in the language shown).</summary>
    public static IReadOnlyList<EventKindInfo> EventKinds =>
        [.. EventCatalog.All.OrderBy(k => k.Name, StringComparer.Create(Loc.Instance.Culture, ignoreCase: true))];
    public static IReadOnlyList<Option<CommandControlTarget>> CommandControlTargets { get; } = Enum<CommandControlTarget>("enum.controlTarget");

    public static IReadOnlyList<Option<SessionEvent>> SessionEvents { get; } = Enum<SessionEvent>("enum.session");
    public static IReadOnlyList<Option<PowerSource>> PowerSources { get; } = Enum<PowerSource>("enum.powerSource");
    public static IReadOnlyList<Option<NetworkState>> NetworkStates { get; } = Enum<NetworkState>("enum.networkState");
    public static IReadOnlyList<Option<AudioDeviceEvent>> AudioDeviceEvents { get; } = Enum<AudioDeviceEvent>("enum.audioDeviceEvent");

    /// <summary>Names of the devices one connects, paired Bluetooth ones included (for «Dispositivo conectado»).</summary>
    public static IReadOnlyList<string> GadgetNames =>
        PnpDevices.Present(pairedToo: true).Select(d => d.Name).Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Names of the playback devices (for the editable box of «Dispositivo de audio»).</summary>
    public static IReadOnlyList<string> AudioDeviceNames => AudioDevices.Playback().Select(d => d.Name).Distinct().ToList();

    /// <summary>Names of the screens plugged in now, also the ones not in use (for «Pantalla»).</summary>
    public static IReadOnlyList<string> ConnectedScreenNames => DisplayTools.ConnectedScreens().Select(s => s.Name).Distinct().ToList();

    /// <summary>Names of the recording devices (for «Dispositivo de audio» with «Entrada»).</summary>
    public static IReadOnlyList<string> AudioInputNames => AudioDevices.Recording().Select(d => d.Name).Distinct().ToList();

    /// <summary>«Salida» / «Entrada» for the event «Dispositivo de audio» (its <c>Input</c>).</summary>
    public static IReadOnlyList<Option<bool>> AudioDirections { get; } = [new(false, "event.audioOutput"), new(true, "event.audioInput")];

    /// <summary>Names of the networks connected now (for the editable box of «Red»).</summary>
    public static IReadOnlyList<string> ConnectedNetworksNow => NetworkInfo.ConnectedNetworks();
    public static IReadOnlyList<Option<AppTheme>> Themes { get; } = Enum<AppTheme>("enum.theme");
    public static IReadOnlyList<Option<UpdateMode>> UpdateModes { get; } = Enum<UpdateMode>("enum.updateMode");
    public static IReadOnlyList<Option<UpdateCheck>> UpdateChecks { get; } = Enum<UpdateCheck>("enum.updateCheck");
    public static IReadOnlyList<Option<OsdPosition>> OsdPositions { get; } = Enum<OsdPosition>("enum.osdPosition");
    public static IReadOnlyList<Option<ScreenChoice>> ScreenChoices { get; } = Enum<ScreenChoice>("enum.screenChoice");
    public static IReadOnlyList<Option<OsdFullscreen>> OsdFullscreens { get; } = Enum<OsdFullscreen>("enum.osdFullscreen");
    public static IReadOnlyList<Option<NotifyCorner>> NotifyCorners { get; } = Enum<NotifyCorner>("enum.notifyCorner");
    public static IReadOnlyList<Option<NotifyFullscreen>> NotifyFullscreens { get; } = Enum<NotifyFullscreen>("enum.notifyFullscreen");
    public static IReadOnlyList<Option<Core.Remote.RemoteScope>> RemoteScopes { get; } = Enum<Core.Remote.RemoteScope>("enum.remoteScope");
    public static IReadOnlyList<Option<NotifyColor>> NotifyColors { get; } = Enum<NotifyColor>("enum.notifyColor");
    public static IReadOnlyList<Option<NotifyPlace>> NotifyPlaces { get; } = Enum<NotifyPlace>("enum.notifyPlace");
    public static IReadOnlyList<Option<NotifyClick>> NotifyClicks { get; } = Enum<NotifyClick>("enum.notifyClick");
    public static IReadOnlyList<Option<FileOperation>> FileOperations { get; } = Enum<FileOperation>("enum.fileOp");
    public static IReadOnlyList<Option<FileExists>> FileExistsChoices { get; } = Enum<FileExists>("enum.fileExists");
    public static IReadOnlyList<Option<BackupMode>> BackupModes { get; } = Enum<BackupMode>("enum.backupMode");
    public static IReadOnlyList<Option<MacroStepKind>> MacroStepKinds { get; } = Enum<MacroStepKind>("enum.stepKind");
    public static IReadOnlyList<Option<TelegramSendWhat>> TelegramSendWhats { get; } = Enum<TelegramSendWhat>("enum.telegramSend");
    public static IReadOnlyList<Option<TelegramSendVia>> TelegramSendVias { get; } = Enum<TelegramSendVia>("enum.telegramVia");
    public static IReadOnlyList<Option<TelegramMessageKind>> TelegramMessageKinds { get; } = Enum<TelegramMessageKind>("event.telegramKind");

    /// <summary>
    /// Who «Enviar por Telegram» can write to: you, and the contacts K-Desktop may write to, of the account and of the bot
    /// (each person once; read when the editor opens).
    /// </summary>
    public static IReadOnlyList<CalendarChoice> TelegramRecipients =>
    [
        new(string.Empty, Loc.T("editor.telegramOwner")),
        .. new[] { App.Current.TelegramAccount, App.Current.Telegram }
            .SelectMany(t => t.Read(s => s.Contacts.Where(c => c.MayWrite && c.Level != Core.Remote.Telegram.TelegramLevel.Ignore).Select(c => (c.Id, c.Shown)).ToList()))
            .DistinctBy(c => c.Id)
            .Select(c => new CalendarChoice(c.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), c.Shown)),
    ];
    public static IReadOnlyList<Option<KDesktop.Core.Input.MouseButton>> MouseButtons { get; } =
        [.. Enum<KDesktop.Core.Input.MouseButton>("macro.button").Where(o => o.Value != KDesktop.Core.Input.MouseButton.None)];

    public static IReadOnlyList<Option<string>> BrowserOptions { get; } =
        [new Option<string>(string.Empty, "browser.default"), .. Browsers.All.Select(b => new Option<string>(b.Id, b.Name))];

    /// <summary>"Custom folder" (null) followed by the special locations in alphabetical order (of the current language).</summary>
    public static IReadOnlyList<Option<string?>> FolderTargets =>
        [new Option<string?>(null, "folder.custom"),
         .. SpecialFolders.All.Select(e => new Option<string?>(e.Key, $"folder.{e.Key}")).OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase)];

    public static IEnumerable<QuickMenu> QuickMenuList => App.Current.Config.QuickMenus;

    public static IEnumerable<Macro> MacroList => App.Current.Config.Macros;

    public static IEnumerable<WindowArrangement> ArrangementList => App.Current.Config.Arrangements;

    public static IEnumerable<KBoardProfile> KBoardList => App.Current.Config.KBoards;

    /// <summary>«Panel»: «Todos los paneles» (empty id) and then each one.</summary>
    public static IEnumerable<NamedChoice<string>> PanelList =>
        [new(string.Empty, Loc.T("panels.all")), .. App.Current.Config.Panels.Select(p => new NamedChoice<string>(p.Id, p.Name))];

    public static IReadOnlyList<Option<double>> MacroSpeeds { get; } =
        [.. new[] { 0.25, 0.5, 0.75, 1, 1.5, 2, 3, 5, 10 }.Select(s => new Option<double>(s, s == 1 ? "editor.speedNormal" : $"×{s:0.##}"))];

    public static IEnumerable<Command> CommandList =>
        App.Current.Config.Commands.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    public static IReadOnlyList<string> RunningProcessesNow => RunningProcesses();

    /// <summary>«Enviar al móvil»: the names of the paired phones and browsers, read when the editor opens.</summary>
    public static IReadOnlyList<string> PhoneDevicesNow => [.. KDesktop.Core.Remote.Web.PhoneInbox.Current.Targets().Select(d => d.Name).Distinct()];

    /// <summary>The extras of the installed assistants («Lander: Modo manual»), read when an editor opens.</summary>
    public static IReadOnlyList<ExtraChoice> AssistantActionsOf(string assistant) =>
    [
        new(AssistantExtraAction.ShowExtra, Loc.T("assistantExtra.show"), string.Empty, Services.IconProvider.Kd("Eye24", "green")),
        new(AssistantExtraAction.HideExtra, Loc.T("assistantExtra.hide"), string.Empty, Services.IconProvider.Kd("EyeOff24", "gray")),
        .. Core.Assistant.Packages.AssistantPackages.Find(assistant) is { } installed
            ? installed.Manifest.Extras.Select(e => new ExtraChoice(e.Id, e.Name.In(Loc.Instance.Language), AssistantLook.Text(e.Description),
                Services.IconProvider.ForExtra(assistant, e.Id)))
            : [],
    ];


    /// <summary>K-Desktop and the installed assistants (an action always names its assistant, 5.0.113).</summary>
    public static IReadOnlyList<AssistantChoice> AssistantList =>
        [new(Core.Assistant.AssistantTargeting.KDesktop, "K-Desktop", AssistantLook.SystemIcon),
         .. Core.Assistant.Packages.AssistantPackages.Installed().Select(a => new AssistantChoice(a.Id, a.Manifest.Name, AssistantLook.Icon(a)))];

    /// <summary>«Asistente: chat»: the last one the window had («»), or one of them.</summary>
    public static IReadOnlyList<AssistantChoice> AssistantChatList =>
        [new(string.Empty, Loc.T("editor.assistantChatLast"), null), .. AssistantList];

    public static IReadOnlyList<int> MenuSizes { get; } = [0, 1, 2, 3, 4, 5];

    /// <summary>Names of the processes that currently have a window.</summary>
    public static IReadOnlyList<string> RunningProcesses()
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var withWindows = Core.Platform.WindowTools.ProcessesWithWindows();
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (withWindows.Contains((uint)p.Id) && p.Id != Environment.ProcessId) names.Add(p.ProcessName.ToLowerInvariant());
            }
            catch { /* access denied */ }
            finally { p.Dispose(); }
        }
        return names.ToList();
    }
}

/// <summary>Routed commands used by the editor templates and handled by the pages.</summary>
public static class EditorCommands
{
    /// <summary>«Elegir ventana» next to an action's process box (not routed: it works on every page with editors).</summary>
    public static readonly ICommand PickWindow = new PickWindowCommand(fromFile: false);

    /// <summary>«Elegir ejecutable» next to the same boxes: the process of a program file chosen.</summary>
    public static readonly ICommand PickExe = new PickWindowCommand(fromFile: true);

    public static readonly RoutedUICommand BrowseFile = new("BrowseFile", nameof(BrowseFile), typeof(EditorCommands));
    public static readonly RoutedUICommand BrowseFolder = new("BrowseFolder", nameof(BrowseFolder), typeof(EditorCommands));
    public static readonly RoutedUICommand BrowseWorkingDirectory = new("BrowseWorkingDirectory", nameof(BrowseWorkingDirectory), typeof(EditorCommands));
    public static readonly RoutedUICommand CaptureKeys = new("CaptureKeys", nameof(CaptureKeys), typeof(EditorCommands));
    public static readonly RoutedUICommand CaptureMouse = new("CaptureMouse", nameof(CaptureMouse), typeof(EditorCommands));
    public static readonly RoutedUICommand TestAction = new("TestAction", nameof(TestAction), typeof(EditorCommands));
    public static readonly RoutedUICommand RemoveAction = new("RemoveAction", nameof(RemoveAction), typeof(EditorCommands));
    public static readonly RoutedUICommand MoveActionUp = new("MoveActionUp", nameof(MoveActionUp), typeof(EditorCommands));
    public static readonly RoutedUICommand MoveActionDown = new("MoveActionDown", nameof(MoveActionDown), typeof(EditorCommands));
    public static readonly RoutedUICommand DuplicateAction = new("DuplicateAction", nameof(DuplicateAction), typeof(EditorCommands));
    public static readonly RoutedUICommand RemoveHotkey = new("RemoveHotkey", nameof(RemoveHotkey), typeof(EditorCommands));
    public static readonly RoutedUICommand RemoveProcess = new("RemoveProcess", nameof(RemoveProcess), typeof(EditorCommands));
    public static readonly RoutedUICommand RemoveVoicePhrase = new("RemoveVoicePhrase", nameof(RemoveVoicePhrase), typeof(EditorCommands));
    public static readonly RoutedUICommand EditMacro = new("EditMacro", nameof(EditMacro), typeof(EditorCommands));
    public static readonly RoutedUICommand EditArrangement = new("EditArrangement", nameof(EditArrangement), typeof(EditorCommands));
    public static readonly RoutedUICommand EditPanel = new("EditPanel", nameof(EditPanel), typeof(EditorCommands));
    public static readonly RoutedUICommand CaptureStepKey = new("CaptureStepKey", nameof(CaptureStepKey), typeof(EditorCommands));
    public static readonly RoutedUICommand CaptureStepPosition = new("CaptureStepPosition", nameof(CaptureStepPosition), typeof(EditorCommands));
    public static readonly RoutedUICommand AddAudioDevice = new("AddAudioDevice", nameof(AddAudioDevice), typeof(EditorCommands));
    public static readonly RoutedUICommand RemoveAudioDevice = new("RemoveAudioDevice", nameof(RemoveAudioDevice), typeof(EditorCommands));
    public static readonly RoutedUICommand EditKBoard = new("EditKBoard", nameof(EditKBoard), typeof(EditorCommands));
    public static readonly RoutedUICommand AddHttpHeader = new("AddHttpHeader", nameof(AddHttpHeader), typeof(EditorCommands));
    public static readonly RoutedUICommand RemoveHttpHeader = new("RemoveHttpHeader", nameof(RemoveHttpHeader), typeof(EditorCommands));
    public static readonly RoutedUICommand TestHttpRequest = new("TestHttpRequest", nameof(TestHttpRequest), typeof(EditorCommands));
    public static readonly RoutedUICommand FindMac = new("FindMac", nameof(FindMac), typeof(EditorCommands));
    public static readonly RoutedUICommand PickNotificationIcon = new("PickNotificationIcon", nameof(PickNotificationIcon), typeof(EditorCommands));
    public static readonly RoutedUICommand ResetNotificationIcon = new("ResetNotificationIcon", nameof(ResetNotificationIcon), typeof(EditorCommands));
    public static readonly RoutedUICommand AddFileSource = new("AddFileSource", nameof(AddFileSource), typeof(EditorCommands));
    public static readonly RoutedUICommand AddFileSourceFiles = new("AddFileSourceFiles", nameof(AddFileSourceFiles), typeof(EditorCommands));
    public static readonly RoutedUICommand AddFileSourceFolder = new("AddFileSourceFolder", nameof(AddFileSourceFolder), typeof(EditorCommands));
    public static readonly RoutedUICommand RemoveFileSource = new("RemoveFileSource", nameof(RemoveFileSource), typeof(EditorCommands));
    public static readonly RoutedUICommand PickCommand = new("PickCommand", nameof(PickCommand), typeof(EditorCommands));
}

/// <summary>The program of the window clicked next (or of the file chosen) goes into the action (the parameter) as its process.</summary>
public sealed class PickWindowCommand(bool fromFile) : ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter)
    {
        Action<string>? set = parameter switch
        {
            AppControlAction a => name => a.ProcessName = name,
            WindowAction a => name => a.ProcessName = name,
            VolumeAction a => name => a.ProcessName = name,
            KeepAwakeAction a => name => a.ProcessName = name,
            ConditionAction a => name => a.Text = name,
            _ => null,
        };
        if (set is null) return;
        if (fromFile) WindowPicker.PickFile(System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive), (name, _) => set(name));
        else WindowPicker.Pick(set);
    }
}
