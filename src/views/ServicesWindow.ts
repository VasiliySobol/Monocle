import { isUiLanguage, UiLanguage } from '../models/UiLanguage';
import { ServicesViewModel } from '../viewmodels/ServicesViewModel';
import { Binder } from './Binder';

// The main process opens the window with the UI language in the query string.
const language = new URLSearchParams(location.search).get('language');
const viewModel = new ServicesViewModel(window.monocle, isUiLanguage(language) ? language : UiLanguage.Ukrainian);
Binder.bind(document, viewModel);
void viewModel.load();

// Escape closes the window without saving, as it does any dialog; with unsaved changes the view model asks first.
document.addEventListener('keydown', event => {
  if (event.key === 'Escape') {
    void viewModel.closeCommand.execute();
  }
});

// The title bar's close button closes the window past the view model. While that would lose unsaved changes,
// the page stops it, which Electron does without a prompt of its own, and closes through the view model instead.
window.addEventListener('beforeunload', event => {
  if (!viewModel.canClose) {
    event.preventDefault();
    void viewModel.closeCommand.execute();
  }
});

// A new service is the last row: its name box gets the focus, which also scrolls it into view.
// The binder added its click handler first, so the row is already shown when this one runs.
document.getElementById('add-rule')?.addEventListener('click', () => {
  [...document.querySelectorAll<HTMLInputElement>('.rule-name')].at(-1)?.focus();
});
