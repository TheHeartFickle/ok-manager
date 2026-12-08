using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;
using ScriptManager.Core.Services;

namespace ScriptManager.App.ViewModels;

/// <summary>The About page: the running version and links to the project's website, community, source and sponsor page.</summary>
public partial class AboutViewModel : ViewModelBase
{
    public const string WebsiteUrl = "https://ok-script.com/ok-manager/";
    public const string CommunityUrl = "https://ok-script.com/community/?project=ok-manager";
    public const string GitHubUrl = "https://github.com/ok-oldking/ok-manager";
    public const string SponsorUrl = "https://afdian.com/a/ok-oldking";

    public string VersionText => $"v{AppUpdateService.CurrentVersion}";

    [RelayCommand]
    private void OpenLink(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}
