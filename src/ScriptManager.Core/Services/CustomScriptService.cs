using System.Diagnostics;
using System.Text.RegularExpressions;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

/// <summary>What the add form is filled in with after the user picks a file.</summary>
public sealed record CustomScriptAutoFill(
    string ScriptPath,
    string Arguments,
    string WorkingDirectory,
    string Name,
    string? GameProcess = null);

/// <summary>A process with a window, offered as the game to track.</summary>
public sealed record RunningWindowProcess(string ProcessFileName, string WindowTitle);

/// <summary>
/// The user's own scripts added as projects: filling in the add form from the picked file, building the
/// manifest they run with, and choosing the interpreter for each kind of script.
/// </summary>
public static class CustomScriptService
{
    public const string IdPrefix = "custom-";

    /// <summary>Files that can be run as a custom script.</summary>
    public static readonly IReadOnlyList<string> ScriptExtensions = new[] { ".exe", ".bat", ".cmd", ".ps1", ".py" };

    /// <summary>Patterns for the file picker: the script kinds plus shortcuts, which are read when picked.</summary>
    public static readonly IReadOnlyList<string> PickerPatterns = new[] { "*.exe", "*.bat", "*.cmd", "*.ps1", "*.py", "*.lnk" };

    /// <summary>File names that say nothing about the project; the folder's name is used for them instead.</summary>
    private static readonly HashSet<string> GenericNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "main", "run", "start", "launch", "launcher", "app", "index", "__main__", "script", "go", "setup", "gui"
    };

    /// <summary>Processes that have windows but are never a game.</summary>
    private static readonly HashSet<string> NotGames = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "ApplicationFrameHost", "TextInputHost", "SystemSettings", "ShellExperienceHost",
        "SearchHost", "StartMenuExperienceHost", "LockApp", "dwm", "taskmgr", "cmd", "powershell", "pwsh",
        "WindowsTerminal", "OpenConsole", "conhost", "msedgewebview2", "ScriptManager.App", "OK-Manager"
    };

    public static bool IsCustomId(string? id) => id?.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase) == true;

    public static bool IsSupportedScript(string? path)
        => !string.IsNullOrWhiteSpace(path) &&
           ScriptExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public static string NewId(IEnumerable<string> existingIds)
    {
        var taken = new HashSet<string>(existingIds, StringComparer.OrdinalIgnoreCase);
        while (true)
        {
            var id = IdPrefix + Guid.NewGuid().ToString("N")[..8];
            if (!taken.Contains(id))
                return id;
        }
    }

    /// <summary>
    /// Fills in the add form from a picked file: a shortcut gives its target, arguments and "Start in"
    /// folder; otherwise the script runs in its own folder. Returns null with an error when the file
    /// cannot be run.
    /// </summary>
    public static CustomScriptAutoFill? AutoFill(string pickedPath, IShortcutResolver? shortcutResolver, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(pickedPath) || !File.Exists(pickedPath))
        {
            error = Loc.Format("Custom_FileNotFound", pickedPath);
            return null;
        }

        var path = Path.GetFullPath(pickedPath);
        var arguments = string.Empty;
        string? workingDir = null;
        string? shortcutName = null;

        if (string.Equals(Path.GetExtension(path), ".lnk", StringComparison.OrdinalIgnoreCase))
        {
            var shortcut = (shortcutResolver ?? new WindowsShortcutResolver()).Resolve(path);
            if (shortcut?.TargetPath is not { Length: > 0 } target || !File.Exists(target))
            {
                error = Loc.Format("Custom_ShortcutUnreadable", path);
                return null;
            }

            shortcutName = Path.GetFileNameWithoutExtension(path);
            arguments = shortcut.Arguments?.Trim() ?? string.Empty;
            workingDir = string.IsNullOrWhiteSpace(shortcut.WorkingDirectory) ? null : shortcut.WorkingDirectory;
            path = Path.GetFullPath(target);
        }

        if (!IsSupportedScript(path))
        {
            error = Loc.Format("Custom_UnsupportedType", Path.GetFileName(path), string.Join(" ", ScriptExtensions));
            return null;
        }

        var dir = Path.GetDirectoryName(path)!;
        return new CustomScriptAutoFill(
            path,
            arguments,
            workingDir is not null && Directory.Exists(workingDir) ? Path.GetFullPath(workingDir) : dir,
            shortcutName ?? DefaultName(path));
    }

    /// <summary>
    /// A name for the script: an exe's product name or description, else the file name, or the folder's
    /// name when the file is called something like main.py or run.bat.
    /// </summary>
    public static string DefaultName(string scriptPath)
    {
        if (string.Equals(Path.GetExtension(scriptPath), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var info = FileVersionInfo.GetVersionInfo(scriptPath);
                foreach (var candidate in new[] { info.ProductName, info.FileDescription })
                {
                    if (!string.IsNullOrWhiteSpace(candidate))
                        return candidate.Trim();
                }
            }
            catch
            {
                // No version resource: fall back to the file name.
            }
        }

        var name = Path.GetFileNameWithoutExtension(scriptPath);
        if (GenericNames.Contains(name))
        {
            var folder = Path.GetFileName(Path.GetDirectoryName(scriptPath)?.TrimEnd('\\', '/'));
            if (!string.IsNullOrWhiteSpace(folder))
                return folder;
        }
        return name;
    }

    /// <summary>The game process name from a picked game executable, e.g. "StarRail.exe".</summary>
    public static string GameProcessFromExecutable(string exePath) => Path.GetFileName(exePath.Trim());

    /// <summary>Checks a definition before it is saved; returns an error message or null.</summary>
    public static string? Validate(CustomProjectDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definition.Name))
            return Loc.Get("Custom_NameRequired");
        if (string.IsNullOrWhiteSpace(definition.ScriptPath) || !File.Exists(definition.ScriptPath))
            return Loc.Format("Custom_FileNotFound", definition.ScriptPath);
        if (!IsSupportedScript(definition.ScriptPath))
            return Loc.Format("Custom_UnsupportedType", Path.GetFileName(definition.ScriptPath), string.Join(" ", ScriptExtensions));
        if (!string.IsNullOrWhiteSpace(definition.WorkingDirectory) && !Directory.Exists(definition.WorkingDirectory))
            return Loc.Format("Custom_WorkingDirNotFound", definition.WorkingDirectory);
        if (!string.IsNullOrWhiteSpace(definition.CompletionPattern))
        {
            try
            {
                _ = new Regex(definition.CompletionPattern);
            }
            catch (ArgumentException ex)
            {
                return Loc.Format("Custom_BadPattern", ex.Message);
            }
        }
        return null;
    }

    /// <summary>The manifest a custom script runs with, as if it were a catalog project.</summary>
    public static ScriptManifest CreateManifest(CustomProjectDefinition definition)
    {
        var scriptPath = Path.GetFullPath(definition.ScriptPath);
        var extension = Path.GetExtension(scriptPath);
        var game = new GameWindowSpec
        {
            Process = string.IsNullOrWhiteSpace(definition.GameProcess) ? null : definition.GameProcess.Trim(),
            Title = string.IsNullOrWhiteSpace(definition.GameTitle) ? null : definition.GameTitle.Trim()
        };

        return new ScriptManifest
        {
            Id = definition.Id,
            Name = definition.Name.Trim(),
            Description = scriptPath,
            Category = "Custom",
            Icon = string.IsNullOrWhiteSpace(definition.IconPath) || !File.Exists(definition.IconPath) ? null : definition.IconPath,
            Source = new DownloadSource { Type = DownloadSourceType.Custom },
            InstallDirectory = Path.GetDirectoryName(scriptPath)!,
            Executable = scriptPath,
            Arguments = definition.Arguments?.Trim() ?? string.Empty,
            WorkingDirectory = string.IsNullOrWhiteSpace(definition.WorkingDirectory) ? null : Path.GetFullPath(definition.WorkingDirectory),
            QueueCompletionPattern = string.IsNullOrWhiteSpace(definition.CompletionPattern) ? null : definition.CompletionPattern,
            GameWindow = game.IsEmpty ? null : game,
            OutputEncoding = string.Equals(extension, ".py", StringComparison.OrdinalIgnoreCase) ? "utf-8" : null,
            SupportsDesktop = true,
            SupportsChildSession = true,
            DefaultSessionMode = ExecutionSessionMode.MainDesktop
        };
    }

    /// <summary>
    /// How to start <paramref name="scriptPath"/>: an exe directly, a batch file through cmd, a PowerShell
    /// script through Windows PowerShell, and a Python script with the virtual environment next to it or
    /// the Python on PATH.
    /// </summary>
    public static ResolvedScriptLaunch ResolveLaunch(string scriptPath, string arguments, string workingDirectory, string? pathVariable = null)
    {
        var args = arguments?.Trim() ?? string.Empty;
        var extension = Path.GetExtension(scriptPath).ToLowerInvariant();
        switch (extension)
        {
            case ".bat":
            case ".cmd":
            {
                // /s keeps cmd from mangling the quotes of a path with spaces followed by quoted arguments.
                var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
                return new ResolvedScriptLaunch(cmd, $"/d /s /c \"{Join($"\"{scriptPath}\"", args)}\"", workingDirectory);
            }
            case ".ps1":
            {
                var powershell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
                return new ResolvedScriptLaunch(
                    powershell,
                    Join($"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{scriptPath}\"", args),
                    workingDirectory);
            }
            case ".py":
            {
                var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["PYTHONIOENCODING"] = "utf-8",
                    ["PYTHONUTF8"] = "1"
                };
                var scriptArgs = Join($"-X utf8 -u \"{scriptPath}\"", args);
                if (FindVirtualEnvironmentPython(Path.GetDirectoryName(scriptPath)!) is { } venvPython)
                    return new ResolvedScriptLaunch(venvPython, scriptArgs, workingDirectory, env);
                if (FindOnPath("py.exe", pathVariable) is { } launcher)
                    return new ResolvedScriptLaunch(launcher, Join("-3", scriptArgs), workingDirectory, env);
                if (FindOnPath("python.exe", pathVariable) is { } python)
                    return new ResolvedScriptLaunch(python, scriptArgs, workingDirectory, env);
                return new ResolvedScriptLaunch("python.exe", scriptArgs, workingDirectory, env,
                    Loc.Format("Custom_PythonNotFound", scriptPath));
            }
            default:
                return new ResolvedScriptLaunch(scriptPath, args, workingDirectory);
        }
    }

    private static string Join(string first, string rest) => string.IsNullOrEmpty(rest) ? first : $"{first} {rest}";

    /// <summary>
    /// python.exe of a virtual environment (.venv, venv or env) in the script's folder or up to three
    /// folders above it, where projects usually keep it.
    /// </summary>
    public static string? FindVirtualEnvironmentPython(string scriptDirectory)
    {
        var dir = new DirectoryInfo(scriptDirectory);
        for (var depth = 0; depth <= 3 && dir is not null; depth++, dir = dir.Parent)
        {
            foreach (var venv in new[] { ".venv", "venv", "env" })
            {
                var python = Path.Combine(dir.FullName, venv, "Scripts", "python.exe");
                if (File.Exists(python))
                    return python;
            }
        }
        return null;
    }

    /// <summary>
    /// Full path of <paramref name="fileName"/> in a PATH folder, skipping the WindowsApps stubs that open
    /// the Microsoft Store instead of running Python.
    /// </summary>
    public static string? FindOnPath(string fileName, string? pathVariable = null)
    {
        var path = pathVariable ?? Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var folder in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (folder.Contains("WindowsApps", StringComparison.OrdinalIgnoreCase))
                continue;
            try
            {
                var candidate = Path.Combine(Environment.ExpandEnvironmentVariables(folder.Trim('"')), fileName);
                if (File.Exists(candidate))
                    return Path.GetFullPath(candidate);
            }
            catch
            {
                // A malformed PATH entry.
            }
        }
        return null;
    }

    /// <summary>Running processes with a titled window, for choosing the game to track.</summary>
    public static IReadOnlyList<RunningWindowProcess> ListWindowedProcesses()
    {
        var result = new List<RunningWindowProcess>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ownId = Environment.ProcessId;
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == ownId || process.MainWindowHandle == IntPtr.Zero)
                        continue;
                    var title = process.MainWindowTitle;
                    if (string.IsNullOrWhiteSpace(title) || NotGames.Contains(process.ProcessName))
                        continue;
                    var fileName = process.ProcessName + ".exe";
                    if (seen.Add(fileName))
                        result.Add(new RunningWindowProcess(fileName, title.Trim()));
                }
                catch
                {
                    // The process exited or cannot be read.
                }
            }
        }
        return result.OrderBy(p => p.ProcessFileName, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
