using System.Windows;
using KDesktop.Core.Localization;
using Wpf.Ui.Controls;

namespace KDesktop.Views.Dialogs;

/// <summary>
/// The assistant's prompt (Options → Assistant → «Editar prompt»), in a window of its own like the guides: the text the
/// AI gets as its instructions. Saved as written; the module's text (or nothing) means none of its own.
/// </summary>
public partial class PromptDialog : FluentWindow
{
    private readonly App _app = App.Current;

    public PromptDialog()
    {
        InitializeComponent();
        PromptBox.Text = _app.AssistantPrompt;
        ShowState();
        Loaded += (_, _) =>
        {
            PromptBox.Focus();
            PromptBox.CaretIndex = PromptBox.Text.Length;
        };
    }

    /// <summary>Opens it over <paramref name="owner"/>; the prompt is saved there with «Guardar».</summary>
    public static void Open(Window? owner) => new PromptDialog { Owner = owner }.ShowDialog();

    private bool IsDefault => PromptBox.Text.Trim() == App.DefaultAssistantPrompt.Trim() || PromptBox.Text.Trim().Length == 0;

    private void ShowState() =>
        StateText.Text = Loc.T(IsDefault ? "assistantPrompt.isDefault" : "assistantPrompt.isOwn", PromptBox.Text.Trim().Length);

    private void OnTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (IsLoaded) ShowState();
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        PromptBox.Text = App.DefaultAssistantPrompt;
        ShowState();
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        _app.SetAssistantPrompt(IsDefault ? null : PromptBox.Text);
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
