namespace ScriptManager.Core.Localization;

internal static partial class Translations
{
    public static readonly IReadOnlyDictionary<string, string> En = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // App & Navigation
        ["App_Name"] = "OK-Manager",
        ["App_Subtitle"] = "Script Manager & Child Session Isolation",
        ["App_WindowTitle"] = "OK-Manager v{0}",
        ["Nav_Scripts"] = "Projects",
        ["Nav_Reports"] = "Reports",
        ["Nav_Logs"] = "Live Logs",
        ["Nav_ChildSession"] = "Child Session",
        ["Nav_Emulator"] = "Emulators",
        ["Nav_Settings"] = "Settings",
        ["Nav_NewVersionBadge"] = "Update",

        ["Nav_About"] = "About",

        ["About_Title"] = "About",

        ["About_Subtitle"] = "Version, website and community",

        ["About_Version"] = "Version",

        ["About_LinksTitle"] = "Links",

        ["About_Website"] = "Website & docs",

        ["About_Community"] = "Community",

        ["About_GitHub"] = "GitHub source code",

        ["About_Sponsor"] = "Sponsor on Afdian",

        // Common
        ["Common_Ready"] = "Ready",
        ["Common_Ok"] = "OK",
        ["Common_Cancel"] = "Cancel",
        ["Common_Close"] = "Close",
        ["Common_Save"] = "Save",
        ["Common_Clear"] = "Clear",
        ["Common_Refresh"] = "Refresh",
        ["Common_Back"] = "Back",
        ["Common_Select"] = "Select",
        ["Common_Enable"] = "Enable",
        ["Common_Start"] = "Start",
        ["Common_Stop"] = "Stop",
        ["Common_Unknown"] = "Unknown",
        ["Common_None"] = "None",
        ["Common_Yes64Bit"] = "Yes (64-bit)",
        ["Common_No"] = "No",
        ["Common_Enabled"] = "Enabled",
        ["Common_Disabled"] = "Disabled",
        ["Common_Connected"] = "Connected",
        ["Common_Disconnected"] = "Disconnected",
        ["Common_Connecting"] = "Connecting...",
        ["Common_ConnectionError"] = "Connection error",
        ["Common_MainDesktop"] = "Main Desktop",
        ["Common_ChildSession"] = "Child Session",
        ["Common_System"] = "System",

        // Projects / Scripts
        ["Scripts_Title"] = "Projects",
        ["Scripts_AddProjectBtn"] = "+ Add Built-in Project",
        ["Scripts_AddBtn"] = "Add Project",
        ["Scripts_AddBuiltInItem"] = "Built-in project…",
        ["Scripts_AddCustomItem"] = "Custom script…",
        ["Scripts_GroupQueued"] = "In queue · {0}",
        ["Scripts_GroupNotQueued"] = "Not in queue · {0}",
        ["Scripts_GroupDragHint"] = "Drag cards to reorder within a group; use a card's switch to move it between groups",
        ["Scripts_QueueToggleName"] = "Add to queue",
        ["Scripts_CheckAllUpdates"] = "Check All Updates",
        ["Scripts_UpdateAllFmt"] = "Update All ({0})",
        ["Scripts_Loading"] = "Loading projects...",
        ["Scripts_EmptyTitle"] = "No projects added yet",
        ["Scripts_EmptyHint"] = "Add a built-in project to download, install and run it, or add your own script.",
        ["Scripts_BannerEmpty"] = "No projects added yet",
        ["Scripts_BannerCount"] = "{0} project(s) added",
        ["Scripts_BannerCountWithWarnings"] = "{0} project(s) added ({1} manifest warning(s)).",
        ["Scripts_QueueToggleTooltip"] = "Toggle whether this project runs in the queue",
        ["Scripts_QueueTaskTooltip"] = "Task to run in queue",
        ["Scripts_ResolutionTooltip"] = "Resize game window before running the task",
        ["Scripts_SessionModeTooltip"] = "Select execution session mode",
        ["Scripts_DesktopSessionSingle"] = "PC Desktop Session (single choice)",
        ["Scripts_EmulatorInstancesMulti"] = "Emulator Instances (multi-select, run in order)",
        ["Scripts_NoEmulatorOptionsHint"] = "No emulator instances detected. Open Emulators or click Refresh to scan.",
        ["Scripts_RunReport"] = "Run Report",
        ["Scripts_RunReportTooltip"] = "Open the latest run report with screenshots, stuck detection, and errors",
        ["Scripts_NoReportYet"] = "No run report yet: it is created when the project runs",
        ["Scripts_Uninstall"] = "Uninstall",
        ["Scripts_UninstallTooltip"] = "Delete installed files and remove from list",
        ["Scripts_AddDialogTitle"] = "Add Built-in Project",
        ["Scripts_AddDialogSubtitle"] = "Projects OK-Manager can download, install and update for you",
        ["Scripts_SearchProjectsPlaceholder"] = "Search projects by name or description...",
        ["Scripts_NoMatchingProjects"] = "No matching projects found.",
        ["Scripts_AllProjectsAdded"] = "All available projects have been added.",
        ["Scripts_ChooseSourceTitle"] = "Choose Source",
        ["Scripts_ChooseSourceSubtitle"] = "Where should {0} be installed from? Selecting a download source starts installation immediately.",
        ["Scripts_CdkDialogTitle"] = "Enter MirrorChyan CDK",
        ["Scripts_CdkDialogSubtitle"] = "{0} downloads and updates via MirrorChyan and requires a valid CDK. One CDK works for all MirrorChyan projects and is stored locally only.",
        ["Scripts_CdkPlaceholder"] = "Enter CDK",
        ["Scripts_ShowCdk"] = "Show CDK",
        ["Scripts_GetCdkLink"] = "No CDK yet? Get one at MirrorChyan",
        ["Scripts_QueueNotQueued"] = "Skip",
        ["Scripts_QueueRunProject"] = "Run",
        ["Scripts_NoResize"] = "Don't resize",
        ["Scripts_TargetSelect"] = "Select targets",
        ["Scripts_TargetNone"] = "No targets selected",
        ["Scripts_TargetEmulatorsCount"] = "{0} emulator(s)",
        ["Scripts_TargetDesktopAndEmulators"] = "{0} + {1} emulator(s)",
        ["Scripts_TargetOrder"] = "Order: {0}",
        ["Scripts_InstallBtn"] = "Install",
        ["Scripts_UpdateBtn"] = "Update",
        ["Scripts_ReinstallBtn"] = "Reinstall",
        ["Scripts_BadgeRunning"] = "Running",
        ["Scripts_BadgeInstalling"] = "Installing...",
        ["Scripts_BadgeChecking"] = "Checking...",
        ["Scripts_BadgeStopping"] = "Stopping...",
        ["Scripts_BadgeUninstalling"] = "Uninstalling...",
        ["Scripts_BadgeError"] = "Error",
        ["Scripts_BadgeInstalled"] = "Installed",
        ["Scripts_BadgeNotInstalled"] = "Not Installed",
        ["Scripts_QueueBadgeRunning"] = "Running",
        ["Scripts_QueueBadgeSucceeded"] = "Completed",
        ["Scripts_QueueBadgeFailed"] = "Failed",
        ["Scripts_QueueBadgeCancelled"] = "Cancelled",
        ["Scripts_QueueBadgeQueued"] = "Queued",
        ["Scripts_LocalLabel"] = "Local",
        ["Scripts_InstalledLocal"] = "Installed (Local)",
        ["Scripts_LatestVersionFmt"] = "{0}  ->  Latest: {1}",
        ["Scripts_CatalogBadgeGameHasApp"] = "Already added for this game",
        ["Scripts_CatalogBadgeGameDetected"] = "Game detected",
        ["Scripts_CatalogSourcesPrefix"] = "Sources: {0}",
        ["Scripts_CatalogLocalInstall"] = "Local Install",
        ["Source_Title_MirrorChyan"] = "Download from MirrorChyan",
        ["Source_Title_Netdisk"] = "Download from Netdisk",
        ["Source_ShareBaidu"] = "Open Baidu Netdisk",
        ["Source_ShareQuark"] = "Open Quark Netdisk",
        ["Source_Title_GitHub"] = "Download from GitHub",
        ["Source_Title_DirectUrl"] = "Download from Direct URL",
        ["Source_Title_GitCheckout"] = "Use Local Git Clone",
        ["Source_Title_Local"] = "Use Existing Local Install",
        ["Source_Desc_MirrorChyan"] = "Fast CDN downloads and online updates. Requires a MirrorChyan CDK.",
        ["Source_Desc_Netdisk"] = "After downloading and installing manually from Netdisk, click \"Use Existing Local Install\".",
        ["Source_Desc_GitHub_OkScript"] = "Free full package from GitHub Releases ({0}), with incremental git updates afterwards.",
        ["Source_Desc_GitHub_Other"] = "Free full package from GitHub Releases ({0}), re-downloaded on updates.",
        ["Source_Desc_GitCheckout"] = "Select a git-cloned source repository. Updates via git pull and installs dependencies with pip (requires Git and Python).",
        ["Source_Desc_Local"] = "Select an existing folder on your PC (e.g., manually installed or extracted package). No initial download; supports online updates.",
        ["Source_Action_Netdisk"] = "Download from Netdisk",
        ["Source_Action_Local"] = "Select Folder",
        ["Source_Action_GitCheckout"] = "Select Repo",
        ["Source_Action_Download"] = "Add & Download",
        ["Source_Short_MirrorChyan"] = "MirrorChyan",
        ["Source_Short_GitHub"] = "GitHub",
        ["Source_Short_DirectUrl"] = "Direct URL",
        ["Source_Short_GitCheckout"] = "Git Clone",
        ["Source_Short_Local"] = "Local",
        ["Source_Describe_MirrorChyan"] = "MirrorChyan: {0}",
        ["Source_Describe_Local"] = "Existing local install",
        ["Source_Describe_GitCheckout"] = "Local Git Clone",
        ["Source_Describe_GitHub"] = "GitHub Repo: {0}",
        ["Source_Describe_DirectUrl"] = "Direct URL: {0}",
        ["Scripts_PickGitFolder"] = "Select git repository folder for {0}",
        ["Scripts_PickInstallFolder"] = "Select installation folder for {0}",
        ["Scripts_LocalExeNotFound"] = "Could not find {1} in \"{0}\". Please select the installation folder for {2}.",
        ["Scripts_DownloadCancelledRetry"] = "Download cancelled. You can choose another source.",
        ["Scripts_DownloadFailedFmt"] = "Download/install failed: {0}",
        ["Scripts_UninstallUnsafeFmt"] = "Cannot uninstall: {0}",
        ["Scripts_UninstallConfirmFiles"] = "This will permanently delete the installation folder of \"{0}\" and all files inside it (including configs). This cannot be undone:\n\n{1}",
        ["Scripts_UninstallConfirmGit"] = "\"{0}\" will be removed from the list. Files in the git repository will not be deleted:\n\n{1}",
        ["Custom_AddScriptBtn"] = "+ Add Custom Script",
        ["Custom_AddScriptTooltip"] = "Run your own .exe, .bat, .cmd, .ps1 or .py file, or a shortcut to one",
        ["Scripts_AddProjectTooltip"] = "Choose from the projects OK-Manager can download, install and update",
        ["Custom_AddTitle"] = "Add Custom Script",
        ["Custom_EditTitle"] = "Edit Custom Script",
        ["Custom_AddButton"] = "Add",
        ["Custom_FormSubtitle"] = "Filled in from the file. Usually you can just click Add.",
        ["Custom_NameLabel"] = "Name",
        ["Custom_ScriptLabel"] = "Script",
        ["Custom_Change"] = "Change…",
        ["Custom_ArgumentsLabel"] = "Arguments",
        ["Custom_ArgumentsPlaceholder"] = "Optional",
        ["Custom_WorkingDirLabel"] = "Working directory",
        ["Custom_Browse"] = "Browse…",
        ["Custom_GameLabel"] = "Game to track (optional)",
        ["Custom_GameHint"] = "Like built-in projects: run reports screenshot the game window, and the run does not wait for the game to close.",
        ["Custom_GamePlaceholder"] = "Game process, e.g. StarRail.exe",
        ["Custom_GameChoose"] = "Choose…",
        ["Custom_GameNoSuggestions"] = "No open game windows found. Start the game, or use Browse to pick its program.",
        ["Custom_GameBrowseTooltip"] = "Pick the game's .exe",
        ["Custom_GameClear"] = "Clear",
        ["Custom_GameRunningFmt"] = "{0} — open: {1}",
        ["Custom_GameInstalledFmt"] = "{0} — installed, used by {1}",
        ["Custom_GameKnownFmt"] = "{0} — used by {1}",
        ["Custom_Advanced"] = "Advanced",
        ["Custom_GameTitleLabel"] = "Game window title",
        ["Custom_GameTitlePlaceholder"] = "Optional, parts separated by |",
        ["Custom_CompletionLabel"] = "Finished when output matches",
        ["Custom_CompletionHint"] = "For scripts that never exit: when a line of output matches this regular expression, the queue stops the script and counts the run as successful.",
        ["Custom_CompletionPlaceholder"] = "Optional regular expression",
        ["Custom_PickScript"] = "Choose a script to run",
        ["Custom_PickWorkingDir"] = "Choose the working directory",
        ["Custom_PickGame"] = "Choose the game's program",
        ["Custom_Edit"] = "Edit",
        ["Custom_EditTooltip"] = "Change this custom script's settings",
        ["Custom_EditWhileRunning"] = "Stop the run or the queue before editing.",
        ["Custom_Remove"] = "Remove",
        ["Custom_RemoveTooltip"] = "Remove from the list; the script file is kept",
        ["Custom_RemoveDialogTitle"] = "Remove {0}",
        ["Custom_RemoveConfirm"] = "\"{0}\" will be removed from the list. The script file will not be deleted:\n\n{1}",
        ["Custom_SourceSummary"] = "Custom script: {0}",
        ["Custom_FileNotFound"] = "File not found: {0}",
        ["Custom_ShortcutUnreadable"] = "Could not find the program this shortcut opens: {0}",
        ["Custom_UnsupportedType"] = "{0} cannot be run as a script. Supported: {1}",
        ["Custom_NameRequired"] = "Enter a name.",
        ["Custom_WorkingDirNotFound"] = "Working directory not found: {0}",
        ["Custom_BadPattern"] = "Invalid regular expression: {0}",
        ["Custom_PythonNotFound"] = "No Python found to run {0}. Install Python, or create a .venv next to the script.",
        ["Scripts_UninstallConfirmNoFiles"] = "\"{0}\" has no installed files and will be removed from the list.",
        ["Scripts_UninstallDialogTitle"] = "Uninstall {0}",
        ["Scripts_DeletingFiles"] = "Deleting installed files...",
        ["Scripts_UninstallFailedFmt"] = "Uninstall failed: {0} (make sure the program is closed)",
        ["Scripts_DailyCompletedIssues"] = "Today {0} Completed ({1} issue(s))",
        ["Scripts_DailyCompleted"] = "Today {0} Completed",
        ["Scripts_DailyFailedCode"] = "Today {0} Failed (exit code {1})",
        ["Scripts_DailyFailedMsg"] = "Today {0} Failed: {1}",
        ["Scripts_DailyStopped"] = "Today {0} Stopped",
        ["Scripts_OpenReportFailed"] = "Failed to open run report: {0}",

        // Queue
        ["Queue_Title"] = "Run Queue",
        ["Scripts_RunAlone"] = "Open",
        ["Scripts_RunAloneTip"] = "Open {0} only, without running tasks",
        ["Scripts_QueueTimeoutWatermark"] = "Timeout (min)",
        ["Scripts_QueueTimeoutTooltip"] = "Queue run timeout in minutes (1-10080); leave empty for no limit. On timeout the project is terminated and the queue continues.",
        ["Scripts_QueueTimeoutInvalid"] = "Enter whole minutes between 1 and 10080, or leave empty for no limit.",
        ["Scripts_More"] = "More",
        ["Scripts_OpenHomepage"] = "Open the project page on GitHub",
        ["Queue_StopBtn"] = "Stop Queue",
        ["Queue_StoppingBtn"] = "Stopping…",
        ["Queue_StartTip"] = "Run every project switched on below, in list order",        ["Queue_ViewChildSession"] = "View Child Session",        ["Queue_ViewChildSessionTip"] = "Show the Child Session preview window, where the projects run",
        ["Queue_StartBtn"] = "Start Queue",
        ["Queue_Idle"] = "Queue idle",
        ["Queue_EmptyHint"] = "Select a task on any project card to add it to the queue",
        ["Queue_AllCompleted"] = "{0} project(s) · all done today",
        ["Queue_PendingAndSkipped"] = "{0} project(s) · {1} pending · {2} done today",
        ["Queue_QueuedOrder"] = "{0} project(s) · run in list order",
        ["Queue_AutoRun_Never"] = "Never",
        ["Queue_AutoRun_Immediate"] = "Immediately after app starts",
        ["Queue_AutoRun_After15Min"] = "15 minutes after app starts",
        ["Queue_AutoRun_After1Hour"] = "1 hour after app starts",
        ["Queue_AutoRun_After15MinIdle"] = "After 15 minutes computer is idle",
        ["Queue_AutoRunTriggeredLog"] = "Auto-running configured queue ({0}).",

        // Tray
        ["Tray_ShowWindow"] = "Show Window",
        ["Tray_StartQueue"] = "Start Queue",
        ["Tray_StopQueue"] = "Stop Queue",
        ["Tray_Exit"] = "Exit",
        ["Close_DialogTitle"] = "Close OK-Manager",
        ["Close_DialogMessage"] = "Minimize to the system tray instead? The default action is to exit.",
        ["Close_MinimizeToTray"] = "Minimize to Tray",
        ["Close_ExitApp"] = "Exit",
        ["Close_DontAskAgain"] = "Don't ask again",
        ["Close_RunningTasksTitle"] = "Tasks Still Running",
        ["Close_RunningTasksMessage"] = "Tasks are still running. Exiting will stop all running tasks. Are you sure you want to stop them and exit?",
        ["Close_StopAndExit"] = "Stop & Exit",

        // Reports
        ["Reports_Title"] = "Run Reports",
        ["Reports_OpenFolder"] = "Open Reports Folder",
        ["Reports_EmptyTitle"] = "No runs in the last 7 days",
        ["Reports_EmptyHint"] = "After running a project or queue from Projects, daily summaries and individual project reports will appear here.",
        ["Reports_ViewReport"] = "View Report",
        ["Reports_SubtitleEmpty"] = "Day resets at {0} daily. Keeps the last 7 days of run history and reports.",
        ["Reports_SubtitleCount"] = "{0} run(s) in the last 7 days (day resets at {1}). Click a run to expand project reports.",
        ["Reports_Expand"] = "Expand",
        ["Reports_Collapse"] = "Collapse",
        ["Reports_QueueRun"] = "Queue Run",
        ["Reports_SingleRun"] = "Single Run",
        ["Reports_QueueRunTitle"] = "Queue Run · {0} project(s)",
        ["Reports_OutcomeSucceeded"] = "Completed",
        ["Reports_OutcomePartialFailed"] = "Partial Failure",
        ["Reports_OutcomeFailed"] = "Failed",
        ["Reports_OutcomeCancelled"] = "Stopped",
        ["Reports_ItemSucceeded"] = "Succeeded",
        ["Reports_ItemFailed"] = "Failed",
        ["Reports_ItemCancelled"] = "Cancelled",
        ["Reports_IssueFound"] = "{0} issue(s)",
        ["Reports_NoIssues"] = "No issues",
        ["Reports_DayRuns"] = "{0} run(s)",
        ["Reports_DayOk"] = "{0} succeeded",
        ["Reports_DayFail"] = "{0} failed",
        ["Reports_DayStop"] = "{0} stopped",
        ["Reports_DurationHms"] = "{0}h {1}m {2}s",
        ["Reports_DurationMs"] = "{0}m {1}s",
        ["Reports_DurationS"] = "{0}s",
        ["Reports_FileNotFound"] = "Report file not found (it may have been cleaned up or reporting was disabled).",
        ["Reports_OpenFailed"] = "Failed to open report: {0}",
        ["Reports_OpenFolderFailed"] = "Failed to open reports folder: {0}",
        ["Date_Today"] = "Today",
        ["Date_Yesterday"] = "Yesterday",
        ["Date_Mon"] = "Mon",
        ["Date_Tue"] = "Tue",
        ["Date_Wed"] = "Wed",
        ["Date_Thu"] = "Thu",
        ["Date_Fri"] = "Fri",
        ["Date_Sat"] = "Sat",
        ["Date_Sun"] = "Sun",

        // Logs
        ["Logs_Title"] = "Live Logs",
        ["Logs_Subtitle"] = "Streams stdout and stderr in real time and saves daily log files locally.",
        ["Logs_ClearView"] = "Clear View",
        ["Logs_ExportLogs"] = "Export Logs",
        ["Logs_Exporting"] = "Packaging latest day's logs and reports...",
        ["Logs_ExportDone"] = "Exported logs: {0} ({1:F2} MB)",
        ["Logs_ExportDoneTrimmed"] = "Exported logs: {0} ({1:F2} MB, removed {2} older report(s) to stay within 20 MB)",
        ["Logs_ExportNoFiles"] = "No log or report files found to export.",
        ["Logs_ExportFailed"] = "Failed to export logs: {0}",
        ["Logs_OpenFolder"] = "Open Logs Folder",
        ["Logs_ScriptLabel"] = "Script:",
        ["Logs_LevelLabel"] = "Level:",
        ["Logs_SearchPlaceholder"] = "Search logs...",
        ["Logs_AutoScroll"] = "Auto-scroll",
        ["Logs_FilterAll"] = "All",
        ["Logs_LevelInfo"] = "Info",
        ["Logs_LevelStdOut"] = "StdOut",
        ["Logs_LevelStdErr"] = "StdErr",
        ["Logs_LevelWarning"] = "Warning",
        ["Logs_LevelError"] = "Error",

        // Child Session
        ["Child_Title"] = "Windows Child Session",
        ["Child_CheckEnv"] = "Check Environment",
        ["Child_RepairEnv"] = "One-Click Repair",
        ["Child_EnvCardTitle"] = "Environment Check",
        ["Child_Label64Bit"] = "Windows 64-bit:",
        ["Child_LabelSystemVersion"] = "Windows Version:",
        ["Child_LabelWts"] = "Child Sessions (WTS):",
        ["Child_LabelRdpHardwareGpu"] = "RDP Hardware GPU:",
        ["Child_LabelTermService"] = "Remote Desktop (TermService):",
        ["Child_LabelScheduleService"] = "Task Scheduler (Schedule):",
        ["Child_LabelActiveSession"] = "Active Session ID:",
        ["Child_LabelAgentPipe"] = "Session Agent (Named Pipe):",
        ["Child_RdpCardTitle"] = "Loopback RDP Session Control",
        ["Child_LabelConnectionState"] = "Connection Status:",
        ["Child_LabelResolution"] = "Desktop Resolution:",
        ["Child_ConnectBtn"] = "Connect",
        ["Child_DisconnectBtn"] = "Disconnect",
        ["Child_LogoffOtherSessionsBtn"] = "Log Off Other Sessions",
        ["Child_NoOtherSessions"] = "No other user sessions found to log off.",
        ["Child_LogoffOtherConfirmTitle"] = "Confirm Log Off Other Sessions",
        ["Child_LogoffOtherConfirmMsg"] = "Found {0} other session(s) belonging to the current user (excluding main desktop and services):\n\n{1}\n\nLog off these sessions? Any scripts or apps running in them will be closed.",
        ["Child_LogoffOtherConfirmBtn"] = "Log Off",
        ["Child_LogoffOtherSuccess"] = "Requested logoff for {0} session(s): {1}.",
        ["Child_LogoffOtherPartial"] = "Requested logoff for {0} session(s); {1} failed. Check logs for details.",
        ["Child_ShowPreviewBtn"] = "Show Preview",
        ["Child_HidePreviewBtn"] = "Hide Preview",
        ["Child_NotChecked"] = "Not checked",
        ["Child_InitialStatus"] = "Click \"Check Environment\" to check child session readiness.",
        ["Child_EnvReady"] = "Environment is ready. You can connect to a Windows Child Session.",
        ["Child_EnvNotReady"] = "Environment not ready. Go to \"Child Session -> One-Click Repair\" to fix it.",
        ["Child_EnvNotReadyToRun"] = "Windows Child Session environment is not ready. Please go to \"Child Session -> One-Click Repair\" first.",
        ["Child_RepairPromptTitle"] = "Child Session Repair Required",
        ["Child_RepairPromptMessage"] = "Child Session failed to run because the environment is not ready. Please run \"Child Session -> One-Click Repair\":\n\n{0}\n\nRun One-Click Repair now?",
        ["Child_RepairNowBtn"] = "Repair Now",
        ["Child_RestartPromptTitle"] = "Restart Recommended",
        ["Child_RestartPromptMessage"] = "Child Session One-Click Repair completed:\n{0}\n\nSome Windows policies and Remote Desktop service changes require a restart to take full effect. Restart your PC now?",
        ["Child_RestartNowBtn"] = "Restart Now",
        ["Child_RestartFailed"] = "Failed to restart computer: {0}",
        ["Child_SessionIdFmt"] = "Session #{0}",
        ["Child_Res1080p"] = "1920 x 1080 (Recommended)",
        ["Child_Res720p"] = "1280 x 720 (HD)",
        ["Child_Res720pWarning"] = "Most games don't work at 1280 x 720. Choose it only if you are sure.",
        ["Child_Res1440p"] = "2560 x 1440 (2K)",
        ["Child_ResMatchPrimary"] = "Match Primary Monitor",
        ["Child_SystemUnsupportedShort"] = "Unsupported",
        ["Child_UnsupportedAlertTitle"] = "System Upgrade Required",
        ["Child_UnsupportedAlertMessage"] = "Your current system ({0}) does not support Windows Child Sessions. The Child Session needs 64-bit Windows 10 or 11.",
        ["Child_DiagSystemUnsupported"] = "Current system ({0}) does not support Windows Child Sessions. It needs 64-bit Windows 10 or 11.",
        ["Child_DiagHomeEdition"] = "{0} is a Home edition. Windows Home cannot host Remote Desktop for other PCs, but the local Child Session usually still works. If connecting fails, note the error code shown.",
        ["Child_DiagTermServiceDllReplaced"] = "The Remote Desktop service does not run Windows' own termsrv.dll but \"{0}\", usually left by RDP Wrapper or a similar patch. The Child Session fails while it is in place: uninstall the patch, or set HKLM\\SYSTEM\\CurrentControlSet\\Services\\TermService\\Parameters\\ServiceDll back to %SystemRoot%\\System32\\termsrv.dll, then restart the PC.",
        ["Child_ConnectSocketFailed"] = "The Child Session could not reach the Windows Remote Desktop service (error 516). This is not a password problem. Check that the Remote Desktop Services (TermService) service is running and not modified by RDP Wrapper or similar tools, then run One-Click Repair and restart the PC. If it keeps failing, export the logs and send them to us.",
        ["Child_CredCaptionMicrosoft"] = "OK-Manager — Microsoft Account Sign-In",
        ["Child_CredMessageMicrosoft"] = "Enter your Microsoft account password (not Windows Hello PIN) to sign in to the local Child Session. If it does not work, turn off \"Only allow Windows Hello sign-in for Microsoft accounts\" in Windows Settings -> Accounts -> Sign-in options, then sign out and sign back in once with your Microsoft account password.",
        ["Child_CredCaptionAzureAd"] = "OK-Manager — Work or School Account Sign-In",
        ["Child_CredMessageAzureAd"] = "Enter your work or school account password (not Windows Hello PIN) to sign in to the local Child Session.",
        ["Child_CredCaptionLocal"] = "OK-Manager — Local Account Sign-In",
        ["Child_CredMessageLocal"] = "Enter your local Windows account password (not Windows Hello PIN) to sign in to the local Child Session.",
        ["Child_BlankPasswordBlocked"] = "Child Session sign-in was refused: the Windows account has no password and passwordless sign-in was not allowed.",
        ["Child_BlankPasswordPromptTitle"] = "Account Has No Password",
        ["Child_BlankPasswordPromptMessage"] = "Your Windows account has no password, and Windows blocks passwordless accounts from Remote Desktop sign-in, which the Child Session uses.\n\nRecommended: set a password (Settings > Accounts > Sign-in options > Password) and connect again.\n\nOr OK-Manager can turn off the Windows policy \"Accounts: Limit local account use of blank passwords to console logon only\". Warning: this lowers security. Other devices on your network could then sign in to passwordless accounts on this PC (for example through file sharing) without a password. You can turn the policy back on from the Child Session page at any time.\n\nAllow passwordless sign-in and connect now?",
        ["Child_BlankPasswordAllowBtn"] = "Allow and Connect",
        ["Child_BlankPasswordAllowedLog"] = "Turned off the Windows policy that limits blank-password accounts to console logon (LimitBlankPasswordUse = 0) at the user's request.",
        ["Child_BlankPasswordRestoredLog"] = "Turned the Windows policy that limits blank-password accounts to console logon back on (LimitBlankPasswordUse = 1).",
        ["Child_BlankPasswordPolicyFailed"] = "Failed to change the blank-password sign-in policy: {0}",
        ["Child_BlankPasswordAllowedNotice"] = "Passwordless accounts are allowed to sign in remotely on this PC (needed for the Child Session without a password). This lowers security; turn it back off if you set a password or stop using the Child Session.",
        ["Child_BlankPasswordRestoreBtn"] = "Block Passwordless Remote Sign-In Again",

        // Emulator
        ["Emulator_Title"] = "Emulator Manager",
        ["Emulator_ScanRefresh"] = "Scan & Refresh",
        ["Emulator_InstancesTitle"] = "Emulator Instances",
        ["Emulator_EmptyHint"] = "No emulator instances detected. Install MuMu Player or LDPlayer and click \"Scan & Refresh\".",
        ["Emulator_AutoHideWindow"] = "Hide emulator window after launch",
        ["Emulator_AutoHideWindowDesc"] = "Currently supported for MuMu Player 12. Hides the emulator window in the background after OK-Manager starts it without affecting ADB automation.",
        ["Emulator_ResolutionPrefix"] = "Resolution: ",
        ["Emulator_StatusOnline"] = "Running",
        ["Emulator_StatusStarting"] = "Starting...",
        ["Emulator_StatusStartingShort"] = "Starting",
        ["Emulator_StatusStopping"] = "Stopping...",
        ["Emulator_StatusStoppingShort"] = "Stopping",
        ["Emulator_StatusOffline"] = "Stopped",
        ["Emulator_StatusError"] = "Error",
        ["Emulator_InitialStatus"] = "Click \"Scan & Refresh\" to detect local emulator instances.",
        ["Emulator_Scanning"] = "Scanning for local emulator instances...",
        ["Emulator_NoneDetected"] = "No emulator instances detected (supports MuMu, LDPlayer).",
        ["Emulator_DetectedCount"] = "Detected {0} instance(s) ({1} running).",
        ["Emulator_ScanFailed"] = "Failed to scan emulators: {0}",
        ["Emulator_StartingInstance"] = "Starting {0} #{1} ({2})...",
        ["Emulator_StartedInstance"] = "{0} #{1} ({2}) started.",
        ["Emulator_StartFailed"] = "Failed to start {0} #{1}: {2}",
        ["Emulator_StoppingInstance"] = "Stopping {0} #{1} ({2})...",
        ["Emulator_StoppedInstance"] = "{0} #{1} ({2}) stopped.",
        ["Emulator_StopFailed"] = "Failed to stop {0} #{1}: {2}",

        // Settings
        ["Settings_Title"] = "Settings",
        ["Settings_Subtitle"] = "Global settings for all projects",
        ["Settings_LanguageTitle"] = "Language",
        ["Settings_LanguageSubtitle"] = "Choose the display language (applies immediately)",
        ["Settings_LangSystem"] = "Follow System",
        ["Settings_UpdateTitle"] = "OK-Manager Updates",
        ["Settings_CheckUpdate"] = "Check for Updates",
        ["Settings_UpdateAndRestart"] = "Update & Restart",
        ["Settings_ViewReleasePage"] = "View Release",
        ["Settings_LogonTasksTitle"] = "Don't start in child session",
        ["Settings_LogonTasksDesc"] = "Connecting a child session starts your logon tasks again, which can bring apps like Clash Verge to the front. Checked tasks are disabled for up to 3 minutes while connecting, then re-enabled.",
        ["Settings_LogonTasksEmpty"] = "No logon tasks found for your account.",
        ["Settings_LogonTasksFailed"] = "Failed to read logon tasks: {0}",
        ["Settings_AutoStartTitle"] = "Start with Windows",
        ["Settings_AutoStartDesc"] = "Automatically start OK-Manager when your computer starts (never auto-starts inside a Windows Child Session).",
        ["Settings_AutoStartSyncFailed"] = "Failed to update Windows startup setting: {0}",
        ["Settings_AutoCheckUpdate"] = "Check for updates on startup",
        ["Settings_RunReportTitle"] = "Run Reports",
        ["Settings_RunReportDesc"] = "Periodically captures app and game windows during runs and generates a report highlighting freezes, log stalls, and errors.",
        ["Settings_ScreenshotInterval"] = "Screenshot Interval",
        ["Settings_StuckThreshold"] = "Stuck Threshold",
        ["Settings_DailyResetTitle"] = "Daily Reset Hour",
        ["Settings_DailyResetDesc"] = "Defines when a new logical day begins in local time for grouping reports and daily project status (default 05:00).",
        ["Settings_ThemeTitle"] = "Theme",
        ["Settings_ThemeSubtitle"] = "Switch between Dark, Light, or System theme",
        ["Settings_ThemeSystem"] = "Follow System",
        ["Settings_ThemeDark"] = "Dark",
        ["Settings_ThemeLight"] = "Light",
        ["Settings_CdkTitle"] = "MirrorChyan CDK",
        ["Settings_CdkDesc"] = "Used to download and update projects via MirrorChyan. One CDK works for all projects and is stored locally only.",
        ["Settings_CurrentVersion"] = "Current version v{0}",
        ["Settings_CdkSet"] = "CDK is set.",
        ["Settings_CdkNotSet"] = "CDK is not set.",
        ["Settings_CdkSaved"] = "CDK saved.",
        ["Settings_CdkCleared"] = "CDK cleared.",
        ["Settings_CdkValidating"] = "Validating CDK...",
        ["Cdk_InvalidAlertTitle"] = "Invalid MirrorChyan CDK",
        ["Settings_NewVersionFmt"] = "New Version {0}",
        ["Settings_EveryNSeconds"] = "Every {0}s",
        ["Settings_NMinutes"] = "{0} min",
        ["Settings_CheckingUpdate"] = "Checking for updates...",
        ["Settings_UpToDate"] = "You are up to date.",
        ["Settings_NoUpdatePackage"] = "No update package available for this release. Please download the full installer from the release page.",
        ["Settings_UpdateFoundFmt"] = "New version {0} available ({1}package {2}).",
        ["Settings_CheckUpdateFailed"] = "Update check failed: {0}",
        ["Settings_ConfirmUpdateTitle"] = "Update OK-Manager",
        ["Settings_ConfirmUpdateBusy"] = "OK-Manager will restart after updating to {0}. Running projects and queues will be stopped. Continue?",
        ["Settings_ConfirmUpdateIdle"] = "OK-Manager will restart after updating to {0}. Continue?",
        ["Settings_ReplacingFiles"] = "Replacing files...",
        ["Settings_UpdateRestarting"] = "Update complete, restarting...",
        ["Settings_UpdateFailed"] = "Update failed: {0}",
        ["Settings_NoReleaseNotes"] = "(No release notes for this version)",

        // Install Dialog & Main Runtime
        ["Install_TitleFmt"] = "Install {0}",
        ["Install_FetchingVersion"] = "Fetching version info...",
        ["Install_Failed"] = "Installation failed",
        ["Install_Cancelling"] = "Cancelling...",
        ["Main_StartedLog"] = "{0} {1} started ({2}) with {3} project(s).",
        ["Main_DetectedAppOne"] = "Auto-detected installed project \"{0}\".",
        ["Main_DetectedAppMany"] = "Auto-detected {0} installed projects.",
        ["Main_UpdatedFromTo"] = "{0} updated from v{1} to v{2}.",
        ["Main_ProjectAdded"] = "Added project \"{0}\".",
        ["Main_AppUpdateFound"] = "New {0} version {1} available in Settings.",
        ["Main_CheckingLatest"] = "Checking latest version...",
        ["Main_CheckingProjectUpdate"] = "Checking updates for \"{0}\"...",
        ["Main_NewVersionDetail"] = "New version: {0} ({1})",
        ["Main_UpToDateVersion"] = "Up to date ({0})",
        ["Main_CheckUpdateFailedStatus"] = "{0}: Update check failed.",
        ["Main_InstallingProject"] = "Installing \"{0}\"...",
        ["Main_UpdatingTo"] = "Updating to {0}...",
        ["Main_InstallingDeps"] = "Installing dependencies...",
        ["Main_IncrementalUpdatingTo"] = "Incrementally updating to {0}...",
        ["Main_PreparingDownload"] = "Preparing to download {0}...",
        ["Main_InstalledVersion"] = "Installed {0}",
        ["Main_ProjectReady"] = "\"{0}\" is ready ({1}).",
        ["Main_InstallCancelled"] = "Installation cancelled.",
        ["Main_InstallCancelledStatus"] = "{0}: Installation cancelled.",
        ["Main_InstallFailedFmt"] = "Installation failed: {0}",
        ["Main_InstallFailedStatus"] = "{0}: Installation failed.",
        ["Main_RunningInMode"] = "Running in {0}...",
        ["Main_StartedInMode"] = "Started \"{0}\" ({1}).",
        ["Main_ManuallyStopped"] = "Stopped manually.",
        ["Main_ErrorFmt"] = "Error: {0}",
        ["Main_ExitedWithCode"] = "Exited (exit code {0}).",
        ["Main_StoppingProcessTree"] = "Stopping process tree...",
        ["Main_QueueAllAlreadyDone"] = "All queued projects have already completed.",
        ["Main_QueueRunningCount"] = "Running queue ({0} project(s))...",
        ["Main_QueueSkipBusy"] = "Skipped: project is busy or already running.",
        ["Main_QueueSkipNotInstalled"] = "Skipped: project is not installed.",
        ["Main_QueueSkipNoTarget"] = "Skipped: no execution target selected.",
        ["Main_TargetUnselected"] = "None",
        ["Main_QueueTaskPart"] = "Task {0}, ",
        ["Main_QueueTaskResizePart"] = "Task {0}, {1}, ",
        ["Main_QueueExecutingItem"] = "Running in queue ({0}{1}{2})...",
        ["Main_QueueStatusExecuting"] = "Running \"{0}\" ({1}{2}{3})...",
        ["Main_QueueStartingEmulator"] = "Queue ({0}starting emulator {1}...)",
        ["Main_QueueStatusStartingEmulator"] = "Starting emulator {0} (for \"{1}\")...",
        ["Main_QueueStoppingEmulator"] = "Queue ({0}stopping emulator {1}...)",
        ["Main_ExitCodeFmt"] = "Exit code {0}",
        ["Main_ExecFailedFmt"] = "Failed ({0}, exit code {1}).",
        ["Main_Stopped"] = "Stopped.",
        ["Main_CompletedAllTargets"] = "Completed all {0} targets.",
        ["Main_CompletedExit0"] = "Completed (exit code 0).",
        ["Main_ExecFailed"] = "Execution failed.",
        ["Main_QueueTimeoutMsg"] = "Ran over {0} minutes; terminated and skipped.",
        ["Main_QueueStopped"] = "Queue stopped.",
        ["Main_QueueAllDone"] = "Queue completed.",
        ["Main_QueuePartialFailed"] = "Queue finished with some failures.",
        ["Main_QueueStopping"] = "Stopping current queue task...",
        ["Main_ChildRepairing"] = "Repairing child session environment...",
        ["Main_ChildRepairDone"] = "Child session environment repaired.",
        ["Main_ChildConnecting"] = "Connecting loopback RDP child session and starting agent...",
        ["Main_ChildConnected"] = "Child session connected; agent is ready.",
        ["Main_ChildDisconnected"] = "Child session disconnected.",

        // Notifications
        ["Nav_Notifications"] = "Notifications",
        ["Notify_Title"] = "Notifications",
        ["Notify_Subtitle"] = "Push a summary to your phone or mailbox when runs finish.",
        ["Notify_WhenTitle"] = "When to notify",
        ["Notify_QueueRuns"] = "After queue runs",
        ["Notify_SingleRuns"] = "After single project runs",
        ["Notify_TriggerLabel"] = "Send",
        ["Notify_TriggerAlways"] = "Every run",
        ["Notify_TriggerProblems"] = "Failures or problems found",
        ["Notify_TriggerFailures"] = "Failures only",
        ["Notify_DetailedReport"] = "Send detailed reports",
        ["Notify_DetailedReportDesc"] = "Mail and Discord also get each run's report as an HTML file with screenshots; PushPlus gets an HTML summary.",
        ["Notify_ChannelsTitle"] = "Channels",
        ["Notify_ChannelsDesc"] = "Add one or more channels. Keys and passwords are saved only on this PC.",
        ["Notify_AddChannel"] = "Add",
        ["Notify_NoChannels"] = "No channels yet. Pick a type and click Add.",
        ["Notify_Test"] = "Send Test",
        ["Notify_Delete"] = "Delete",
        ["Notify_Testing"] = "Sending…",
        ["Notify_TestOk"] = "Test message sent.",
        ["Notify_TestFailed"] = "Failed: {0}",
        ["Notify_TestTitle"] = "{0} test notification",
        ["Notify_TestBody"] = "If you can read this, the channel works. ({0})",
        ["Notify_SentLog"] = "Notification sent: {0}",
        ["Notify_SendFailedLog"] = "Notification failed ({0}): {1}",
        ["Notify_ShowSecrets"] = "Show keys",
        ["Notify_FieldName"] = "Name",
        ["Notify_FieldUrl"] = "Webhook URL",
        ["Notify_FieldSendKey"] = "SendKey",
        ["Notify_FieldToken"] = "Token",
        ["Notify_FieldTopic"] = "Group topic (optional)",
        ["Notify_FieldSecret"] = "Signing secret (optional)",
        ["Notify_FieldDeviceKey"] = "Device key",
        ["Notify_FieldBarkServer"] = "Server (optional)",
        ["Notify_FieldSmtpPreset"] = "Mailbox",
        ["Notify_FieldSmtpHost"] = "SMTP server",
        ["Notify_FieldSmtpPort"] = "Port",
        ["Notify_FieldSmtpUser"] = "Sender address",
        ["Notify_FieldSmtpPassword"] = "Authorization code / password",
        ["Notify_FieldSmtpTo"] = "Recipients (empty = sender)",
        ["Notify_FieldMethod"] = "Method",
        ["Notify_FieldHeaders"] = "Headers (JSON)",
        ["Notify_FieldTemplate"] = "Body template",
        ["Notify_SmtpPresetQQ"] = "QQ Mail",
        ["Notify_SmtpPreset163"] = "163 Mail",
        ["Notify_SmtpPresetCustom"] = "Other",
        ["Notify_Type_System"] = "Windows notification",
        ["Notify_Type_Smtp"] = "Email (SMTP)",
        ["Notify_Type_ServerChan"] = "Server酱",
        ["Notify_Type_PushPlus"] = "PushPlus",
        ["Notify_Type_WeCom"] = "WeCom robot",
        ["Notify_Type_DingTalk"] = "DingTalk robot",
        ["Notify_Type_Feishu"] = "Feishu / Lark bot",
        ["Notify_Type_Bark"] = "Bark",
        ["Notify_Type_Discord"] = "Discord",
        ["Notify_Type_CustomWebhook"] = "Custom webhook",
        ["Notify_Hint_System"] = "Shows a Windows notification on this PC.",
        ["Notify_Hint_Smtp"] = "For QQ/163 mail, turn on SMTP in the mailbox settings and use the authorization code it gives you, not your login password.",
        ["Notify_Hint_ServerChan"] = "Get a SendKey at sct.ftqq.com. Server酱³ keys (sctp…) work too.",
        ["Notify_Hint_PushPlus"] = "Get a token at pushplus.plus.",
        ["Notify_Hint_WeCom"] = "Group robot webhook URL: https://qyapi.weixin.qq.com/cgi-bin/webhook/send?key=…",
        ["Notify_Hint_DingTalk"] = "Robot webhook URL. If the robot uses signing (加签), also fill in its SEC… secret.",
        ["Notify_Hint_Feishu"] = "Custom bot webhook URL. If signature verification is on, also fill in the secret.",
        ["Notify_Hint_Bark"] = "Device key from the Bark app. Leave the server empty to use https://api.day.app.",
        ["Notify_Hint_Discord"] = "Channel settings → Integrations → Webhooks → copy the webhook URL.",
        ["Notify_Hint_CustomWebhook"] = "Placeholders: {title} {content} {markdown} {html} {short} {outcome} {datetime} {date} {time}",

        // Scheduling
        ["Nav_Scheduling"] = "Scheduling",
        ["Queue_EditSchedule"] = "Schedule…",
        ["Sched_Title"] = "Scheduling",
        ["Sched_Subtitle"] = "Run the queue at set times, wake this PC for it, and choose what the PC does when the queue is done.",
        ["Sched_NextRunLabel"] = "Next scheduled run",
        ["Sched_NoTimes"] = "Daily run is off",
        ["Sched_NoTimesHint"] = "Turn on \"Run every day\" below, or let the queue start when OK-Manager starts.",
        ["Sched_StartupOnlyHint"] = "The queue still runs automatically: {0}.",
        ["Sched_Today"] = "Today",
        ["Sched_Tomorrow"] = "Tomorrow",
        ["Sched_DayLong_Monday"] = "Monday",
        ["Sched_DayLong_Tuesday"] = "Tuesday",
        ["Sched_DayLong_Wednesday"] = "Wednesday",
        ["Sched_DayLong_Thursday"] = "Thursday",
        ["Sched_DayLong_Friday"] = "Friday",
        ["Sched_DayLong_Saturday"] = "Saturday",
        ["Sched_DayLong_Sunday"] = "Sunday",
        ["Sched_InUnderMinute"] = "in under a minute",
        ["Sched_InMinutes"] = "in {0} min",
        ["Sched_InHoursMinutes"] = "in {0} h {1} min",
        ["Sched_InDaysHours"] = "in {0} d {1} h",
        ["Sched_DetailWakeAt"] = "Wakes the PC at {0}",
        ["Sched_DetailThen"] = "then: {0}",
        ["Sched_DetailThenNothing"] = "the PC stays on afterwards",
        ["Sched_QueueSummaryNext"] = "Next run: {0}",
        ["Sched_QueueSummaryManual"] = "No automatic runs",
        ["Sched_QueueSummaryThen"] = "After the queue: {0}",
        ["Sched_QueueSummaryAuto"] = "Runs automatically: {0}",
        ["Sched_WarnQueueEmpty"] = "The queue is empty. Choose a task on the project cards, or automatic runs will have nothing to do.",
        ["Sched_WarnWakeTimersOff"] = "Windows wake timers are off, so this PC will not wake for scheduled runs. Turn them on in \"Wake this PC\" below.",
        ["Sched_WarnNoAutoStart"] = "Scheduled runs only happen while OK-Manager is running. Turn on Start with Windows so it is running after a restart.",
        ["Sched_WarnShutdownWake"] = "A PC that is shut down cannot be woken by a timer. To wake for the next scheduled run, choose Sleep or Hibernate.",
        ["Sched_DailyTimeLabel"] = "Time",
        ["Sched_TimesTitle"] = "Run every day",
        ["Sched_TimesDesc"] = "Start the queue every day at the time below. A run missed by more than 10 minutes (PC off or asleep) is skipped.",
        ["Sched_StartupTitle"] = "When OK-Manager starts",
        ["Sched_AutoRunTitle"] = "Run the queue automatically",
        ["Sched_AutoRunDesc"] = "At most once per day; the day starts at the Daily reset hour in Settings. Works together with the set times above.",
        ["Sched_WakeTitle"] = "Wake this PC",
        ["Sched_WakeDesc"] = "Wake the PC from sleep or hibernation shortly before each scheduled run.",
        ["Sched_WakeLeadLabel"] = "Wake up",
        ["Sched_MinutesBefore"] = "{0} min before the run",
        ["Sched_WakeTimersOn"] = "✓ Windows wake timers are allowed in the current power plan.",
        ["Sched_WakeTimersOff"] = "Windows wake timers are off in the current power plan, so the PC will not wake.",
        ["Sched_WakeTimersImportant"] = "Windows only allows important wake timers in the current power plan, so the PC may not wake.",
        ["Sched_WakeTimersUnknown"] = "Could not read the Windows wake timer setting.",
        ["Sched_WakeTimersEnableBtn"] = "Allow wake timers",
        ["Sched_WakeTimersEnableFailed"] = "Could not allow wake timers: {0}",
        ["Sched_WakeSyncFailed"] = "Could not set up the wake task: {0}",
        ["Sched_WakeNote"] = "Works from sleep and hibernation while you are signed in to Windows; a PC that is shut down cannot be woken. Some PCs also need wake timers allowed in the BIOS.",
        ["Sched_AfterTitle"] = "After the queue finishes",
        ["Sched_AfterDesc"] = "What to do with this PC once every queued project has run.",
        ["Sched_Power_None"] = "Do nothing",
        ["Sched_Power_Sleep"] = "Sleep",
        ["Sched_Power_Hibernate"] = "Hibernate",
        ["Sched_Power_Shutdown"] = "Shut down",
        ["Sched_HintSleep"] = "Low power, resumes in seconds. Pairs well with \"Wake this PC\" for the next scheduled run.",
        ["Sched_HintSleepUnavailable"] = "This PC does not report sleep support; it may not go to sleep.",
        ["Sched_HintModernStandby"] = "This PC uses Modern Standby: the display turns off and the PC enters standby.",
        ["Sched_HintHibernate"] = "Saves your session to disk and powers off; can still be woken for the next scheduled run.",
        ["Sched_HintHibernateUnavailable"] = "Hibernation is not turned on for this PC (run \"powercfg /hibernate on\" as administrator), so this may fail.",
        ["Sched_HintShutdown"] = "Closes all apps and turns the PC off.",
        ["Sched_CountdownLabel"] = "Wait before acting",
        ["Sched_Seconds"] = "{0} seconds",
        ["Sched_Minutes"] = "{0} minutes",
        ["Sched_OnlyAfterAuto"] = "Only after automatic runs",
        ["Sched_OnlyAfterAutoDesc"] = "Skip the action when you start the queue yourself, so a manual run never turns off the PC you are using.",
        ["Sched_KeepAwake"] = "Keep the PC awake while the queue runs",
        ["Sched_KeepAwakeDesc"] = "Stops Windows from sleeping or turning the display off in the middle of a run. Power settings are not changed.",
        ["Sched_CountdownTitle"] = "Queue finished · {0}",
        ["Sched_CountdownText"] = "This PC will {0} in {1} s.",
        ["Sched_CountdownRunNow"] = "{0} now",
        ["Sched_PowerCancelledLog"] = "Cancelled: {0} after the queue.",
        ["Sched_PowerCountdownLog"] = "Queue finished. {0} in {1} seconds unless cancelled.",
        ["Sched_PowerCountdownToast"] = "{0} in {1} seconds. Open OK-Manager to cancel.",
        ["Sched_PowerSkippedBusy"] = "Power action skipped: a task started during the countdown.",
        ["Sched_PowerExecutingLog"] = "Running power action: {0}.",
        ["Sched_PowerFailed"] = "{0} failed: {1}",
        ["Sched_SkippedBusyLog"] = "Scheduled run at {0} skipped: the queue or a project is already running.",
        ["Sched_SkippedEmptyLog"] = "Scheduled run at {0} skipped: the queue is empty.",
        ["Sched_SkippedDoneLog"] = "Scheduled run at {0} skipped: every queued project has already finished today.",
        ["Sched_TriggeredLog"] = "Starting the scheduled queue run ({0}).",
    };
}
