using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using KDesktop.Assistant.Host.Runtime;
using KDesktop.Core.Assistant;
using KDesktop.Assistant.Tools;
using KDesktop.Core.Assistant.Pipe;
using KDesktop.Core.Localization;

namespace KDesktop.Assistant.Tests;

/// <summary>Stage 13.4: the new states and what the assistant is busy with.</summary>
[Collection(OnTheDesktop.Name)]
public class StateTests
{
    private static string Exe { get; } = Path.GetFullPath(typeof(StateTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "KDesktopExe").Value!);

    [Fact]
    public void WhatWinsIsTheQuestionThenSpeakingThenATool()
    {
        var of = new ModuleStates.Of { Talk = "thinking" };
        Assert.Equal((AssistantState.Thinking, AssistantActivity.None, (string?)null), ModuleStates.Compose(of, brainLoading: false));
        // The model loads while it thinks.
        Assert.Equal(AssistantState.LoadingBrain, ModuleStates.Compose(of, brainLoading: true).Item1);
        // A tool runs: busy with it.
        of.Tools.Add(new ToolUse("tic", "look_up_web", AssistantActivity.SearchingWeb, ToolPhase.Running));
        Assert.Equal((AssistantState.Busy, AssistantActivity.SearchingWeb, "look_up_web"), ModuleStates.Compose(of, brainLoading: true));
        // Another one asks for permission meanwhile: that is what it shows.
        of.Tools.Add(new ToolUse("tic", "run_command", AssistantActivity.Command, ToolPhase.Asking));
        Assert.Equal((AssistantState.AwaitingConfirmation, AssistantActivity.Command, "run_command"), ModuleStates.Compose(of, false));
        of.Tools.RemoveAt(1);
        // Speaking goes over a tool still running (an answer that said ahead).
        of.Talk = "speaking";
        Assert.Equal((AssistantState.Speaking, AssistantActivity.None, (string?)null), ModuleStates.Compose(of, false));
        of.Tools.Clear();
        of.Talk = "thinkingHard";
        Assert.Equal(AssistantState.ThinkingHard, ModuleStates.Compose(of, false).Item1);
        Assert.Equal(AssistantState.LoadingBrain, ModuleStates.Compose(of, true).Item1);
        of.Talk = "noBrain";
        Assert.Equal(AssistantState.NoBrain, ModuleStates.Compose(of, true).Item1);
        // A dictation is listening, with that activity; at rest the brain loading for nobody shows nothing.
        of.Talk = "idle";
        Assert.Equal(AssistantState.Idle, ModuleStates.Compose(of, true).Item1);
        of.Dictating = true;
        Assert.Equal((AssistantState.Listening, AssistantActivity.Dictation, (string?)null), ModuleStates.Compose(of, false));
        Assert.Equal("awaitingConfirmation", ModuleStates.NameOf(AssistantState.AwaitingConfirmation));
        Assert.Equal("loadingBrain", ModuleStates.NameOf(AssistantState.LoadingBrain));
    }

    [Fact]
    public void EveryActivityHasItsWordsAndItsName()
    {
        foreach (var activity in Enum.GetValues<AssistantActivity>())
        {
            var id = ToolActivities.Id(activity);
            Assert.Equal(activity, ToolActivities.Parse(id));
            if (activity == AssistantActivity.None) Assert.Null(ToolActivities.Text(activity));
            else Assert.False(ToolActivities.Text(activity)!.StartsWith("assistant.", StringComparison.Ordinal), id);
        }
        Assert.Equal("searchingWeb", ToolActivities.Id(AssistantActivity.SearchingWeb));
        Assert.Equal(AssistantActivity.None, ToolActivities.Parse("flying"));
        Assert.Equal(AssistantActivity.SearchingWeb, ToolActivities.Of("look_up_web"));
        Assert.Equal(AssistantActivity.Other, ToolActivities.Of("mcp_calendar_list_events"));
        // A tool with no title of its own is named as it is.
        Assert.Contains("mcp_calendar_list_events", ToolActivities.Text(AssistantActivity.Other, "mcp_calendar_list_events"), StringComparison.Ordinal);
        Assert.Contains(Loc.T("tool.weather.title"), ToolActivities.Text(AssistantActivity.Other, "weather"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheRunnerSaysWhenAToolAsksRunsAndIsOver()
    {
        var folder = Path.Combine(Path.GetTempPath(), "kdesktop-tests", "states-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(folder);
        var registry = new ToolRegistry();
        registry.Add(new Named("weather", ToolRisk.Safe));
        registry.Add(new Named("risky", ToolRisk.AskAlways));
        var answer = "yes";
        var runner = new ToolRunner(registry, () => new HashSet<string>(), (_, _) => Task.FromResult(answer), _ => { }, Path.Combine(folder, "undo.json"));
        var uses = new ConcurrentQueue<ToolUse>();
        runner.Using += uses.Enqueue;
        var args = JsonDocument.Parse("{}").RootElement;

        await runner.RunAsync("weather", args, new ToolContext("tic"), "¿qué tiempo hace?", "ai", default);
        Assert.Equal([ToolPhase.Running, ToolPhase.Over], uses.Select(u => u.Phase));
        Assert.All(uses, u => Assert.Equal(("tic", AssistantActivity.Weather), (u.Assistant!, u.Activity)));

        uses.Clear();
        answer = "no";
        await runner.RunAsync("risky", args, new ToolContext("tic"), "haz algo", "ai", default);
        Assert.Equal([ToolPhase.Asking, ToolPhase.Over], uses.Select(u => u.Phase));
        Assert.Equal(AssistantActivity.Other, uses.First().Activity);

        // One that is not there says nothing.
        uses.Clear();
        await runner.RunAsync("nothing", args, new ToolContext("tic"), "x", "ai", default);
        Assert.Empty(uses);
        try { Directory.Delete(folder, recursive: true); } catch (IOException) { }
    }

    private static async Task Until(Func<bool> condition)
    {
        var limit = DateTime.UtcNow.AddSeconds(30);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "No ha pasado a tiempo");
            await Task.Delay(100);
        }
    }

    private sealed class Named(string name, ToolRisk risk) : ITool
    {
        public string Name => name;
        public string Description => "A tool.";
        public string ParametersSchemaJson => """{"type":"object","properties":{}}""";
        public IReadOnlyList<string> Examples => [];
        public ToolRisk Risk => risk;
        public string Intent(JsonElement arguments) => "hacer algo";
        public Task<ToolResult> RunAsync(JsonElement arguments, ToolContext context, CancellationToken cancellationToken) => Task.FromResult<ToolResult>("done");
    }
}
