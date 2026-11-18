namespace Monocle.Services;

public static class ServiceRecognitionService
{
    // A receipt may contain several keys, so the order matters: the first matching key wins.
    private static readonly (string Key, string ServiceName)[] ServiceNames =
    [
        ("КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ)", "Абонентське обслуговування Дніпроводоканал"),
        ("КП ТЕПЛОЕНЕРГО ДМР(ОБСЛУГОВУВАННЯ)", "Абонентське обслуговування Теплоенерго"),
        ("За вивіз сміття", "Вивіз сміття"),
        ("КП ЖИЛСЕРВІС-5 ДМР (СМІТТЯ)", "Вивіз сміття"),
        ("За воду та каналізацію", "Вода та каналізація"),
        ("Доставка газу", "Газ (доставка)"),
        ("Газорозпод.мер.", "Газ (доставка)"),
        ("Плата за спожитий газ", "Газ"),
        ("Нафтогаз України", "Газ"),
        ("За електроенергію", "Електроенергія"),
        ("Дніпровський міський енергоофіс", "Електроенергія"),
        ("Квартплата", "Квартплата"),
        ("ОСББ 33 квартал", "Квартплата"),
        ("За опалення та гарячу воду", "Опалення та гаряча вода")
    ];

    public static string? Recognize(string text)
    {
        foreach (var (key, serviceName) in ServiceNames)
        {
            if (text.Contains(key, StringComparison.OrdinalIgnoreCase))
            {
                return serviceName;
            }
        }

        return null;
    }
}
