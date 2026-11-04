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
}
