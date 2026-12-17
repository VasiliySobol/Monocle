import { describe, expect, it } from 'vitest';
import type { Period } from '../../src/models/Period';
import type { RenameEntry } from '../../src/models/RenameEntry';
import { ReceiptPeriodService } from '../../src/services/ReceiptPeriodService';

function createEntry(period: Period | null): RenameEntry {
  return { oldName: '', newName: '', period };
}

describe('ReceiptPeriodService', () => {
  it.each([
    { text: 'Період: 01 квітня 2026 - 30 квітня 2026', year: 2026, month: 4 },
    { text: '15 березня 2026 – 14 квітня 2026', year: 2026, month: 3 },
    { text: 'Оплата за період 03.2026', year: 2026, month: 3 },
    { text: 'период 11.2025', year: 2025, month: 11 },
    { text: 'Нараховано за червня 2026', year: 2026, month: 6 }
  ])('parse_KnownFormat_ReturnsPeriod ("$text")', ({ text, year, month }) => {
    // Act
    const period = ReceiptPeriodService.parse(text);

    // Assert
    expect(period).toEqual({ year, month });
  });

  it('parse_DateRange_WinsOverBareMonthName', () => {
    // Arrange
    // The bare "month year" regex alone would take the earlier "квітня 2026".
    const text = 'Борг за квітня 2026. Період: 01 травня 2026 - 31 травня 2026';

    // Act
    const period = ReceiptPeriodService.parse(text);

    // Assert
    expect(period).toEqual({ year: 2026, month: 5 });
  });

  it.each(['', 'Квитанція без періоду', 'Дата платежу: 15 червня 2026', 'червня 00001234'])(
    'parse_NoPeriod_ReturnsNull ("%s")',
    text => {
      // Act
      const period = ReceiptPeriodService.parse(text);

      // Assert
      expect(period).toBeNull();
    }
  );

  it.each([
    { year: 2026, month: 3, day: 15, expectedYear: 2026, expectedMonth: 2 },
    { year: 2026, month: 1, day: 1, expectedYear: 2025, expectedMonth: 12 }
  ])('getFallbackPeriod_ReturnsPreviousMonth ($year-$month-$day)', ({ year, month, day, expectedYear, expectedMonth }) => {
    // Arrange
    const today = new Date(year, month - 1, day);

    // Act
    const fallback = ReceiptPeriodService.getFallbackPeriod(today);

    // Assert
    expect(fallback).toEqual({ year: expectedYear, month: expectedMonth });
  });

  it('getCommonPeriod_SamePeriodIgnoringMissing_ReturnsIt', () => {
    // Arrange
    const period: Period = { year: 2026, month: 4 };
    const entries = [createEntry(period), createEntry(null), createEntry({ year: 2026, month: 4 })];

    // Act
    const commonPeriod = ReceiptPeriodService.getCommonPeriod(entries);

    // Assert
    expect(commonPeriod).toEqual(period);
  });

  it('getCommonPeriod_DifferentPeriods_ReturnsNull', () => {
    // Arrange
    const entries = [createEntry({ year: 2026, month: 4 }), createEntry({ year: 2026, month: 5 })];

    // Act
    const commonPeriod = ReceiptPeriodService.getCommonPeriod(entries);

    // Assert
    expect(commonPeriod).toBeNull();
  });

  it('getCommonPeriod_NoPeriods_ReturnsNull', () => {
    // Arrange
    const entries = [createEntry(null), createEntry(null)];

    // Act
    const commonPeriod = ReceiptPeriodService.getCommonPeriod(entries);

    // Assert
    expect(commonPeriod).toBeNull();
  });

  it('fillMissingPeriods_CommonPeriod_FillsEntriesWithoutPeriod', () => {
    // Arrange
    const period: Period = { year: 2026, month: 4 };
    const entries = [createEntry(period), createEntry(null)];

    // Act
    ReceiptPeriodService.fillMissingPeriods(entries);

    // Assert
    expect(entries.map(entry => entry.period)).toEqual([period, period]);
  });

  it('fillMissingPeriods_NoCommonPeriod_LeavesEntriesUnchanged', () => {
    // Arrange
    const entries = [createEntry({ year: 2026, month: 4 }), createEntry({ year: 2026, month: 5 }), createEntry(null)];

    // Act
    ReceiptPeriodService.fillMissingPeriods(entries);

    // Assert
    expect(entries[2].period).toBeNull();
  });
});
