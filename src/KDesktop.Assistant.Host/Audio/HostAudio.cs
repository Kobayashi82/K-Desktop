using KDesktop.Core;

namespace KDesktop.Assistant.Host.Audio;

/// <summary>
/// The sound of the process: one mixer and one output for the assistant's voice, under the module's settings (the
/// <c>general</c> section of <c>config</c>).
/// </summary>
internal sealed class HostAudio : IDisposable
{
    private readonly Mixer _mixer = new();
    private readonly SoundOutput _output;

    public HostAudio() => _output = new SoundOutput(_mixer);

    public bool Enabled => !_mixer.Muted;

    /// <summary>The module's settings changed (or came with the welcome).</summary>
    public void Apply(bool enabled, double volume)
    {
        if (Enabled != enabled) Log.Info(enabled ? "Asistente: sonido activado" : "Asistente: sonido desactivado");
        _mixer.Volume = volume;
        _mixer.Muted = !enabled;
        // Loops that were up sound again.
        if (enabled && _mixer.HasSound) _output.Wake();
    }

    public void Play(HostSound sound, double gain, double pan)
    {
        if (!Enabled) return;
        _mixer.Play(sound, gain, pan);
        _output.Wake();
    }

    public HostLoop Loop(HostSound sound) => _mixer.Loop(sound);

    /// <summary>Starts a sentence of an assistant's voice (it ends at once with the sound off).</summary>
    public void Speak(SpeechLine line, double gain, double pan)
    {
        _mixer.Speak(line, gain, pan);
        if (Enabled) _output.Wake();
    }

    /// <summary>A loop went up: the output must be running.</summary>
    public void Wake()
    {
        if (Enabled) _output.Wake();
    }

    public void Dispose() => _output.Dispose();
}
