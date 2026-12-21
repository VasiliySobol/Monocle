using System.Diagnostics;
using System.Windows;
using Monocle.ViewModels;

namespace Monocle.Views;

// Shows the dialogs over the given window, or over the main window when none is given.
public class DialogHost(Window? owner = null) : IDialogHost
{
    private Window? Owner => owner ?? Application.Current?.MainWindow;

    public void ShowMessage(string title, string message, MessageBoxImage icon)
    {
        if (Owner is { } window)
        {
            MessageBox.Show(window, message, title, MessageBoxButton.OK, icon);
        }
        else
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, icon);
        }
    }

    // A MessageBox cannot name its buttons, and the question needs verbs that answer it.
    public bool Confirm(string title, string message, string confirmButton, string cancelButton)
    {
        return new ConfirmWindow(title, message, confirmButton, cancelButton) { Owner = Owner }.ShowDialog() == true;
    }

    // UseShellExecute hands the file to the program Windows associates with it.
    public void OpenFile(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
