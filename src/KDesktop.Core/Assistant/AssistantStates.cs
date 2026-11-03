namespace KDesktop.Core.Assistant;

/// <summary>What the assistant is doing (its <c>status</c>: the OSD, the chat and Panel → Assistant show it).</summary>
public enum AssistantState
{
    Idle,
    /// <summary>Its wake word was heard, or its talk key: it is listening (also while dictating).</summary>
    Listening,
    /// <summary>The AI is working on an answer.</summary>
    Thinking,
    /// <summary>The AI thinks it over, slowly (it asked to, or the user said «think it over»): it may take half a minute.</summary>
    ThinkingHard,
    /// <summary>Its model is being loaded into memory before it can think (from a few seconds to a minute).</summary>
    LoadingBrain,
    /// <summary>The order needed the AI and there is none (no model, or its server does not answer): it comes right before <see cref="Speaking"/>, which says so.</summary>
    NoBrain,
    Speaking,
    /// <summary>A yes/no question is waiting for the user (the little window that asks for permission).</summary>
    AwaitingConfirmation,
    /// <summary>Carrying out an order: one of its tools or a command is running (its activity says which).</summary>
    Busy,
    Sleeping,
}

/// <summary>What the assistant is busy with, besides its state.</summary>
public enum AssistantActivity
{
    /// <summary>Nothing in particular (or nothing to tell).</summary>
    None,
    /// <summary>Something not listed here: a tool of the user or of an MCP server.</summary>
    Other,
    /// <summary>Running, finding or explaining one of the user's K-Desktop commands, or an event.</summary>
    Command,
    /// <summary>Opening, closing or controlling a program or a window, or ending a process.</summary>
    Apps,
    /// <summary>Searching the internet.</summary>
    SearchingWeb,
    /// <summary>Reading a web page.</summary>
    ReadingWeb,
    /// <summary>Opening a web page in the user's browser.</summary>
    OpeningWeb,
    /// <summary>Looking for files, or opening one.</summary>
    Files,
    /// <summary>Writing down a note, or looking for one.</summary>
    Notes,
    /// <summary>Remembering or forgetting something about the user.</summary>
    Memory,
    /// <summary>Looking at the weather.</summary>
    Weather,
    /// <summary>What is playing, or controlling the player.</summary>
    Music,
    /// <summary>Setting or cancelling a timer.</summary>
    Timer,
    /// <summary>Setting a watch («avísame cuando…»), or stopping one.</summary>
    Watching,
    /// <summary>K-Desktop writes what the user says where the cursor is (with <see cref="AssistantState.Listening"/>).</summary>
    Dictation,
    /// <summary>Looking at the screen (reading its text or seeing it).</summary>
    Screen,
    /// <summary>Rewriting a text: translating, correcting, summing up…</summary>
    Writing,
    /// <summary>Doing sums, converting units or money, working out dates.</summary>
    Calculating,
    /// <summary>Looking at the PC (processor, memory, disks…) or freeing its brain.</summary>
    System,
}
