using KDesktop.Core.Localization;
using KDesktop.Core.Model;

namespace KDesktop.Core.Achievements;

/// <summary>
/// Definition of an achievement. Texts come from the language files:
/// <c>ach.{Id}.name</c>, and for counters <c>goal.{Stat}</c> / <c>goal.{Stat}.1</c> (otherwise <c>ach.{Id}.desc</c>).
/// </summary>
/// <param name="Stat">Counter that unlocks it when it reaches <paramref name="Target"/> (null = unlocked by an event).</param>
/// <param name="Secret">Name and description are hidden until it is unlocked.</param>
/// <param name="Kind">"Use this action type" achievements.</param>
public sealed record AchievementDef(string Id, string Category, string? Stat = null, long Target = 1, bool Secret = false, ActionKind? Kind = null)
{
    public string Name => Kind is { } k ? Loc.T("ach.kind.name", ActionCatalog.Get(k).Name) : Loc.T($"ach.{Id}.name");

    public string Description
    {
        get
        {
            if (Kind is { } k) return Loc.T("ach.kind.desc", ActionCatalog.Get(k).Name);
            if (Stat is null || Stat == global::KDesktop.Core.Achievements.Stat.Kinds) return Loc.T($"ach.{Id}.desc");
            return Target == 1 ? Loc.T($"goal.{Stat}.1") : Loc.T($"goal.{Stat}", Target.ToString("N0", Loc.Instance.Culture));
        }
    }

    /// <summary>Fluent symbol of its category.</summary>
    public string Symbol => AchievementCatalog.CategorySymbol(Category);

    /// <summary>Has a progress bar (counters with a target above 1).</summary>
    public bool HasProgress => Stat is not null && Target > 1;
}

public static class AchievementCatalog
{
    public const string Master = "master";
    public const string First = "first";

    public static IReadOnlyList<string> Categories { get; } =
        ["commands", "actions", "menus", "events", "macros", "kboard", "apps", "system", "panels", "remote", "calendar", "mail", "telegram", "voice", "time", "kinds", "misc"];

    public static string CategorySymbol(string category) => category switch
    {
        "commands" => "Flash24",
        "actions" => "Rocket24",
        "menus" => "TextBulletListTree24",
        "events" => "ArrowForwardDownLightning24",
        "macros" => "Record24",
        "kboard" => "KeyboardLayoutFloat24",
        "apps" => "WindowApps24",
        "system" => "Wrench24",
        "panels" => "Gauge24",
        "remote" => "PlugConnected24",
        "calendar" => "CalendarLtr24",
        "mail" => "Mail24",
        "telegram" => "Send24",
        "voice" => "Mic24",
        "time" => "CalendarStar24",
        "kinds" => "Sparkle24",
        _ => "Star24",
    };

    public static IReadOnlyList<AchievementDef> All { get; } = Build();

    private static readonly Dictionary<string, AchievementDef> ById = All.ToDictionary(a => a.Id, StringComparer.Ordinal);

    public static AchievementDef? Get(string id) => ById.GetValueOrDefault(id);

    private static List<AchievementDef> Build()
    {
        var list = new List<AchievementDef>();
        void Tier(string category, string idPrefix, string stat, params long[] targets)
        {
            foreach (var target in targets) list.Add(new AchievementDef($"{idPrefix}-{target}", category, stat, target));
        }

        // Commands
        Tier("commands", "cmd-create", Stat.CommandsCreated, 1, 10, 100);
        Tier("commands", "cmd-delete", Stat.CommandsDeleted, 1, 10);
        Tier("commands", "cmd-run", Stat.CommandsRun, 1, 10, 100, 1000, 10000);
        Tier("commands", "cmd-owned", Stat.CommandsOwned, 50);
        list.Add(new("multi", "commands"));
        list.Add(new("chord", "commands"));
        list.Add(new("speedrun", "commands", Secret: true));

        // Actions
        Tier("actions", "act-create", Stat.ActionsCreated, 1, 10, 100);
        Tier("actions", "act-delete", Stat.ActionsDeleted, 1, 10);
        Tier("actions", "act-run", Stat.ActionsRun, 1, 10, 100, 1000, 10000);
        list.Add(new("reorder", "actions"));

        // QuickMenus
        Tier("menus", "menu-create", Stat.MenusCreated, 1, 10);
        Tier("menus", "menu-delete", Stat.MenusDeleted, 1, 10);
        Tier("menus", "menu-open", Stat.MenusOpened, 1, 10, 100, 1000);
        list.Add(new("menu-nested", "menus", Stat.MenuDepth, 3));
        Tier("menus", "launcher", Stat.LauncherUsed, 1, 10, 100);

        // Events
        Tier("events", "event-create", Stat.EventsCreated, 1, 10);
        Tier("events", "event-fire", Stat.EventsFired, 10, 100, 1000);
        Tier("events", "event-end", Stat.EventsEnded, 1);

        // Macros
        Tier("macros", "macro-record", Stat.MacrosRecorded, 1, 10);
        Tier("macros", "macro-play", Stat.MacrosPlayed, 1, 10, 100);
        list.Add(new("macro-long", "macros", Stat.MacroLongest, 100));
        list.Add(new("macro-loop", "macros", Secret: true));

        // K-Board
        Tier("kboard", "kboard-create", Stat.KBoardsCreated, 1, 10);
        Tier("kboard", "kboard-remap", Stat.KBoardRemapped, 100, 1000, 10000, 100000);
        Tier("kboard", "kboard-toggle", Stat.KBoardToggled, 1, 100);

        // Applications, folders, web, scripts
        Tier("apps", "app", Stat.AppsLaunched, 1, 10, 100, 1000);
        Tier("apps", "folder", Stat.FoldersOpened, 1, 10, 100);
        Tier("apps", "web", Stat.WebOpened, 1, 10, 100);
        Tier("apps", "script", Stat.ScriptsRun, 1, 10);
        Tier("apps", "cmd-script", Stat.ScriptsCmd, 1, 10);
        Tier("apps", "ps-script", Stat.ScriptsPowerShell, 1);

        // System
        Tier("system", "shutdown", Stat.Shutdowns, 1, 10, 100);
        Tier("system", "recycle", Stat.RecycleEmptied, 1, 10, 100, 1000);
        Tier("system", "hidden", Stat.HiddenFilesToggled, 1, 10, 100);
        Tier("system", "disabledin", Stat.DisabledInToggled, 1, 10, 100);
        Tier("system", "topmost", Stat.TopMostToggled, 1, 10, 100);
        Tier("system", "volume", Stat.VolumeChanged, 1, 100);
        Tier("system", "audio", Stat.AudioSwitched, 1, 10, 100);
        Tier("system", "icon", Stat.IconsChanged, 1, 10);
        list.Add(new("custom-sound", "system"));

        // Panels (5.0.467): made, with a graph, with every figure, over the taskbar; a ghost and a hot graphics card, secret
        Tier("panels", "panel-create", Stat.PanelsCreated, 1, 5);
        list.Add(new("panel-graph", "panels"));
        list.Add(new("panel-all", "panels"));
        list.Add(new("panel-taskbar", "panels"));
        list.Add(new("panel-ghost", "panels", Secret: true));
        list.Add(new("panel-hot", "panels", Secret: true));

        // Remote
        Tier("remote", "remote", Stat.RemoteRun, 1, 10, 100);
        list.Add(new("pair", "remote"));
        list.Add(new("touchpad", "remote", Secret: true));

        // Calendar, mail and Telegram
        Tier("calendar", "cal-add", Stat.CalendarAdded, 1, 10, 100);
        Tier("calendar", "cal-remind", Stat.RemindersShown, 1, 100);
        Tier("calendar", "cal-join", Stat.MeetingsJoined, 1, 10);
        list.Add(new("cal-connect", "calendar"));
        Tier("mail", "mail-send", Stat.MailSent, 1, 10, 100);
        Tier("mail", "mail-important", Stat.MailImportant, 1, 100);
        Tier("mail", "mail-invite", Stat.InvitationsAdded, 1);
        list.Add(new("mail-connect", "mail"));
        Tier("telegram", "tg-received", Stat.TelegramServed, 1, 100, 1000);
        Tier("telegram", "tg-sent", Stat.TelegramSent, 1, 100, 1000);
        Tier("telegram", "tg-command", Stat.TelegramCommands, 1, 50);
        Tier("telegram", "tg-voice", Stat.TelegramVoice, 1, 50);
        list.Add(new("tg-bot", "telegram"));
        list.Add(new("tg-account", "telegram"));

        // Voice
        Tier("voice", "voice", Stat.VoiceOrders, 1, 10, 100, 1000);
        Tier("voice", "wake", Stat.WakeWords, 1, 100, 1000);
        Tier("voice", "meaning", Stat.VoiceMeaning, 1, 10, 100);
        list.Add(new("wake-create", "voice"));

        // Time of use
        Tier("time", "days", Stat.Days, 7, 30, 365);
        list.Add(new("night-owl", "time", Secret: true));
        list.Add(new("sunday", "time", Secret: true));
        list.Add(new("marathon", "time", Secret: true));

        // One per action type
        foreach (var info in ActionCatalog.Everyday)
            list.Add(new($"kind-{info.Kind}", "kinds", Kind: info.Kind));
        list.Add(new("completist", "kinds", Stat.Kinds, ActionCatalog.Everyday.Count));

        // Miscellaneous
        list.Add(new("welcome", "misc", Stat.AppStarted, 1));
        list.Add(new(First, "misc", Secret: true));
        Tier("misc", "tips", Stat.TipsSeen, 10, 50);
        list.Add(new("curious", "misc", Secret: true));
        list.Add(new("export", "misc"));
        list.Add(new("import", "misc"));
        list.Add(new("quick-opener", "misc", Secret: true));
        list.Add(new("polyglot", "misc"));
        list.Add(new("theme", "misc"));
        list.Add(new("cancel", "misc", Secret: true));
        list.Add(new("pause", "misc"));
        list.Add(new("update", "misc"));
        list.Add(new(Master, "misc"));

        return list;
    }
}
