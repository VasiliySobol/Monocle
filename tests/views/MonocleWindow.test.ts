import { describe, expect, it } from 'vitest';
import type { RenameEntry } from '../../src/models/RenameEntry';
import { UiLanguage } from '../../src/models/UiLanguage';
import { UiTextService } from '../../src/services/UiTextService';
import { MonocleViewModel } from '../../src/viewmodels/MonocleViewModel';
import { TestApi } from '../testUtilities/TestApi';
import { ViewBindings } from '../testUtilities/ViewBindings';

describe('MonocleWindow', () => {
  const bindings = ViewBindings.read('MonocleWindow.html');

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
    const viewModel = new MonocleViewModel(new TestApi());

    // Act
    const missing = bindings.members.filter(name => !(name in viewModel));

    // Assert
    expect(bindings.members).not.toEqual([]);
    expect(missing).toEqual([]);
  });

  it('page_ShowsOnlyExistingItemFields', () => {
    // Arrange
    const entry: RenameEntry = { oldName: '', newName: '', period: null };

    // Act
    const missing = bindings.itemFields.filter(field => !(field in entry));

    // Assert
    expect(bindings.itemFields).not.toEqual([]);
    expect(missing).toEqual([]);
  });
});
