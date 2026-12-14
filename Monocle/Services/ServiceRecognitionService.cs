namespace Monocle.Services;

public static class ServiceRecognitionService
{
    // A receipt may contain several keys, so the order matters: the first matching key wins.
    private static readonly (string ServiceName, string[] Keys)[] Services =
    [
        ("Абонентське обслуговування Дніпроводоканал", ["КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ)"]),
        ("Абонентське обслуговування Теплоенерго", ["КП ТЕПЛОЕНЕРГО ДМР(ОБСЛУГОВУВАННЯ)"]),
        ("Вивіз сміття", ["За вивіз сміття", "КП ЖИЛСЕРВІС-5 ДМР (СМІТТЯ)"]),
        ("Вода та каналізація", ["За воду та каналізацію"]),
        ("Газ (доставка)", ["Доставка газу", "Газорозпод.мер."]),
        ("Газ", ["Плата за спожитий газ", "Нафтогаз України"]),
        ("Електроенергія", ["За електроенергію", "Дніпровський міський енергоофіс"]),
        ("Квартплата", ["Квартплата", "ОСББ 33 квартал"]),
        ("Опалення та гаряча вода", ["За опалення та гарячу воду"])
    ];

    public static string? Recognize(string text)
    {
        foreach (var (serviceName, keys) in Services)
        {
            foreach (var key in keys)
            {
                if (text.Contains(key, StringComparison.OrdinalIgnoreCase))
                {
                    return serviceName;
                }
            }
        }

        return null;
    }
}
