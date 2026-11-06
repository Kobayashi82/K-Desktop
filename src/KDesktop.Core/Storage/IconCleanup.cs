using System.Text.Json;
using KDesktop.Core.Model;

namespace KDesktop.Core.Storage;

/// <summary>
/// The pictures of the Icons folder that nothing uses any more go (5.1.7), so they don't pile up: each icon chosen makes a
/// file and changing or removing it leaves the old one behind. It runs when K-Desktop starts, when no icon can be half
/// chosen. Any text of the configuration naming the file keeps it, so it doesn't depend on knowing every place that has
/// an icon (commands, actions, QuickMenus, events, the tray…).
/// </summary>
public static class IconCleanup
{
    private static readonly HashSet<string> Pictures = new(StringComparer.OrdinalIgnoreCase) { ".ico", ".png", ".jpg", ".jpeg", ".bmp" };

    /// <summary>
    /// Deletes the pictures of <paramref name="folder"/> (not its subfolders) the configuration doesn't name and returns how
    /// many went. When it names none of them something is wrong with the configuration, and nothing is touched.
    /// </summary>
    public static int Sweep(AppConfig config, string folder)
    {
        if (!Directory.Exists(folder)) return 0;
        var files = Directory.EnumerateFiles(folder).Where(f => Pictures.Contains(Path.GetExtension(f))).ToList();
        var named = Named(config);
        if (!files.Any(f => named.Contains(Path.GetFileName(f)))) return 0;
        var gone = 0;
        foreach (var file in files.Where(f => !named.Contains(Path.GetFileName(f))))
        {
            try
            {
                File.Delete(file);
                gone++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn($"Iconos: no se pudo borrar {Path.GetFileName(file)} ({ex.Message})");
            }
        }
        if (gone > 0) Log.Info($"Iconos: {gone} sin usar borrados");
        return gone;
    }

    /// <summary>The file name of every text of the configuration.</summary>
    private static HashSet<string> Named(AppConfig config)
    {
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var document = JsonDocument.Parse(Json.Serialize(config));
        Walk(document.RootElement);
        return named;

        void Walk(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    named.Add(Path.GetFileName(element.GetString() ?? string.Empty));
                    break;
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray()) Walk(item);
                    break;
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject()) Walk(property.Value);
                    break;
            }
        }
    }
}
