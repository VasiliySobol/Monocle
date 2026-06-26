using System.Windows;
using RapidPdfReceiptOrganizer.ViewModels;

namespace RapidPdfReceiptOrganizer.Views;

public partial class RapidPdfReceiptOrganizerWindow : Window
{
    public RapidPdfReceiptOrganizerWindow()
    {
        InitializeComponent();
    }

    private void DropZone_Drop(object sender, DragEventArgs e)
    {
        if (DataContext is not RapidPdfReceiptViewModel vm) return;
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;

        vm.DropInputCommand.Execute(files[0]);
    }
}