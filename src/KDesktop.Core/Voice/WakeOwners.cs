namespace KDesktop.Core.Voice;

/// <summary>Whose a recorded wake word is (5.0.109): K-Desktop's commands, the assistant or nobody.</summary>
public enum WakeOwner { Nobody, Commands, Assistant }

/// <summary>
/// Whose each recorded wake word is (5.0.109): the recorded words are a pool and each one has one owner —K-Desktop's
/// commands, the assistant (it can have several since 5.0.486) or nobody. A word nobody has, or the assistant's while it is
/// not active, is not listened to.
/// </summary>
public static class WakeOwners
{
    /// <summary>Its owner.</summary>
    public static WakeOwner Of(string wordId, IReadOnlyCollection<string>? assistantWords, IReadOnlyCollection<string>? kdesktopWords) =>
        assistantWords?.Contains(wordId) == true ? WakeOwner.Assistant
        : kdesktopWords?.Contains(wordId) == true ? WakeOwner.Commands : WakeOwner.Nobody;

    /// <summary>The words that are not listened to now: those of nobody, and the assistant's while it is not active.</summary>
    public static HashSet<string> Asleep(IEnumerable<string> words, IReadOnlyCollection<string>? assistantWords, IReadOnlyCollection<string>? kdesktopWords,
        bool assistantActive) =>
        [.. words.Where(id => Of(id, assistantWords, kdesktopWords) switch
        {
            WakeOwner.Commands => false,
            WakeOwner.Assistant => !assistantActive,
            _ => true,
        })];

    /// <summary>
    /// The words of before 5.0.109 for K-Desktop: those the assistant did not have (until then every such word called its commands).
    /// </summary>
    public static List<string> Migrated(IEnumerable<string> words, IReadOnlyCollection<string>? assistantWords) =>
        [.. words.Where(id => assistantWords?.Contains(id) != true)];
}
