using System.Windows.Input;

namespace Monocle.Commands;

public class RestoreCommand(Action execute, Func<bool> canExecute) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => canExecute();

    public void Execute(object? parameter) => execute();
}
