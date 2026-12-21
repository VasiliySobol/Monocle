using System.Windows;
using Monocle.ViewModels;

namespace Monocle.Tests.TestUtilities;

// Records the dialogs instead of showing them, so the view models run here without opening windows.
public sealed class TestDialogHost : IDialogHost
{
    public List<(string Title, string Message, MessageBoxImage Icon)> Messages { get; } = [];
    public List<(string Title, string Message, string ConfirmButton, string CancelButton)> Confirmations { get; } = [];
    public List<string> OpenedFiles { get; } = [];

    // The answer to every confirmation: true for the confirm button.
    public bool ConfirmAnswer { get; set; } = true;

    public void ShowMessage(string title, string message, MessageBoxImage icon)
    {
        Messages.Add((title, message, icon));
    }

    public bool Confirm(string title, string message, string confirmButton, string cancelButton)
    {
        Confirmations.Add((title, message, confirmButton, cancelButton));

        return ConfirmAnswer;
    }

    public void OpenFile(string path)
    {
        OpenedFiles.Add(path);
    }
}
