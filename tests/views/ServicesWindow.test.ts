import { describe, expect, it } from 'vitest';
import { UiLanguage } from '../../src/models/UiLanguage';
import { UiTextService } from '../../src/services/UiTextService';
import { ServiceRuleRow, ServicesViewModel } from '../../src/viewmodels/ServicesViewModel';
import { TestApi } from '../testUtilities/TestApi';
import { ViewBindings } from '../testUtilities/ViewBindings';

describe('ServicesWindow', () => {
  const bindings = ViewBindings.read('ServicesWindow.html');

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
    const viewModel = new ServicesViewModel(new TestApi(), UiLanguage.Ukrainian);

    // Act
    const missing = bindings.members.filter(name => !(name in viewModel));

    // Assert
    expect(bindings.members).not.toEqual([]);
    expect(missing).toEqual([]);
  });

  it('page_EditsOnlyExistingItemFields', () => {
    // Arrange
    const row = new ServiceRuleRow('', '', () => {});

    // Act
    const missing = bindings.itemFields.filter(field => !(field in row));

    // Assert
    expect(bindings.itemFields).not.toEqual([]);
    expect(missing).toEqual([]);
  });
});
