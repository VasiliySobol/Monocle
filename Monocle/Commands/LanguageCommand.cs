using System.Windows.Input;
using Monocle.Models;

namespace Monocle.Commands;

public class LanguageCommand(Action<UiLanguage> execute) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter)
    {
        if (parameter is UiLanguage language)
        {
            execute(language);
        }
    }
}
