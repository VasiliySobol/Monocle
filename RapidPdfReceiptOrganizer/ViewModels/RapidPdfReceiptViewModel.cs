using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RapidPdfReceiptOrganizer.ViewModels;

public class RapidPdfReceiptViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}