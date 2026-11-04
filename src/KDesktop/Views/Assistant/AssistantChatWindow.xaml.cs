using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KDesktop.Core.Localization;
using Wpf.Ui.Controls;

namespace KDesktop.Views.Assistant;

/// <summary>
/// «Asistente: chat» (D3, 5.0.371): the conversation of Panel → Asistente in a window of its own, apart from the main one.
/// The pin keeps it on top. Esc closes it. Where it was and the pin are kept in the settings.
/// </summary>
public partial class AssistantChatWindow : FluentWindow
{
    private readonly App _app = App.Current;


    public AssistantChatWindow()
    {
        InitializeComponent();
        Chat.Detach();
        var settings = _app.Config.Settings;
        WindowBounds.Apply(this, settings.AssistantChatWindowBounds);
        Pin(settings.AssistantChatWindowPinned);
        Refresh();
        Loaded += (_, _) =>
        {
            _app.AssistantChanged += Refresh;
            Chat.FocusInput();
        };
        Closing += (_, _) => settings.AssistantChatWindowBounds = WindowBounds.Save(this);
        Closed += (_, _) => _app.AssistantChanged -= Refresh;
    }

    /// <summary>The name, the icon and whether it can be written to (active) as they are now.</summary>
    private void Refresh()
    {
        var name = App.AssistantName;
        Title = Loc.T("assistantChatWindow.title", name);
        Bar.Title = Title;
        WhoName.Text = name;
        WhoIcon.Source = AssistantLook.SystemIcon;
        Chat.Show(name, _app.AssistantActive);
    }

    private void OnPin(object sender, RoutedEventArgs e) => Pin(!Topmost);

    private void Pin(bool on)
    {
        Topmost = on;
        _app.Config.Settings.AssistantChatWindowPinned = on;
        PinIcon.Symbol = on ? SymbolRegular.PinOff24 : SymbolRegular.Pin24;
        var tip = Loc.T(on ? "assistantChatWindow.unpin" : "assistantChatWindow.pin");
        PinButton.ToolTip = tip;
        System.Windows.Automation.AutomationProperties.SetName(PinButton, tip);
    }

    private void OnClear(object sender, RoutedEventArgs e) => _app.ClearAssistantChat();

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        Close();
    }
}
