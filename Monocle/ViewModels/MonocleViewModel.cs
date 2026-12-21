using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Monocle.Commands;
using Monocle.Models;
using Monocle.Services;
using Monocle.Views;

namespace Monocle.ViewModels;

public class MonocleViewModel : INotifyPropertyChanged
{
    // From <Version> in Monocle.csproj, the only place the version is written.
    private static readonly string AppVersion = typeof(MonocleViewModel).Assembly.GetName().Version!.ToString(3);

    #region Fields
    private readonly IDialogHost _dialogs;
    private readonly string _serviceRulesPath;
    // Set when the input could not be recognized, as with a broken rules file; renaming is then off.
    private bool _inputFailed;
    private bool _deleteSource;
    private bool _createSubfolder;

    private string _inputPath = string.Empty;
    private string _outputPath = string.Empty;
    private string _namingPattern = "YYYY.MM";
    private UiLanguage _language = UiLanguage.Ukrainian;
    private DateOnly _fallbackPeriod;
    private List<RenameEntry> _recognizedEntries = [];
    private List<RenameEntry> _previewItems = [];
    #endregion

    #region Events
    public event PropertyChangedEventHandler? PropertyChanged;
    #endregion

    #region Properties
    // The views bind to Text[Key], so raising PropertyChanged for Text re-reads every label at once.
    public IReadOnlyDictionary<string, string> Text => UiTextService.For(_language);

    public bool IsUkrainian => _language == UiLanguage.Ukrainian;

    public bool IsEnglish => _language == UiLanguage.English;

    public string AboutVersionText => string.Format(Text["AboutVersion"], AppVersion);

    public string InputPath
    {
        get => _inputPath;
        set
        {
            _inputPath = value;
            OnPropertyChanged();
            RecognizeInput();
        }
    }

    public List<RenameEntry> PreviewItems
    {
        get => _previewItems;
        set
        {
            _previewItems = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PreviewCountText));
            OnPropertyChanged(nameof(RenameButtonText));
        }
    }

    public string PreviewCountText => FormatFileCount(_previewItems.Count);

    // Only recognized receipts get a new name, so only they are counted.
    public string RenameButtonText
    {
        get
        {
            if (_inputFailed || !ReceiptSourceService.IsSupported(_inputPath))
            {
                return Text["StartRenaming"];
            }

            var count = _previewItems.Count(entry => !string.IsNullOrWhiteSpace(entry.NewName));

            return string.Format(Text["RenameFiles"], FormatFileCount(count));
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
    public ICommand AboutCommand { get; }
    public ICommand BrowseInputCommand { get; }
    public ICommand BrowseOutputCommand { get; }
    public ICommand DropInputCommand { get; }
    public ICommand ExitCommand { get; }
    public ICommand OpenLinkCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand ServicesCommand { get; }
    public ICommand SetLanguageCommand { get; }
    #endregion

    #region Constructors
    public MonocleViewModel() : this(ServiceRuleFileService.UserFilePath, new DialogHost())
    {
    }

    // Tests pass a rules file of their own and record the dialogs.
    public MonocleViewModel(string serviceRulesPath, IDialogHost dialogs)
    {
        _serviceRulesPath = serviceRulesPath;
        _dialogs = dialogs;

        AboutCommand = new AboutCommand(ShowAbout);
        BrowseInputCommand = new BrowseCommand(BrowseInput);
        BrowseOutputCommand = new BrowseCommand(BrowseOutput);
        DropInputCommand = new DropCommand(path => InputPath = path);
        ExitCommand = new ExitCommand(Exit);
        OpenLinkCommand = new OpenLinkCommand(OpenLink);
        RenameCommand = new RenameCommand(Rename, CanRename);
        ServicesCommand = new ServicesCommand(ShowServices);
        SetLanguageCommand = new LanguageCommand(SetLanguage);
    }
    #endregion

    #region Methods
    // Recognizes the receipts of the current input; runs again after the service rules change.
    public void RecognizeInput()
    {
        try
        {
            _recognizedEntries = RenameService.GetRenameEntries(_inputPath, () => ServiceRuleFileService.Read(_serviceRulesPath));
            _inputFailed = false;
        }
        catch (Exception ex)
        {
            // An unreadable receipt only stays unrecognized, so a failure here is the user's rules file.
            _recognizedEntries = [];
            _inputFailed = true;
            _dialogs.ShowMessage(Text["ServicesTitle"], string.Format(Text["ServicesReadFailed"], ex.Message), MessageBoxImage.Error);
        }

        UpdatePreview();
    }

    private void BrowseInput()
    {
        var dialog = new OpenFileDialog
        {
            Title = Text["OpenInputTitle"],
            Filter = Text["OpenInputFilter"]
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
            Title = Text["OpenOutputTitle"]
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

    private string FormatFileCount(int count)
    {
        return UiTextService.FormatFileCount(_language, count);
    }

    private void SetLanguage(UiLanguage language)
    {
        _language = language;
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(IsUkrainian));
        OnPropertyChanged(nameof(IsEnglish));
        OnPropertyChanged(nameof(AboutVersionText));
        OnPropertyChanged(nameof(PreviewCountText));
        OnPropertyChanged(nameof(RenameButtonText));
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

            var message = string.Format(Text["ResultSummary"], result.RenamedCount, result.TotalCount, result.TargetDirectory);

            if (result.RenamedCount < result.TotalCount)
            {
                message += "\n" + Text["ResultSkipped"];
            }

            if (_deleteSource)
            {
                if (result.SourceDeleted)
                {
                    message += "\n" + Text["SourceDeleted"];
                }
                else if (result.RenamedCount < result.TotalCount)
                {
                    message += "\n" + Text["SourceKeptNotAllRenamed"];
                }
                else if (result.SourceHasOtherFiles)
                {
                    message += "\n" + Text["SourceKeptOtherFiles"];
                }
                else
                {
                    message += "\n" + Text["SourceNotDeleted"];
                }
            }

            var icon = result.RenamedCount == result.TotalCount ? MessageBoxImage.Information : MessageBoxImage.Warning;
            _dialogs.ShowMessage(Text["ResultCaption"], message, icon);
        }
        catch (Exception ex)
        {
            _dialogs.ShowMessage(Text["ResultCaption"], string.Format(Text["RenameFailed"], ex.Message), MessageBoxImage.Error);
        }
    }

    private bool CanRename()
    {
        return !_inputFailed && ReceiptSourceService.IsSupported(_inputPath) && Directory.Exists(_outputPath);
    }

    private void ShowAbout()
    {
        new AboutWindow { Owner = Application.Current.MainWindow, DataContext = this }.ShowDialog();
    }

    // Saved rules change the recognition, so the receipts on show are read again.
    private void ShowServices()
    {
        var window = new ServicesWindow(_serviceRulesPath, _language) { Owner = Application.Current.MainWindow };

        if (window.ShowDialog() == true)
        {
            RecognizeInput();
        }
    }

    // UseShellExecute hands the URL to the default browser; without it Process.Start looks for an executable.
    private static void OpenLink(string url)
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    private void Exit()
    {
        Application.Current.Shutdown();
    }
    #endregion
}