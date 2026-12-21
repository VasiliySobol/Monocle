using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using Monocle.Models;

namespace Monocle.Services;

// The user's rules file, [{"name": "...", "keys": ["..."]}], edited in the Services window or by hand.
public static class ServiceRuleFileService
{
    // The Electron version of Monocle keeps its data in the same folder, so both share the file.
    public static string UserFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Monocle", "services.json");

    // Indented and with Cyrillic unescaped, so the file stays easy to edit by hand; relaxed escaping matters only in HTML.
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The rules from the file, or the default ones while there is none.
    public static IReadOnlyList<ServiceRule> Read(string path)
    {
        if (!File.Exists(path))
        {
            return ServiceRecognitionService.DefaultRules;
        }

        // ReadAllText drops the byte order mark Notepad may add.
        var json = File.ReadAllText(path);

        try
        {
            using var document = JsonDocument.Parse(json);

            return ToRules(document.RootElement);
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        {
            // A hand-edited file may be broken, so the message names it.
            throw new InvalidDataException($"{path}: {ex.Message}", ex);
        }
    }

    public static void Write(string path, IEnumerable<ServiceRule> rules)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(rules, WriteOptions) + "\n");
    }

    // Writes the default rules if there is no file yet, so there is one to edit by hand.
    public static void CreateIfMissing(string path)
    {
        if (!File.Exists(path))
        {
            Write(path, ServiceRecognitionService.DefaultRules);
        }
    }

    // Checks the value is a list of rules, each with a name and a list of keys.
    private static List<ServiceRule> ToRules(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Expected a list of services in square brackets.");
        }

        return value.EnumerateArray().Select(ToRule).ToList();
    }

    private static ServiceRule ToRule(JsonElement item, int index)
    {
        if (item.ValueKind == JsonValueKind.Object
            && item.TryGetProperty("name", out var name)
            && name.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(name.GetString())
            && item.TryGetProperty("keys", out var keys)
            && keys.ValueKind == JsonValueKind.Array
            && keys.EnumerateArray().All(key => key.ValueKind == JsonValueKind.String))
        {
            return new ServiceRule { Name = name.GetString()!, Keys = [.. keys.EnumerateArray().Select(key => key.GetString()!)] };
        }

        throw new InvalidDataException($"Service {index + 1} needs a non-empty \"name\" and a \"keys\" list of texts.");
    }
}
