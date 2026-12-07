using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;

namespace ScriptManager.App.ViewModels;

/// <summary>A game the user can pick to track: a running window, or a game a built-in project tracks.</summary>
public sealed record GameSuggestion(string Process, string Label)
{
    public override string ToString() => Label;
}

/// <summary>The add / edit form of a custom script, filled in from the picked file.</summary>
public sealed partial class CustomScriptEditorViewModel : ViewModelBase
{
    /// <summary>A new script, filled in from the picked file.</summary>
    public CustomScriptEditorViewModel(CustomScriptAutoFill fill)
    {
        IsNew = true;
        ApplyFill(fill);
    }

    /// <summary>Editing an existing custom script.</summary>
    public CustomScriptEditorViewModel(CustomProjectDefinition existing)
    {
        EditingId = existing.Id;
        _name = existing.Name;
        _scriptPath = existing.ScriptPath;
        _arguments = existing.Arguments;
        _workingDirectory = existing.WorkingDirectory ?? string.Empty;
        _gameProcess = existing.GameProcess ?? string.Empty;
        _gameTitle = existing.GameTitle ?? string.Empty;
        _completionPattern = existing.CompletionPattern ?? string.Empty;
        _nameIsAutomatic = false;
        _showAdvanced = !string.IsNullOrWhiteSpace(existing.GameTitle) || !string.IsNullOrWhiteSpace(existing.CompletionPattern);
    }

    public bool IsNew { get; }

    /// <summary>Id of the custom script being edited; null when adding.</summary>
    public string? EditingId { get; }

    public string Title => Loc.Get(IsNew ? "Custom_AddTitle" : "Custom_EditTitle");
    public string ConfirmText => Loc.Get(IsNew ? "Custom_AddButton" : "Common_Save");

    /// <summary>True while the name is still the one filled in from the file, so a new file renames it.</summary>
    private bool _nameIsAutomatic = true;
    private bool _applyingFill;

    [ObservableProperty]
    private string _name = string.Empty;

    partial void OnNameChanged(string value)
    {
        if (!_applyingFill) _nameIsAutomatic = false;
        Error = string.Empty;
    }

    [ObservableProperty]
    private string _scriptPath = string.Empty;

    [ObservableProperty]
    private string _arguments = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WorkingDirectoryPlaceholder))]
    private string _workingDirectory = string.Empty;

    public string WorkingDirectoryPlaceholder => Path.GetDirectoryName(ScriptPath) ?? string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TracksGame))]
    private string _gameProcess = string.Empty;

    public bool TracksGame => !string.IsNullOrWhiteSpace(GameProcess);

    [ObservableProperty]
    private string _gameTitle = string.Empty;

    [ObservableProperty]
    private string _completionPattern = string.Empty;

    [ObservableProperty]
    private bool _showAdvanced;

    [ObservableProperty]
    private string _error = string.Empty;

    public ObservableCollection<GameSuggestion> GameSuggestions { get; } = new();

    public bool HasNoGameSuggestions => GameSuggestions.Count == 0;

    [ObservableProperty]
    private GameSuggestion? _selectedGameSuggestion;

    partial void OnSelectedGameSuggestionChanged(GameSuggestion? value)
    {
        if (value is null) return;
        GameProcess = value.Process;
        SelectedGameSuggestion = null;
    }

    /// <summary>A different file was picked: take its path, folder and arguments, and its name unless the user typed one.</summary>
    public void ApplyFill(CustomScriptAutoFill fill)
    {
        _applyingFill = true;
        try
        {
            ScriptPath = fill.ScriptPath;
            Arguments = fill.Arguments;
            // The script's own folder is the default; only keep a different one (from a shortcut).
            WorkingDirectory = string.Equals(fill.WorkingDirectory, Path.GetDirectoryName(fill.ScriptPath), StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : fill.WorkingDirectory;
            if (_nameIsAutomatic || string.IsNullOrWhiteSpace(Name))
            {
                Name = fill.Name;
                _nameIsAutomatic = true;
            }
            if (!string.IsNullOrWhiteSpace(fill.GameProcess))
                GameProcess = fill.GameProcess;
        }
        finally
        {
            _applyingFill = false;
        }
        Error = string.Empty;
    }

    public void SetGameSuggestions(IEnumerable<GameSuggestion> suggestions)
    {
        GameSuggestions.Clear();
        foreach (var suggestion in suggestions)
            GameSuggestions.Add(suggestion);
        OnPropertyChanged(nameof(HasNoGameSuggestions));
    }

    /// <summary>The definition to save, keeping the id and icon of the one being edited.</summary>
    public CustomProjectDefinition ToDefinition(string id, string? iconPath) => new()
    {
        Id = id,
        Name = Name.Trim(),
        ScriptPath = ScriptPath.Trim(),
        Arguments = Arguments.Trim(),
        WorkingDirectory = string.IsNullOrWhiteSpace(WorkingDirectory) ? null : WorkingDirectory.Trim(),
        GameProcess = string.IsNullOrWhiteSpace(GameProcess) ? null : GameProcess.Trim(),
        GameTitle = string.IsNullOrWhiteSpace(GameTitle) ? null : GameTitle.Trim(),
        CompletionPattern = string.IsNullOrWhiteSpace(CompletionPattern) ? null : CompletionPattern.Trim(),
        IconPath = iconPath
    };

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ConfirmText));
    }
}
