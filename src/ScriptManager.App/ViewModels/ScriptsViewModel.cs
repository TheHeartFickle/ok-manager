using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;

namespace ScriptManager.App.ViewModels;

public partial class ScriptsViewModel : ViewModelBase
{
    private readonly AppPaths _paths;
    private readonly ManifestService _manifestService;
    private readonly StateStoreService _stateStore;
    private readonly AppState _appState;
    private readonly bool _isChildSessionSupportedBySystem;

    public ScriptsViewModel(
        AppPaths paths,
        ManifestService manifestService,
        StateStoreService stateStore,
        AppState appState,
        QueueViewModel queue,
        bool isChildSessionSupportedBySystem = true)
    {
        _paths = paths;
        _manifestService = manifestService;
        _stateStore = stateStore;
        _appState = appState;
        _isChildSessionSupportedBySystem = isChildSessionSupportedBySystem;
        Queue = queue;
        Scripts.CollectionChanged += (_, _) =>
        {
            UpdateQueueCount();
            NotifyPendingUpdatesChanged();
            RefreshGroupHeaders();
        };
        _bannerMessage = Loc.Get("Scripts_Loading");
    }

    /// <summary>The run queue, shown as a panel on the project page.</summary>
    public QueueViewModel Queue { get; }

    private readonly Dictionary<string, ScriptManifest> _catalog = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Manifests of the user's custom scripts (<see cref="AppState.CustomProjects"/>), by id.</summary>
    private readonly Dictionary<string, ScriptManifest> _customManifests = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _detectedGameProcesses = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Projects the user has added.</summary>
    public ObservableCollection<ScriptItemViewModel> Scripts { get; } = new();

    /// <summary>Catalog projects (from scripts/*.json) that can still be added.</summary>
    public ObservableCollection<CatalogProjectViewModel> AvailableProjects { get; } = new();

    /// <summary>Subset of <see cref="AvailableProjects"/> matching <see cref="AddProjectSearchText"/>.</summary>
    public ObservableCollection<CatalogProjectViewModel> FilteredAvailableProjects { get; } = new();

    [ObservableProperty]
    private string _addProjectSearchText = string.Empty;

    partial void OnAddProjectSearchTextChanged(string value) => ApplyAvailableProjectFilter();

    public ObservableCollection<string> LoadWarnings { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoProjects))]
    private bool _isLoading = true;

    public bool HasProjects => Scripts.Count > 0;
    public bool HasNoProjects => !IsLoading && Scripts.Count == 0;
    public bool HasAvailableProjects => AvailableProjects.Count > 0;
    public bool HasNoAvailableProjects => AvailableProjects.Count == 0;
    public bool HasNoMatchingProjects => AvailableProjects.Count > 0 && FilteredAvailableProjects.Count == 0;

    [ObservableProperty]
    private bool _isAddProjectOpen;

    // CDK prompt: shown when adding a MirrorChyan project, or from a card's "设置 CDK" button.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsProjectPickerVisible))]
    [NotifyPropertyChangedFor(nameof(IsSourcePickerVisible))]
    private bool _isCdkPromptOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CdkPromptSubtitle))]
    private string _cdkPromptProjectName = string.Empty;

    public string CdkPromptSubtitle => Loc.Format("Scripts_CdkDialogSubtitle", CdkPromptProjectName);

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCdkCommand))]
    private string _cdkInput = string.Empty;

    partial void OnCdkInputChanged(string value) => CdkError = string.Empty;

    [ObservableProperty]
    private string _cdkError = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCdkCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCdkCommand))]
    private bool _isValidatingCdk;

    private ScriptManifest? _cdkPromptManifest;
    private bool _cdkPromptAddsProject;

    // Step 2 of adding: choose where the project comes from.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsProjectPickerVisible))]
    [NotifyPropertyChangedFor(nameof(IsSourcePickerVisible))]
    [NotifyPropertyChangedFor(nameof(ChooseSourceSubtitle))]
    private CatalogProjectViewModel? _selectedProject;

    public string ChooseSourceSubtitle => SelectedProject is { } p
        ? Loc.Format("Scripts_ChooseSourceSubtitle", p.Name)
        : string.Empty;

    [ObservableProperty]
    private string _sourceError = string.Empty;

    public ObservableCollection<SourceOptionViewModel> SourceOptions { get; } = new();

    private SourceOptionViewModel? _pendingSource;

    public bool IsProjectPickerVisible => !IsCdkPromptOpen && SelectedProject is null && CustomEditor is null;
    public bool IsSourcePickerVisible => !IsCdkPromptOpen && SelectedProject is not null && CustomEditor is null;
    public bool IsCustomEditorVisible => !IsCdkPromptOpen && CustomEditor is not null;

    /// <summary>The add / edit form of a custom script; null when it is not shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsProjectPickerVisible))]
    [NotifyPropertyChangedFor(nameof(IsSourcePickerVisible))]
    [NotifyPropertyChangedFor(nameof(IsCustomEditorVisible))]
    private CustomScriptEditorViewModel? _customEditor;

    /// <summary>Set by the view: shows a file picker (title, patterns such as "*.exe") and returns the chosen path.</summary>
    public Func<string, IReadOnlyList<string>, Task<string?>>? PickFileHandler { get; set; }

    /// <summary>Set by the view: shows a folder picker and returns the chosen local path.</summary>
    public Func<string, Task<string?>>? PickFolderHandler { get; set; }

    /// <summary>Set by the view: shows a modal error alert (title, message).</summary>
    public Func<string, string, Task>? AlertHandler { get; set; }

    /// <summary>Validates a candidate MirrorChyan CDK (e.g. by checking OK-Manager update). Throws if invalid.</summary>
    public Func<string, Task>? ValidateCdkHandler { get; set; }

    public event Action<ScriptItemViewModel>? ProjectAdded;

    [ObservableProperty]
    private bool _isBusyAll;

    [ObservableProperty]
    private string _bannerMessage = string.Empty;

    public Func<ScriptItemViewModel, Task>? CheckUpdateHandler { get; set; }
    public Func<ScriptItemViewModel, Task<InstallResult>>? InstallOrUpdateHandler { get; set; }
    public Func<ScriptItemViewModel, Task>? StartScriptHandler { get; set; }
    public Func<ScriptItemViewModel, Task>? StopScriptHandler { get; set; }
    public Func<Task>? RefreshEmulatorsHandler { get; set; }

    private IReadOnlyList<EmulatorInstanceInfo> _knownEmulators = Array.Empty<EmulatorInstanceInfo>();

    public void RefreshLocalization()
    {
        RefreshGroupHeaders();
        foreach (var script in Scripts)
        {
            script.RefreshLocalization();
        }
        RefreshAvailableProjects();
        if (IsLoading)
            BannerMessage = Loc.Get("Scripts_Loading");
        else
            UpdateBanner(LoadWarnings.Count);
        OnPropertyChanged(nameof(ChooseSourceSubtitle));
        OnPropertyChanged(nameof(CdkPromptSubtitle));
        CustomEditor?.RefreshLocalization();
        OnPropertyChanged(nameof(CheckOrUpdateAllButtonText));
    }

    public void SyncEmulatorInstances(IReadOnlyList<EmulatorInstanceInfo> instances)
    {
        _knownEmulators = instances;
        foreach (var script in Scripts)
        {
            script.SyncEmulatorInstances(instances);
        }
    }

    [RelayCommand]
    private async Task RefreshEmulatorsAsync()
    {
        if (RefreshEmulatorsHandler is not null)
        {
            await RefreshEmulatorsHandler();
        }
    }

    public void ReloadManifests()
    {
        ApplyManifests(_manifestService.LoadAll());
    }

    public void ApplyManifests(ManifestLoadResult result)
    {
        Scripts.Clear();
        LoadWarnings.Clear();
        _catalog.Clear();

        foreach (var err in result.Errors)
        {
            LoadWarnings.Add(err);
        }

        foreach (var manifest in result.Manifests)
        {
            _catalog[manifest.Id] = manifest;
        }

        _customManifests.Clear();
        foreach (var custom in _appState.CustomProjects)
        {
            if (!string.IsNullOrWhiteSpace(custom.Id) && !_catalog.ContainsKey(custom.Id))
                _customManifests[custom.Id] = CustomScriptService.CreateManifest(custom);
        }

        // Only projects the user added are shown: queued projects first, each group in the saved order.
        var items = new List<ScriptItemViewModel>();
        foreach (var id in _appState.AddedProjectIds)
        {
            if (_catalog.TryGetValue(id, out var manifest))
            {
                items.Add(CreateItem(manifest));
            }
            else if (_customManifests.TryGetValue(id, out var customManifest))
            {
                items.Add(CreateCustomItem(customManifest));
            }
        }
        foreach (var item in items.Where(i => i.IsInQueue).Concat(items.Where(i => !i.IsInQueue)))
        {
            Scripts.Add(item);
        }

        IsLoading = false;
        RefreshAvailableProjects();
        UpdateBanner(result.Errors.Count);
    }

    public void UpdateDetectedGames(IReadOnlySet<string> detectedGameProcesses)
    {
        _detectedGameProcesses = new HashSet<string>(detectedGameProcesses, StringComparer.OrdinalIgnoreCase);
        RefreshAvailableProjects();
    }

    /// <summary>
    /// Adds apps auto-detected from Start Menu / Desktop / Pinned Taskbar shortcuts as local projects
    /// when they are not already in the user's project list.
    /// </summary>
    public async Task<IReadOnlyList<ScriptItemViewModel>> AddDetectedLocalProjectsAsync(IReadOnlyList<DetectedInstalledApp> detectedApps)
    {
        var added = new List<ScriptItemViewModel>();
        foreach (var detected in detectedApps)
        {
            if (_appState.AddedProjectIds.Contains(detected.ScriptId, StringComparer.OrdinalIgnoreCase) ||
                Scripts.Any(s => string.Equals(s.Id, detected.ScriptId, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (!_catalog.TryGetValue(detected.ScriptId, out var catalogManifest))
                continue;

            string? installDir;
            if (detected.SourceType == DownloadSourceType.GitCheckout)
            {
                if (!catalogManifest.IsOkScript || ManifestService.ValidateGitCheckout(detected.InstallDirectory) is not null)
                    continue;
                installDir = Path.GetFullPath(detected.InstallDirectory);
            }
            else
            {
                installDir = ManifestService.FindLocalInstallDirectory(catalogManifest, detected.InstallDirectory);
                if (installDir is null)
                    continue;
            }

            var state = GetOrCreateState(catalogManifest.Id);
            state.SourceType = detected.SourceType;
            state.LocalDirectory = installDir;
            _appState.AddedProjectIds.Add(catalogManifest.Id);

            var manifest = ManifestService.CreateEffectiveManifest(catalogManifest, detected.SourceType, installDir);
            var item = AttachItem(new ScriptItemViewModel(manifest, state, _paths, _isChildSessionSupportedBySystem));
            AddToList(item);
            added.Add(item);
            ProjectAdded?.Invoke(item);
        }

        if (added.Count > 0)
        {
            await _stateStore.SaveAsync(_appState);
            RefreshAvailableProjects();
            UpdateBanner(LoadWarnings.Count);
        }

        return added;
    }

    /// <summary>Fired when the user changes a project's queue toggle or task choice.</summary>
    public event Action<ScriptItemViewModel>? QueueItemSelectionChanged;

    /// <summary>Projects whose queue dropdown is set to run, in card order.</summary>
    public IReadOnlyList<ScriptItemViewModel> QueuedScripts => Scripts.Where(s => s.IsInQueue).ToList();

    private void UpdateQueueCount()
    {
        var queued = Scripts.Where(s => s.IsInQueue).ToList();
        Queue.QueuedCount = queued.Count;
        Queue.PendingCount = queued.Count(s => !s.IsQueueCompleted);
    }

    private GameResolution? _childSessionMaxResolution;

    public void UpdateChildSessionMaxResolution(GameResolution? maxResolution)
    {
        _childSessionMaxResolution = maxResolution;
        foreach (var script in Scripts)
        {
            script.UpdateChildSessionMaxResolution(maxResolution);
        }
    }

    private ScriptItemViewModel CreateItem(ScriptManifest catalogManifest)
    {
        _appState.Scripts.TryGetValue(catalogManifest.Id, out var savedState);
        var manifest = ManifestService.CreateEffectiveManifest(
            catalogManifest, savedState?.SourceType, savedState?.LocalDirectory);
        return AttachItem(new ScriptItemViewModel(manifest, savedState, _paths, _isChildSessionSupportedBySystem, _childSessionMaxResolution));
    }

    private ScriptItemViewModel CreateCustomItem(ScriptManifest manifest)
    {
        _appState.Scripts.TryGetValue(manifest.Id, out var savedState);
        return AttachItem(new ScriptItemViewModel(manifest, savedState, _paths, _isChildSessionSupportedBySystem, _childSessionMaxResolution));
    }

    private ScriptItemViewModel AttachItem(ScriptItemViewModel item)
    {
        item.RefreshEmulatorsHandler = RefreshEmulatorsAsync;
        item.SyncEmulatorInstances(_knownEmulators);
        item.TargetSelectionChanged += async () => await SaveScriptStateAsync(item);
        item.PropertyChanged += async (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(ScriptItemViewModel.SelectedSessionModeOption):
                    if (!item.IsRefreshingQueueOptions) await SaveScriptStateAsync(item);
                    break;
                case nameof(ScriptItemViewModel.SelectedQueueTaskOption):
                    UpdateQueueCount();
                    if (!item.IsRefreshingQueueOptions)
                    {
                        QueueItemSelectionChanged?.Invoke(item);
                        await SaveScriptStateAsync(item);
                    }
                    break;
                case nameof(ScriptItemViewModel.IsQueueCompleted):
                    UpdateQueueCount();
                    break;
                case nameof(ScriptItemViewModel.IsInQueue):
                    // After the switch has finished handling its click, not in the middle of it.
                    Dispatcher.UIThread.Post(() => _ = PlaceByQueueAsync(item));
                    break;
                case nameof(ScriptItemViewModel.SelectedResolutionOption):
                    if (!item.IsRefreshingQueueOptions) await SaveScriptStateAsync(item);
                    break;
                case nameof(ScriptItemViewModel.QueueTimeoutInput):
                    if (!item.IsRefreshingQueueOptions && !item.IsQueueTimeoutInvalid) await SaveScriptStateAsync(item);
                    break;
                case nameof(ScriptItemViewModel.HasUpdate):
                    NotifyPendingUpdatesChanged();
                    break;
            }
        };
        return item;
    }

    private void RefreshAvailableProjects()
    {
        AvailableProjects.Clear();

        var gamesWithInstalledApp = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var script in Scripts)
        {
            var gameKey = GameWindowSpec.NormalizeProcessOrNull(script.Manifest.GameWindow?.Process);
            if (gameKey is not null)
                gamesWithInstalledApp.Add(gameKey);
        }

        var unadded = _catalog.Values
            .Where(m => !Scripts.Any(s => string.Equals(s.Id, m.Id, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var ordered = CatalogProjectOrdering.Order(unadded, _detectedGameProcesses, gamesWithInstalledApp);
        foreach (var entry in ordered)
        {
            AvailableProjects.Add(new CatalogProjectViewModel(
                entry.Manifest,
                entry.IsGameDetected,
                entry.GameAlreadyHasApp));
        }

        OnPropertyChanged(nameof(HasProjects));
        OnPropertyChanged(nameof(HasNoProjects));
        OnPropertyChanged(nameof(HasAvailableProjects));
        OnPropertyChanged(nameof(HasNoAvailableProjects));
        ApplyAvailableProjectFilter();
    }

    private void ApplyAvailableProjectFilter()
    {
        FilteredAvailableProjects.Clear();
        foreach (var project in AvailableProjects)
        {
            if (project.MatchesSearch(AddProjectSearchText))
            {
                FilteredAvailableProjects.Add(project);
            }
        }
        OnPropertyChanged(nameof(HasNoMatchingProjects));
    }

    private void UpdateBanner(int warningCount = 0)
    {
        BannerMessage = Scripts.Count == 0
            ? Loc.Get("Scripts_BannerEmpty")
            : warningCount > 0
                ? Loc.Format("Scripts_BannerCountWithWarnings", Scripts.Count, warningCount)
                : Loc.Format("Scripts_BannerCount", Scripts.Count);
    }

    [RelayCommand]
    private void OpenAddProject()
    {
        RefreshAvailableProjects();
        ResetAddDialog();
        IsAddProjectOpen = true;
    }

    [RelayCommand]
    private void CloseAddProject()
    {
        IsAddProjectOpen = false;
        ResetAddDialog();
    }

    private void ResetAddDialog()
    {
        CustomEditor = null;
        IsCdkPromptOpen = false;
        SelectedProject = null;
        SourceOptions.Clear();
        SourceError = string.Empty;
        AddProjectSearchText = string.Empty;
        _pendingSource = null;
        _cdkPromptManifest = null;
        _cdkPromptAddsProject = false;
        CdkInput = string.Empty;
        CdkError = string.Empty;
    }

    /// <summary>Step 1 → 2: the user picked a project; offer its download sources plus "local".</summary>
    [RelayCommand]
    private void AddProject(CatalogProjectViewModel? project)
    {
        if (project is null) return;

        SourceOptions.Clear();
        foreach (var source in project.Manifest.GetDownloadSources())
        {
            SourceOptions.Add(new SourceOptionViewModel(source.Type, source, project.Manifest.IsOkScript));
        }
        if (project.Manifest.ShareLinks is { } shareLinks &&
            (!string.IsNullOrWhiteSpace(shareLinks.Baidu) || !string.IsNullOrWhiteSpace(shareLinks.Quark)))
        {
            SourceOptions.Add(SourceOptionViewModel.CreateNetdisk(shareLinks));
        }
        SourceOptions.Add(new SourceOptionViewModel(DownloadSourceType.Local, null));
        // Installing from source only works for ok-script projects (pyappify.yml / main.py / requirements.txt).
        if (project.Manifest.IsOkScript)
            SourceOptions.Add(new SourceOptionViewModel(DownloadSourceType.GitCheckout, null));

        SourceError = string.Empty;
        SelectedProject = project;
    }

    [RelayCommand]
    private void BackToProjectPicker()
    {
        SelectedProject = null;
        SourceOptions.Clear();
        SourceError = string.Empty;
    }

    [RelayCommand]
    private void OpenShareLink(string? link)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return;

        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    [RelayCommand]
    private async Task ChooseSourceAsync(SourceOptionViewModel? option)
    {
        var project = SelectedProject;
        if (option is null || project is null) return;
        SourceError = string.Empty;

        if (option.Type == DownloadSourceType.GitCheckout)
        {
            if (!project.Manifest.IsOkScript) return;
            if (PickFolderHandler is null) return;
            var repoFolder = await PickFolderHandler(Loc.Format("Scripts_PickGitFolder", project.Name));
            if (string.IsNullOrWhiteSpace(repoFolder)) return;

            var gitError = ManifestService.ValidateGitCheckout(repoFolder);
            if (gitError is not null)
            {
                SourceError = gitError;
                return;
            }

            // Adding a clone sets up its dependencies (creates .venv if needed, pip install).
            await AddProjectWithSourceAsync(project.Manifest, option, Path.GetFullPath(repoFolder));
            return;
        }

        if (option.Type == DownloadSourceType.Local)
        {
            if (PickFolderHandler is null) return;
            var folder = await PickFolderHandler(Loc.Format("Scripts_PickInstallFolder", project.Name));
            if (string.IsNullOrWhiteSpace(folder)) return;

            var installDir = ManifestService.FindLocalInstallDirectory(project.Manifest, folder);
            if (installDir is null)
            {
                var expectedExes = string.Join(" / ", project.Manifest.GetExecutableCandidates());
                SourceError = Loc.Format("Scripts_LocalExeNotFound", folder, expectedExes, project.Name);
                return;
            }

            await AddProjectWithSourceAsync(project.Manifest, option, installDir);
            return;
        }

        if (option.Type == DownloadSourceType.MirrorChyan && string.IsNullOrWhiteSpace(_appState.MirrorChyanCdk))
        {
            // No MirrorChyan CDK saved yet: ask for it, then add and download.
            _pendingSource = option;
            ShowCdkPrompt(project.Manifest, addsProject: true);
            return;
        }

        await AddProjectWithSourceAsync(project.Manifest, option, localDirectory: null);
    }

    private void ShowCdkPrompt(ScriptManifest manifest, bool addsProject)
    {
        _cdkPromptManifest = manifest;
        _cdkPromptAddsProject = addsProject;
        CdkPromptProjectName = manifest.GetLocalizedName();
        CdkInput = _appState.MirrorChyanCdk ?? string.Empty;
        CdkError = string.Empty;
        IsCdkPromptOpen = true;
    }

    private bool CanConfirmCdk() => !IsValidatingCdk && !string.IsNullOrWhiteSpace(CdkInput);

    [RelayCommand(CanExecute = nameof(CanConfirmCdk))]
    private async Task ConfirmCdkAsync()
    {
        var manifest = _cdkPromptManifest;
        if (manifest is null) return;

        var cdk = CdkInput.Trim();
        if (string.IsNullOrWhiteSpace(cdk)) return;

        CdkError = string.Empty;
        if (ValidateCdkHandler is not null)
        {
            IsValidatingCdk = true;
            try
            {
                await ValidateCdkHandler(cdk);
            }
            catch (Exception ex)
            {
                CdkError = ex.Message;
                if (AlertHandler is not null)
                {
                    await AlertHandler(Loc.Get("Cdk_InvalidAlertTitle"), ex.Message);
                }
                return;
            }
            finally
            {
                IsValidatingCdk = false;
            }
        }

        _appState.MirrorChyanCdk = cdk;
        await _stateStore.SaveAsync(_appState);

        if (_pendingSource is not null)
        {
            await AddProjectWithSourceAsync(manifest, _pendingSource, localDirectory: null);
            return;
        }

        CloseAddProject();
    }

    private bool CanCancelCdk() => !IsValidatingCdk;

    [RelayCommand(CanExecute = nameof(CanCancelCdk))]
    private void CancelCdk()
    {
        if (_cdkPromptAddsProject)
        {
            // Back to the source picker.
            IsCdkPromptOpen = false;
            _pendingSource = null;
            _cdkPromptManifest = null;
            CdkInput = string.Empty;
            CdkError = string.Empty;
        }
        else
        {
            CloseAddProject();
        }
    }

    [RelayCommand]
    private void OpenMirrorChyanSite()
    {
        Process.Start(new ProcessStartInfo("https://mirrorchyan.com/?source=ok-manager_scripts") { UseShellExecute = true });
    }

    private InstalledScriptState GetOrCreateState(string id)
    {
        if (!_appState.Scripts.TryGetValue(id, out var state))
        {
            state = new InstalledScriptState { ScriptId = id };
            _appState.Scripts[id] = state;
        }
        return state;
    }

    private async Task AddProjectWithSourceAsync(ScriptManifest catalogManifest, SourceOptionViewModel option, string? localDirectory)
    {
        var id = catalogManifest.Id;
        _appState.Scripts.TryGetValue(id, out var savedState);
        var manifest = ManifestService.CreateEffectiveManifest(catalogManifest, option.Type, localDirectory);
        var item = AttachItem(new ScriptItemViewModel(manifest, savedState, _paths, _isChildSessionSupportedBySystem));

        // Download sources: download and install right away in the modal install window.
        // The project is only added once that succeeds; on cancel or failure the user is
        // taken back to the source picker.
        if (!item.IsLocal && InstallOrUpdateHandler is not null)
        {
            IsCdkPromptOpen = false;
            _pendingSource = null;

            var result = await InstallOrUpdateHandler(item);
            if (!result.Succeeded)
            {
                SourceError = result.Cancelled ? Loc.Get("Scripts_DownloadCancelledRetry") : Loc.Format("Scripts_DownloadFailedFmt", result.Error);
                return;
            }
        }

        var state = GetOrCreateState(id);
        state.SourceType = option.Type;
        state.LocalDirectory = option.Type is DownloadSourceType.Local or DownloadSourceType.GitCheckout ? localDirectory : null;
        if (!_appState.AddedProjectIds.Contains(id, StringComparer.OrdinalIgnoreCase))
        {
            _appState.AddedProjectIds.Add(id);
        }
        await _stateStore.SaveAsync(_appState);

        var existing = Scripts.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            Scripts.Remove(existing);
        }

        AddToList(item);
        ProjectAdded?.Invoke(item);

        CloseAddProject();
        RefreshAvailableProjects();
        UpdateBanner();
    }

    /// <summary>Set by the view: shows a modal confirmation and returns true when confirmed.</summary>
    public Func<string, string, string, Task<bool>>? ConfirmHandler { get; set; }

    [RelayCommand]
    private async Task UninstallProjectAsync(ScriptItemViewModel? item)
    {
        if (item is null || !item.CanRemove || ConfirmHandler is null) return;

        if (item.IsCustom)
        {
            await RemoveCustomScriptAsync(item);
            return;
        }

        var installDir = item.InstallDirectory;
        // A git clone is the user's source code: uninstalling only removes it from the list.
        var hasFiles = !item.UsesGit && Directory.Exists(installDir) && Directory.EnumerateFileSystemEntries(installDir).Any();

        string message;
        if (hasFiles)
        {
            var unsafeReason = UninstallService.GetUnsafeReason(installDir, _paths);
            if (unsafeReason is not null)
            {
                item.StatusMessage = Loc.Format("Scripts_UninstallUnsafeFmt", unsafeReason);
                return;
            }

            message = Loc.Format("Scripts_UninstallConfirmFiles", item.Name, installDir);
        }
        else if (item.UsesGit)
        {
            message = Loc.Format("Scripts_UninstallConfirmGit", item.Name, installDir);
        }
        else
        {
            message = Loc.Format("Scripts_UninstallConfirmNoFiles", item.Name);
        }

        if (!await ConfirmHandler(Loc.Format("Scripts_UninstallDialogTitle", item.Name), message, Loc.Get("Scripts_Uninstall"))) return;

        item.RunState = ScriptRunState.Uninstalling;
        item.StatusMessage = Loc.Get("Scripts_DeletingFiles");
        try
        {
            if (hasFiles)
            {
                await UninstallService.DeleteDirectoryAsync(installDir);
            }
            if (!item.UsesGit)
            {
                await UninstallService.DeleteDirectoryAsync(Path.Combine(_paths.DownloadsDirectory, item.Id));
            }
        }
        catch (Exception ex)
        {
            item.RefreshInstallStatus();
            item.RunState = ScriptRunState.Error;
            item.StatusMessage = Loc.Format("Scripts_UninstallFailedFmt", ex.Message);
            return;
        }

        _appState.AddedProjectIds.RemoveAll(id => string.Equals(id, item.Id, StringComparison.OrdinalIgnoreCase));
        _appState.Scripts.Remove(item.Id);
        await _stateStore.SaveAsync(_appState);

        Scripts.Remove(item);
        RefreshAvailableProjects();
        UpdateBanner();
    }

    public int PendingUpdateCount => Scripts.Count(s => s.CanDownload && s.HasUpdate);
    public bool HasPendingUpdates => PendingUpdateCount > 0;
    public string CheckOrUpdateAllButtonText => HasPendingUpdates
        ? Loc.Format("Scripts_UpdateAllFmt", PendingUpdateCount)
        : Loc.Get("Scripts_CheckAllUpdates");

    private void NotifyPendingUpdatesChanged()
    {
        OnPropertyChanged(nameof(PendingUpdateCount));
        OnPropertyChanged(nameof(HasPendingUpdates));
        OnPropertyChanged(nameof(CheckOrUpdateAllButtonText));
    }

    [RelayCommand]
    private async Task CheckAllUpdatesAsync()
    {
        if (HasPendingUpdates)
        {
            if (InstallOrUpdateHandler is null) return;
            IsBusyAll = true;
            try
            {
                var toUpdate = Scripts.Where(s => s.CanDownload && s.HasUpdate && !s.IsRunning && !s.IsBusy).ToList();
                foreach (var script in toUpdate)
                {
                    var result = await InstallOrUpdateHandler(script);
                    if (result.Cancelled)
                        break;
                }
            }
            finally
            {
                IsBusyAll = false;
                NotifyPendingUpdatesChanged();
            }
            return;
        }

        if (CheckUpdateHandler is null) return;
        IsBusyAll = true;
        try
        {
            foreach (var script in Scripts.Where(s => !s.IsCustom).ToList())
            {
                await CheckUpdateHandler(script);
            }
        }
        finally
        {
            IsBusyAll = false;
            NotifyPendingUpdatesChanged();
        }
    }

    [RelayCommand]
    private async Task InstallOrUpdateAsync(ScriptItemViewModel? item)
    {
        if (item is not null && InstallOrUpdateHandler is not null)
        {
            await InstallOrUpdateHandler(item);
        }
    }

    [RelayCommand]
    private async Task StartScriptAsync(ScriptItemViewModel? item)
    {
        if (item is not null && StartScriptHandler is not null)
        {
            await StartScriptHandler(item);
        }
    }

    [RelayCommand]
    private async Task StopScriptAsync(ScriptItemViewModel? item)
    {
        if (item is not null && StopScriptHandler is not null)
        {
            await StopScriptHandler(item);
        }
    }

    /// <summary>Index of the first card that is not queued: queued cards always come first.</summary>
    private int QueuedCount(ScriptItemViewModel? except = null)
        => Scripts.Count(s => s.IsInQueue && !ReferenceEquals(s, except));

    /// <summary>Adds a new card at the end of its group (queued or not queued).</summary>
    private void AddToList(ScriptItemViewModel item)
    {
        if (item.IsInQueue) Scripts.Insert(QueuedCount(), item);
        else Scripts.Add(item);
    }

    /// <summary>
    /// Keeps queued cards in front after a card is switched into or out of the queue: it moves to the
    /// boundary, i.e. the end of the queued group or the top of the not-queued group. Saves the new order.
    /// </summary>
    private async Task PlaceByQueueAsync(ScriptItemViewModel item)
    {
        var from = Scripts.IndexOf(item);
        if (from < 0) return;
        RefreshGroupHeaders();
        var queuedBefore = Scripts.Take(from).Count(s => s.IsInQueue);
        var notQueuedBefore = from - queuedBefore;
        // Already in place: a queued card with only queued cards above it, or a not-queued card with no
        // queued card below it.
        var inPlace = item.IsInQueue
            ? notQueuedBefore == 0
            : !Scripts.Skip(from + 1).Any(s => s.IsInQueue);
        if (inPlace) return;

        Scripts.Move(from, QueuedCount(item));
        await SaveProjectOrderAsync();
    }

    /// <summary>Puts "In queue · n" above the first queued card and "Not in queue · n" above the first other card.</summary>
    private void RefreshGroupHeaders()
    {
        var queued = Scripts.Count(s => s.IsInQueue);
        var notQueued = Scripts.Count - queued;
        for (var i = 0; i < Scripts.Count; i++)
        {
            var item = Scripts[i];
            var first = i == 0 || Scripts[i - 1].IsInQueue != item.IsInQueue;
            item.GroupHeaderText = !first ? null
                : item.IsInQueue ? Loc.Format("Scripts_GroupQueued", queued)
                : Loc.Format("Scripts_GroupNotQueued", notQueued);
        }
    }

    /// <summary>The range of indexes a card can be dragged within: its own group (queued or not queued).</summary>
    public (int First, int Last) GetDragRange(ScriptItemViewModel item)
    {
        var queued = QueuedCount();
        return item.IsInQueue ? (0, queued - 1) : (queued, Scripts.Count - 1);
    }

    /// <summary>Moves a card while it is dragged; <see cref="SaveProjectOrderAsync"/> stores the order when dropped.</summary>
    public void MoveProject(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= Scripts.Count || to >= Scripts.Count) return;
        Scripts.Move(from, to);
    }

    /// <summary>Saves the card order, which is also the order the queue runs in.</summary>
    public async Task SaveProjectOrderAsync()
    {
        var shown = Scripts.Select(s => s.Id).ToList();
        // Keep ids whose manifest is missing right now, so they come back if it returns.
        var hidden = _appState.AddedProjectIds.Where(id => !shown.Contains(id, StringComparer.OrdinalIgnoreCase));
        _appState.AddedProjectIds = shown.Concat(hidden).ToList();
        await _stateStore.SaveAsync(_appState);
    }

    /// <summary>Remembers the report of the project's latest run (shown by its Run Report button).</summary>
    public async Task RecordReportAsync(ScriptItemViewModel item, string? reportPath)
    {
        if (string.IsNullOrWhiteSpace(reportPath)) return;
        item.LastReportPath = reportPath;
        GetOrCreateState(item.Id).LastReportPath = reportPath;
        await _stateStore.SaveAsync(_appState);
    }

    /// <summary>
    /// Updates idle project cards to reflect each project's latest run on the current logical day,
    /// resetting cards that have not run yet today back to their waiting/idle state.
    /// </summary>
    public void ApplyDailyRunStatus(IReadOnlyDictionary<string, RunHistoryItem> latestToday)
    {
        foreach (var script in Scripts)
        {
            if (script.IsRunning || script.IsBusy)
                continue;

            if (latestToday.TryGetValue(script.Id, out var item))
            {
                var timeText = (item.EndedAt != default ? item.EndedAt : item.StartedAt).ToLocalTime().ToString("HH:mm");
                switch (item.Status)
                {
                    case RunHistoryItemStatus.Succeeded:
                        script.QueueStatus = QueueItemStatus.Succeeded;
                        script.RunState = ScriptRunState.Idle;
                        script.StatusMessage = item.IssueCount > 0
                            ? Loc.Format("Scripts_DailyCompletedIssues", timeText, item.IssueCount)
                            : Loc.Format("Scripts_DailyCompleted", timeText);
                        break;
                    case RunHistoryItemStatus.Failed:
                        script.QueueStatus = QueueItemStatus.Failed;
                        script.RunState = ScriptRunState.Error;
                        script.StatusMessage = string.IsNullOrWhiteSpace(item.ErrorMessage)
                            ? Loc.Format("Scripts_DailyFailedCode", timeText, item.ExitCode)
                            : Loc.Format("Scripts_DailyFailedMsg", timeText, item.ErrorMessage);
                        break;
                    case RunHistoryItemStatus.Cancelled:
                        script.QueueStatus = QueueItemStatus.Cancelled;
                        script.RunState = ScriptRunState.Idle;
                        script.StatusMessage = Loc.Format("Scripts_DailyStopped", timeText);
                        break;
                }
            }
            else
            {
                script.QueueStatus = null;
                if (script.RunState == ScriptRunState.Error)
                    script.RunState = ScriptRunState.Idle;
                script.StatusMessage = Loc.Get("Common_Ready");
            }
        }
    }

    [RelayCommand]
    private void OpenReport(ScriptItemViewModel? item)
    {
        if (item?.LastReportPath is not { } path || !File.Exists(path)) return;
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            item.StatusMessage = Loc.Format("Scripts_OpenReportFailed", ex.Message);
        }
    }

    public async Task SaveScriptStateAsync(ScriptItemViewModel item)
    {
        var state = GetOrCreateState(item.Id);
        state.InstalledVersion = item.InstalledVersion;
        state.InstalledAtUtc = DateTimeOffset.UtcNow;
        state.InstalledAssetName = item.LatestRelease?.AssetName;
        state.PreferredSessionMode = item.SelectedSessionMode;
        state.DesktopTargetEnabled = item.DesktopTargetEnabled;
        state.SelectedEmulatorInstanceKeys = item.SelectedEmulatorInstanceKeys.ToList();
        state.QueueTask = item.QueueTaskStateValue;
        state.QueueResize = item.QueueResizeStateValue;
        state.QueueTimeoutMinutes = item.QueueTimeoutStateValue;

        await _stateStore.SaveAsync(_appState);
    }
}
