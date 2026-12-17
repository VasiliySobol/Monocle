import { isUiLanguage, UiLanguage } from '../models/UiLanguage';
import { AboutViewModel } from '../viewmodels/AboutViewModel';
import { Binder } from './Binder';

// The main process opens the window with the UI language in the query string.
const language = new URLSearchParams(location.search).get('language');
const viewModel = new AboutViewModel(window.monocle, isUiLanguage(language) ? language : UiLanguage.Ukrainian);
Binder.bind(document, viewModel);

// Escape closes the window, as it does any dialog.
document.addEventListener('keydown', event => {
  if (event.key === 'Escape') {
    void viewModel.closeCommand.execute();
  }
});
