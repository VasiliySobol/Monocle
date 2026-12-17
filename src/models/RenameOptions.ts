import type { Period } from './Period';

export interface RenameOptions {
  outputPath: string;
  deleteSource: boolean;
  createSubfolder: boolean;
  namingPattern: string;
  fallbackPeriod: Period;
}
