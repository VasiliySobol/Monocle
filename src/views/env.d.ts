import type { MonocleApi } from '../api/MonocleApi';

declare global {
  interface Window {
    // Exposed by the preload script.
    monocle: MonocleApi;
  }
}
