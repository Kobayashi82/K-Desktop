using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using KDesktop.Core;
using KDesktop.Core.Assistant;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Localization;
using KDesktop.Core.Platform;

namespace KDesktop.Views.Pages;

/// <summary>
/// Panel → Assistant (stage 1.8, §13.2): K-Desktop's assistant — its card with how it is doing, what it is doing and its
/// model in one line, its options, freeing the brain and turning the module off — the conversation with it, what it did
/// and the technical details (memory, processor, restart, log).
/// </summary>
public partial class AssistantPage : UserControl
{
    /// <summary>The states of the <c>status</c> message (protocolo.md).</summary>
    private static readonly HashSet<string> States = ["idle", "listening", "thinking", "thinkingHard", "loadingBrain", "noBrain", "speaking", "awaitingConfirmation", "busy", "sleeping"];

    private readonly App _app = App.Current;
    private readonly DispatcherTimer _usage = new() { Interval = TimeSpan.FromSeconds(2) };
    private (int Pid, TimeSpan Cpu, DateTime At)? _lastCpu;
    private readonly string _shown = AssistantTargeting.KDesktop;

    public AssistantPage()
    {
        InitializeComponent();
        _usage.Tick += (_, _) => UpdateUsage();
        Loaded += (_, _) =>
        {
            _app.AssistantChanged += Refresh;
            _app.AssistantBrainChanged += OnBrainChanged;
            Refresh();
            OnBrainChanged();
            _usage.Start();
        };
        Unloaded += (_, _) =>
        {
            _app.AssistantChanged -= Refresh;
            _app.AssistantBrainChanged -= OnBrainChanged;
            _usage.Stop();
        };
    }

    private void Refresh()
    {
        var on = _app.Assistant is not null;
        OffPanel.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        OnPanel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (!on) return;

        var name = App.AssistantName(_shown);
        HeroName.Text = name;
        HeroByline.Text = AssistantLook.CallText(_app);
        HeroIcon.Source = AssistantLook.SystemIcon;
        HeroFallback.Visibility = HeroIcon.Source is null ? Visibility.Visible : Visibility.Collapsed;
        var (state, brush) = AssistantLook.Summary(_app);
        HeroState.Text = state;
        HeroDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brush);
        var disabled = _app.Config.Settings.AssistantDisabled;
        DisableButton.Content = Loc.T(disabled ? "assistantPanel.enable" : "assistantPanel.disable");
        DisableButton.Icon = new Wpf.Ui.Controls.SymbolIcon { Symbol = disabled ? Wpf.Ui.Controls.SymbolRegular.Play24 : Wpf.Ui.Controls.SymbolRegular.Pause24 };
        DisableButton.Appearance = disabled ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
        Chat.Show(_shown, name, !disabled);
        Activity.Show(_shown, name);

        // What the assistant says of itself (its own status, or the process's), only while it is there: one short line.
        var status = _app.AssistantStatus;
        NowRow.Visibility = status is null ? Visibility.Collapsed : Visibility.Visible;
        if (status is not null)
        {
            var now = StateText(status);
            if (status.Model is { Length: > 0 } model)
            {
                var label = Core.Assistant.Brain.BrainProviders.ModelLabel(model);
                now += " · " + (status.ModelLoaded == true ? Loc.T("assistantPanel.modelLoaded", label) : Loc.T("assistantPanel.modelNotLoaded", label));
            }
            NowText.Text = now;
            NowRow.ToolTip = now;
            NowIcon.Symbol = status.State switch
            {
                "listening" => Wpf.Ui.Controls.SymbolRegular.Mic24,
                "thinking" or "thinkingHard" or "loadingBrain" => Wpf.Ui.Controls.SymbolRegular.BrainCircuit24,
                "speaking" => Wpf.Ui.Controls.SymbolRegular.Speaker224,
                "awaitingConfirmation" => Wpf.Ui.Controls.SymbolRegular.QuestionCircle24,
                "busy" => Wpf.Ui.Controls.SymbolRegular.ArrowSync24,
                "sleeping" => Wpf.Ui.Controls.SymbolRegular.WeatherMoon24,
                "noBrain" => Wpf.Ui.Controls.SymbolRegular.Warning24,
                _ => Wpf.Ui.Controls.SymbolRegular.CheckmarkCircle24,
            };
        }
        ErrorPanel.Visibility = _app.AssistantError is null ? Visibility.Collapsed : Visibility.Visible;
        if (_app.AssistantError is { } error) ErrorText.Text = $"{error.Text} ({error.At.ToString("g", Loc.Instance.Culture)})";
        UpdateUsage();
    }

    /// <summary>Its state in words, and what it is busy with («Ocupado · Buscando en internet», stage 13.4).</summary>
    private static string StateText(StatusMessage status)
    {
        var state = States.Contains(status.State) ? Loc.T("assistantPanel.state." + status.State) : status.State;
        var key = "assistant.activity." + status.Activity;
        string? activity = status.Activity switch
        {
            null or "" or "none" => null,
            "other" when status.Tool is { Length: > 0 } tool => Loc.T("assistant.activity.otherTool", ToolTitle(tool)),
            _ when Loc.T(key) != key => Loc.T(key),
            _ => null,
        };
        return activity is null ? state : $"{state} · {activity}";
    }

    private static string ToolTitle(string tool)
    {
        var key = "tool." + tool + ".title";
        var title = Loc.T(key);
        return title == key ? tool : title;
    }

    /// <summary>Shows the assistant's page (<c>--page assistant/&lt;id&gt;</c>, from before: there is one).</summary>
    public void Show(string id)
    {
        if (IsLoaded) Refresh();
    }

    private void OnTechExpanded(object sender, RoutedEventArgs e) => UpdateUsage();

    /// <summary>
    /// The process line, its memory and its processor use: every two seconds while the page is shown and the
    /// technical details are open.
    /// </summary>
    private void UpdateUsage()
    {
        if (_app.Assistant is not { } supervisor || !TechExpander.IsExpanded) return;
        var pid = supervisor.ProcessId;
        ProcessText.Text = supervisor.State switch
        {
            AssistantProcessState.Running when _app.AssistantConnectedAt is { } since =>
                Loc.T("assistantPanel.running", pid, Elapsed(DateTime.Now - since)),
            AssistantProcessState.Running or AssistantProcessState.Starting => Loc.T("assistantState.starting"),
            AssistantProcessState.Restarting => Loc.T("assistantState.restarting"),
            _ => Loc.T("assistantState.stopped"),
        };
        RestartButton.IsEnabled = supervisor.State == AssistantProcessState.Running;

        string memory = "—", cpu = "—";
        if (pid != 0)
        {
            try
            {
                using var process = Process.GetProcessById(pid);
                memory = Loc.T("assistantPanel.memoryValue", Megabytes(process.WorkingSet64), Megabytes(process.PrivateMemorySize64));
                var now = DateTime.UtcNow;
                var used = process.TotalProcessorTime;
                if (_lastCpu is { } last && last.Pid == pid && now > last.At)
                {
                    var percent = (used - last.Cpu).TotalMilliseconds / (now - last.At).TotalMilliseconds / Environment.ProcessorCount * 100;
                    cpu = Math.Max(0, percent).ToString("0.0", Loc.Instance.Culture) + " %";
                }
                _lastCpu = (pid, used, now);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                _lastCpu = null; // it just ended
            }
        }
        MemoryText.Text = memory;
        CpuText.Text = cpu;
    }

    private static string Megabytes(long bytes) => (bytes / 1048576.0).ToString("N0", Loc.Instance.Culture) + " MB";

    private static string Elapsed(TimeSpan time) =>
        time.TotalMinutes < 1 ? Loc.T("assistantPanel.seconds", (int)time.TotalSeconds)
        : time.TotalHours < 1 ? Loc.T("assistantPanel.minutes", (int)time.TotalMinutes)
        : Loc.T("assistantPanel.hours", (int)time.TotalHours, time.Minutes);

    private void OnTurnOn(object sender, RoutedEventArgs e) => _app.Config.Settings.AssistantEnabled = true;

    /// <summary>Disables the assistant (it neither listens nor answers) or enables it again; the module stays on.</summary>
    private void OnToggleDisabled(object sender, RoutedEventArgs e) => _app.SetAssistantDisabled(!_app.Config.Settings.AssistantDisabled);

    private void OnBrainChanged() => Dispatcher.BeginInvoke(() => FreeBrainButton.IsEnabled = _app.AssistantBrainInMemory);

    private void OnFreeBrain(object sender, RoutedEventArgs e) => _app.FreeAssistantBrain();

    private void OnOptions(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.Navigate("settings/assistant");

    private void OnRestart(object sender, RoutedEventArgs e) => _app.RestartAssistantProcess();

    private void OnOpenLog(object sender, RoutedEventArgs e)
    {
        var log = Path.Combine(AppPaths.LogDir, "assistant.log");
        if (File.Exists(log)) ProcessLauncher.Launch(new LaunchSpec(log), asAdmin: false);
        else _app.Ui.ShowNotice(Loc.T("assistantPanel.noLog"), Core.Engine.OsdKind.Info);
    }
}
