import { describe, expect, it } from 'vitest';
import { UiLanguage } from '../../src/models/UiLanguage';
import { AboutViewModel } from '../../src/viewmodels/AboutViewModel';
import { TestApi } from '../testUtilities/TestApi';

describe('AboutViewModel', () => {
  it('text_FollowsGivenLanguage', () => {
    // Arrange
    const viewModel = new AboutViewModel(new TestApi(), UiLanguage.English);

    // Act
    const title = viewModel.text.AboutTitle;

    // Assert
    expect(title).toBe('About');
  });

  it('openLinkCommand_Url_OpensIt', async () => {
    // Arrange
    const api = new TestApi();
    const viewModel = new AboutViewModel(api, UiLanguage.Ukrainian);

    // Act
    await viewModel.openLinkCommand.execute('https://soboldev.com');

    // Assert
    expect(api.openedLinks).toEqual(['https://soboldev.com']);
  });

  it('closeCommand_ClosesWindow', () => {
    // Arrange
    const api = new TestApi();
    const viewModel = new AboutViewModel(api, UiLanguage.Ukrainian);

    // Act
    viewModel.closeCommand.execute();

    // Assert
    expect(api.isWindowClosed).toBe(true);
  });
});
