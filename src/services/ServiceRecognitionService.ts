// A receipt may contain several keys, so the order matters: the first matching key wins.
const services: ReadonlyArray<readonly [serviceName: string, keys: readonly string[]]> = [
  ['Абонентське обслуговування Дніпроводоканал', ['КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ)']],
  ['Абонентське обслуговування Теплоенерго', ['КП ТЕПЛОЕНЕРГО ДМР(ОБСЛУГОВУВАННЯ)']],
  ['Вивіз сміття', ['За вивіз сміття', 'КП ЖИЛСЕРВІС-5 ДМР (СМІТТЯ)']],
  ['Вода та каналізація', ['За воду та каналізацію']],
  ['Газ (доставка)', ['Доставка газу', 'Газорозпод.мер.']],
  ['Газ', ['Плата за спожитий газ', 'Нафтогаз України']],
  ['Електроенергія', ['За електроенергію', 'Дніпровський міський енергоофіс']],
  ['Квартплата', ['Квартплата', 'ОСББ 33 квартал']],
  ['Опалення та гаряча вода', ['За опалення та гарячу воду']]
];

export class ServiceRecognitionService {
  // Returns the name of the first service whose key occurs in the text (ignoring case and whitespace), or null if none matches.
  static recognize(text: string): string | null {
    const normalizedText = ServiceRecognitionService.normalize(text);

    for (const [serviceName, keys] of services) {
      if (keys.some(key => normalizedText.includes(ServiceRecognitionService.normalize(key)))) {
        return serviceName;
      }
    }

    return null;
  }

  // Lowercases the text and drops all whitespace: a PDF may wrap a long recipient name onto the next line.
  private static normalize(text: string): string {
    return text.toLowerCase().replace(/\s+/g, '');
  }
}
