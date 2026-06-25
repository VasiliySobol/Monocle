using System.Windows.Input;

namespace RapidPdfReceiptOrganizer.Commands;

public class ExitCommand(Action execute) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => execute();
}