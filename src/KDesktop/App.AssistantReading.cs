using KDesktop.Core;
using KDesktop.Core.Assistant;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Localization;
using KDesktop.Native;
using KDesktop.Views;
using KDesktop.Views.Assistant;

namespace KDesktop;

/// <summary>
/// Long answers (stage 14.2): the whole text the assistant writes comes with its chat lines (<see cref="ChatLineMessage.Written"/>),
/// and K-Desktop shows it on a reading sheet while its voice says the summary. One sheet: the next long answer replaces the
/// text. Not when it was asked in the panel's chat (which shows it whole) or from the phone (the phone shows it). UI thread.
/// </summary>
public partial class App
{
    private ReadingSheetWindow? _sheet;

    /// <summary>A chat line with a long text: on the sheet (made, or the one there is).</summary>
    private void OnLongAnswer(ChatLineMessage line)
    {
        if (line.Written is not { Length: > 0 } text) return;
        if (_sheet is { } open && open.Turn == line.Turn)
        {
            open.Show(line.Turn, text, line.Final, At(line));
            return;
        }
        if (_chatSource is "panel" or "phone" or ReplySource) return;
        ShowReadingSheet(line.Turn, text, line.Final, At(line));
    }

    private static UiNative.POINT? At(ChatLineMessage line) => line is { X: { } x, Y: { } y } ? new UiNative.POINT { X = x, Y = y } : null;

    /// <summary>The sheet with that text (the chat's «Leer entero» too).</summary>
    internal void ShowReadingSheet(string turn, string markdown, bool final = true, UiNative.POINT? at = null)
    {
        if (_sheet is not { } sheet)
        {
            sheet = new ReadingSheetWindow(AssistantName, AssistantLook.SystemIcon,
                SaveAssistantNote,
                ReadAloud,
                CancelAssistant,
                IsAssistantThinking,
                ShowChatWindow);
            var made = sheet;
            sheet.Closed += (_, _) =>
            {
                if (_sheet == made) _sheet = null;
            };
            _sheet = sheet;
            Log.Info($"Asistente: hoja de lectura ({markdown.Length} letras)");
        }
        sheet.Show(turn, markdown, final, at);
    }

    /// <summary>«Guardar como nota»: the text goes to the assistant's notes (Options → Assistant → Notes).</summary>
    private void SaveAssistantNote(string text)
    {
        if (_assistant is not { IsRunning: true } || !_assistant.Send(new NotesMessage("add", Text: text)))
            Ui.ShowOsd(Loc.T("readingSheet.noteFailed"), Core.Engine.OsdKind.Warning);
    }

    /// <summary>«Léemela»: the assistant reads it aloud, only with its voice.</summary>
    private void ReadAloud(string text)
    {
        if (_assistant is { IsRunning: true }) _assistant.Send(new SayMessage(text, Aloud: true));
    }

    /// <summary>The sheet goes with the module.</summary>
    private void CloseReadingSheets() => _sheet?.Leave();
}
