import { readFileSync, writeFileSync } from 'node:fs';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import type { ServiceRule } from '../../src/models/ServiceRule';
import { ServiceRecognitionService } from '../../src/services/ServiceRecognitionService';
import { ServiceRuleFileService } from '../../src/services/ServiceRuleFileService';
import { TempDirectory } from '../testUtilities/TempDirectory';

describe('ServiceRuleFileService', () => {
  let temp: TempDirectory;
  let path: string;

  beforeEach(() => {
    temp = new TempDirectory();
    path = temp.combine('services.json');
  });

  afterEach(() => {
    temp.dispose();
  });

  it('read_NoFile_ReturnsDefaultRules', async () => {
    // Act
    const rules = await ServiceRuleFileService.read(path);

    // Assert
    expect(rules).toEqual(ServiceRecognitionService.DefaultRules);
  });

  it('write_ThenRead_ReturnsSameRules', async () => {
    // Arrange
    const rules: ServiceRule[] = [{ name: 'Інтернет', keys: ['Оплата за інтернет', 'Воля'] }];

    // Act
    await ServiceRuleFileService.write(path, rules);

    // Assert
    expect(await ServiceRuleFileService.read(path)).toEqual(rules);
  });

  it('write_MissingFolder_CreatesIt', async () => {
    // Arrange
    const nestedPath = temp.combine('Monocle', 'services.json');

    // Act
    await ServiceRuleFileService.write(nestedPath, [{ name: 'Газ', keys: ['Нафтогаз'] }]);

    // Assert
    expect(await ServiceRuleFileService.read(nestedPath)).toEqual([{ name: 'Газ', keys: ['Нафтогаз'] }]);
  });

  it('write_ExtraFields_KeepsOnlyNameAndKeys', async () => {
    // Arrange
    const rules = [{ name: 'Газ', keys: ['Нафтогаз'], comment: 'зайве' }];

    // Act
    await ServiceRuleFileService.write(path, rules);

    // Assert
    expect(JSON.parse(readFileSync(path, 'utf8'))).toEqual([{ name: 'Газ', keys: ['Нафтогаз'] }]);
  });

  it('write_InvalidRules_ThrowsAndWritesNothing', async () => {
    // Arrange
    const rules = [{ name: 'Газ', keys: 'Нафтогаз' }] as unknown as ServiceRule[];

    // Act
    const act = () => ServiceRuleFileService.write(path, rules);

    // Assert
    await expect(act()).rejects.toThrow('Service 1');
    expect(await ServiceRuleFileService.read(path)).toEqual(ServiceRecognitionService.DefaultRules);
  });

  it('read_FileWithByteOrderMark_ReadsIt', async () => {
    // Arrange
    writeFileSync(path, '\uFEFF[{"name": "Газ", "keys": ["Нафтогаз"]}]', 'utf8');

    // Act
    const rules = await ServiceRuleFileService.read(path);

    // Assert
    expect(rules).toEqual([{ name: 'Газ', keys: ['Нафтогаз'] }]);
  });

  it('read_InvalidJson_ThrowsWithPath', async () => {
    // Arrange
    writeFileSync(path, '[{"name": "Газ",}]', 'utf8');

    // Act
    const act = () => ServiceRuleFileService.read(path);

    // Assert
    await expect(act()).rejects.toThrow(path);
  });

  it.each([
    { json: '{"name": "Газ", "keys": ["Нафтогаз"]}', expected: 'Expected a list' },
    { json: '[{"keys": ["Нафтогаз"]}]', expected: 'Service 1' },
    { json: '[{"name": "Газ", "keys": ["Нафтогаз"]}, {"name": " ", "keys": ["Вода"]}]', expected: 'Service 2' },
    { json: '[{"name": "Газ"}]', expected: 'Service 1' },
    { json: '[{"name": "Газ", "keys": ["Нафтогаз", 5]}]', expected: 'Service 1' },
    { json: '["Газ"]', expected: 'Service 1' }
  ])('read_WrongStructure_ThrowsNamingProblem ($json)', async ({ json, expected }) => {
    // Arrange
    writeFileSync(path, json, 'utf8');

    // Act
    const act = () => ServiceRuleFileService.read(path);

    // Assert
    await expect(act()).rejects.toThrow(expected);
  });

  it('createIfMissing_NoFile_WritesDefaultRules', async () => {
    // Act
    await ServiceRuleFileService.createIfMissing(path);

    // Assert
    expect(JSON.parse(readFileSync(path, 'utf8'))).toEqual(ServiceRecognitionService.DefaultRules);
  });

  it('createIfMissing_BrokenFile_KeepsItToBeFixed', async () => {
    // Arrange
    writeFileSync(path, 'not json', 'utf8');

    // Act
    await ServiceRuleFileService.createIfMissing(path);

    // Assert
    expect(readFileSync(path, 'utf8')).toBe('not json');
  });
});
