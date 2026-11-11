using System.Windows;
using Monocle.ViewModels;

namespace Monocle.Views;

public partial class MonocleWindow : Window
{
    public MonocleWindow()
    {
        InitializeComponent();
    }

    private void DropZone_Drop(object sender, DragEventArgs e)
    {
        if (DataContext is not MonocleViewModel vm) return;
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;

        vm.DropInputCommand.Execute(files[0]);
    }
}