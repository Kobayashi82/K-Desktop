namespace KDesktop.Core.Assistant;

/// <summary>
/// The assistant to K-Desktop: K-Desktop itself, without a body, called by its own word or its own key. Its settings are
/// kept under its id (<see cref="KDesktop"/>).
/// </summary>
public static class AssistantTargeting
{
    /// <summary>
    /// K-Desktop itself as the assistant (5.0.112): it answers with a notice and its voice. In the assistant process it is
    /// the one without an id (null); what it has of its own goes under this key.
    /// </summary>
    public const string KDesktop = "kdesktop";

    public static bool IsSystem(string? id) => id == KDesktop;

    /// <summary>The assistant a wake word calls (null: none of them).</summary>
    public static string? ForWakeWord(IReadOnlyDictionary<string, string> wakeWords, string wakeWordId) =>
        wakeWords.FirstOrDefault(p => p.Value == wakeWordId).Key;

    /// <summary>
    /// The wake words with <paramref name="wakeWordId"/> given to <paramref name="assistant"/> (taken from any other one:
    /// a word calls one assistant at most); null <paramref name="wakeWordId"/> leaves it without one. A new dictionary.
    /// </summary>
    public static Dictionary<string, string> Assign(IReadOnlyDictionary<string, string> wakeWords, string assistant, string? wakeWordId)
    {
        var result = wakeWords.Where(p => p.Key != assistant && p.Value != wakeWordId).ToDictionary(p => p.Key, p => p.Value);
        if (wakeWordId is not null) result[assistant] = wakeWordId;
        return result;
    }
}
