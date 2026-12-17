import { randomUUID } from 'node:crypto';
import { mkdirSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

// A unique folder under %TEMP% that is removed with everything inside when the test ends.
export class TempDirectory {
  readonly path = join(tmpdir(), 'Monocle.Tests', randomUUID().replaceAll('-', ''));

  constructor() {
    mkdirSync(this.path, { recursive: true });
  }

  combine(...parts: string[]): string {
    return join(this.path, ...parts);
  }

  dispose(): void {
    rmSync(this.path, { recursive: true, force: true });
  }
}
