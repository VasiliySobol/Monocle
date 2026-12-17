import { describe, expect, it } from 'vitest';
import type { Period } from '../../src/models/Period';
import { NamingPatternService } from '../../src/services/NamingPatternService';

const period: Period = { year: 2026, month: 4 };
const fallbackPeriod: Period = { year: 2025, month: 12 };

describe('NamingPatternService', () => {
  it.each([
    { pattern: 'yyyy.mm', expected: 'YYYY.MM' },
    { pattern: 'YYYY-MM_abc!', expected: 'YYYY-MM_' },
    { pattern: 'Квітень 2026', expected: ' 2026' },
    { pattern: '', expected: '' }
  ])('sanitize_KeepsOnlyTokensDigitsAndSeparators ("$pattern")', ({ pattern, expected }) => {
    // Act
    const sanitized = NamingPatternService.sanitize(pattern);

    // Assert
    expect(sanitized).toBe(expected);
  });

  it.each([
    { pattern: 'YYYY.MM', expected: '2026.04 Газ.pdf' },
    { pattern: 'MM-YYYY', expected: '04-2026 Газ.pdf' },
    { pattern: 'YYYY', expected: '2026 Газ.pdf' },
    { pattern: 'YYYYY.M', expected: '2026 Газ.pdf' }
  ])('apply_ReplacesTokensWithPeriod ("$pattern")', ({ pattern, expected }) => {
    // Act
    const name = NamingPatternService.apply(pattern, 'Газ.pdf', period, fallbackPeriod);

    // Assert
    expect(name).toBe(expected);
  });

  it('apply_NoPeriod_UsesFallbackPeriod', () => {
    // Act
    const name = NamingPatternService.apply('YYYY.MM', 'Газ.pdf', null, fallbackPeriod);

    // Assert
    expect(name).toBe('2025.12 Газ.pdf');
  });

  it.each(['', ' ._-'])('apply_EmptyDatePart_ReturnsBaseName ("%s")', pattern => {
    // Act
    const name = NamingPatternService.apply(pattern, 'Газ.pdf', period, fallbackPeriod);

    // Assert
    expect(name).toBe('Газ.pdf');
  });

  it('getSubfolderName_Tokens_UsesPeriod', () => {
    // Act
    const subfolderName = NamingPatternService.getSubfolderName('YYYY.MM', period, fallbackPeriod);

    // Assert
    expect(subfolderName).toBe('2026.04 Квітень');
  });

  it('getSubfolderName_NoPeriod_UsesFallbackPeriod', () => {
    // Act
    const subfolderName = NamingPatternService.getSubfolderName('YYYY.MM', null, fallbackPeriod);

    // Assert
    expect(subfolderName).toBe('2025.12 Грудень');
  });

  it('getSubfolderName_LiteralYearAndMonth_WinOverPeriod', () => {
    // Act
    const subfolderName = NamingPatternService.getSubfolderName('2024.11', period, fallbackPeriod);

    // Assert
    expect(subfolderName).toBe('2024.11 Листопад');
  });

  it('getSubfolderName_TokenPresent_LiteralIsIgnoredForThatPart', () => {
    // Act
    const subfolderName = NamingPatternService.getSubfolderName('YYYY 05', period, fallbackPeriod);

    // Assert
    expect(subfolderName).toBe('2026.05 Травень');
  });
});
