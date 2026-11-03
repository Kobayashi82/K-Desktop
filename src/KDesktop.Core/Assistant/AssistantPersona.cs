using System.Text.Json;
using KDesktop.Core.Localization;

namespace KDesktop.Core.Assistant;

/// <summary>
/// How the assistant is and talks: the instructions for the AI (the module's, <c>assistant.persona.default</c>, or the
/// ones the user wrote) and its fixed phrases (what it says without the AI: «ok», «cancelled»…: the module's,
/// <c>assistant.phrase.&lt;key&gt;</c> of the language files, several separated by «|»; tests may bring their own).
/// </summary>
/// <param name="Name">What it is called («K-Desktop»).</param>
/// <param name="Prompt">Its instructions for the AI.</param>
public sealed record AssistantPersona(string Name, string Prompt, IReadOnlyDictionary<string, IReadOnlyList<string>> Phrases)
{
    /// <summary>The module's own.</summary>
    public static AssistantPersona Module(string? name = null) =>
        new(name ?? Loc.T("assistant.persona.name"), Loc.T("assistant.persona.default"), new Dictionary<string, IReadOnlyList<string>>());

    /// <summary>
    /// One of its phrases for <paramref name="key"/> («ok», «cancelled»…), chosen at random among its own or, when it has
    /// none, the module's; with <paramref name="args"/> for «{0}». Empty when nobody has one.
    /// </summary>
    public string Phrase(string key, Random? random = null, params object?[] args)
    {
        var options = PhrasesFor(key);
        if (options.Count == 0) return string.Empty;
        var text = options[(random ?? Random.Shared).Next(options.Count)];
        if (args.Length == 0) return text;
        try { return string.Format(Loc.Instance.Culture, text, args); }
        catch (FormatException) { return text; }
    }

    /// <summary>All its phrases for <paramref name="key"/>: its own or, when it has none, the module's.</summary>
    public IReadOnlyList<string> PhrasesFor(string key) => Phrases.TryGetValue(key, out var own) && own.Count > 0 ? own : ModulePhrases(key);

    private static IReadOnlyList<string> ModulePhrases(string key)
    {
        var name = "assistant.phrase." + key;
        var text = Loc.T(name);
        return text == name ? [] : text.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
