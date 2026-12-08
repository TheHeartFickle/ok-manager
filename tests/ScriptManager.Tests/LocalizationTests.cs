using System.Globalization;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using Xunit;

namespace ScriptManager.Tests;

[Collection(GlobalLanguageCollection.Name)]
public sealed class LocalizationTests : IDisposable
{
    private readonly AppLanguage _originalLanguage = Loc.CurrentLanguage;

    public void Dispose()
    {
        Loc.SetLanguage(_originalLanguage);
    }

    [Theory]
    [InlineData("en-US", AppLanguage.En)]
    [InlineData("en-GB", AppLanguage.En)]
    [InlineData("ja-JP", AppLanguage.En)]
    [InlineData("zh-CN", AppLanguage.ZhHans)]
    [InlineData("zh-SG", AppLanguage.ZhHans)]
    [InlineData("zh-Hans", AppLanguage.ZhHans)]
    [InlineData("zh-TW", AppLanguage.ZhHant)]
    [InlineData("zh-HK", AppLanguage.ZhHant)]
    [InlineData("zh-MO", AppLanguage.ZhHant)]
    [InlineData("zh-Hant", AppLanguage.ZhHant)]
    public void SystemCulture_ResolvesToExpectedAppLanguage(string cultureName, AppLanguage expected)
    {
        var culture = CultureInfo.GetCultureInfo(cultureName);
        Assert.Equal(expected, AppLanguageHelper.ResolvePreference("System", culture));
    }

    [Fact]
    public void ExplicitLanguagePreference_OverridesSystemCulture()
    {
        var enCulture = CultureInfo.GetCultureInfo("en-US");
        Assert.Equal(AppLanguage.ZhHans, AppLanguageHelper.ResolvePreference("zh-Hans", enCulture));
        Assert.Equal(AppLanguage.ZhHant, AppLanguageHelper.ResolvePreference("zh-Hant", enCulture));
        Assert.Equal(AppLanguage.En, AppLanguageHelper.ResolvePreference("en", CultureInfo.GetCultureInfo("zh-CN")));
    }

    [Fact]
    public void AppNameAndTitle_MatchExpectedNamesPerLanguage()
    {
        Assert.Equal("OK脚本管家", Loc.Get("App_Name", AppLanguage.ZhHans));
        Assert.Equal("OK腳本管家", Loc.Get("App_Name", AppLanguage.ZhHant));
        Assert.Equal("OK-Manager", Loc.Get("App_Name", AppLanguage.En));

        Loc.SetLanguage(AppLanguage.ZhHans);
        Assert.Equal("OK脚本管家 v1.2.3", Loc.Format("App_WindowTitle", "1.2.3"));

        Loc.SetLanguage(AppLanguage.ZhHant);
        Assert.Equal("OK腳本管家 v1.2.3", Loc.Format("App_WindowTitle", "1.2.3"));

        Loc.SetLanguage(AppLanguage.En);
        Assert.Equal("OK-Manager v1.2.3", Loc.Format("App_WindowTitle", "1.2.3"));
    }

    [Fact]
    public void AllLanguages_HaveIdenticalTranslationKeys()
    {
        var zhHansKeys = Loc.GetKeys(AppLanguage.ZhHans).ToHashSet(StringComparer.Ordinal);
        var zhHantKeys = Loc.GetKeys(AppLanguage.ZhHant).ToHashSet(StringComparer.Ordinal);
        var enKeys = Loc.GetKeys(AppLanguage.En).ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(zhHansKeys);
        Assert.Empty(zhHansKeys.Except(zhHantKeys));
        Assert.Empty(zhHantKeys.Except(zhHansKeys));
        Assert.Empty(zhHansKeys.Except(enKeys));
        Assert.Empty(enKeys.Except(zhHansKeys));
    }

    [Fact]
    public void DailyResetSchedule_FormatDayHeader_ReflectsActiveLanguage()
    {
        var today = new DateOnly(2026, 12, 2);

        Loc.SetLanguage(AppLanguage.ZhHans);
        Assert.StartsWith("今天 · 2026-12-02", DailyResetSchedule.FormatDayHeader(today, today));

        Loc.SetLanguage(AppLanguage.ZhHant);
        Assert.Contains("週三", DailyResetSchedule.FormatDayHeader(today, today));

        Loc.SetLanguage(AppLanguage.En);
        Assert.Equal("Today · 2026-12-02 (Wed)", DailyResetSchedule.FormatDayHeader(today, today));
    }

    [Fact]
    public void AllCatalogManifests_ProvideEnglishAndTraditionalChineseTranslations()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var scriptsDir = Path.Combine(repoRoot, "scripts");
        var paths = new AppPaths(repoRoot);
        var result = new ManifestService(paths).LoadAll();

        Assert.Empty(result.Errors);
        Assert.NotEmpty(result.Manifests);
        foreach (var m in result.Manifests)
        {
            Assert.False(string.IsNullOrWhiteSpace(m.GetLocalizedName(AppLanguage.ZhHans)), m.Id);
            Assert.False(string.IsNullOrWhiteSpace(m.GetLocalizedName(AppLanguage.ZhHant)), m.Id);
            Assert.False(string.IsNullOrWhiteSpace(m.GetLocalizedName(AppLanguage.En)), m.Id);
            Assert.NotEqual(m.Name, m.GetLocalizedName(AppLanguage.En));
            Assert.NotEqual(m.Description, m.GetLocalizedDescription(AppLanguage.En));
        }
    }

    [Fact]
    public void AppState_CopyFrom_PreservesLanguagePreference()
    {
        var src = new AppState { LanguagePreference = "zh-Hant" };
        var dst = new AppState();
        dst.CopyFrom(src);
        Assert.Equal("zh-Hant", dst.LanguagePreference);
    }
}
