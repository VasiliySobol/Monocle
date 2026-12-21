import { isUiLanguage, UiLanguage } from '../models/UiLanguage';
import { AboutViewModel } from '../viewmodels/AboutViewModel';
import { Binder } from './Binder';

// The main process opens the window with the UI language and the app version in the query string.
const query = new URLSearchParams(location.search);
const language = query.get('language');
const viewModel = new AboutViewModel(
  window.monocle,
  isUiLanguage(language) ? language : UiLanguage.Ukrainian,
  query.get('version') ?? ''
);
Binder.bind(document, viewModel);

// Escape closes the window, as it does any dialog.
document.addEventListener('keydown', event => {
  if (event.key === 'Escape') {
    void viewModel.closeCommand.execute();
  }
});
