using System.IO;
using System.Windows;
using KDesktop.Core.Engine;
using KDesktop.Core.Input;
using KDesktop.Core.Localization;
using Microsoft.Win32;

namespace KDesktop.Views;

/// <summary>
/// "Elegir ventana": the next click on any window returns its process name (Esc cancels). "Elegir ejecutable": the
/// program file chosen (or the one a shortcut points to) gives it, for a program that is not open.
/// </summary>
public static class WindowPicker
{
    /// <summary>The <c>Tag</c> of the «Elegir ejecutable» buttons, which share the click handler of «Elegir ventana».</summary>
    public const string ExeTag = "exe";

    /// <summary>The window or the program file, by the button pressed (<see cref="ExeTag"/>).</summary>
    public static void Pick(object sender, Action<string> onProcess)
    {
        if (sender is FrameworkElement { Tag: ExeTag } button) PickFile(Window.GetWindow(button), (name, _) => onProcess(name));
        else Pick(onProcess);
    }

    public static void Pick(Action<string> onProcess)
    {
        var app = App.Current;
        if (!app.Router.IsRunning)
        {
            app.Ui.ShowNotice(Loc.T("picker.unavailable"), OsdKind.Warning);
            return;
        }
        var osd = app.Ui.ShowPersistentOsd(Loc.T("picker.prompt"));
        app.Router.PickWindow(window => Application.Current.Dispatcher.BeginInvoke(() =>
        {
            osd.Dispose();
            if (window is null) return;
            if (window.ProcessName.Length == 0 || window.ProcessId == (uint)Environment.ProcessId)
            {
                app.Ui.ShowOsd(Loc.T("picker.invalid"), OsdKind.Warning);
                return;
            }
            onProcess(window.ProcessName);
            app.Ui.ShowOsd(window.ProcessName, OsdKind.Success);
        }));
    }

    /// <summary>Where the last program was chosen (the dialog opens there the next time).</summary>
    private static string? _folder;

    /// <summary>A .exe (or a shortcut to one) chosen in a file dialog: its process name and its full path.</summary>
    public static void PickFile(Window? owner, Action<string, string> onProgram)
    {
        var dialog = new OpenFileDialog
        {
            Title = Loc.T("picker.exeTitle"),
            Filter = Loc.T("editor.filterPrograms") + "|*.exe;*.lnk",
            InitialDirectory = _folder ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        };
        if (dialog.ShowDialog(owner) != true) return;
        var path = dialog.FileName; // a shortcut comes already resolved to its target
        if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            App.Current.Ui.ShowOsd(Loc.T("picker.notExe"), OsdKind.Warning);
            return;
        }
        _folder = Path.GetDirectoryName(path);
        var name = ProcessNames.Normalize(Path.GetFileName(path));
        onProgram(name, path);
        App.Current.Ui.ShowOsd(name, OsdKind.Success);
    }
}
