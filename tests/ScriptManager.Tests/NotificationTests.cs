using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Core.Services.Notifications;

namespace ScriptManager.Tests;

[Collection(GlobalLanguageCollection.Name)]
public sealed class NotificationTests : IDisposable
{
    private readonly AppLanguage _originalLanguage = Loc.CurrentLanguage;
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "ScriptManagerNotifyTests_" + Guid.NewGuid().ToString("N"));

    public NotificationTests()
    {
        Loc.SetLanguage(AppLanguage.En);
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        Loc.SetLanguage(_originalLanguage);
        try { Directory.Delete(_tempRoot, true); } catch { }
    }

    private static RunHistoryEntry Entry(bool queue, RunHistoryOutcome outcome, params RunHistoryItem[] items) => new()
    {
        IsQueueRun = queue,
        StartedAt = new DateTimeOffset(2026, 12, 6, 8, 0, 0, TimeSpan.FromHours(8)),
        EndedAt = new DateTimeOffset(2026, 12, 6, 8, 30, 5, TimeSpan.FromHours(8)),
        Outcome = outcome,
        Summary = "2 items",
        Items = items.ToList()
    };

    private static RunHistoryItem Item(string name, RunHistoryItemStatus status, int issues = 0, string? error = null, string? report = null) => new()
    {
        ScriptId = name.ToLowerInvariant(),
        ScriptName = name,
        TargetName = "Main Desktop",
        StartedAt = new DateTimeOffset(2026, 12, 6, 8, 0, 0, TimeSpan.FromHours(8)),
        EndedAt = new DateTimeOffset(2026, 12, 6, 8, 12, 3, TimeSpan.FromHours(8)),
        Status = status,
        IssueCount = issues,
        ErrorMessage = error,
        ReportPath = report
    };

    [Fact]
    public void ShouldNotify_RespectsRunKindAndTrigger()
    {
        var settings = new NotificationSettings { NotifyQueueRuns = true, NotifySingleRuns = false };
        var ok = Entry(true, RunHistoryOutcome.Succeeded, Item("A", RunHistoryItemStatus.Succeeded));
        var withIssue = Entry(true, RunHistoryOutcome.Succeeded, Item("A", RunHistoryItemStatus.Succeeded, issues: 2));
        var failed = Entry(true, RunHistoryOutcome.PartialFailed, Item("A", RunHistoryItemStatus.Failed));
        var single = Entry(false, RunHistoryOutcome.Failed, Item("A", RunHistoryItemStatus.Failed));

        Assert.True(NotificationComposer.ShouldNotify(settings, ok));
        Assert.False(NotificationComposer.ShouldNotify(settings, single));

        settings.Trigger = NotificationTrigger.ProblemsOnly;
        Assert.False(NotificationComposer.ShouldNotify(settings, ok));
        Assert.True(NotificationComposer.ShouldNotify(settings, withIssue));
        Assert.True(NotificationComposer.ShouldNotify(settings, failed));

        settings.Trigger = NotificationTrigger.FailuresOnly;
        Assert.False(NotificationComposer.ShouldNotify(settings, withIssue));
        Assert.True(NotificationComposer.ShouldNotify(settings, failed));
    }

    [Fact]
    public void Compose_IncludesItemsErrorsAndInlinedReport()
    {
        var reportDir = Path.Combine(_tempRoot, "run1");
        Directory.CreateDirectory(Path.Combine(reportDir, "frames"));
        var jpg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 };
        File.WriteAllBytes(Path.Combine(reportDir, "frames", "00001-app.jpg"), jpg);
        var reportPath = Path.Combine(reportDir, "report.html");
        File.WriteAllText(reportPath, "<html><body><img loading=\"lazy\" src=\"frames/00001-app.jpg\" alt=\"app\"></body></html>");

        var entry = Entry(true, RunHistoryOutcome.PartialFailed,
            Item("OK-WW", RunHistoryItemStatus.Succeeded, issues: 1, report: reportPath),
            Item("MAA", RunHistoryItemStatus.Failed, error: "Exit code 3"));

        var msg = NotificationComposer.Compose(entry, includeReports: true);

        Assert.Contains("Partial Failure", msg.Title);
        Assert.Contains("OK-WW", msg.Text);
        Assert.Contains("Exit code 3", msg.Text);
        Assert.Contains("12m 3s", msg.Markdown);
        Assert.Contains("<table", msg.Html);
        Assert.True(msg.IsFailure);

        var attachment = Assert.Single(msg.Attachments);
        Assert.EndsWith(".html", attachment.FileName);
        var html = Encoding.UTF8.GetString(attachment.Content);
        Assert.Contains("src=\"data:image/jpeg;base64," + Convert.ToBase64String(jpg) + "\"", html);
        Assert.DoesNotContain("frames/", html);

        Assert.Empty(NotificationComposer.Compose(entry, includeReports: false).Attachments);
    }

    [Fact]
    public void InlineReport_DropsImagesPastBudget()
    {
        var reportDir = Path.Combine(_tempRoot, "run2");
        Directory.CreateDirectory(Path.Combine(reportDir, "frames"));
        File.WriteAllBytes(Path.Combine(reportDir, "frames", "a.jpg"), new byte[3000]);
        File.WriteAllBytes(Path.Combine(reportDir, "frames", "b.jpg"), new byte[3000]);
        var path = Path.Combine(reportDir, "report.html");
        File.WriteAllText(path, "<img src=\"frames/a.jpg\"><img src=\"frames/b.jpg\">");

        var html = NotificationComposer.InlineReport(path, budgetBytes: 5000);

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "data:image/jpeg"));
        Assert.Contains("src=\"data:,\"", html);
    }

    [Fact]
    public void ServerChanUrl_SupportsBothKeyFormats()
    {
        Assert.Equal("https://sctapi.ftqq.com/SCT123abc.send", NotificationSender.ServerChanUrl("SCT123abc"));
        Assert.Equal("https://42.push.ft07.com/send/sctp42tXYZ.send", NotificationSender.ServerChanUrl("sctp42tXYZ"));
        Assert.Throws<ArgumentException>(() => NotificationSender.ServerChanUrl("sctpbad"));
    }

    [Fact]
    public void DingTalkAndFeishuSignatures_MatchPublishedAlgorithms()
    {
        var url = NotificationSender.DingTalkSignedUrl("https://oapi.dingtalk.com/robot/send?access_token=t", "SECabc", 1700000000000);
        using var hmac = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes("SECabc"));
        var expected = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes("1700000000000\nSECabc")));
        Assert.Equal($"https://oapi.dingtalk.com/robot/send?access_token=t&timestamp=1700000000000&sign={Uri.EscapeDataString(expected)}", url);
        Assert.Equal("https://x/robot", NotificationSender.DingTalkSignedUrl("https://x/robot", "", 1));

        using var fhmac = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes("1700000000\nsec"));
        Assert.Equal(Convert.ToBase64String(fhmac.ComputeHash(Array.Empty<byte>())), NotificationSender.FeishuSign("sec", 1700000000));
    }

    [Fact]
    public void RenderTemplate_EscapesValuesInsideJson()
    {
        var msg = NotificationComposer.ComposeTest();
        var withQuotes = new NotificationMessage
        {
            Title = "a \"quoted\" title",
            Text = "line1\nline2",
            Markdown = msg.Markdown,
            Html = msg.Html,
            Short = msg.Short,
            Outcome = "Failed"
        };

        var (body, isJson) = NotificationSender.RenderTemplate(
            "{\"msg\": \"{title}: {content}\", \"tags\": [\"{outcome}\"]}", withQuotes, new DateTime(2026, 12, 6));
        Assert.True(isJson);
        var node = JsonNode.Parse(body)!;
        Assert.Equal("a \"quoted\" title: line1\nline2", (string)node["msg"]!);
        Assert.Equal("Failed", (string)node["tags"]![0]!);

        var (text, textIsJson) = NotificationSender.RenderTemplate("{title} at {date}", withQuotes, new DateTime(2026, 12, 6));
        Assert.False(textIsJson);
        Assert.Equal("a \"quoted\" title at 2026-12-06", text);
    }

    [Fact]
    public void BodyFailure_DetectsRobotRejections()
    {
        Assert.Equal("errcode=310000", NotificationSender.BodyFailure("{\"errcode\":310000,\"errmsg\":\"keywords not in content\"}", "https://oapi.dingtalk.com/robot/send"));
        Assert.Null(NotificationSender.BodyFailure("{\"errcode\":0}", "https://qyapi.weixin.qq.com/cgi-bin/webhook/send"));
        Assert.Equal("code=19021", NotificationSender.BodyFailure("{\"code\":19021}", "https://open.feishu.cn/open-apis/bot/v2/hook/x"));
        Assert.Null(NotificationSender.BodyFailure("{\"code\":200}", "https://example.com/hook"));
        Assert.Null(NotificationSender.BodyFailure("ok", "https://example.com/hook"));
    }

    [Fact]
    public async Task WeCom_PostsMarkdownAndFailsOnErrcode()
    {
        var handler = new RecordingHandler("{\"errcode\":0,\"errmsg\":\"ok\"}");
        var sender = new NotificationSender(new HttpClient(handler));
        var channel = new NotificationChannelConfig { Type = NotificationChannelType.WeCom, Url = "https://qyapi.weixin.qq.com/cgi-bin/webhook/send?key=k" };

        await sender.SendAsync(channel, NotificationComposer.ComposeTest(), includeReports: false);

        var body = JsonNode.Parse(handler.Bodies.Single())!;
        Assert.Equal("markdown", (string)body["msgtype"]!);
        Assert.Contains("test notification", (string)body["markdown"]!["content"]!);

        handler.Response = "{\"errcode\":93000,\"errmsg\":\"invalid webhook url\"}";
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(channel, NotificationComposer.ComposeTest(), false));
        Assert.Contains("93000", ex.Message);
    }

    [Fact]
    public async Task Discord_AttachesReportsAsMultipart()
    {
        var handler = new RecordingHandler(string.Empty, HttpStatusCode.NoContent);
        var sender = new NotificationSender(new HttpClient(handler));
        var channel = new NotificationChannelConfig { Type = NotificationChannelType.Discord, Url = "https://discord.com/api/webhooks/1/x" };
        var test = NotificationComposer.ComposeTest();
        var message = new NotificationMessage
        {
            Title = test.Title, Text = test.Text, Markdown = test.Markdown, Html = test.Html, Short = test.Short,
            Outcome = "Failed",
            Attachments = new[] { new NotificationAttachment("r.html", "text/html", Encoding.UTF8.GetBytes("<html></html>")) }
        };

        await sender.SendAsync(channel, message, includeReports: true);

        Assert.StartsWith("multipart/form-data", handler.ContentTypes.Single());
        Assert.Contains("payload_json", handler.Bodies.Single());
        Assert.Contains("filename=r.html", handler.Bodies.Single());

        await sender.SendAsync(channel, message, includeReports: false);
        Assert.Equal("application/json", handler.ContentTypes[1]);
    }

    [Fact]
    public async Task NotifyRun_SendsOnlyToEnabledChannels()
    {
        var shown = new List<string>();
        var settings = new NotificationSettings
        {
            Channels =
            {
                new NotificationChannelConfig { Type = NotificationChannelType.System },
                new NotificationChannelConfig { Type = NotificationChannelType.System, Enabled = false }
            }
        };
        var service = new NotificationService(
            new NotificationSender(systemNotify: (t, b) => { lock (shown) shown.Add(t); return Task.CompletedTask; }),
            () => settings);

        await service.NotifyRunAsync(Entry(true, RunHistoryOutcome.Succeeded, Item("A", RunHistoryItemStatus.Succeeded)));
        Assert.Single(shown);

        settings.NotifyQueueRuns = false;
        await service.NotifyRunAsync(Entry(true, RunHistoryOutcome.Succeeded, Item("A", RunHistoryItemStatus.Succeeded)));
        Assert.Single(shown);
    }

    [Fact]
    public void AppState_RoundTripsNotificationSettings()
    {
        var state = new AppState();
        state.Notification.Trigger = NotificationTrigger.FailuresOnly;
        state.Notification.Channels.Add(new NotificationChannelConfig { Type = NotificationChannelType.Bark, Token = "dev" });

        var json = JsonSerializer.Serialize(state, ManifestService.JsonOptions);
        var loaded = JsonSerializer.Deserialize<AppState>(json, ManifestService.JsonOptions)!;
        var copy = new AppState();
        copy.CopyFrom(loaded);

        Assert.Equal(NotificationTrigger.FailuresOnly, copy.Notification.Trigger);
        var channel = Assert.Single(copy.Notification.Channels);
        Assert.Equal(NotificationChannelType.Bark, channel.Type);
        Assert.Equal("dev", channel.Token);

        // A state.json from before notifications existed still loads.
        var old = JsonSerializer.Deserialize<AppState>("{\"ThemePreference\":\"Dark\"}", ManifestService.JsonOptions)!;
        Assert.NotNull(old.Notification);
        Assert.Empty(old.Notification.Channels);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;

        public RecordingHandler(string response, HttpStatusCode status = HttpStatusCode.OK)
        {
            Response = response;
            _status = status;
        }

        public string Response { get; set; }
        public List<string> Bodies { get; } = new();
        public List<string> ContentTypes { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct));
            ContentTypes.Add(request.Content?.Headers.ContentType?.MediaType ?? string.Empty);
            return new HttpResponseMessage(_status) { Content = new StringContent(Response) };
        }
    }
}
