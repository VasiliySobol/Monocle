import { describe, expect, it } from 'vitest';
import { ServiceRecognitionService } from '../../src/services/ServiceRecognitionService';

describe('ServiceRecognitionService', () => {
  it.each([
    { text: 'Призначення: За електроенергію', expected: 'Електроенергія' },
    { text: 'Отримувач: Нафтогаз України', expected: 'Газ' },
    { text: 'Газорозпод.мер. Дніпро', expected: 'Газ (доставка)' },
    { text: 'ОСББ 33 квартал, кв. 12', expected: 'Квартплата' },
    { text: 'За опалення та гарячу воду', expected: 'Опалення та гаряча вода' }
  ])('recognize_KnownKey_ReturnsServiceName ("$text")', ({ text, expected }) => {
    // Act
    const serviceName = ServiceRecognitionService.recognize(text);

    // Assert
    expect(serviceName).toBe(expected);
  });

  it('recognize_IgnoresCase', () => {
    // Arrange
    const text = 'за вивіз сміття';

    // Act
    const serviceName = ServiceRecognitionService.recognize(text);

    // Assert
    expect(serviceName).toBe('Вивіз сміття');
  });

  it.each([
    { text: 'Назва КП ДНІПРОВОДОКАНАЛ\n(ОБСЛУГОВУВАННЯ)', expected: 'Абонентське обслуговування Дніпроводоканал' },
    { text: 'Назва КП ТЕПЛОЕНЕРГО ДМР\n(ОБСЛУГОВУВАННЯ)', expected: 'Абонентське обслуговування Теплоенерго' },
    { text: 'КП ЖИЛСЕРВІС-5 ДМР(СМІТТЯ)', expected: 'Вивіз сміття' },
    { text: 'За   електроенергію', expected: 'Електроенергія' }
  ])('recognize_KeyWithDifferentWhitespace_ReturnsServiceName ("$text")', ({ text, expected }) => {
    // Act
    const serviceName = ServiceRecognitionService.recognize(text);

    // Assert
    expect(serviceName).toBe(expected);
  });

  it('recognize_SeveralKeys_FirstKeyInListWins', () => {
    // Arrange
    const text = 'КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ) За воду та каналізацію';

    // Act
    const serviceName = ServiceRecognitionService.recognize(text);

    // Assert
    expect(serviceName).toBe('Абонентське обслуговування Дніпроводоканал');
  });

  it.each(['', 'Оплата за інтернет'])('recognize_UnknownText_ReturnsNull ("%s")', text => {
    // Act
    const serviceName = ServiceRecognitionService.recognize(text);

    // Assert
    expect(serviceName).toBeNull();
  });
});
