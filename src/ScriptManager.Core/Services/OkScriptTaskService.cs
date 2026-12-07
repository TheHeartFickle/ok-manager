using System.Text.RegularExpressions;

namespace ScriptManager.Core.Services;

/// <summary>A one-time task listed in an ok-script project's <c>config.py</c>.</summary>
/// <param name="Index">1-based position in <c>onetime_tasks</c>, the value ok-script's <c>-t</c> expects.</param>
public sealed record OkScriptTask(int Index, string Module, string ClassName)
{
    public override string ToString() => ClassName;
}

/// <summary>Game window client size for ok-script's <c>-r</c>, written <c>WIDTHxHEIGHT</c>.</summary>
public sealed partial record GameResolution(int Width, int Height)
{
    public static readonly IReadOnlyList<GameResolution> Presets = new[]
    {
        new GameResolution(1280, 720),
        new GameResolution(1600, 900),
        new GameResolution(1920, 1080),
        new GameResolution(2560, 1440),
        new GameResolution(3840, 2160)
    };

    public override string ToString() => $"{Width}x{Height}";

    public bool FitsWithin(GameResolution max) => Width <= max.Width && Height <= max.Height;

    /// <summary>Returns the presets that do not exceed <paramref name="maxResolution"/> (all presets when null).</summary>
    public static IReadOnlyList<GameResolution> PresetsWithin(GameResolution? maxResolution)
        => maxResolution is null
            ? Presets
            : Presets.Where(r => r.FitsWithin(maxResolution)).ToList();

    /// <summary>
    /// Clamps <paramref name="selected"/> so it does not exceed <paramref name="maxResolution"/>,
    /// picking the highest fitting preset (or null / no-resize if none fit).
    /// </summary>
    public static GameResolution? ClampToMax(GameResolution? selected, GameResolution? maxResolution)
    {
        if (selected is null || maxResolution is null || selected.FitsWithin(maxResolution))
            return selected;
        return PresetsWithin(maxResolution).LastOrDefault();
    }

    /// <summary>Parses <c>1920x1080</c> (also <c>*</c>, <c>,</c> or <c>×</c> as separator), as ok-script does.</summary>
    public static bool TryParse(string? text, out GameResolution? resolution)
    {
        resolution = null;
        var m = SizePattern().Match(text ?? string.Empty);
        if (!m.Success || !int.TryParse(m.Groups[1].Value, out var w) || !int.TryParse(m.Groups[2].Value, out var h)
            || w <= 0 || h <= 0)
            return false;
        resolution = new GameResolution(w, h);
        return true;
    }

    [GeneratedRegex(@"^\s*(\d{1,5})\s*[xX*,×]\s*(\d{1,5})\s*$")]
    private static partial Regex SizePattern();
}

/// <summary>
/// Reads the <c>onetime_tasks</c> of an ok-script project (<c>src/config.py</c>) so a queue item can
/// pick one, and builds the command line that runs it (see <see cref="BuildTaskArguments"/>).
/// </summary>
public static partial class OkScriptTaskService
{
    /// <summary>
    /// Arguments that run <paramref name="task"/>: <c>-t</c> the task's 1-based index,
    /// <c>-e</c> exit when it is done, <c>--headless</c> no Qt window (when <paramref name="headless"/> is true),
    /// and <c>-r WIDTHxHEIGHT</c> to resize the game window first when <paramref name="resize"/> is set.
    /// The long <c>--headless</c> is required: ok-script's logger parses argv again with argparse's default
    /// <c>-h/--help</c>, so <c>-h</c> prints usage and exits with code 0.
    /// Inside a Child Session, <paramref name="headless"/> should be false: the Child Session desktop is already
    /// isolated, and ok-script's <c>--headless</c> mode can deadlock before <c>LauncherTask</c> starts when no
    /// game window exists yet in the session.
    /// </summary>
    public static string BuildTaskArguments(OkScriptTask task, GameResolution? resize = null, bool headless = true)
    {
        var args = headless ? $"-t {task.Index} -e --headless" : $"-t {task.Index} -e";
        return resize is null ? args : $"{args} -r {resize}";
    }

    public static string AppendTaskArguments(string? baseArguments, OkScriptTask task, GameResolution? resize = null, bool headless = true)
    {
        var extra = BuildTaskArguments(task, resize, headless);
        return string.IsNullOrWhiteSpace(baseArguments) ? extra : $"{baseArguments.TrimEnd()} {extra}";
    }

    /// <summary>
    /// config.py of the project installed in <paramref name="installDirectory"/>. Projects keep it at the
    /// root (<c>main.py</c> does <c>from config import config</c>) or in <c>src/</c>; a pyappify package
    /// has the project under <c>data/apps/&lt;name&gt;/working</c>. Only a file with <c>onetime_tasks</c> counts.
    /// </summary>
    public static string? FindConfigFile(string installDirectory)
    {
        if (string.IsNullOrWhiteSpace(installDirectory) || !Directory.Exists(installDirectory))
            return null;

        var roots = new List<string> { installDirectory };
        if (PyAppifyUpdateService.FindApp(installDirectory) is { } app)
            roots.Add(app.WorkingDir);

        foreach (var root in roots)
        {
            foreach (var candidate in new[] { Path.Combine(root, "config.py"), Path.Combine(root, "src", "config.py") })
            {
                if (File.Exists(candidate) && HasOnetimeTasks(candidate))
                    return candidate;
            }
        }

        return null;
    }

    private static bool HasOnetimeTasks(string path)
    {
        try
        {
            return OnetimeTasksKey().IsMatch(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>One-time tasks of the project in <paramref name="installDirectory"/>; empty when it is not an ok-script project.</summary>
    public static IReadOnlyList<OkScriptTask> LoadTasks(string installDirectory)
    {
        var config = FindConfigFile(installDirectory);
        if (config is null)
            return Array.Empty<OkScriptTask>();

        try
        {
            return ParseOnetimeTasks(File.ReadAllText(config));
        }
        catch (IOException)
        {
            return Array.Empty<OkScriptTask>();
        }
        catch (UnauthorizedAccessException)
        {
            return Array.Empty<OkScriptTask>();
        }
    }

    /// <summary>
    /// Parses the <c>"onetime_tasks": [ ["module", "Class"], ... ]</c> entry of config.py.
    /// Commented-out entries are skipped, so indices match the list ok-script builds.
    /// </summary>
    public static IReadOnlyList<OkScriptTask> ParseOnetimeTasks(string configText)
    {
        var start = OnetimeTasksKey().Match(configText);
        if (!start.Success)
            return Array.Empty<OkScriptTask>();

        var body = ExtractBracketed(configText, start.Index + start.Length - 1);
        if (body is null)
            return Array.Empty<OkScriptTask>();

        var tasks = new List<OkScriptTask>();
        foreach (Match m in TaskEntry().Matches(StripComments(body)))
        {
            tasks.Add(new OkScriptTask(tasks.Count + 1, m.Groups["module"].Value, m.Groups["cls"].Value));
        }
        return tasks;
    }

    /// <summary>Text between the '[' at <paramref name="openIndex"/> and its matching ']', or null.</summary>
    private static string? ExtractBracketed(string text, int openIndex)
    {
        var depth = 0;
        char? quote = null;
        for (var i = openIndex; i < text.Length; i++)
        {
            var c = text[i];
            if (quote is not null)
            {
                if (c == '\\') i++;
                else if (c == quote) quote = null;
                continue;
            }

            switch (c)
            {
                case '"' or '\'':
                    quote = c;
                    break;
                case '#':
                    while (i < text.Length && text[i] != '\n') i++;
                    break;
                case '[':
                    depth++;
                    break;
                case ']':
                    if (--depth == 0)
                        return text.Substring(openIndex + 1, i - openIndex - 1);
                    break;
            }
        }
        return null;
    }

    /// <summary>Removes <c>#</c> comments that are not inside a string literal.</summary>
    private static string StripComments(string text)
    {
        var lines = text.Split('\n');
        for (var l = 0; l < lines.Length; l++)
        {
            var line = lines[l];
            char? quote = null;
            for (var i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (quote is not null)
                {
                    if (c == '\\') i++;
                    else if (c == quote) quote = null;
                }
                else if (c is '"' or '\'') quote = c;
                else if (c == '#')
                {
                    lines[l] = line[..i];
                    break;
                }
            }
        }
        return string.Join('\n', lines);
    }

    [GeneratedRegex(@"[""']onetime_tasks[""']\s*:\s*\[")]
    private static partial Regex OnetimeTasksKey();

    [GeneratedRegex(@"[\[(]\s*[""'](?<module>[^""']+)[""']\s*,\s*[""'](?<cls>[^""']+)[""']")]
    private static partial Regex TaskEntry();
}
