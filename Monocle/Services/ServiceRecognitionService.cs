using Monocle.Models;

namespace Monocle.Services;

public static class ServiceRecognitionService
{
    // In effect until the user saves their own (see ServiceRuleFileService). Only keys common across Ukraine:
    // local providers, such as a city's water utility, go in the user's file.
    // A receipt may contain several keys, so the order matters: the first matching rule wins.
    public static IReadOnlyList<ServiceRule> DefaultRules { get; } =
    [
        new() { Name = "Вивіз сміття", Keys = ["За вивіз сміття"] },
        new() { Name = "Вода та каналізація", Keys = ["За воду та каналізацію"] },
        new() { Name = "Газ (доставка)", Keys = ["Доставка газу", "Газорозпод.мер."] },
        new() { Name = "Газ", Keys = ["Плата за спожитий газ", "Нафтогаз України"] },
        new() { Name = "Електроенергія", Keys = ["За електроенергію"] },
        new() { Name = "Квартплата", Keys = ["Квартплата"] },
        new() { Name = "Опалення та гаряча вода", Keys = ["За опалення та гарячу воду"] }
    ];

    // Returns the name of the first rule whose key occurs in the text (ignoring case and whitespace), or null if none matches.
    public static string? Recognize(string text, IEnumerable<ServiceRule> rules)
    {
        var normalizedText = Normalize(text);

        return rules.FirstOrDefault(rule => rule.Keys.Any(key => OccursIn(key, normalizedText)))?.Name;
    }

    // A blank key, possible in a hand-edited file, would match every text, so it matches none.
    private static bool OccursIn(string key, string normalizedText)
    {
        var normalizedKey = Normalize(key);

        return normalizedKey.Length > 0 && normalizedText.Contains(normalizedKey, StringComparison.OrdinalIgnoreCase);
    }

    // Drops all whitespace: a PDF may wrap a long recipient name onto the next line.
    private static string Normalize(string text)
    {
        return string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
    }
}
