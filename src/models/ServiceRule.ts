// A service and the receipt texts that identify it.
export interface ServiceRule {
  // The service part of the new file name.
  readonly name: string;
  // Any of them in the receipt text means this service.
  readonly keys: readonly string[];
}
