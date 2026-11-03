using KDesktop.Assistant.Host.Audio;
using KDesktop.Assistant.Host.Engine;
using KDesktop.Assistant.Host.Pipe;
using KDesktop.Core.Assistant.Pipe;

namespace KDesktop.Assistant.Host.Runtime;

/// <summary>
/// What the assistant process shares between its modules: the engine thread they post to and the sound they play. K-Desktop
/// has one assistant, without a body on the desktop: what it says shows in K-Desktop (its chat and the OSD) and sounds
/// through <see cref="Audio"/>.
/// </summary>
internal sealed class AssistantRuntime(EngineLoop engine, KDesktopLink? link) : IDisposable
{
    /// <summary>The language the assistant speaks in: what its <c>host.Language</c> says.</summary>
    public Func<string, string>? LanguageOf { get; set; }

    /// <summary>The sound of the process (the assistant's voice).</summary>
    public HostAudio Audio { get; } = new();

    /// <summary>One engine tick: nothing of its own to do (the modules post their work); returns the seconds it may sleep.</summary>
    public static double Tick(double now) => 60;

    /// <summary>When the engine should come back (the interval asked, as is).</summary>
    public static double NextTick(double now, double interval) => interval;

    public void Notify(string assistant, string title, string text) => link?.Send(new NotifyMessage(title, text, assistant));

    public void Post(Action action) => engine.Post(action);

    public void Dispose() => Audio.Dispose();
}
