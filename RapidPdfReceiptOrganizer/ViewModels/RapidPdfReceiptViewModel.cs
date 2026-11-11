using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using RapidPdfReceiptOrganizer.Commands;
using RapidPdfReceiptOrganizer.Models;
using RapidPdfReceiptOrganizer.Services;

namespace RapidPdfReceiptOrganizer.ViewModels;

public class RapidPdfReceiptViewModel : INotifyPropertyChanged
{
    #region Fields
    private bool _deleteSource;
    private bool _createSubfolder;

    private string _inputPath = string.Empty;
    private string _outputPath = string.Empty;
    private string _namingPattern = "YYYY.MM %FileName%";
    private List<RenameEntry> _previewItems = new();
    #endregion

    #region Events
    public event PropertyChangedEventHandler? PropertyChanged;
    #endregion

    #region Properties
    public string InputPath
    {
        get => _inputPath;
        set
        {
            _inputPath = value;
            OnPropertyChanged();
            var fileObject = new[] { RenameService.GetPdfEntries(value) }.FirstOrDefault();
            PreviewItems = fileObject?.PdfEntries ?? new List<RenameEntry>();

            var now = DateTime.Now;
            var prevMonth = now.AddMonths(-1);
            var year = prevMonth.Month == 12 ? prevMonth.Year : now.Year;

            foreach (var item in PreviewItems)
            {
                var name = NamingPattern;
                if (NamingPattern.Contains("YYYY"))
                {
                    name = name.Replace("YYYY", year.ToString());
                }
                
                if (NamingPattern.Contains("MM"))
                {
                    name = name.Replace("MM", prevMonth.Month.ToString("D2"));
                }
                
                if (NamingPattern.Contains("%FileName%"))
                {
                    name = name.Replace("%FileName%", item.NewName);
                }
                
                item.NewName = name;
            }
        }
    }

    public List<RenameEntry> PreviewItems
    {
        get => _previewItems;
        set
        {
            _previewItems = value;
            OnPropertyChanged();
        }
    }

    public string NamingPattern
    {
        get => _namingPattern;
        set
        {
            _namingPattern = value;
            OnPropertyChanged();
        }
    }

    public string OutputPath
    {
        get => _outputPath;
        set
        {
            _outputPath = value;
            OnPropertyChanged();
        }
    }

    public bool DeleteSource
    {
        get => _deleteSource;
        set
        {
            _deleteSource = value;
            OnPropertyChanged();
        }
    }

    public bool CreateSubfolder
    {
        get => _createSubfolder;
        set
        {
            _createSubfolder = value;
            OnPropertyChanged();
        }
    }
    #endregion

    #region Commands
    public ICommand BrowseInputCommand { get; }
    public ICommand BrowseOutputCommand { get; }
    public ICommand DropInputCommand { get; }
    public ICommand ExitCommand { get; }
    public ICommand RenameCommand { get; }
    #endregion

    #region Constructors
    public RapidPdfReceiptViewModel()
    {
        BrowseInputCommand = new BrowseCommand(BrowseInput);
        BrowseOutputCommand = new BrowseCommand(BrowseOutput);
        DropInputCommand = new DropCommand(path => InputPath = path);
        ExitCommand = new ExitCommand(Exit);
        RenameCommand = new RenameCommand(Rename, CanRename);
    }
    #endregion

    #region Methods
    private void BrowseInput()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select ZIP archive or PDF files",
            Filter = "Supported files (*.zip;*.pdf)|*.zip;*.pdf|ZIP archives (*.zip)|*.zip|PDF files (*.pdf)|*.pdf",
            Multiselect = true
        };

        if (dialog.ShowDialog() == true)
        {
            InputPath = dialog.FileName;
        }
    }

    private void BrowseOutput()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select output folder"
        };

        if (dialog.ShowDialog() == true)
        {
            OutputPath = dialog.FolderName;
        }
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void Rename()
    {
        try
        {
            var result = RenameService.Rename(_inputPath, _outputPath, _deleteSource, _createSubfolder, _previewItems);

            var message = $"Renamed {result.RenamedCount} of {result.TotalCount} file(s).\n" +
                          $"Output folder: {result.TargetDirectory}";

            if (result.RenamedCount < result.TotalCount)
            {
                message += "\nSome files were not recognized and were skipped.";
            }

            if (_deleteSource)
            {
                message += result.SourceDeleted
                    ? "\nThe source file was deleted."
                    : "\nThe source file was kept because not all files were renamed.";
            }

            var icon = result.RenamedCount == result.TotalCount ? MessageBoxImage.Information : MessageBoxImage.Warning;
            MessageBox.Show(message, "Rename result", MessageBoxButton.OK, icon);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Rename failed:\n{ex.Message}", "Rename result", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool CanRename()
    {
        return RenameService.IsValidPath(_inputPath) && Directory.Exists(_outputPath);
    }

    private void Exit()
    {
        Application.Current.Shutdown();
    }
    #endregion
}