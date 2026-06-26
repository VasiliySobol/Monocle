using System.Windows.Input;

namespace RapidPdfReceiptOrganizer.Commands;

public class DropCommand(Action<string> execute) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter)
    {
        if (parameter is string path)
        {
            execute(path);
        }
    }
}