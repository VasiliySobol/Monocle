using System.Windows;

namespace Monocle.ViewModels;

// The message boxes and other windows the view models open. The views implement it; tests record the calls instead.
public interface IDialogHost
{
    void ShowMessage(string title, string message, MessageBoxImage icon);

    // Asks a two-button question; returns true for the confirm button.
    bool Confirm(string title, string message, string confirmButton, string cancelButton);

    // Opens the file in the program Windows associates with it.
    void OpenFile(string path);
}
