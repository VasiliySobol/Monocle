import type { Period } from '../models/Period';
import type { RenameEntry } from '../models/RenameEntry';
import { UkrainianMonthsService } from './UkrainianMonthsService';

const monthGenitiveAlternatives = UkrainianMonthsService.Genitive.join('|');

// Case-insensitive; with 'u' the case of Cyrillic letters is folded by the Unicode rules.
const periodRegexFlags = 'iu';

// Electricity: "01 квітня 2026 - 30 квітня 2026", the period is the month of the start date.
const dateRangePeriodRegex = new RegExp(
  `\\d{1,2}\\s*(?<month>${monthGenitiveAlternatives})\\s*(?<year>\\d{4})\\s*[-–—]\\s*\\d{1,2}\\s*(?:${monthGenitiveAlternatives})\\s*\\d{4}`,
  periodRegexFlags
);

// Rent: "період 03.2026" (or "период 03.2026").
const numericPeriodRegex = new RegExp('пер[іи]од\\D{0,20}?(?<month>0[1-9]|1[0-2])\\.(?<year>\\d{4})', periodRegexFlags);

// Other utilities: "червня 2026". A day number in front means a date, not a period.
const monthNamePeriodRegex = new RegExp(
  `(?<!\\d\\s*)(?<month>${monthGenitiveAlternatives})\\s*(?<year>\\d{4})`,
  periodRegexFlags
);

// The most specific formats go first, so a date range is not taken for a bare "month year".
const periodRegexes = [dateRangePeriodRegex, numericPeriodRegex, monthNamePeriodRegex];

export class ReceiptPeriodService {
  // Finds the receipt period in the text, or returns null when there is none.
  static parse(text: string): Period | null {
    for (const regex of periodRegexes) {
      const groups = regex.exec(text)?.groups;

      if (groups !== undefined) {
        return ReceiptPeriodService.toPeriod(groups.month, groups.year);
      }
    }

    return null;
  }

  // Turns the matched month (a number or a genitive name) and year into a period, or null when they are not valid.
  private static toPeriod(monthValue: string, yearValue: string): Period | null {
    const month = /^\d+$/.test(monthValue) ? Number(monthValue) : UkrainianMonthsService.fromGenitive(monthValue);
    const year = Number(yearValue);

    // A number like "00001234" right after a month name gives year 0, which is not a valid date.
    if (year < 1 || month === 0) {
      return null;
    }

    return { year, month };
  }

  // Returns the period shared by all receipts that have one, or null when their periods differ.
  static getCommonPeriod(entries: readonly RenameEntry[]): Period | null {
    const periods = new Map<string, Period>();

    for (const { period } of entries) {
      if (period !== null) {
        periods.set(`${period.year}.${period.month}`, period);
      }
    }

    return periods.size === 1 ? [...periods.values()][0] : null;
  }

  // Returns the previous month, as receipts without a period are usually paid for it.
  static getFallbackPeriod(today: Date): Period {
    const year = today.getFullYear();
    const month = today.getMonth() + 1;

    return month === 1 ? { year: year - 1, month: 12 } : { year, month: month - 1 };
  }

  // Gives receipts without a period (e.g. Dniprovodokanal service) the period common to the others.
  static fillMissingPeriods(entries: RenameEntry[]): void {
    const commonPeriod = ReceiptPeriodService.getCommonPeriod(entries);

    if (commonPeriod === null) {
      return;
    }

    for (const entry of entries) {
      if (entry.period === null) {
        entry.period = commonPeriod;
      }
    }
  }
}
