import type { ServiceRule } from '../models/ServiceRule';

export class ServiceRecognitionService {
  // The rules in effect until the user saves their own (see ServiceRuleFileService). They hold only keys
  // found across Ukraine; the names of local providers, such as a city's water utility, go in the user's file.
  // A receipt may contain several keys, so the order matters: the first matching rule wins.
  static readonly DefaultRules: readonly ServiceRule[] = [
    { name: 'Вивіз сміття', keys: ['За вивіз сміття'] },
    { name: 'Вода та каналізація', keys: ['За воду та каналізацію'] },
    { name: 'Газ (доставка)', keys: ['Доставка газу', 'Газорозпод.мер.'] },
    { name: 'Газ', keys: ['Плата за спожитий газ', 'Нафтогаз України'] },
    { name: 'Електроенергія', keys: ['За електроенергію'] },
    { name: 'Квартплата', keys: ['Квартплата'] },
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
