import type { Period } from '../models/Period';
import { UkrainianMonthsService } from './UkrainianMonthsService';

const yearToken = 'YYYY';
const monthToken = 'MM';

// Embedded into regex character classes, so '-' must stay last to be taken literally, not as a range.
const separators = '._ -';

// Matches characters not allowed in the pattern: anything but tokens, digits and simple separators.
const invalidPatternCharsRegex = new RegExp(`[^YM0-9${separators}]`, 'g');

// Matches the separators at both ends of the date part.
const edgeSeparatorsRegex = new RegExp(`^[${separators}]+|[${separators}]+$`, 'g');

// Matches a standalone 4-digit year written explicitly in the pattern.
const literalYearRegex = /(?<!\d)\d{4}(?!\d)/;

// Matches a standalone 2-digit month (01-12) written explicitly in the pattern.
const literalMonthRegex = /(?<!\d)(0[1-9]|1[0-2])(?!\d)/;

// Matches token letters left after replacement, e.g. the extra one in "YYYYY" or a lone "M".
const leftoverTokenCharsRegex = /[YM]/g;

export class NamingPatternService {
  // Drops everything from the pattern except the date part: tokens, digits and separators.
  static sanitize(pattern: string): string {
    return pattern.toUpperCase().replace(invalidPatternCharsRegex, '');
  }

  // Builds the new file name by prefixing the base name with the date part of the pattern.
  static apply(pattern: string, baseName: string, period: Period | null, fallbackPeriod: Period): string {
    const date = period ?? fallbackPeriod;
    const datePart = pattern
      .replaceAll(yearToken, String(date.year))
      .replaceAll(monthToken, NamingPatternService.formatMonth(date.month))
      .replace(leftoverTokenCharsRegex, '')
      .replace(edgeSeparatorsRegex, '');

    return datePart === '' ? baseName : `${datePart} ${baseName}`;
  }

  // Builds the subfolder name like "2026.04 Квітень" from the pattern and the receipt period.
  static getSubfolderName(pattern: string, period: Period | null, fallbackPeriod: Period): string {
    const { year, month } = NamingPatternService.resolvePeriod(pattern, period ?? fallbackPeriod);

    return `${year}.${NamingPatternService.formatMonth(month)} ${UkrainianMonthsService.getName(month)}`;
  }

  // Resolves the subfolder year and month, a literal one in the pattern wins over the period.
  private static resolvePeriod(pattern: string, period: Period): Period {
    return {
      year: NamingPatternService.resolveLiteral(pattern, yearToken, literalYearRegex, period.year),
      month: NamingPatternService.resolveLiteral(pattern, monthToken, literalMonthRegex, period.month)
    };
  }

  // Takes a literal value from the pattern, but only when the pattern has no token for it.
  private static resolveLiteral(pattern: string, token: string, literalRegex: RegExp, periodValue: number): number {
    if (pattern.includes(token)) {
      return periodValue;
    }

    const literal = literalRegex.exec(pattern);

    return literal === null ? periodValue : Number(literal[0]);
  }

  // Writes the month with two digits: "04".
  private static formatMonth(month: number): string {
    return String(month).padStart(2, '0');
  }
}
