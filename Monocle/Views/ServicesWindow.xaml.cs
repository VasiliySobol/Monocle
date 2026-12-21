using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Monocle.Models;
using Monocle.ViewModels;

namespace Monocle.Views;

public partial class ServicesWindow : Window
{
    private readonly ServicesViewModel _viewModel;

    public ServicesWindow(string serviceRulesPath, UiLanguage language)
    {
        InitializeComponent();
        _viewModel = new ServicesViewModel(new DialogHost(this), serviceRulesPath, language);
        // A saved list is the dialog's result: the main window then recognizes its receipts again.
        _viewModel.CloseRequested += saved =>
        {
            if (saved)
            {
                DialogResult = true;
            }
            else
            {
                Close();
            }
        };
        DataContext = _viewModel;
    }

    // Loaded comes before the first render, so the window appears with its list filled.
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _viewModel.Load();
        FocusLastRule();
    }

    // Every way of closing comes here, the title bar's button and Alt+F4 included, so unsaved changes are asked about once.
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        e.Cancel = !_viewModel.ConfirmDiscard();
    }

    // Click comes before the command adds the row, so the focus waits for the row to be shown.
    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        FocusLastRule();
    }

    // Puts the caret into the last row's name, the blank one for a new service.
    private void FocusLastRule()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (RulesList.ItemContainerGenerator.ContainerFromIndex(RulesList.Items.Count - 1) is ContentPresenter row
                && row.ContentTemplate?.FindName("RuleName", row) is TextBox name)
            {
                name.Focus();
                name.BringIntoView();
            }
        });
    }
}
