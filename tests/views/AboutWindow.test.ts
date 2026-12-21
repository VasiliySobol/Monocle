import { describe, expect, it } from 'vitest';
import { UiLanguage } from '../../src/models/UiLanguage';
import { UiTextService } from '../../src/services/UiTextService';
import { AboutViewModel } from '../../src/viewmodels/AboutViewModel';
import { TestApi } from '../testUtilities/TestApi';
import { ViewBindings } from '../testUtilities/ViewBindings';

describe('AboutWindow', () => {
  const bindings = ViewBindings.read('AboutWindow.html');

  it('page_BindsOnlyExistingTexts', () => {
    // Arrange
    const texts = UiTextService.for(UiLanguage.Ukrainian);

    // Act
    const missing = bindings.texts.filter(key => !(key in texts));

    // Assert
    expect(bindings.texts).not.toEqual([]);
    expect(missing).toEqual([]);
  });

  it('page_BindsOnlyExistingViewModelMembers', () => {
    // Arrange
    const viewModel = new AboutViewModel(new TestApi(), UiLanguage.Ukrainian, '1.1.0');

    // Act
    const missing = bindings.members.filter(name => !(name in viewModel));

    // Assert
    expect(bindings.members).not.toEqual([]);
    expect(missing).toEqual([]);
  });
});
