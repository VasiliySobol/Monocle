import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

// The names a view page binds to. They are strings in the HTML, which the compiler cannot check against
// the UI texts and the view model, so the view tests do.
export class ViewBindings {
  readonly texts: string[];
  // Properties and commands of the view model.
  readonly members: string[];
  // Fields of the items a list shows or edits.
  readonly itemFields: string[];

  private constructor(html: string) {
    this.texts = ViewBindings.getValues(html, 'data-text');
    this.members = ['data-bind', 'data-items', 'data-command', 'data-item-command'].flatMap(attribute =>
      ViewBindings.getValues(html, attribute)
    );
    this.itemFields = ['data-item-text', 'data-item-title', 'data-item-bind'].flatMap(attribute =>
      ViewBindings.getValues(html, attribute)
    );
  }

  static read(pageFileName: string): ViewBindings {
    return new ViewBindings(readFileSync(resolve('src/views', pageFileName), 'utf8'));
  }

  private static getValues(html: string, attribute: string): string[] {
    return [...html.matchAll(new RegExp(`\\s${attribute}="([^"]*)"`, 'g'))].map(match => match[1]);
  }
}
