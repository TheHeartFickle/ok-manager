using ScriptManager.Core.Services;

namespace ScriptManager.Tests;

public sealed class OkScriptTaskTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "ScriptManagerTests_" + Guid.NewGuid().ToString("N"));

    private const string Config = """
        config = {
            "debug": False,
            "gui_icon": "icons/icon.png",  # [not a task]
            "onetime_tasks": [  # 用户点击触发的任务
                ["src.tasks.LauncherTask", "LauncherTask"],
                ["src.tasks.DailyTask", "DailyTask"],
                # ["src.tasks.ShopSpecialTask", "ShopSpecialTask"],
                ['src.tasks.FishingTask', 'FishingTask'],
                ["ok", "DiagnosisTask"],
            ],
            "trigger_tasks": [
                ["src.tasks.AutoCombatTask", "AutoCombatTask"],
            ],
        }
        """;

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot)) Directory.Delete(_tempRoot, recursive: true);
    }

    [Fact]
    public void Parse_SkipsCommentedEntriesAndStopsAtListEnd()
    {
        var tasks = OkScriptTaskService.ParseOnetimeTasks(Config);

        Assert.Equal(new[] { "LauncherTask", "DailyTask", "FishingTask", "DiagnosisTask" }, tasks.Select(t => t.ClassName));
        Assert.Equal(new[] { 1, 2, 3, 4 }, tasks.Select(t => t.Index));
        Assert.Equal("ok", tasks[3].Module);
    }

    [Fact]
    public void Parse_NoOnetimeTasks_ReturnsEmpty()
    {
        Assert.Empty(OkScriptTaskService.ParseOnetimeTasks("config = {'debug': True}"));
    }

    [Fact]
    public void TaskArguments_RunTaskHeadlessAndExit()
    {
        var task = new OkScriptTask(2, "src.tasks.DailyTask", "DailyTask");
        Assert.Equal("-t 2 -e --headless", OkScriptTaskService.AppendTaskArguments("", task));
        Assert.Equal("-X utf8 -u \"main.py\" -t 2 -e --headless", OkScriptTaskService.AppendTaskArguments("-X utf8 -u \"main.py\"", task));
        Assert.Equal("-t 2 -e --headless -r 1920x1080", OkScriptTaskService.AppendTaskArguments(null, task, new GameResolution(1920, 1080)));
        Assert.Equal("-t 2 -e", OkScriptTaskService.AppendTaskArguments("", task, headless: false));
        Assert.Equal("-X utf8 -u \"main.py\" -t 2 -e -r 1920x1080", OkScriptTaskService.AppendTaskArguments("-X utf8 -u \"main.py\"", task, new GameResolution(1920, 1080), headless: false));
    }

    [Theory]
    [InlineData("1920x1080", 1920, 1080)]
    [InlineData(" 2560 X 1440 ", 2560, 1440)]
    [InlineData("1280*720", 1280, 720)]
    [InlineData("1600,900", 1600, 900)]
    public void Resolution_ParsesOkScriptFormats(string text, int width, int height)
    {
        Assert.True(GameResolution.TryParse(text, out var r));
        Assert.Equal(new GameResolution(width, height), r);
        Assert.Equal($"{width}x{height}", r!.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("1920")]
    [InlineData("0x1080")]
    [InlineData("abcxdef")]
    public void Resolution_RejectsInvalid(string text)
    {
        Assert.False(GameResolution.TryParse(text, out _));
    }

    [Fact]
    public void LoadTasks_FindsRootConfigAndIgnoresConfigWithoutTasks()
    {
        // ok-wuthering-waves keeps config.py at the root (main.py: from config import config).
        var project = Path.Combine(_tempRoot, "root");
        Directory.CreateDirectory(Path.Combine(project, "src"));
        File.WriteAllText(Path.Combine(project, "config.py"), Config);
        File.WriteAllText(Path.Combine(project, "src", "config.py"), "x = 1");
        Assert.Equal(4, OkScriptTaskService.LoadTasks(project).Count);

        var other = Path.Combine(_tempRoot, "other");
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other, "config.py"), "settings = {}");
        Assert.Empty(OkScriptTaskService.LoadTasks(other));
    }

    [Fact]
    public void LoadTasks_FindsGitCloneAndPyAppifyLayouts()
    {
        var clone = Path.Combine(_tempRoot, "clone");
        Directory.CreateDirectory(Path.Combine(clone, "src"));
        File.WriteAllText(Path.Combine(clone, "src", "config.py"), Config);
        Assert.Equal(4, OkScriptTaskService.LoadTasks(clone).Count);

        var package = Path.Combine(_tempRoot, "package");
        var app = Path.Combine(package, "data", "apps", "ok-ww");
        Directory.CreateDirectory(Path.Combine(app, "working", "src"));
        File.WriteAllText(Path.Combine(app, "app.json"), "{}");
        File.WriteAllText(Path.Combine(app, "working", "src", "config.py"), Config);
        Assert.Equal("LauncherTask", OkScriptTaskService.LoadTasks(package)[0].ClassName);

        Assert.Empty(OkScriptTaskService.LoadTasks(Path.Combine(_tempRoot, "missing")));
    }

    [Fact]
    public void GameResolution_PresetsWithinAndClampToMax_RespectChildSessionLimit()
    {
        var cap1080 = new GameResolution(1920, 1080);
        var presets1080 = GameResolution.PresetsWithin(cap1080);
        Assert.Equal(
            new[] { "1280x720", "1600x900", "1920x1080" },
            presets1080.Select(r => r.ToString()));

        Assert.Equal(cap1080, GameResolution.ClampToMax(new GameResolution(2560, 1440), cap1080));
        Assert.Equal(cap1080, GameResolution.ClampToMax(new GameResolution(3840, 2160), cap1080));
        Assert.Equal(new GameResolution(1600, 900), GameResolution.ClampToMax(new GameResolution(1600, 900), cap1080));
        Assert.Null(GameResolution.ClampToMax(null, cap1080));
        Assert.Null(GameResolution.ClampToMax(new GameResolution(1920, 1080), new GameResolution(800, 600)));
        Assert.Equal(new GameResolution(3840, 2160), GameResolution.ClampToMax(new GameResolution(3840, 2160), null));
    }
}
