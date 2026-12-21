import { existsSync } from 'node:fs';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { dirname } from 'node:path';
import type { ServiceRule } from '../models/ServiceRule';
import { ServiceRecognitionService } from './ServiceRecognitionService';

// The user's rules file, [{"name": "...", "keys": ["..."]}], edited in the Services window or by hand.
export class ServiceRuleFileService {
  // The rules from the file, or the default ones while there is none.
  static async read(path: string): Promise<ServiceRule[]> {
    if (!existsSync(path)) {
      return [...ServiceRecognitionService.DefaultRules];
    }

    try {
      // Notepad may add a byte order mark, which JSON.parse rejects.
      const json = (await readFile(path, 'utf8')).replace(/^\uFEFF/, '');

      return ServiceRuleFileService.toRules(JSON.parse(json));
    } catch (error) {
      // A hand-edited file may be broken, so the message names it.
      throw new Error(`${path}: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  // Indented, so the file stays easy to edit by hand.
  static async write(path: string, rules: readonly ServiceRule[]): Promise<void> {
    // Rules arrive over IPC untyped, so they are checked like those read from the file.
    const json = JSON.stringify(ServiceRuleFileService.toRules(rules), null, 2);

    await mkdir(dirname(path), { recursive: true });
    await writeFile(path, json + '\n', 'utf8');
  }

  // Writes the default rules if there is no file yet, so there is one to edit by hand.
  static async createIfMissing(path: string): Promise<void> {
    if (!existsSync(path)) {
      await ServiceRuleFileService.write(path, ServiceRecognitionService.DefaultRules);
    }
  }

  // Checks the value is a list of rules with a name and keys, keeping only those two fields.
  private static toRules(value: unknown): ServiceRule[] {
    if (!Array.isArray(value)) {
      throw new Error('Expected a list of services in square brackets.');
    }

    return value.map((item: unknown, index) => {
      const { name, keys }: { name?: unknown; keys?: unknown } = typeof item === 'object' && item !== null ? item : {};

      if (
        typeof name !== 'string' ||
        name.trim() === '' ||
        !Array.isArray(keys) ||
        !keys.every((key: unknown): key is string => typeof key === 'string')
      ) {
        throw new Error(`Service ${index + 1} needs a non-empty "name" and a "keys" list of texts.`);
      }

      return { name, keys };
    });
  }
}
