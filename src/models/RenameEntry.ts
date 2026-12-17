import type { Period } from './Period';

export interface RenameEntry {
  oldName: string;
  newName: string;
  period: Period | null;
}
