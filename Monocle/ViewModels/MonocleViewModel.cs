using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Monocle.Commands;
using Monocle.Models;
using Monocle.Services;

namespace Monocle.ViewModels;

public class MonocleViewModel : INotifyPropertyChanged
{
    #region Fields
    private bool _deleteSource;
    private bool _createSubfolder;

    private string _inputPath = string.Empty;
    private string _outputPath = string.Empty;
    private string _namingPattern = "YYYY.MM";
    private DateOnly _fallbackPeriod;
    private List<RenameEntry> _recognizedEntries = [];
    private List<RenameEntry> _previewItems = [];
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
            _recognizedEntries = RenameService.GetRenameEntries(value);
            UpdatePreview();
        }
    }

    public List<RenameEntry> PreviewItems
    {
        get => _previewItems;
        set
        {
            _previewItems = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RenameButtonText));
        }
    }

    // Only recognized receipts get a new name, so only they are counted.
    public string RenameButtonText
    {
        get
        {
            if (!ReceiptSourceService.IsSupported(_inputPath))
            {
                return "Start renaming";
            }

            var count = _previewItems.Count(entry => !string.IsNullOrWhiteSpace(entry.NewName));

            return count == 1 ? "Rename 1 file" : $"Rename {count} files";
        }
    }

    public string NamingPattern
    {
        get => _namingPattern;
        set
        {
            _namingPattern = NamingPatternService.Sanitize(value);
            OnPropertyChanged();
            UpdatePreview();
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
    public MonocleViewModel()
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
            Title = "Select ZIP archive or PDF file",
            Filter = "Supported files (*.zip;*.pdf)|*.zip;*.pdf|ZIP archives (*.zip)|*.zip|PDF files (*.pdf)|*.pdf"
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

    // The fallback period is fixed together with the preview, so renaming gives exactly the names shown.
    private void UpdatePreview()
    {
        _fallbackPeriod = ReceiptPeriodService.GetFallbackPeriod(DateOnly.FromDateTime(DateTime.Now));

        PreviewItems = _recognizedEntries
            .Select(entry => new RenameEntry
            {
                OldName = entry.OldName,
                NewName = string.IsNullOrEmpty(entry.NewName)
                    ? string.Empty
                    : NamingPatternService.Apply(_namingPattern, entry.NewName, entry.Period, _fallbackPeriod),
                Period = entry.Period
            })
            .ToList();
    }

    private void Rename()
    {
        try
        {
            var options = new RenameOptions
            {
                OutputPath = _outputPath,
                DeleteSource = _deleteSource,
                CreateSubfolder = _createSubfolder,
                NamingPattern = _namingPattern,
                FallbackPeriod = _fallbackPeriod
            };
            var result = RenameService.Rename(_inputPath, options, _previewItems);

            var message = $"Renamed {result.RenamedCount} of {result.TotalCount} file(s).\n" +
                          $"Output folder: {result.TargetDirectory}";

            if (result.RenamedCount < result.TotalCount)
            {
                message += "\nSome files were not recognized and were skipped.";
            }

            if (_deleteSource)
            {
                if (result.SourceDeleted)
                {
                    message += "\nThe source file was deleted.";
                }
                else if (result.RenamedCount < result.TotalCount)
                {
                    message += "\nThe source file was kept because not all files were renamed.";
                }
                else if (result.SourceHasOtherFiles)
                {
                    message += "\nThe source file was kept because it contains files other than PDF.";
                }
                else
                {
                    message += "\nThe source file could not be deleted.";
                }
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
        return ReceiptSourceService.IsSupported(_inputPath) && Directory.Exists(_outputPath);
    }

    private void Exit()
    {
        Application.Current.Shutdown();
    }
    #endregion
}