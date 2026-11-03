using System.Text.Json;
using Json.Schema;

namespace KDesktop.Core.Assistant;

/// <summary>
/// The JSON schemas of the user's own tools and MCP servers (Assistant\Schemas, built into the assembly): «tool» and
/// «mcp». Only data is checked here.
/// </summary>
public static class ToolSchemas
{
    private const string Prefix = "AssistantSchemas/";

    private static readonly Lazy<Dictionary<string, JsonSchema>> Schemas = new(Load);

    private static Dictionary<string, JsonSchema> Load()
    {
        var assembly = typeof(ToolSchemas).Assembly;
        var options = new BuildOptions { SchemaRegistry = new SchemaRegistry() };
        var result = new Dictionary<string, JsonSchema>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            result[name[Prefix.Length..].Replace(".schema.json", "", StringComparison.Ordinal)] = JsonSchema.FromText(reader.ReadToEnd(), options);
        }
        return result;
    }

    /// <summary>
    /// Checks <paramref name="json"/> against a schema («tool», «mcp»): the
    /// errors as «/where: what» (empty = valid). Text that is not JSON is one error.
    /// </summary>
    public static IReadOnlyList<string> Validate(string schema, string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException ex) { return [ex.Message]; }
        using (doc)
        {
            var results = Schemas.Value[schema].Evaluate(doc.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
            if (results.IsValid) return [];
            List<string> errors = [.. (results.Details ?? []).Where(d => d.Errors is { Count: > 0 })
                .SelectMany(d => d.Errors!.Select(e => $"{(d.InstanceLocation.ToString() is { Length: > 0 } at ? at : "/")}: {e.Value}"))
                .Distinct()];
            // Invalid without a message (a «oneOf» none of whose choices fit): where it fails, at least.
            if (errors.Count == 0)
                errors = [.. (results.Details ?? []).Where(d => !d.IsValid).Select(d => d.InstanceLocation.ToString()).Where(at => at.Length > 0)
                    .Distinct().Select(at => $"{at}: no es válido").DefaultIfEmpty("/: no es válido")];
            return errors;
        }
    }
}
