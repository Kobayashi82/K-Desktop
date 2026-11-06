namespace KDesktop.Core.Voice;

/// <summary>Whose a recorded wake word is (5.0.109): K-Desktop's commands or nobody.</summary>
public enum WakeOwner { Nobody, Commands }

/// <summary>
/// Whose each recorded wake word is (5.0.109): the recorded words are a pool and each one calls K-Desktop's commands or
/// nobody. A word nobody has is not listened to.
/// </summary>
public static class WakeOwners
{
    /// <summary>Its owner.</summary>
    public static WakeOwner Of(string wordId, IReadOnlyCollection<string>? kdesktopWords) =>
        kdesktopWords?.Contains(wordId) == true ? WakeOwner.Commands : WakeOwner.Nobody;

    /// <summary>The words that are not listened to: those of nobody.</summary>
    public static HashSet<string> Asleep(IEnumerable<string> words, IReadOnlyCollection<string>? kdesktopWords) =>
        [.. words.Where(id => Of(id, kdesktopWords) == WakeOwner.Nobody)];
}
