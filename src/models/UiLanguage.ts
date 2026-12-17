// Values are language codes, so they also fit a URL query and the lang attribute.
export const UiLanguage = {
  Ukrainian: 'uk',
  English: 'en'
} as const;

export type UiLanguage = (typeof UiLanguage)[keyof typeof UiLanguage];

// Checks a value that came from outside the code, such as a menu command or a URL, for being a UI language.
export function isUiLanguage(value: unknown): value is UiLanguage {
  return Object.values<unknown>(UiLanguage).includes(value);
}
