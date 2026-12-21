import { existsSync } from 'node:fs';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { dirname } from 'node:path';
import type { ServiceRule } from '../models/ServiceRule';
import { ServiceRecognitionService } from './ServiceRecognitionService';

// The user's service rules: a JSON list of {"name": "...", "keys": ["...", ...]}, edited in the Services window or by hand.
export class ServiceRuleFileService {
  // Returns the rules from the file, or the default ones while there is no file.
  static async read(path: string): Promise<ServiceRule[]> {
    if (!existsSync(path)) {
      return [...ServiceRecognitionService.DefaultRules];
    }

    try {
      // Notepad may save the file with a byte order mark, which JSON.parse does not accept.
      const json = (await readFile(path, 'utf8')).replace(/^﻿/, '');

      return ServiceRuleFileService.toRules(JSON.parse(json));
    } catch (error) {
      // The file may have been edited by hand, so the message says which file is wrong.
      throw new Error(`${path}: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  // Writes the rules indented, one field per line, so the file stays easy to edit by hand.
  static async write(path: string, rules: readonly ServiceRule[]): Promise<void> {
    // The rules come over IPC untyped, so they are checked the same way as those read from the file.
    const json = JSON.stringify(ServiceRuleFileService.toRules(rules), null, 2);

    await mkdir(dirname(path), { recursive: true });
    await writeFile(path, json + '\n', 'utf8');
  }

  // Writes the default rules when there is no file yet, so that there is one to edit by hand.
  static async createIfMissing(path: string): Promise<void> {
    if (!existsSync(path)) {
      await ServiceRuleFileService.write(path, ServiceRecognitionService.DefaultRules);
    }
  }

  // Checks that the value is a list of rules, each with a name and a list of keys, and keeps only those two fields.
  private static toRules(value: unknown): ServiceRule[] {
    if (!Array.isArray(value)) {
      throw new Error('Expected a list of services in square brackets.');
    }

    return value.map((item: unknown, index) => {
      const name: unknown = typeof item === 'object' && item !== null ? Reflect.get(item, 'name') : undefined;
      const keys: unknown = typeof item === 'object' && item !== null ? Reflect.get(item, 'keys') : undefined;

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
