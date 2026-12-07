using CommunityToolkit.Mvvm.Input;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Win32;

namespace ScriptManager.App.ViewModels;

/// <summary>Adding, editing and removing the user's own scripts (custom projects).</summary>
public partial class ScriptsViewModel
{
    private static readonly IReadOnlyList<string> ExecutablePatterns = new[] { "*.exe" };

    /// <summary>"+ Add Custom Script": pick a file, then show the form filled in from it.</summary>
    [RelayCommand]
    private async Task AddCustomScriptAsync()
    {
        if (PickFileHandler is null) return;
        var picked = await PickFileHandler(Loc.Get("Custom_PickScript"), CustomScriptService.PickerPatterns);
        if (string.IsNullOrWhiteSpace(picked)) return;
        OpenCustomScriptForm(picked);
    }

    /// <summary>
    /// Opens the add form for <paramref name="path"/> (picked or dropped onto the project list).
    /// Returns false when the file cannot be run as a script.
    /// </summary>
    public bool OpenCustomScriptForm(string path)
    {
        var fill = CustomScriptService.AutoFill(path, null, out var error);
        if (fill is null)
        {
            if (AlertHandler is not null && error is not null)
                _ = AlertHandler(Loc.Get("Custom_AddTitle"), error);
            return false;
        }

        ResetAddDialog();
        var editor = new CustomScriptEditorViewModel(fill);
        editor.SetGameSuggestions(BuildGameSuggestions());
        CustomEditor = editor;
        IsAddProjectOpen = true;
        return true;
    }

    [RelayCommand]
    private void EditCustomScript(ScriptItemViewModel? item)
    {
        if (item is null || !item.IsCustom) return;
        if (!item.CanRemove || Queue.IsQueueRunning)
        {
            item.StatusMessage = Loc.Get("Custom_EditWhileRunning");
            return;
        }

        var definition = _appState.CustomProjects.FirstOrDefault(p => string.Equals(p.Id, item.Id, StringComparison.OrdinalIgnoreCase));
        if (definition is null) return;

        ResetAddDialog();
        var editor = new CustomScriptEditorViewModel(definition);
        editor.SetGameSuggestions(BuildGameSuggestions());
        CustomEditor = editor;
        IsAddProjectOpen = true;
    }

    [RelayCommand]
    private void CancelCustomScript() => CloseAddProject();

    [RelayCommand]
    private async Task ChangeCustomScriptFileAsync()
    {
        var editor = CustomEditor;
        if (editor is null || PickFileHandler is null) return;
        var picked = await PickFileHandler(Loc.Get("Custom_PickScript"), CustomScriptService.PickerPatterns);
        if (string.IsNullOrWhiteSpace(picked)) return;

        var fill = CustomScriptService.AutoFill(picked, null, out var error);
        if (fill is null)
        {
            editor.Error = error ?? string.Empty;
            return;
        }
        editor.ApplyFill(fill);
    }

    [RelayCommand]
    private async Task PickCustomWorkingDirectoryAsync()
    {
        var editor = CustomEditor;
        if (editor is null || PickFolderHandler is null) return;
        var folder = await PickFolderHandler(Loc.Get("Custom_PickWorkingDir"));
        if (!string.IsNullOrWhiteSpace(folder))
            editor.WorkingDirectory = Path.GetFullPath(folder);
    }

    /// <summary>Picks the game's executable and tracks its process name.</summary>
    [RelayCommand]
    private async Task PickGameExecutableAsync()
    {
        var editor = CustomEditor;
        if (editor is null || PickFileHandler is null) return;
        var picked = await PickFileHandler(Loc.Get("Custom_PickGame"), ExecutablePatterns);
        if (!string.IsNullOrWhiteSpace(picked))
            editor.GameProcess = CustomScriptService.GameProcessFromExecutable(picked);
    }

    [RelayCommand]
    private void RefreshGameSuggestions()
    {
        CustomEditor?.SetGameSuggestions(BuildGameSuggestions());
    }

    [RelayCommand]
    private void ClearTrackedGame()
    {
        if (CustomEditor is { } editor)
        {
            editor.GameProcess = string.Empty;
            editor.GameTitle = string.Empty;
        }
    }

    /// <summary>
    /// Games to offer for tracking: windows open now, then the games built-in projects track (those found
    /// on this PC first), each listed once.
    /// </summary>
    private List<GameSuggestion> BuildGameSuggestions()
    {
        var suggestions = new List<GameSuggestion>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var knownGames = _catalog.Values
            .Where(m => !string.IsNullOrWhiteSpace(m.GameWindow?.Process))
            .GroupBy(m => GameWindowSpec.NormalizeProcess(m.GameWindow!.Process!), StringComparer.OrdinalIgnoreCase)
            .Select(g => (
                Key: g.Key,
                Process: Path.GetFileName(g.First().GameWindow!.Process!.Trim()),
                Projects: string.Join(", ", g.Select(m => m.GetLocalizedName())),
                Detected: _detectedGameProcesses.Contains(g.Key)))
            .ToList();

        try
        {
            foreach (var running in CustomScriptService.ListWindowedProcesses())
            {
                var key = GameWindowSpec.NormalizeProcess(running.ProcessFileName);
                if (seen.Add(key))
                    suggestions.Add(new GameSuggestion(running.ProcessFileName, Loc.Format("Custom_GameRunningFmt", running.ProcessFileName, running.WindowTitle)));
            }
        }
        catch
        {
            // Listing processes is only a convenience.
        }

        foreach (var game in knownGames.OrderByDescending(g => g.Detected).ThenBy(g => g.Process, StringComparer.OrdinalIgnoreCase))
        {
            if (seen.Add(game.Key))
                suggestions.Add(new GameSuggestion(game.Process, Loc.Format(game.Detected ? "Custom_GameInstalledFmt" : "Custom_GameKnownFmt", game.Process, game.Projects)));
        }

        return suggestions;
    }

    [RelayCommand]
    private async Task ConfirmCustomScriptAsync()
    {
        var editor = CustomEditor;
        if (editor is null) return;

        var existing = editor.EditingId is { } editingId
            ? _appState.CustomProjects.FirstOrDefault(p => string.Equals(p.Id, editingId, StringComparison.OrdinalIgnoreCase))
            : null;
        var id = existing?.Id ?? CustomScriptService.NewId(
            _catalog.Keys.Concat(_customManifests.Keys).Concat(_appState.AddedProjectIds));

        var definition = editor.ToDefinition(id, existing?.IconPath);
        if (CustomScriptService.Validate(definition) is { } error)
        {
            editor.Error = error;
            return;
        }

        // Take the program's own icon when the script is new or now points at another file.
        var scriptChanged = existing is null ||
                            !string.Equals(existing.ScriptPath, definition.ScriptPath, StringComparison.OrdinalIgnoreCase);
        if (scriptChanged)
        {
            var oldIcon = existing?.IconPath;
            var iconPath = Path.Combine(_paths.CustomIconsDirectory, $"{id}-{DateTime.UtcNow:yyyyMMddHHmmss}.png");
            definition.IconPath = await Task.Run(() => ExecutableIconExtractor.TrySave(definition.ScriptPath, iconPath)) ? iconPath : null;
            if (!string.IsNullOrWhiteSpace(oldIcon) && !string.Equals(oldIcon, definition.IconPath, StringComparison.OrdinalIgnoreCase))
                TryDeleteFile(oldIcon);
        }

        if (existing is not null)
        {
            var index = _appState.CustomProjects.IndexOf(existing);
            _appState.CustomProjects[index] = definition;
        }
        else
        {
            _appState.CustomProjects.Add(definition);
        }
        if (!_appState.AddedProjectIds.Contains(id, StringComparer.OrdinalIgnoreCase))
            _appState.AddedProjectIds.Add(id);
        await _stateStore.SaveAsync(_appState);

        var manifest = CustomScriptService.CreateManifest(definition);
        _customManifests[id] = manifest;
        var item = CreateCustomItem(manifest);

        var current = Scripts.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));
        if (current is not null)
        {
            Scripts[Scripts.IndexOf(current)] = item;
        }
        else
        {
            Scripts.Add(item);
            ProjectAdded?.Invoke(item);
        }

        CloseAddProject();
        RefreshAvailableProjects();
        UpdateBanner(LoadWarnings.Count);
    }

    /// <summary>Takes a custom script off the list. The user's file is never deleted.</summary>
    private async Task RemoveCustomScriptAsync(ScriptItemViewModel item)
    {
        if (ConfirmHandler is null) return;
        if (!await ConfirmHandler(
                Loc.Format("Custom_RemoveDialogTitle", item.Name),
                Loc.Format("Custom_RemoveConfirm", item.Name, item.ExecutablePath),
                Loc.Get("Custom_Remove")))
            return;

        var definition = _appState.CustomProjects.FirstOrDefault(p => string.Equals(p.Id, item.Id, StringComparison.OrdinalIgnoreCase));
        if (definition?.IconPath is { } icon)
            TryDeleteFile(icon);

        _appState.CustomProjects.RemoveAll(p => string.Equals(p.Id, item.Id, StringComparison.OrdinalIgnoreCase));
        _appState.AddedProjectIds.RemoveAll(id => string.Equals(id, item.Id, StringComparison.OrdinalIgnoreCase));
        _appState.Scripts.Remove(item.Id);
        _customManifests.Remove(item.Id);
        await _stateStore.SaveAsync(_appState);

        Scripts.Remove(item);
        RefreshAvailableProjects();
        UpdateBanner(LoadWarnings.Count);
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            // Only icons OK-Manager saved itself.
            var full = Path.GetFullPath(path);
            if (full.StartsWith(Path.GetFullPath(_paths.CustomIconsDirectory) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(full))
                File.Delete(full);
        }
        catch
        {
            // A leftover icon file does no harm.
        }
    }
}
