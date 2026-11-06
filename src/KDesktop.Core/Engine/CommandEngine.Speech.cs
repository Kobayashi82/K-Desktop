using KDesktop.Core.Localization;
using KDesktop.Core.Model;
using KDesktop.Core.Speech;

namespace KDesktop.Core.Engine;

public sealed partial class CommandEngine
{
    /// <summary>
    /// «Decir en voz alta» (5.1.0): the text, variables expanded, said with Paradee and the voice settings of Options. With
    /// the selection and nothing selected, with the voice switched off or without Paradee downloaded, the OSD says so instead of saying nothing. With
    /// «Esperar» the command goes on when it has been said (Esc stops it).
    /// </summary>
    private async Task SayAsync(SayAction a, ExecutionContext ctx)
    {
        var text = TextVariables.Expand(a.Text);
        var look = OsdLook.Of("Megaphone24");
        if (text.Trim().Length == 0)
        {
            if (TextVariables.UsesSelection(a.Text)) _ui.ShowOsd(Loc.T("osd.clipboardNoSelection"), OsdKind.Warning, look: look);
            return;
        }
        if (!Config.Settings.SpeechEnabled)
        {
            _ui.ShowOsd(Loc.T("osd.sayOff"), OsdKind.Warning, look: look);
            return;
        }
        if (!ParadeeVoice.Available)
        {
            _ui.ShowOsd(Loc.T("osd.sayNoVoice"), OsdKind.Warning, look: look);
            return;
        }
        var speaking = Speaker.Shared.SayAsync(text, SpeakOptionsFor(Config.Settings, a.Voice), a.Wait ? ctx.Token : CancellationToken.None);
        if (a.Wait) await speaking.ConfigureAwait(false);
    }

    /// <summary>How K-Desktop speaks now (Options › Voz para hablar), with another voice if one is given.</summary>
    public static SpeakOptions SpeakOptionsFor(AppSettings settings, string? voice = null) =>
        new(string.IsNullOrWhiteSpace(voice) ? settings.SpeechVoice : voice, settings.SpeechSpeed, settings.SpeechVolume,
            settings.SpeechDuck ? settings.SpeechDuckLevel : null);
}
