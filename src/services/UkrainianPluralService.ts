export class UkrainianPluralService {
  // Returns the noun form agreeing with the count: one for 1, 21, 31, few for 2-4, 22-24, many for 0, 5-20, 25-30.
  static getForm(count: number, one: string, few: string, many: string): string {
    if (!Number.isInteger(count) || count < 0) {
      throw new RangeError(`The count must be a non-negative integer, got ${count}.`);
    }

    // 11-14 end in 1-4 but still take the "many" form: "11 файлів", "14 файлів".
    const lastTwoDigits = count % 100;

    if (lastTwoDigits >= 11 && lastTwoDigits <= 14) {
      return many;
    }

    const lastDigit = count % 10;

    if (lastDigit === 1) {
      return one;
    }

    return lastDigit >= 2 && lastDigit <= 4 ? few : many;
  }
}
