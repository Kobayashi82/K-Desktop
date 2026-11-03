using System.Windows;
using System.Windows.Controls;
using KDesktop.Core.Assistant;
using KDesktop.Core.Engine;
using KDesktop.Core.Localization;
using KDesktop.Core.Voice;

namespace KDesktop.Views.Pages;

/// <summary>
/// Options → Assistant (stage 1.8): turn the module on and see how it is doing, where the user is, whether it asks before
/// doing something; how it is called (its word, its key) and its prompt («Editar prompt», in a window of its own).
/// </summary>
public partial class AssistantGeneralSection : UserControl
{
    private readonly App _app = App.Current;
    private bool _filling;

    public AssistantGeneralSection()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _app.AssistantChanged += Refresh;
            Refresh();
        };
        Unloaded += (_, _) => _app.AssistantChanged -= Refresh;
    }

    private void Refresh()
    {
        var (text, brush) = AssistantLook.Summary(_app);
        StateText.Text = text;
        StateDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brush);
        var on = _app.Assistant is not null;
        PanelButton.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        CallView.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        PromptCard.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        PromptHint.Text = Loc.T(_app.AssistantPersonalOf(AssistantTargeting.KDesktop).Prompt is null ? "assistantPrompt.hintDefault" : "assistantPrompt.hintOwn");
        FillAskBefore();
    }

    /// <summary>An option of a combo with its value.</summary>
    private sealed record Choice<T>(T Value, string Name)
    {
        public override string ToString() => Name;
    }

    private void FillAskBefore()
    {
        _filling = true;
        var s = _app.Config.Settings;
        List<Choice<string>> asks =
        [
            new(AskPolicy.Never, Loc.T("assistantOptions.askNever")),
            new(AskPolicy.Risky, Loc.T("assistantOptions.askRisky")),
            new(AskPolicy.First, Loc.T("assistantOptions.askFirst")),
        ];
        AskBeforeBox.ItemsSource = asks;
        AskBeforeBox.SelectedItem = asks.FirstOrDefault(o => o.Value == s.AssistantAskBefore) ?? asks[1];
        _filling = false;
    }

    private void OnAskBeforeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_filling && AskBeforeBox.SelectedItem is Choice<string> choice) _app.Config.Settings.AssistantAskBefore = choice.Value;
    }

    private void OnEditPrompt(object sender, RoutedEventArgs e) => Dialogs.PromptDialog.Open(Window.GetWindow(this));

    private void OnOpenPanel(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.Navigate("assistant");
}
