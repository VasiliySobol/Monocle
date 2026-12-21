using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Monocle.Commands;
using Monocle.Models;
using Monocle.Services;

namespace Monocle.ViewModels;

public class ServicesViewModel : INotifyPropertyChanged
{
    // Keys share one line; unlike a comma, a semicolon does not occur in receipt names.
    private const char KeySeparator = ';';

    // Loading: nothing to edit yet; saving would replace the rules with an empty list.
    // Editing: the list can be changed and saved.
    // Unreadable: the file is kept as is, unless the user restores the default rules.
    private enum EditState
    {
        Loading,
        Editing,
        Unreadable
    }

    #region Fields
    private readonly IDialogHost _dialogs;
    private readonly string _rulesPath;
    private readonly UiLanguage _language;
    private EditState _editState = EditState.Loading;
    private bool _fileExists;
    // The rules as last read or saved. Null after a failed read: then any list is a change,
    // so the defaults restored over a broken file can be saved.
    private IReadOnlyList<ServiceRule>? _savedRules;
    // Set once the user agrees to lose the changes, so closing does not ask again.
    private bool _isDiscardConfirmed;
    #endregion

    #region Events
    public event PropertyChangedEventHandler? PropertyChanged;

    // Asks the window to close; true when the rules were saved. The window asks ConfirmDiscard before it closes.
    public event Action<bool>? CloseRequested;
    #endregion

    #region Properties
    public IReadOnlyDictionary<string, string> Text => UiTextService.For(_language);

    public ObservableCollection<ServiceRuleRow> Rules { get; } = [];

    // Whether OpenFileCommand opens or creates the file.
    public string OpenFileText => _fileExists ? Text["OpenServicesFile"] : Text["CreateServicesFile"];

    // True when the list would be saved different from the one last read or saved.
    public bool HasChanges => _editState == EditState.Editing && !SameRules(ToRules(Rules), _savedRules);

    // Whether the window may close without asking.
    public bool CanClose => !HasChanges || _isDiscardConfirmed;

    // True when the list would be saved different from the default one, or the file is unreadable.
    public bool CanRestoreDefaults =>
        _editState == EditState.Unreadable
        || (_editState == EditState.Editing && !SameRules(ToRules(Rules), ServiceRecognitionService.DefaultRules));
    #endregion

    #region Commands
    public ICommand AddRuleCommand { get; }
    public ICommand RemoveRuleCommand { get; }
    public ICommand MoveRuleUpCommand { get; }
    public ICommand MoveRuleDownCommand { get; }
    public ICommand RestoreDefaultsCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand OpenFileCommand { get; }
    public ICommand CloseCommand { get; }
    #endregion

    #region Constructors
    public ServicesViewModel(IDialogHost dialogs, string rulesPath, UiLanguage language)
    {
        _dialogs = dialogs;
        _rulesPath = rulesPath;
        _language = language;

        AddRuleCommand = new AddCommand(AddRule, () => _editState == EditState.Editing);
        RemoveRuleCommand = new RemoveCommand(RemoveRule);
        MoveRuleUpCommand = new MoveCommand(rule => MoveRule(rule, -1), rule => FindMovableIndex(rule, -1) != -1);
        MoveRuleDownCommand = new MoveCommand(rule => MoveRule(rule, 1), rule => FindMovableIndex(rule, 1) != -1);
        RestoreDefaultsCommand = new RestoreCommand(RestoreDefaults, () => CanRestoreDefaults);
        SaveCommand = new SaveCommand(Save, () => HasChanges);
        OpenFileCommand = new OpenFileCommand(OpenFile);
        CloseCommand = new CloseCommand(() => CloseRequested?.Invoke(false));
    }
    #endregion

    #region Methods
    // Reads the rules and adds a blank row, as the window is mostly opened to add a provider; a blank row is no change.
    // A broken file is reported and kept, to be fixed via OpenFileCommand or replaced via RestoreDefaultsCommand.
    public void Load()
    {
        // Checked apart from reading: a broken file still exists and is fixed by opening it.
        _fileExists = File.Exists(_rulesPath);
        OnPropertyChanged(nameof(OpenFileText));

        try
        {
            SetRules(ServiceRuleFileService.Read(_rulesPath));
            Rules.Add(new ServiceRuleRow());
            _savedRules = ToRules(Rules);
            _editState = EditState.Editing;
        }
        catch (Exception ex)
        {
            _editState = EditState.Unreadable;
            ShowError("ServicesReadFailed", ex);
        }

        CommandManager.InvalidateRequerySuggested();
    }

    // True when there are no unsaved changes or the user agrees to lose them.
    // Verb buttons answer the question: "Cancel" would mean the opposite of the window's own Cancel.
    public bool ConfirmDiscard()
    {
        if (!CanClose)
        {
            _isDiscardConfirmed = _dialogs.Confirm(Text["ServicesTitle"], Text["DiscardChangesQuestion"], Text["Close"], Text["GoBack"]);
        }

        return CanClose;
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void AddRule()
    {
        Rules.Add(new ServiceRuleRow());
        CommandManager.InvalidateRequerySuggested();
    }

    private void RemoveRule(object? rule)
    {
        if (rule is ServiceRuleRow row && Rules.Remove(row))
        {
            CommandManager.InvalidateRequerySuggested();
        }
    }

    // The first matching rule wins, so the user sets the order.
    private void MoveRule(object? rule, int offset)
    {
        var index = FindMovableIndex(rule, offset);

        if (index != -1)
        {
            Rules.Move(index, index + offset);
            CommandManager.InvalidateRequerySuggested();
        }
    }

    // The rule's index, or -1 if it is not in the list or the offset would move it past an end.
    private int FindMovableIndex(object? rule, int offset)
    {
        var index = rule is ServiceRuleRow row ? Rules.IndexOf(row) : -1;

        return index != -1 && index + offset >= 0 && index + offset < Rules.Count ? index : -1;
    }

    // Changes only the window's list; the file keeps the old rules until saved.
    private void RestoreDefaults()
    {
        _editState = EditState.Editing;
        SetRules(ServiceRecognitionService.DefaultRules);
        CommandManager.InvalidateRequerySuggested();
    }

    // Blank rows are dropped; every other row needs a name and a key, or nothing is saved and the window stays.
    private void Save()
    {
        var rules = ToRules(Rules);

        if (rules.Any(rule => rule.Name.Length == 0 || rule.Keys.Count == 0))
        {
            _dialogs.ShowMessage(Text["ServicesTitle"], Text["ServicesIncomplete"], MessageBoxImage.Warning);
            return;
        }

        try
        {
            ServiceRuleFileService.Write(_rulesPath, rules);
            // Compared with the saved list from now on, so the window closes without asking.
            _savedRules = rules;
            CloseRequested?.Invoke(true);
        }
        catch (Exception ex)
        {
            ShowError("ServicesSaveFailed", ex);
        }
    }

    // The window closes: saving after the file is edited outside would undo those edits.
    private void OpenFile()
    {
        if (!ConfirmDiscard())
        {
            return;
        }

        try
        {
            ServiceRuleFileService.CreateIfMissing(_rulesPath);
            _dialogs.OpenFile(_rulesPath);
            CloseRequested?.Invoke(false);
        }
        catch (Exception ex)
        {
            ShowError("ServicesOpenFailed", ex);
        }
    }

    private void SetRules(IEnumerable<ServiceRule> rules)
    {
        Rules.Clear();

        foreach (var rule in rules)
        {
            Rules.Add(new ServiceRuleRow { Name = rule.Name, Keys = string.Join(KeySeparator + " ", rule.Keys) });
        }
    }

    private void ShowError(string textKey, Exception ex)
    {
        _dialogs.ShowMessage(Text["ServicesTitle"], string.Format(Text[textKey], ex.Message), MessageBoxImage.Error);
    }

    // The rules as they would be saved: names trimmed, keys split, blank rows dropped.
    private static List<ServiceRule> ToRules(IEnumerable<ServiceRuleRow> rows)
    {
        return rows
            .Select(row => new ServiceRule { Name = row.Name.Trim(), Keys = SplitKeys(row.Keys) })
            .Where(rule => rule.Name.Length > 0 || rule.Keys.Count > 0)
            .ToList();
    }

    // Lists are compared as saved, so separator spacing and blank rows are no change.
    private static bool SameRules(IReadOnlyList<ServiceRule> rules, IReadOnlyList<ServiceRule>? other)
    {
        return other != null
            && rules.Count == other.Count
            && rules.Zip(other).All(pair => pair.First.Name == pair.Second.Name && pair.First.Keys.SequenceEqual(pair.Second.Keys));
    }

    private static List<string> SplitKeys(string keys)
    {
        return keys
            .Split(KeySeparator)
            .Select(key => key.Trim())
            .Where(key => key.Length > 0)
            .ToList();
    }
    #endregion
}
