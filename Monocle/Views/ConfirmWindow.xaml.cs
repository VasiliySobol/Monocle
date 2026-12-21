using System.Windows;

namespace Monocle.Views;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow(string title, string message, string confirmButton, string cancelButton)
    {
        InitializeComponent();
        Title = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmButton;
        CancelButton.Content = cancelButton;
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
