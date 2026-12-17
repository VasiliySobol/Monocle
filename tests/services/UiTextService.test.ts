import { describe, expect, it } from 'vitest';
import { UiLanguage } from '../../src/models/UiLanguage';
import { UiTextService } from '../../src/services/UiTextService';

describe('UiTextService', () => {
  it('for_BothLanguages_HaveSameKeys', () => {
    // Act
    const ukrainian = UiTextService.for(UiLanguage.Ukrainian);
    const english = UiTextService.for(UiLanguage.English);

    // Assert
    expect(Object.keys(english).sort()).toEqual(Object.keys(ukrainian).sort());
  });

  it.each(Object.values(UiLanguage))('for_HasNoEmptyTexts (%s)', language => {
    // Act
    const texts = UiTextService.for(language);

    // Assert
    expect(Object.values(texts).filter(text => text.trim() === '')).toEqual([]);
  });

  it.each([
    { language: UiLanguage.Ukrainian, count: 1, expected: '1 файл' },
    { language: UiLanguage.Ukrainian, count: 3, expected: '3 файли' },
    { language: UiLanguage.Ukrainian, count: 11, expected: '11 файлів' },
    { language: UiLanguage.English, count: 1, expected: '1 file' },
    { language: UiLanguage.English, count: 0, expected: '0 files' },
    { language: UiLanguage.English, count: 21, expected: '21 files' }
  ])('formatFileCount_ReturnsCountWithAgreeingNoun ($language, $count)', ({ language, count, expected }) => {
    // Act
    const text = UiTextService.formatFileCount(language, count);

    // Assert
    expect(text).toBe(expected);
  });

  it('format_ReplacesPlaceholdersWithArguments', () => {
    // Act
    const text = UiTextService.format('Перейменовано файлів: {0} з {1}. {0}', 2, '5');

    // Assert
    expect(text).toBe('Перейменовано файлів: 2 з 5. 2');
  });

  it('format_MissingArgument_KeepsPlaceholder', () => {
    // Act
    const text = UiTextService.format('{0} → {1}', 'a');

    // Assert
    expect(text).toBe('a → {1}');
  });
});
