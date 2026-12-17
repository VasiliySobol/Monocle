import { isUiLanguage, type UiLanguage } from '../models/UiLanguage';
import type { Command } from './Command';

export class LanguageCommand implements Command {
  constructor(private readonly action: (language: UiLanguage) => void) {}

  canExecute(): boolean {
    return true;
  }

  execute(parameter?: unknown): void {
    if (isUiLanguage(parameter)) {
      this.action(parameter);
    }
  }
}
