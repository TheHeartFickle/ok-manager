using System.Security.Principal;
using ScriptManager.Core.Models;
using ScriptManager.Win32;

namespace ScriptManager.Tests;

public sealed class ChildSessionSupportTests
{
    [Theory]
    [InlineData("S-1-5-21-1111111111-2222222222-3333333333-1001", true)]
    [InlineData("S-1-12-1-1111111111-2222222222-3333333333-4444444444", true)]
    [InlineData("S-1-5-18", false)] // SYSTEM
    [InlineData("S-1-5-19", false)] // LOCAL SERVICE
    [InlineData("S-1-5-20", false)] // NETWORK SERVICE
    [InlineData("S-1-5-90-0-15", false)] // DWM-15
    [InlineData("S-1-5-96-0-15", false)] // UMFD-15
    public void IsUserAccountSid_AcceptsOnlyRealUsers(string sid, bool expected)
    {
        Assert.Equal(expected, ChildSessionProcessLauncher.IsUserAccountSid(new SecurityIdentifier(sid)));
    }

    [Fact]
    public void IsUserAccountSid_RejectsUnknownAccount()
    {
        Assert.False(ChildSessionProcessLauncher.IsUserAccountSid(null));
    }

    private static readonly Version Win11 = new(10, 0, 22631);

    [Fact]
    public void EvaluateSystemSupport_Rejects32BitWindows()
    {
        Assert.False(ChildSessionEnvironmentService.EvaluateSystemSupport(is64Bit: false, Win11, hasChildSessionApi: true));
    }

    [Fact]
    public void EvaluateSystemSupport_RejectsWindows7AndOlder()
    {
        Assert.False(ChildSessionEnvironmentService.EvaluateSystemSupport(is64Bit: true, new Version(6, 1, 7601), hasChildSessionApi: true));
    }

    [Fact]
    public void EvaluateSystemSupport_RequiresChildSessionApi()
    {
        Assert.False(ChildSessionEnvironmentService.EvaluateSystemSupport(is64Bit: true, Win11, hasChildSessionApi: false));
        Assert.True(ChildSessionEnvironmentService.EvaluateSystemSupport(is64Bit: true, Win11, hasChildSessionApi: true));
    }

    [Theory]
    [InlineData(@"C:\Windows\System32\termsrv.dll", true)]
    [InlineData(@"c:\windows\system32\TERMSRV.DLL", true)]
    [InlineData(@"C:\Program Files\RDP Wrapper\rdpwrap.dll", false)]
    [InlineData(@"C:\Windows\System32\rdpwrap.dll", false)]
    public void IsNativeTermServiceDll_DetectsReplacedServiceDll(string serviceDll, bool expected)
    {
        Assert.Equal(expected, ChildSessionEnvironmentService.IsNativeTermServiceDll(serviceDll, @"C:\Windows\System32"));
    }

    [Fact]
    public void DescribeRdpServiceState_NamesTheServiceDll()
    {
        Assert.Contains("ServiceDll=", ChildSessionEnvironmentService.DescribeRdpServiceState());
    }

    [Fact]
    public void CheckSystemSupport_AllowsThisMachine()
    {
        // The test machine is 64-bit Windows 10/11 with the Child Session API, whatever its edition.
        Assert.True(ChildSessionEnvironmentService.CheckSystemSupport().IsSupported);
    }

    [Fact]
    public void IsHomeEdition_UsesRemoteConnectionsPolicyWhenAvailable()
    {
        Assert.True(ChildSessionEnvironmentService.IsHomeEdition(false, "Professional", 0x30));
        Assert.False(ChildSessionEnvironmentService.IsHomeEdition(true, "Core", 0x65));
    }

    [Theory]
    [InlineData("Core", 0x65u)]
    [InlineData("CoreSingleLanguage", 0x64u)]
    [InlineData("CoreCountrySpecific", 0x63u)]
    [InlineData("CoreN", 0x62u)]
    [InlineData("Cloud", 0xB2u)]
    [InlineData("HomePremium", 0x03u)]
    [InlineData("Starter", 0x0Bu)]
    public void IsHomeEdition_FallbackDetectsHomeAndCoreEditions(string editionId, uint productType)
    {
        Assert.True(ChildSessionEnvironmentService.IsHomeEdition(null, editionId, productType));
        Assert.True(ChildSessionEnvironmentService.IsHomeEdition(null, editionId, null));
    }

    [Theory]
    [InlineData("Professional", 0x30u)]
    [InlineData("Enterprise", 0x04u)]
    [InlineData("Education", 0x79u)]
    [InlineData("ProfessionalWorkstation", 0xA1u)]
    [InlineData("ServerStandard", 0x07u)]
    public void IsHomeEdition_FallbackIgnoresProEnterpriseEducationServer(string editionId, uint productType)
    {
        Assert.False(ChildSessionEnvironmentService.IsHomeEdition(null, editionId, productType));
        Assert.False(ChildSessionEnvironmentService.IsHomeEdition(null, editionId, null));
    }

    [Fact]
    public void EnvironmentStatus_IsNotReadyWhenSystemVersionUnsupported()
    {
        var status = new ChildSessionEnvironmentStatus
        {
            IsWindows64Bit = true,
            IsSystemVersionSupported = false,
            SystemVersionDisplay = "Windows 11 Home",
            IsChildSessionsEnabled = true,
            IsTermServiceRunning = true,
            IsScheduleServiceRunning = true
        };

        Assert.False(status.IsReady);
    }

    [Fact]
    public void CheckSystemSupport_ReportsCurrentMachineWithoutThrowing()
    {
        var support = ChildSessionEnvironmentService.CheckSystemSupport();
        Assert.False(string.IsNullOrWhiteSpace(support.OsDisplayName));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData("1", true)]
    [InlineData("0", false)]
    [InlineData(null, false)]
    public void EvaluateRdpHardwareGpuPolicyValue_MatchesOnlyOne(object? rawValue, bool expected)
    {
        Assert.Equal(expected, ChildSessionEnvironmentService.EvaluateRdpHardwareGpuPolicyValue(rawValue));
    }

    [Fact]
    public void FormatRdpUser_PrefersMicrosoftAccountInternetIdentity()
    {
        var (domain, user) = RdpChildSessionHost.FormatRdpUser(
            isInternetIdentity: true,
            internetProvider: "MicrosoftAccount",
            internetPrincipal: "alice@outlook.com",
            upn: null,
            userDomain: "MYPC",
            userName: "alice");

        Assert.Equal("MicrosoftAccount", domain);
        Assert.Equal("alice@outlook.com", user);
    }

    [Fact]
    public void FormatRdpUser_UsesUpnForAzureAdAccounts()
    {
        var (domain, user) = RdpChildSessionHost.FormatRdpUser(
            isInternetIdentity: false,
            internetProvider: null,
            internetPrincipal: null,
            upn: "alice@contoso.com",
            userDomain: "AzureAD",
            userName: "AliceSmith");

        Assert.Equal("AzureAD", domain);
        Assert.Equal("alice@contoso.com", user);
    }

    [Fact]
    public void FormatRdpUser_UsesDomainAndUserNameForLocalAndAdAccounts()
    {
        var (domain, user) = RdpChildSessionHost.FormatRdpUser(
            isInternetIdentity: false,
            internetProvider: null,
            internetPrincipal: null,
            upn: null,
            userDomain: "MYPC",
            userName: "bob");

        Assert.Equal("MYPC", domain);
        Assert.Equal("bob", user);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(null, true)]
    [InlineData("0", true)]
    public void EvaluateLimitBlankPasswordUseValue_TreatsMissingOrInvalidAsBlocked(object? rawValue, bool expected)
    {
        Assert.Equal(expected, RdpChildSessionHost.EvaluateLimitBlankPasswordUseValue(rawValue));
    }

    [Theory]
    [InlineData("", true, true)]
    [InlineData(null, true, true)]
    [InlineData("", false, false)]
    [InlineData("secret", true, false)]
    [InlineData("secret", false, false)]
    public void ShouldRejectBlankPassword_OnlyWhenBlankAndPolicyBlocks(string? password, bool blocked, bool expected)
    {
        Assert.Equal(expected, RdpChildSessionHost.ShouldRejectBlankPassword(password, blocked));
    }

    [Fact]
    public void BlankPasswordBlockedException_IsInvalidOperationWithLocalizedMessage()
    {
        var ex = new BlankPasswordBlockedException();
        Assert.IsAssignableFrom<InvalidOperationException>(ex);
        // Other tests switch the UI language in parallel, so only check that the key was resolved.
        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
        Assert.NotEqual("Child_BlankPasswordBlocked", ex.Message);
    }

    [Fact]
    public void ResolveCurrentRdpUser_ReturnsNonEmptyUserName()
    {
        var (_, userName) = RdpChildSessionHost.ResolveCurrentRdpUser();
        Assert.False(string.IsNullOrWhiteSpace(userName));
    }

    [Fact]
    public void BuildSchtasksCliCreateArguments_FormatsSystemTaskWithoutXml()
    {
        var args = ChildSessionProcessLauncher.BuildSchtasksCliCreateArguments(
            "OKManager_ChildAgent_abc",
            @"C:\Program Files\OK-Manager\OK-Manager.exe",
            6,
            "OKManager.ChildAgent.123");

        Assert.Contains("/Create", args);
        Assert.Contains("/TN \"OKManager_ChildAgent_abc\"", args);
        Assert.Contains("/RU SYSTEM", args);
        Assert.Contains("/RL HIGHEST", args);
        Assert.Contains("--launch-child-agent 6 OKManager.ChildAgent.123", args);
        Assert.DoesNotContain("/XML", args);
    }

    [Fact]
    public void BuildOneShotServiceBinaryPath_QuotesExePipeAndServiceName()
    {
        var binPath = ChildSessionProcessLauncher.BuildOneShotServiceBinaryPath(
            @"C:\Program Files\OK-Manager\OK-Manager.exe",
            6,
            "OKManager.ChildAgent.123",
            "OKManagerChildAgent_abc");

        Assert.Equal(
            "\"C:\\Program Files\\OK-Manager\\OK-Manager.exe\" --launch-child-agent-service 6 \"OKManager.ChildAgent.123\" \"OKManagerChildAgent_abc\"",
            binPath);
    }
}
