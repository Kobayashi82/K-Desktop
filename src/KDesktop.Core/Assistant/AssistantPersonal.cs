using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace KDesktop.Core.Assistant;

/// <summary>
/// What K-Desktop's assistant has of its own (Options → Assistant → «Editar prompt»): the instructions written for it.
/// Kept under its id (<see cref="AssistantTargeting.KDesktop"/>) and sent to the assistant process in the <c>personal</c>
/// section of <c>config</c>. Older settings may carry more fields (language, voice… of each assistant): they are ignored.
/// </summary>
public sealed record AssistantPersonal
{
    /// <summary>Its instructions for the AI, written by the user; null: the module's.</summary>
    public string? Prompt { get; init; }

    /// <summary>Nothing of its own: it is not kept.</summary>
    [JsonIgnore]
    public bool IsEmpty => Prompt is null;

    /// <summary>The <c>personal</c> section: assistant id → what it has of its own.</summary>
    public static JsonObject ToJson(IReadOnlyDictionary<string, AssistantPersonal> all) =>
        new(all.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => KeyValuePair.Create(p.Key, JsonSerializer.SerializeToNode(p.Value, Json.Options))));

    /// <summary>Reads the <c>personal</c> section (an entry that cannot be read is left out).</summary>
    public static Dictionary<string, AssistantPersonal> FromJson(JsonObject? section)
    {
        var all = new Dictionary<string, AssistantPersonal>(StringComparer.Ordinal);
        if (section is null) return all;
        foreach (var (id, node) in section)
        {
            if (node is not JsonObject value) continue;
            try
            {
                if (value.Deserialize<AssistantPersonal>(Json.Options) is { } personal) all[id] = personal;
            }
            catch (JsonException ex)
            {
                Log.Warn($"Asistente: no se ha podido leer lo propio de «{id}»: {ex.Message}");
            }
        }
        return all;
    }
}
