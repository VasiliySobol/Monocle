import type { MonocleApi } from '../api/MonocleApi';
import { CloseCommand } from '../commands/CloseCommand';
import type { Command } from '../commands/Command';
import { OpenLinkCommand } from '../commands/OpenLinkCommand';
import type { UiLanguage } from '../models/UiLanguage';
import { UiTextService, type UiTexts } from '../services/UiTextService';
import { ObservableObject } from './ObservableObject';

// The About window is a page of its own, so it gets the UI language and the app version from the main process
// when it opens.
export class AboutViewModel extends ObservableObject {
  readonly openLinkCommand: Command;
  readonly closeCommand: Command;

  constructor(
    private readonly api: MonocleApi,
    private readonly language: UiLanguage,
    private readonly version: string
  ) {
    super();

    this.openLinkCommand = new OpenLinkCommand(url => this.api.openLink(url));
    this.closeCommand = new CloseCommand(() => this.api.closeWindow());
  }

  get text(): UiTexts {
    return UiTextService.for(this.language);
  }

  get versionText(): string {
    return UiTextService.format(this.text.AboutVersion, this.version);
  }
}
