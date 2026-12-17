export interface RenameResult {
  renamedCount: number;
  totalCount: number;
  sourceDeleted: boolean;
  sourceHasOtherFiles: boolean;
  targetDirectory: string;
}
