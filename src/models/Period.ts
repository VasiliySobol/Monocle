// A billing period: the calendar month a receipt is paid for.
export interface Period {
  readonly year: number;
  // 1-12
  readonly month: number;
}
