// A service a receipt can be for, and the texts in a receipt that tell it.
export interface ServiceRule {
  // The service part of the new file name.
  readonly name: string;
  // Any of them occurring in the receipt text means this service.
  readonly keys: readonly string[];
}
