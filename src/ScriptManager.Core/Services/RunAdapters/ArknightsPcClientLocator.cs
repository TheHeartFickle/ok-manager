using System.Diagnostics;
using Microsoft.Win32;

namespace ScriptManager.Core.Services.RunAdapters;

/// <summary>
/// Finds the Arknights PC client (<c>Arknights.exe</c>, installed by the Hypergryph Launcher under
/// <c>games\Arknights</c>) so MAA can open it before binding its window.
/// </summary>
public static class ArknightsPcClientLocator
{
    public const string GameExecutableName = "Arknights.exe";
    private const string LauncherDirectoryName = "Hypergryph Launcher";
    private static readonly string LauncherGameRelativePath = Path.Combine("games", "Arknights", GameExecutableName);
    private const string UninstallRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    /// <summary>
    /// The client's path: from a running Arknights process, then the Hypergryph Launcher's uninstall
    /// registry entry, then the launcher's default install folders. Null when none exists.
    /// </summary>
    public static string? Locate()
    {
        if (!OperatingSystem.IsWindows())
            return null;

        return FromRunningProcess()
               ?? FromCandidates(RegistryLauncherDirectories())
               ?? FromCandidates(DefaultLauncherDirectories());
    }

    /// <summary>Whether <paramref name="path"/> names an existing Arknights.exe.</summary>
    public static bool IsGameExecutable(string? path) =>
        !string.IsNullOrWhiteSpace(path) &&
        string.Equals(Path.GetFileName(path.Trim()), GameExecutableName, StringComparison.OrdinalIgnoreCase) &&
        File.Exists(path.Trim());

    /// <summary>The client under a launcher directory, or the directory itself when it is the game folder.</summary>
    public static string? FromCandidates(IEnumerable<string> launcherDirectories)
    {
        foreach (var dir in launcherDirectories)
        {
            if (string.IsNullOrWhiteSpace(dir))
                continue;

            string[] candidates;
            try
            {
                candidates =
                [
                    Path.Combine(dir, LauncherGameRelativePath),
                    Path.Combine(dir, GameExecutableName)
                ];
            }
            catch (ArgumentException)
            {
                continue;
            }

            foreach (var candidate in candidates)
            {
                if (IsGameExecutable(candidate))
                    return Path.GetFullPath(candidate);
            }
        }

        return null;
    }

    private static string? FromRunningProcess()
    {
        Process[] processes;
        try
        {
            processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(GameExecutableName));
        }
        catch
        {
            return null;
        }

        try
        {
            foreach (var process in processes)
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (IsGameExecutable(path))
                        return path;
                }
                catch
                {
                    // Access denied or the process exited.
                }
            }
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }

        return null;
    }

    private static IEnumerable<string> RegistryLauncherDirectories()
    {
        if (!OperatingSystem.IsWindows())
            yield break;

        var found = new List<string>();
        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                    using var uninstallKey = baseKey.OpenSubKey(UninstallRegistryPath);
                    if (uninstallKey is null)
                        continue;

                    foreach (var subKeyName in uninstallKey.GetSubKeyNames())
                    {
                        using var appKey = uninstallKey.OpenSubKey(subKeyName);
                        if (appKey is null)
                            continue;

                        var displayName = appKey.GetValue("DisplayName") as string ?? string.Empty;
                        var installLocation = appKey.GetValue("InstallLocation") as string ?? string.Empty;
                        var displayIcon = appKey.GetValue("DisplayIcon") as string ?? string.Empty;
                        var uninstallString = appKey.GetValue("UninstallString") as string ?? string.Empty;
                        var isLauncher =
                            displayName.Contains("鹰角启动器", StringComparison.OrdinalIgnoreCase) ||
                            displayName.Contains(LauncherDirectoryName, StringComparison.OrdinalIgnoreCase) ||
                            installLocation.Contains(LauncherDirectoryName, StringComparison.OrdinalIgnoreCase) ||
                            displayIcon.Contains(LauncherDirectoryName, StringComparison.OrdinalIgnoreCase);
                        var isGame = displayName.Contains("明日方舟", StringComparison.Ordinal) ||
                                     displayName.Contains("Arknights", StringComparison.OrdinalIgnoreCase);
                        if (!isLauncher && !isGame)
                            continue;

                        found.Add(installLocation.Trim().Trim('"'));
                        found.Add(DirectoryOfExecutable(displayIcon));
                        found.Add(DirectoryOfExecutable(uninstallString));
                    }
                }
                catch
                {
                    // Registry view not readable; try the next one.
                }
            }
        }

        foreach (var dir in found)
        {
            if (!string.IsNullOrWhiteSpace(dir))
                yield return dir;
        }
    }

    private static IEnumerable<string> DefaultLauncherDirectories()
    {
        foreach (var root in new[]
                 {
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
                 })
        {
            if (!string.IsNullOrEmpty(root))
                yield return Path.Combine(root, LauncherDirectoryName);
        }

        DriveInfo[] drives;
        try
        {
            drives = DriveInfo.GetDrives();
        }
        catch
        {
            yield break;
        }

        foreach (var drive in drives)
        {
            if (drive.DriveType != DriveType.Fixed)
                continue;
            yield return Path.Combine(drive.RootDirectory.FullName, LauncherDirectoryName);
            yield return Path.Combine(drive.RootDirectory.FullName, "Program Files", LauncherDirectoryName);
        }
    }

    /// <summary>The folder of the executable an uninstall value points at ("C:\x\uninst.exe",0 → C:\x).</summary>
    public static string DirectoryOfExecutable(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var path = value.Trim().TrimStart('"');
        var end = path.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (end < 0)
            return string.Empty;

        try
        {
            return Path.GetDirectoryName(path[..(end + 4)]) ?? string.Empty;
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }
}
