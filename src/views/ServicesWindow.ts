import { isUiLanguage, UiLanguage } from '../models/UiLanguage';
import { ServicesViewModel } from '../viewmodels/ServicesViewModel';
import { Binder } from './Binder';

// Focuses the last row's name, the blank one for a new service; focusing also scrolls it into view.
function focusLastRule(): void {
  [...document.querySelectorAll<HTMLInputElement>('.rule-name')].at(-1)?.focus();
}

// The main process opens the window with the UI language in the query string.
const language = new URLSearchParams(location.search).get('language');
const viewModel = new ServicesViewModel(window.monocle, isUiLanguage(language) ? language : UiLanguage.Ukrainian);
Binder.bind(document, viewModel);
// Once loaded, the list ends with a blank row ready for a new service.
void viewModel.load().then(focusLastRule);

// Escape closes the window, as in any dialog; with unsaved changes the view model asks first.
document.addEventListener('keydown', event => {
  if (event.key === 'Escape') {
    void viewModel.closeCommand.execute();
  }
});

// The title bar's close button bypasses the view model, so with unsaved changes the page cancels it
// (silently, in Electron) and closes through the view model, which asks first.
window.addEventListener('beforeunload', event => {
  if (!viewModel.canClose) {
    event.preventDefault();
    void viewModel.closeCommand.execute();
  }
});

// The binder's handler was added first, so the new row already exists.
document.getElementById('add-rule')?.addEventListener('click', focusLastRule);
