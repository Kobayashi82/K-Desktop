using System.Text.Json.Nodes;

namespace KDesktop.Core.Storage;

/// <summary>
/// A configuration (or a backup, or a file of commands) of before 5.1.0 read as it is now: the actions that were renamed
/// take their new type («Asistente: decir» is «Decir en voz alta»), and the actions and events whose type no longer exists
/// (the assistant, the calendar, the mail and Telegram went in 5.1.0) are taken out, so the rest still loads. Without
/// this a single unknown type would make the whole file unreadable.
/// </summary>
public static class LegacyJson
{
    /// <summary>Actions that are now another one with the same fields.</summary>
    private static readonly Dictionary<string, string> RenamedActions = new(StringComparer.Ordinal)
    {
        ["assistantSay"] = "say",
    };

    /// <summary>Actions that no longer exist: they leave their command (the command stays).</summary>
    private static readonly HashSet<string> RemovedActions = new(StringComparer.Ordinal)
    {
        "assistantExtra", "assistantAsk", "assistantBrain", "assistantChat", "assistantTool",
        "calendarAdd", "calendarJoin", "mailSend", "telegramSend",
    };

    /// <summary>Event triggers that no longer exist: the event goes (it could never fire).</summary>
    private static readonly HashSet<string> RemovedTriggers = new(StringComparer.Ordinal) { "calendar", "mail", "telegram" };

    /// <summary>The JSON as K-Desktop reads it now; the same text when there was nothing to change (or it is not JSON).</summary>
    public static string Clean(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json, documentOptions: new System.Text.Json.JsonDocumentOptions
            {
                CommentHandling = System.Text.Json.JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });
        }
        catch (System.Text.Json.JsonException)
        {
            return json;
        }
        return root is not null && Walk(root) ? root.ToJsonString(Json.Options) : json;
    }

    /// <summary>Goes through everything below <paramref name="node"/>; true when something changed.</summary>
    private static bool Walk(JsonNode node)
    {
        var changed = false;
        switch (node)
        {
            case JsonObject obj:
                foreach (var (name, value) in obj.ToList())
                {
                    if (value is null) continue;
                    if (name == "actions" && value is JsonArray actions) changed |= CleanActions(actions);
                    if (name == "events" && value is JsonArray events) changed |= CleanEvents(events);
                    changed |= Walk(value);
                }
                break;
            case JsonArray array:
                foreach (var item in array)
                    if (item is not null) changed |= Walk(item);
                break;
        }
        return changed;
    }

    private static bool CleanActions(JsonArray actions)
    {
        var changed = false;
        for (var i = actions.Count - 1; i >= 0; i--)
        {
            if (actions[i] is not JsonObject action || TypeOf(action) is not { } type) continue;
            if (RemovedActions.Contains(type))
            {
                Log.Info($"Se quita una acción que ya no existe («{type}»)");
                actions.RemoveAt(i);
                changed = true;
            }
            else if (RenamedActions.TryGetValue(type, out var now))
            {
                // The discriminator must stay first for the reader.
                var fields = action.Where(p => p.Key != "type").Select(p => (p.Key, Value: p.Value?.DeepClone())).ToList();
                action.Clear();
                action["type"] = now;
                foreach (var (key, value) in fields) action[key] = value;
                changed = true;
            }
        }
        return changed;
    }

    private static bool CleanEvents(JsonArray events)
    {
        var changed = false;
        for (var i = events.Count - 1; i >= 0; i--)
        {
            if (events[i] is not JsonObject rule || rule["trigger"] is not JsonObject trigger || TypeOf(trigger) is not { } type
                || !RemovedTriggers.Contains(type)) continue;
            Log.Info($"Se quita el evento «{rule["name"]?.GetValue<string>()}»: su tipo («{type}») ya no existe");
            events.RemoveAt(i);
            changed = true;
        }
        return changed;
    }

    private static string? TypeOf(JsonObject obj) =>
        obj["type"] is JsonValue value && value.TryGetValue<string>(out var type) ? type : null;
}
