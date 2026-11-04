using KDesktop.Core.Assistant;
using KDesktop.Assistant.Host.Engine;
using KDesktop.Assistant.Host.Pipe;
using KDesktop.Assistant.Tools;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Localization;

namespace KDesktop.Assistant.Host.Runtime;

/// <summary>
/// What the assistant shows it is doing (stage 13.4), put together from what tells it: the conversation (listening,
/// thinking, thinking hard, no brain, speaking, rest), its tools (asking for permission, running: busy with what), its
/// model loading, and a dictation K-Desktop is doing for it. K-Desktop gets its <c>status</c> (the OSD and the chat show
/// it), only when it changes. Any thread.
/// </summary>
/// <remarks>
/// Which wins: a tool waiting for permission, then speaking, then a tool running, then the model loading while it
/// thinks, then what the conversation says. A dictation is listening, with that activity.
/// </remarks>
internal sealed class ModuleStates
{
    private readonly KDesktopLink _link;
    private readonly Lock _gate = new();
    private readonly Of _of = new();
    private bool _brainLoading;

    public ModuleStates(KDesktopLink link) => _link = link;

    /// <summary>What the conversation says it is doing (<c>thinking</c>, <c>speaking</c>…, see <see cref="KDesktop.Assistant.Brain.Talk.ITalkOutput.State"/>).</summary>
    public void Talk(string state) => Change(of => of.Talk = state);

    /// <summary>One of its tools asks, starts or is over.</summary>
    public void Tool(ToolUse use) => Change(of =>
    {
        of.Tools.RemoveAll(t => t.Tool == use.Tool);
        if (use.Phase != ToolPhase.Over) of.Tools.Add(use);
    });

    /// <summary>K-Desktop is writing what is said for it, or has stopped.</summary>
    public void Dictation(bool active) => Change(of => of.Dictating = active);

    /// <summary>A model of this PC started or finished loading: whoever is thinking now waits for it.</summary>
    public void BrainLoading(bool loading)
    {
        lock (_gate)
        {
            if (_brainLoading == loading) return;
            _brainLoading = loading;
            Publish();
        }
    }

    /// <summary>What it shows now, and its detail (for the tests).</summary>
    public (AssistantState State, AssistantActivity Activity, string? Tool) Now()
    {
        lock (_gate) return Compose(_of, _brainLoading);
    }

    private void Change(Action<Of> change)
    {
        lock (_gate)
        {
            change(_of);
            Publish();
        }
    }

    /// <summary>Tells it (and K-Desktop) when what it shows changed. Inside the lock: the engine gets them in order.</summary>
    private void Publish()
    {
        var now = Compose(_of, _brainLoading);
        if (now == _of.Shown) return;
        _of.Shown = now;
        var (state, activity, tool) = now;
        _link.Send(new StatusMessage(NameOf(state),
            Activity: activity == AssistantActivity.None ? null : ToolActivities.Id(activity), Tool: tool));
    }

    internal static (AssistantState, AssistantActivity, string?) Compose(Of of, bool brainLoading)
    {
        if (of.Tools.LastOrDefault(t => t.Phase == ToolPhase.Asking) is { } asking) return (AssistantState.AwaitingConfirmation, asking.Activity, asking.Tool);
        var talk = of.Talk switch
        {
            "listening" => AssistantState.Listening,
            "thinking" => AssistantState.Thinking,
            "thinkingHard" => AssistantState.ThinkingHard,
            "noBrain" => AssistantState.NoBrain,
            "speaking" => AssistantState.Speaking,
            _ => AssistantState.Idle,
        };
        if (talk == AssistantState.Speaking) return (talk, AssistantActivity.None, null);
        if (of.Tools.LastOrDefault() is { } running) return (AssistantState.Busy, running.Activity, running.Tool);
        if (brainLoading && talk is AssistantState.Thinking or AssistantState.ThinkingHard) return (AssistantState.LoadingBrain, AssistantActivity.None, null);
        if (of.Dictating && talk is AssistantState.Idle or AssistantState.Listening) return (AssistantState.Listening, AssistantActivity.Dictation, null);
        return (talk, AssistantActivity.None, null);
    }

    /// <summary>Its name in <c>status</c>: the state in camelCase.</summary>
    internal static string NameOf(AssistantState state) => char.ToLowerInvariant(state.ToString()[0]) + state.ToString()[1..];

    internal sealed class Of
    {
        public string Talk { get; set; } = "idle";

        public List<ToolUse> Tools { get; } = [];

        public bool Dictating { get; set; }

        public (AssistantState, AssistantActivity, string?)? Shown { get; set; }
    }
}
