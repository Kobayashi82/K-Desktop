using System.Windows;
using Wpf.Ui.Controls;

namespace KDesktop.Views;

/// <summary>
/// A panel of Options that folds (5.0.486): a CardExpander with <c>v:OptionsFold.Key="voice.hotkeys"</c> opens as it was
/// left (<see cref="Core.Model.AppSettings.FoldedOptions"/>; open the first time) and remembers being folded or opened.
/// </summary>
public static class OptionsFold
{
    public static readonly DependencyProperty KeyProperty =
        DependencyProperty.RegisterAttached("Key", typeof(string), typeof(OptionsFold), new PropertyMetadata(null, OnChanged));

    public static string? GetKey(DependencyObject d) => (string?)d.GetValue(KeyProperty);

    public static void SetKey(DependencyObject d, string? value) => d.SetValue(KeyProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not CardExpander expander || e.NewValue is not string key || e.OldValue is not null) return;
        expander.IsExpanded = !App.Current.Config.Settings.FoldedOptions.Contains(key);
        // Routed events: an expander inside this one also comes here.
        expander.Expanded += (_, ev) =>
        {
            if (ev.OriginalSource == expander) Remember(key, folded: false);
        };
        expander.Collapsed += (_, ev) =>
        {
            if (ev.OriginalSource == expander) Remember(key, folded: true);
        };
    }

    private static void Remember(string key, bool folded)
    {
        var settings = App.Current.Config.Settings;
        if (settings.FoldedOptions.Contains(key) == folded) return;
        settings.FoldedOptions = folded ? [.. settings.FoldedOptions, key] : [.. settings.FoldedOptions.Where(k => k != key)];
    }
}
