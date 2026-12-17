export interface ReceiptDocument {
  name: string;
  // Null when the PDF cannot be read.
  text: string | null;
}
