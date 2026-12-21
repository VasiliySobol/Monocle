import { describe, expect, it } from 'vitest';
import { UiLanguage } from '../../src/models/UiLanguage';
import { AboutViewModel } from '../../src/viewmodels/AboutViewModel';
import { TestApi } from '../testUtilities/TestApi';

describe('AboutViewModel', () => {
  it('text_FollowsGivenLanguage', () => {
    // Arrange
    const viewModel = new AboutViewModel(new TestApi(), UiLanguage.English, '1.1.0');

    // Act
    const title = viewModel.text.AboutTitle;

    // Assert
    expect(title).toBe('About');
  });

  it.each([
    { language: UiLanguage.Ukrainian, expected: 'Версія 2.3.4' },
    { language: UiLanguage.English, expected: 'Version 2.3.4' }
  ])('versionText_ShowsGivenVersion ($language)', ({ language, expected }) => {
    // Arrange
    const viewModel = new AboutViewModel(new TestApi(), language, '2.3.4');

    // Act
    const versionText = viewModel.versionText;

    // Assert
    expect(versionText).toBe(expected);
  });

  it('openLinkCommand_Url_OpensIt', async () => {
    // Arrange
    const api = new TestApi();
    const viewModel = new AboutViewModel(api, UiLanguage.Ukrainian, '1.1.0');

    // Act
    await viewModel.openLinkCommand.execute('https://soboldev.com');

    // Assert
    expect(api.openedLinks).toEqual(['https://soboldev.com']);
  });

  it('closeCommand_ClosesWindow', () => {
    // Arrange
    const api = new TestApi();
    const viewModel = new AboutViewModel(api, UiLanguage.Ukrainian, '1.1.0');

    // Act
    viewModel.closeCommand.execute();

    // Assert
    expect(api.isWindowClosed).toBe(true);
  });
});
