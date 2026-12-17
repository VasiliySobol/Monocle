export type PropertyChangedListener = (propertyName: string) => void;

// The base of view models: tells listeners, such as the binder, which property changed.
export abstract class ObservableObject {
  private readonly propertyChangedListeners: PropertyChangedListener[] = [];

  addPropertyChangedListener(listener: PropertyChangedListener): void {
    this.propertyChangedListeners.push(listener);
  }

  // Taking only public members of the view model, the name cannot point to a property the views do not see.
  protected onPropertyChanged(propertyName: keyof this & string): void {
    for (const listener of this.propertyChangedListeners) {
      listener(propertyName);
    }
  }
}
