import { describe, expect, it } from 'vitest';
import { UkrainianMonthsService } from '../../src/services/UkrainianMonthsService';

describe('UkrainianMonthsService', () => {
  it.each([
    { month: 1, expected: 'Січень' },
    { month: 6, expected: 'Червень' },
    { month: 12, expected: 'Грудень' }
  ])('getName_ReturnsNominativeName ($month)', ({ month, expected }) => {
    // Act
    const name = UkrainianMonthsService.getName(month);

    // Assert
    expect(name).toBe(expected);
  });

  it.each([0, 13])('getName_MonthOutOfRange_Throws (%i)', month => {
    // Act
    const act = () => UkrainianMonthsService.getName(month);

    // Assert
    expect(act).toThrow(RangeError);
  });

  it.each([
    { name: 'січня', expected: 1 },
    { name: 'червня', expected: 6 },
    { name: 'ГРУДНЯ', expected: 12 }
  ])('fromGenitive_GenitiveName_ReturnsMonthNumber ("$name")', ({ name, expected }) => {
    // Act
    const month = UkrainianMonthsService.fromGenitive(name);

    // Assert
    expect(month).toBe(expected);
  });

  it.each(['червень', '', 'june'])('fromGenitive_NotGenitiveName_ReturnsZero ("%s")', name => {
    // Act
    const month = UkrainianMonthsService.fromGenitive(name);

    // Assert
    expect(month).toBe(0);
  });

  it('Genitive_HasTwelveMonthsInOrder', () => {
    // Act
    const genitive = UkrainianMonthsService.Genitive;

    // Assert
    expect(genitive).toHaveLength(12);
    expect(genitive[0]).toBe('січня');
    expect(genitive[11]).toBe('грудня');
  });
});
