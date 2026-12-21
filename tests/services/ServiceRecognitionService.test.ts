import { describe, expect, it } from 'vitest';
import { ServiceRecognitionService } from '../../src/services/ServiceRecognitionService';

describe('ServiceRecognitionService', () => {
  const defaultRules = ServiceRecognitionService.DefaultRules;

  // Rules for local providers, of the kind a user adds to the file. The matching itself is tested on them,
  // so the tests do not depend on what the default list holds.
  const waterServiceRule = { name: 'Абонентське обслуговування Дніпроводоканал', keys: ['КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ)'] };
  const waterRule = { name: 'Вода та каналізація', keys: ['За воду та каналізацію'] };
  const wasteRule = { name: 'Вивіз сміття', keys: ['За вивіз сміття', 'КП ЖИЛСЕРВІС-5 ДМР (СМІТТЯ)'] };
  const localRules = [waterServiceRule, waterRule, wasteRule];

  it.each([
    { text: 'Призначення: За електроенергію', expected: 'Електроенергія' },
    { text: 'Отримувач: Нафтогаз України', expected: 'Газ' },
    { text: 'Газорозпод.мер. Дніпро', expected: 'Газ (доставка)' },
    { text: 'Квартплата за грудень', expected: 'Квартплата' },
    { text: 'За воду та каналізацію', expected: 'Вода та каналізація' },
    { text: 'За опалення та гарячу воду', expected: 'Опалення та гаряча вода' }
  ])('recognize_DefaultKey_ReturnsServiceName ("$text")', ({ text, expected }) => {
    // Act
    const serviceName = ServiceRecognitionService.recognize(text, defaultRules);

    // Assert
    expect(serviceName).toBe(expected);
  });

  it('recognize_IgnoresCase', () => {
    // Arrange
    const text = 'за вивіз сміття';

    // Act
    const serviceName = ServiceRecognitionService.recognize(text, defaultRules);

    // Assert
    expect(serviceName).toBe('Вивіз сміття');
  });

  it.each([
    // A PDF wraps a long recipient name onto the next line
    { text: 'Назва КП ДНІПРОВОДОКАНАЛ\n(ОБСЛУГОВУВАННЯ)', expected: 'Абонентське обслуговування Дніпроводоканал' },
    { text: 'КП ЖИЛСЕРВІС-5 ДМР(СМІТТЯ)', expected: 'Вивіз сміття' },
    { text: 'За   воду та каналізацію', expected: 'Вода та каналізація' }
  ])('recognize_KeyWithDifferentWhitespace_ReturnsServiceName ("$text")', ({ text, expected }) => {
    // Act
    const serviceName = ServiceRecognitionService.recognize(text, localRules);

    // Assert
    expect(serviceName).toBe(expected);
  });

  it.each([
    { rules: [waterServiceRule, waterRule], expected: 'Абонентське обслуговування Дніпроводоканал' },
    { rules: [waterRule, waterServiceRule], expected: 'Вода та каналізація' }
  ])('recognize_SeveralKeys_FirstRuleInListWins ($expected)', ({ rules, expected }) => {
    // Arrange
    const text = 'КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ) За воду та каналізацію';

    // Act
    const serviceName = ServiceRecognitionService.recognize(text, rules);

    // Assert
    expect(serviceName).toBe(expected);
  });

  it.each(['', 'Оплата за інтернет'])('recognize_UnknownText_ReturnsNull ("%s")', text => {
    // Act
    const serviceName = ServiceRecognitionService.recognize(text, defaultRules);

    // Assert
    expect(serviceName).toBeNull();
  });

  it('recognize_GivenRules_UsesOnlyThem', () => {
    // Arrange
    const rules = [{ name: 'Інтернет', keys: ['Оплата за інтернет'] }];

    // Act
    const serviceNames = ['Оплата за  інтернет', 'За електроенергію'].map(text =>
      ServiceRecognitionService.recognize(text, rules)
    );

    // Assert
    expect(serviceNames).toEqual(['Інтернет', null]);
  });

  it.each(['', '  \n'])('recognize_BlankKey_MatchesNothing ("%s")', key => {
    // Arrange
    const rules = [{ name: 'Порожньо', keys: [key] }];

    // Act
    const serviceName = ServiceRecognitionService.recognize('За електроенергію', rules);

    // Assert
    expect(serviceName).toBeNull();
  });
});
