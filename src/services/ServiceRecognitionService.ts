import type { ServiceRule } from '../models/ServiceRule';

export class ServiceRecognitionService {
  // The rules in effect until the user saves their own (see ServiceRuleFileService).
  // A receipt may contain several keys, so the order matters: the first matching rule wins.
  static readonly DefaultRules: readonly ServiceRule[] = [
    { name: 'Абонентське обслуговування Дніпроводоканал', keys: ['КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ)'] },
    { name: 'Абонентське обслуговування Теплоенерго', keys: ['КП ТЕПЛОЕНЕРГО ДМР(ОБСЛУГОВУВАННЯ)'] },
    { name: 'Вивіз сміття', keys: ['За вивіз сміття', 'КП ЖИЛСЕРВІС-5 ДМР (СМІТТЯ)'] },
    { name: 'Вода та каналізація', keys: ['За воду та каналізацію'] },
    { name: 'Газ (доставка)', keys: ['Доставка газу', 'Газорозпод.мер.'] },
    { name: 'Газ', keys: ['Плата за спожитий газ', 'Нафтогаз України'] },
    { name: 'Електроенергія', keys: ['За електроенергію', 'Дніпровський міський енергоофіс'] },
    { name: 'Квартплата', keys: ['Квартплата', 'ОСББ 33 квартал'] },
    { name: 'Опалення та гаряча вода', keys: ['За опалення та гарячу воду'] }
  ];

  // Returns the name of the first rule whose key occurs in the text (ignoring case and whitespace), or null if none matches.
  static recognize(text: string, rules: readonly ServiceRule[]): string | null {
    const normalizedText = ServiceRecognitionService.normalize(text);

    for (const { name, keys } of rules) {
      if (keys.some(key => ServiceRecognitionService.occursIn(key, normalizedText))) {
        return name;
      }
    }

    return null;
  }

  // A blank key, which a hand-edited rules file may hold, would occur in every text, so it occurs in none.
  private static occursIn(key: string, normalizedText: string): boolean {
    const normalizedKey = ServiceRecognitionService.normalize(key);

    return normalizedKey !== '' && normalizedText.includes(normalizedKey);
  }

  // Lowercases the text and drops all whitespace: a PDF may wrap a long recipient name onto the next line.
  private static normalize(text: string): string {
    return text.toLowerCase().replace(/\s+/g, '');
  }
}
