import { describe, expect, it } from 'vitest';
import { UkrainianPluralService } from '../../src/services/UkrainianPluralService';

describe('UkrainianPluralService', () => {
  it.each([
    { count: 1, expected: 'файл' },
    { count: 21, expected: 'файл' },
    { count: 101, expected: 'файл' },
    { count: 2, expected: 'файли' },
    { count: 4, expected: 'файли' },
    { count: 24, expected: 'файли' },
    { count: 0, expected: 'файлів' },
    { count: 5, expected: 'файлів' },
    { count: 20, expected: 'файлів' },
    { count: 100, expected: 'файлів' }
  ])('getForm_ReturnsFormAgreeingWithCount ($count)', ({ count, expected }) => {
    // Act
    const form = UkrainianPluralService.getForm(count, 'файл', 'файли', 'файлів');

    // Assert
    expect(form).toBe(expected);
  });

  it.each([11, 12, 14, 112])('getForm_ElevenToFourteen_ReturnsMany (%i)', count => {
    // Act
    const form = UkrainianPluralService.getForm(count, 'файл', 'файли', 'файлів');

    // Assert
    expect(form).toBe('файлів');
  });

  it('getForm_NegativeCount_Throws', () => {
    // Act
    const act = () => UkrainianPluralService.getForm(-1, 'файл', 'файли', 'файлів');

    // Assert
    expect(act).toThrow(RangeError);
  });
});
