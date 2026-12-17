import { MonocleViewModel } from '../viewmodels/MonocleViewModel';
import { Binder } from './Binder';

const viewModel = new MonocleViewModel(window.monocle);
Binder.bind(document, viewModel);

// The main process runs view model commands by name: those of its menu items, which live outside the page,
// and the UI language after each page load.
window.monocle.onCommand((command, parameter) => Binder.execute(viewModel, command, parameter));

// Only the drop zone takes files: a file dropped anywhere else would be opened in place of the page.
document.addEventListener('dragover', event => {
  event.preventDefault();

  if (event.dataTransfer !== null) {
    event.dataTransfer.dropEffect = 'none';
  }
});
document.addEventListener('drop', event => event.preventDefault());

const dropZone = document.getElementById('drop-zone');

dropZone?.addEventListener('dragover', event => {
  event.preventDefault();
  event.stopPropagation();

  if (event.dataTransfer !== null) {
    event.dataTransfer.dropEffect = 'copy';
  }
});

dropZone?.addEventListener('drop', event => {
  event.preventDefault();
  event.stopPropagation();

  const file = event.dataTransfer?.files[0];

  if (file !== undefined) {
    void viewModel.dropInputCommand.execute(window.monocle.getPathForFile(file));
  }
});
