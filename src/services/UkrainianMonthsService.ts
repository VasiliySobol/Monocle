const nominativeNames: readonly string[] = [
  'Січень',
  'Лютий',
  'Березень',
  'Квітень',
  'Травень',
  'Червень',
  'Липень',
  'Серпень',
  'Вересень',
  'Жовтень',
  'Листопад',
  'Грудень'
];

export class UkrainianMonthsService {
  // Receipts write the period with the month name in the genitive case: "червня 2026".
  static readonly Genitive: readonly string[] = Object.freeze([
    'січня',
    'лютого',
    'березня',
    'квітня',
    'травня',
    'червня',
    'липня',
    'серпня',
    'вересня',
    'жовтня',
    'листопада',
    'грудня'
  ]);

  // Returns the nominative month name for the month number (1-12), e.g. "Червень" for 6.
  static getName(month: number): string {
    if (!Number.isInteger(month) || month < 1 || month > nominativeNames.length) {
      throw new RangeError(`The month must be from 1 to ${nominativeNames.length}, got ${month}.`);
    }

    return nominativeNames[month - 1];
  }

  // Returns the month number (1-12), or 0 if the name is not a genitive month name.
  static fromGenitive(name: string): number {
    const lowerName = name.toLowerCase();

    return UkrainianMonthsService.Genitive.findIndex(genitive => genitive === lowerName) + 1;
  }
}
