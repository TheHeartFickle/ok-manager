namespace ScriptManager.Core.Localization;

internal static partial class Translations
{
    public static readonly IReadOnlyDictionary<string, string> ZhHans = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // App & Navigation
        ["App_Name"] = "OK脚本管家",
        ["App_Subtitle"] = "脚本管理与子会话隔离",
        ["App_WindowTitle"] = "OK脚本管家 v{0}",
        ["Nav_Scripts"] = "项目管理",
        ["Nav_Reports"] = "运行报告",
        ["Nav_Logs"] = "实时日志",
        ["Nav_ChildSession"] = "子会话",
        ["Nav_Emulator"] = "模拟器",
        ["Nav_Settings"] = "设置",
        ["Nav_NewVersionBadge"] = "有新版本",

        ["Nav_About"] = "关于",

        ["About_Title"] = "关于",

        ["About_Subtitle"] = "版本、官网与社区",

        ["About_Version"] = "版本",

        ["About_LinksTitle"] = "链接",

        ["About_Website"] = "官网与文档",

        ["About_Community"] = "社区",

        ["About_GitHub"] = "GitHub 源码",

        ["About_Sponsor"] = "爱发电赞助",

        // Common
        ["Common_Ready"] = "就绪",
        ["Common_Ok"] = "确定",
        ["Common_Cancel"] = "取消",
        ["Common_Close"] = "关闭",
        ["Common_Save"] = "保存",
        ["Common_Clear"] = "清除",
        ["Common_Refresh"] = "刷新",
        ["Common_Back"] = "返回",
        ["Common_Select"] = "选择",
        ["Common_Enable"] = "启用",
        ["Common_Start"] = "启动",
        ["Common_Stop"] = "停止",
        ["Common_Unknown"] = "未知",
        ["Common_None"] = "无",
        ["Common_Yes64Bit"] = "是（64位）",
        ["Common_No"] = "否",
        ["Common_Enabled"] = "已启用",
        ["Common_Disabled"] = "未启用",
        ["Common_Connected"] = "已连接",
        ["Common_Disconnected"] = "未连接",
        ["Common_Connecting"] = "连接中...",
        ["Common_ConnectionError"] = "连接出错",
        ["Common_MainDesktop"] = "主桌面",
        ["Common_ChildSession"] = "子会话",
        ["Common_System"] = "系统",

        // Projects / Scripts
        ["Scripts_Title"] = "项目管理",
        ["Scripts_AddProjectBtn"] = "+ 添加内置项目",
        ["Scripts_AddBtn"] = "添加项目",
        ["Scripts_AddBuiltInItem"] = "内置项目…",
        ["Scripts_AddCustomItem"] = "自定义脚本…",
        ["Scripts_GroupQueued"] = "队列中 · {0}",
        ["Scripts_GroupNotQueued"] = "未加入队列 · {0}",
        ["Scripts_GroupDragHint"] = "拖动卡片可在同一组内调整顺序；用卡片右侧的开关在两组之间移动",
        ["Scripts_QueueToggleName"] = "加入队列",
        ["Scripts_CheckAllUpdates"] = "检查全部更新",
        ["Scripts_UpdateAllFmt"] = "全部更新 ({0})",
        ["Scripts_Loading"] = "正在加载项目...",
        ["Scripts_EmptyTitle"] = "还没有添加任何项目",
        ["Scripts_EmptyHint"] = "添加内置项目即可下载安装并启动它，也可以添加你自己的脚本。",
        ["Scripts_BannerEmpty"] = "还没有添加任何项目",
        ["Scripts_BannerCount"] = "已添加 {0} 个项目",
        ["Scripts_BannerCountWithWarnings"] = "已添加 {0} 个项目，配置加载时发现 {1} 条警告。",
        ["Scripts_QueueToggleTooltip"] = "切换是否将此项目加入执行队列",
        ["Scripts_QueueTaskTooltip"] = "队列中执行的任务",
        ["Scripts_ResolutionTooltip"] = "执行任务前调整游戏分辨率",
        ["Scripts_SessionModeTooltip"] = "选择运行会话模式",
        ["Scripts_DesktopSessionSingle"] = "PC 桌面会话（单选）",
        ["Scripts_EmulatorInstancesMulti"] = "模拟器实例（可多选，按顺序执行）",
        ["Scripts_NoEmulatorOptionsHint"] = "未检测到模拟器实例，请在「模拟器」页或点击刷新扫描。",
        ["Scripts_RunReport"] = "运行报告",
        ["Scripts_RunReportTooltip"] = "打开最近一次运行的报告：定时截图，重点标出卡住与报错",
        ["Scripts_NoReportYet"] = "还没有运行报告：项目运行后生成",
        ["Scripts_Uninstall"] = "卸载",
        ["Scripts_UninstallTooltip"] = "删除已安装的文件并从列表中移除",
        ["Scripts_AddDialogTitle"] = "添加内置项目",
        ["Scripts_AddDialogSubtitle"] = "OK脚本管家可以为你下载、安装与更新的项目",
        ["Scripts_SearchProjectsPlaceholder"] = "搜索项目名称或简介...",
        ["Scripts_NoMatchingProjects"] = "没有找到匹配的项目。",
        ["Scripts_AllProjectsAdded"] = "所有可用项目都已添加。",
        ["Scripts_ChooseSourceTitle"] = "选择来源",
        ["Scripts_ChooseSourceSubtitle"] = "{0} 从哪里获取？选择下载来源后会立即开始下载安装。",
        ["Scripts_CdkDialogTitle"] = "填写 Mirror酱 CDK",
        ["Scripts_CdkDialogSubtitle"] = "{0} 通过 Mirror酱 下载与更新，需要有效的 CDK。同一个 CDK 适用于所有 Mirror酱 项目，仅保存在本机。",
        ["Scripts_CdkPlaceholder"] = "请输入 CDK",
        ["Scripts_ShowCdk"] = "显示 CDK",
        ["Scripts_GetCdkLink"] = "还没有 CDK？前往 Mirror酱 获取",
        ["Scripts_QueueNotQueued"] = "不执行",
        ["Scripts_QueueRunProject"] = "执行",
        ["Scripts_NoResize"] = "不调整分辨率",
        ["Scripts_TargetSelect"] = "选择运行目标",
        ["Scripts_TargetNone"] = "尚未选择运行目标",
        ["Scripts_TargetEmulatorsCount"] = "{0} 个模拟器",
        ["Scripts_TargetDesktopAndEmulators"] = "{0} + {1} 个模拟器",
        ["Scripts_TargetOrder"] = "执行顺序: {0}",
        ["Scripts_InstallBtn"] = "安装",
        ["Scripts_UpdateBtn"] = "更新",
        ["Scripts_ReinstallBtn"] = "重新安装",
        ["Scripts_BadgeRunning"] = "运行中",
        ["Scripts_BadgeInstalling"] = "安装中...",
        ["Scripts_BadgeChecking"] = "检查中...",
        ["Scripts_BadgeStopping"] = "正在停止...",
        ["Scripts_BadgeUninstalling"] = "卸载中...",
        ["Scripts_BadgeError"] = "出错",
        ["Scripts_BadgeInstalled"] = "已安装",
        ["Scripts_BadgeNotInstalled"] = "未安装",
        ["Scripts_QueueBadgeRunning"] = "执行中",
        ["Scripts_QueueBadgeSucceeded"] = "已完成",
        ["Scripts_QueueBadgeFailed"] = "执行失败",
        ["Scripts_QueueBadgeCancelled"] = "已取消",
        ["Scripts_QueueBadgeQueued"] = "已加入队列",
        ["Scripts_LocalLabel"] = "本地",
        ["Scripts_InstalledLocal"] = "已安装（本地）",
        ["Scripts_LatestVersionFmt"] = "{0}  ->  最新版本: {1}",
        ["Scripts_CatalogBadgeGameHasApp"] = "该游戏已有项目",
        ["Scripts_CatalogBadgeGameDetected"] = "已检测到游戏",
        ["Scripts_CatalogSourcesPrefix"] = "可选来源: {0}",
        ["Scripts_CatalogLocalInstall"] = "本地安装",
        ["Source_Title_MirrorChyan"] = "从 Mirror酱 下载",
        ["Source_Title_Netdisk"] = "从网盘下载",
        ["Source_ShareBaidu"] = "打开百度网盘",
        ["Source_ShareQuark"] = "打开夸克网盘",
        ["Source_Title_GitHub"] = "从 GitHub 下载",
        ["Source_Title_DirectUrl"] = "从直链下载",
        ["Source_Title_GitCheckout"] = "使用本地 Git Clone",
        ["Source_Title_Local"] = "使用本地已有安装",
        ["Source_Desc_MirrorChyan"] = "国内高速下载，支持在线更新，需要 Mirror酱 CDK。",
        ["Source_Desc_Netdisk"] = "从网盘下载手动安装后, 再点击使用本地已有安装.",
        ["Source_Desc_GitHub_OkScript"] = "从 GitHub Releases（{0}）免费下载完整安装包，之后通过 git 增量更新。",
        ["Source_Desc_GitHub_Other"] = "从 GitHub Releases（{0}）免费下载完整安装包，更新时重新下载。",
        ["Source_Desc_GitCheckout"] = "选择 git clone 下来的源码仓库，用 git 拉取更新、pip 安装依赖（需要 Git 和 Python）。",
        ["Source_Desc_Local"] = "选择电脑上已安装的文件夹（如网盘下载安装或解压的安装包），不重新下载，支持在线更新。",
        ["Source_Action_Netdisk"] = "从网盘下载",
        ["Source_Action_Local"] = "选择文件夹",
        ["Source_Action_GitCheckout"] = "选择仓库",
        ["Source_Action_Download"] = "添加并下载",
        ["Source_Short_MirrorChyan"] = "Mirror酱",
        ["Source_Short_GitHub"] = "GitHub",
        ["Source_Short_DirectUrl"] = "直链",
        ["Source_Short_GitCheckout"] = "Git Clone",
        ["Source_Short_Local"] = "本地",
        ["Source_Describe_MirrorChyan"] = "Mirror酱: {0}",
        ["Source_Describe_Local"] = "本地已有安装",
        ["Source_Describe_GitCheckout"] = "本地 Git Clone",
        ["Source_Describe_GitHub"] = "GitHub 仓库: {0}",
        ["Source_Describe_DirectUrl"] = "直链下载: {0}",
        ["Scripts_PickGitFolder"] = "选择 {0} 的 git 仓库文件夹",
        ["Scripts_PickInstallFolder"] = "选择 {0} 的安装文件夹",
        ["Scripts_LocalExeNotFound"] = "在「{0}」中未找到 {1}，请选择 {2} 的安装文件夹。",
        ["Scripts_DownloadCancelledRetry"] = "已取消下载，可重新选择来源。",
        ["Scripts_DownloadFailedFmt"] = "下载安装失败: {0}",
        ["Scripts_UninstallUnsafeFmt"] = "无法卸载: {0}",
        ["Scripts_UninstallConfirmFiles"] = "将永久删除「{0}」的安装文件夹及其中的所有文件（包括配置），且无法恢复：\n\n{1}",
        ["Scripts_UninstallConfirmGit"] = "将从列表中移除「{0}」。git 仓库中的文件不会被删除：\n\n{1}",
        ["Custom_AddScriptBtn"] = "+ 添加自定义脚本",
        ["Custom_AddScriptTooltip"] = "运行你自己的 .exe、.bat、.cmd、.ps1、.py 文件或它们的快捷方式",
        ["Scripts_AddProjectTooltip"] = "从 OK脚本管家可下载、安装与更新的项目中选择",
        ["Custom_AddTitle"] = "添加自定义脚本",
        ["Custom_EditTitle"] = "编辑自定义脚本",
        ["Custom_AddButton"] = "添加",
        ["Custom_FormSubtitle"] = "已根据文件自动填写，一般直接点击「添加」即可。",
        ["Custom_NameLabel"] = "名称",
        ["Custom_ScriptLabel"] = "脚本",
        ["Custom_Change"] = "更换…",
        ["Custom_ArgumentsLabel"] = "启动参数",
        ["Custom_ArgumentsPlaceholder"] = "可选",
        ["Custom_WorkingDirLabel"] = "工作目录",
        ["Custom_Browse"] = "浏览…",
        ["Custom_GameLabel"] = "跟踪的游戏（可选）",
        ["Custom_GameHint"] = "与内置项目相同：运行报告会截取游戏窗口，脚本结束后不会等待游戏退出。",
        ["Custom_GamePlaceholder"] = "游戏进程，例如 StarRail.exe",
        ["Custom_GameChoose"] = "选择…",
        ["Custom_GameNoSuggestions"] = "未找到已打开的游戏窗口。请先启动游戏，或点击「浏览」选择游戏程序。",
        ["Custom_GameBrowseTooltip"] = "选择游戏的 .exe",
        ["Custom_GameClear"] = "清除",
        ["Custom_GameRunningFmt"] = "{0} — 已打开：{1}",
        ["Custom_GameInstalledFmt"] = "{0} — 已安装，{1} 使用",
        ["Custom_GameKnownFmt"] = "{0} — {1} 使用",
        ["Custom_Advanced"] = "高级",
        ["Custom_GameTitleLabel"] = "游戏窗口标题",
        ["Custom_GameTitlePlaceholder"] = "可选，多个用 | 分隔",
        ["Custom_CompletionLabel"] = "输出匹配时视为完成",
        ["Custom_CompletionHint"] = "适用于不会自行退出的脚本：队列运行时输出的某一行匹配此正则表达式后，即结束脚本并视为成功。",
        ["Custom_CompletionPlaceholder"] = "可选，正则表达式",
        ["Custom_PickScript"] = "选择要运行的脚本",
        ["Custom_PickWorkingDir"] = "选择工作目录",
        ["Custom_PickGame"] = "选择游戏程序",
        ["Custom_Edit"] = "编辑",
        ["Custom_EditTooltip"] = "修改此自定义脚本的设置",
        ["Custom_EditWhileRunning"] = "请先停止运行或队列再编辑。",
        ["Custom_Remove"] = "移除",
        ["Custom_RemoveTooltip"] = "从列表移除，不会删除脚本文件",
        ["Custom_RemoveDialogTitle"] = "移除 {0}",
        ["Custom_RemoveConfirm"] = "将从列表中移除「{0}」。脚本文件不会被删除：\n\n{1}",
        ["Custom_SourceSummary"] = "自定义脚本：{0}",
        ["Custom_FileNotFound"] = "找不到文件：{0}",
        ["Custom_ShortcutUnreadable"] = "无法找到此快捷方式指向的程序：{0}",
        ["Custom_UnsupportedType"] = "无法将 {0} 作为脚本运行。支持：{1}",
        ["Custom_NameRequired"] = "请填写名称。",
        ["Custom_WorkingDirNotFound"] = "找不到工作目录：{0}",
        ["Custom_BadPattern"] = "正则表达式无效：{0}",
        ["Custom_PythonNotFound"] = "找不到运行 {0} 所需的 Python。请安装 Python，或在脚本旁创建 .venv 虚拟环境。",
        ["Scripts_UninstallConfirmNoFiles"] = "「{0}」没有已安装的文件，将从列表中移除。",
        ["Scripts_UninstallDialogTitle"] = "卸载 {0}",
        ["Scripts_DeletingFiles"] = "正在删除安装文件...",
        ["Scripts_UninstallFailedFmt"] = "卸载失败: {0}（请确认程序已关闭）",
        ["Scripts_DailyCompletedIssues"] = "今日 {0} 已完成（发现 {1} 个问题）",
        ["Scripts_DailyCompleted"] = "今日 {0} 已完成",
        ["Scripts_DailyFailedCode"] = "今日 {0} 失败（退出码 {1}）",
        ["Scripts_DailyFailedMsg"] = "今日 {0} 失败: {1}",
        ["Scripts_DailyStopped"] = "今日 {0} 已停止",
        ["Scripts_OpenReportFailed"] = "无法打开运行报告: {0}",

        // Queue
        ["Queue_Title"] = "执行队列",
        ["Scripts_RunAlone"] = "打开",
        ["Scripts_RunAloneTip"] = "仅打开{0}，不执行任务",
        ["Scripts_QueueTimeoutWatermark"] = "超时(分钟)",
        ["Scripts_QueueTimeoutTooltip"] = "队列运行超时分钟数（1–10080）；留空表示不限时。超时后终止该项目并继续队列。",
        ["Scripts_QueueTimeoutInvalid"] = "请输入 1–10080 的整数分钟，或留空表示不限时。",
        ["Scripts_More"] = "更多",
        ["Scripts_OpenHomepage"] = "在 GitHub 上打开项目主页",
        ["Queue_StopBtn"] = "停止队列",
        ["Queue_StoppingBtn"] = "正在停止…",
        ["Queue_StartTip"] = "按列表顺序运行下方所有已开启「执行」的项目",        ["Queue_ViewChildSession"] = "查看子会话",        ["Queue_ViewChildSessionTip"] = "显示子会话预览窗口，查看正在运行的项目",
        ["Queue_StartBtn"] = "开始队列",
        ["Queue_Idle"] = "队列空闲",
        ["Queue_EmptyHint"] = "在项目卡片上选择要执行的任务即可加入队列",
        ["Queue_AllCompleted"] = "{0} 个项目 · 今日已全部完成",
        ["Queue_PendingAndSkipped"] = "{0} 个项目 · {1} 个待执行 · {2} 个今日已完成",
        ["Queue_QueuedOrder"] = "{0} 个项目 · 按列表顺序执行",
        ["Queue_AutoRun_Never"] = "从不",
        ["Queue_AutoRun_Immediate"] = "启动后立即运行",
        ["Queue_AutoRun_After15Min"] = "启动 15 分钟后",
        ["Queue_AutoRun_After1Hour"] = "启动 1 小时后",
        ["Queue_AutoRun_After15MinIdle"] = "电脑空闲 15 分钟后",
        ["Queue_AutoRunTriggeredLog"] = "已触发自动执行队列（{0}）。",

        // Tray
        ["Tray_ShowWindow"] = "显示主窗口",
        ["Tray_StartQueue"] = "开始队列",
        ["Tray_StopQueue"] = "停止队列",
        ["Tray_Exit"] = "退出",
        ["Close_DialogTitle"] = "关闭提示",
        ["Close_DialogMessage"] = "是否最小化到系统托盘？默认将直接退出程序。",
        ["Close_MinimizeToTray"] = "最小化到托盘",
        ["Close_ExitApp"] = "退出程序",
        ["Close_DontAskAgain"] = "不再提示",
        ["Close_RunningTasksTitle"] = "仍有运行中的任务",
        ["Close_RunningTasksMessage"] = "当前仍有任务正在运行，退出程序将停止所有运行中的任务。确定要停止并退出吗？",
        ["Close_StopAndExit"] = "停止并退出",

        // Reports
        ["Reports_Title"] = "运行报告",
        ["Reports_OpenFolder"] = "打开报告目录",
        ["Reports_EmptyTitle"] = "最近 7 天还没有运行记录",
        ["Reports_EmptyHint"] = "在「项目管理」中运行单个项目或执行队列后，这里会按日汇总每次运行结果并支持展开查看各项目报告。",
        ["Reports_ViewReport"] = "查看报告",
        ["Reports_SubtitleEmpty"] = "每天 {0} 刷新日期，保留最近 7 天的运行记录，运行后可在此查看每次运行的汇总与各项目报告。",
        ["Reports_SubtitleCount"] = "最近 7 天共 {0} 次运行（每天 {1} 刷新日期），点击任意一次运行可展开查看各项目报告。",
        ["Reports_Expand"] = "展开详情",
        ["Reports_Collapse"] = "收起",
        ["Reports_QueueRun"] = "队列运行",
        ["Reports_SingleRun"] = "单项运行",
        ["Reports_QueueRunTitle"] = "队列运行 · {0} 个项目",
        ["Reports_OutcomeSucceeded"] = "已完成",
        ["Reports_OutcomePartialFailed"] = "部分失败",
        ["Reports_OutcomeFailed"] = "失败",
        ["Reports_OutcomeCancelled"] = "已停止",
        ["Reports_ItemSucceeded"] = "成功",
        ["Reports_ItemFailed"] = "失败",
        ["Reports_ItemCancelled"] = "已取消",
        ["Reports_IssueFound"] = "发现 {0} 个问题",
        ["Reports_NoIssues"] = "无问题",
        ["Reports_DayRuns"] = "{0} 次运行",
        ["Reports_DayOk"] = "{0} 成功",
        ["Reports_DayFail"] = "{0} 失败",
        ["Reports_DayStop"] = "{0} 已停止",
        ["Reports_DurationHms"] = "{0} 小时 {1} 分 {2} 秒",
        ["Reports_DurationMs"] = "{0} 分 {1} 秒",
        ["Reports_DurationS"] = "{0} 秒",
        ["Reports_FileNotFound"] = "未找到该项目的运行报告文件（可能已被清理或未开启报告）。",
        ["Reports_OpenFailed"] = "无法打开运行报告: {0}",
        ["Reports_OpenFolderFailed"] = "无法打开报告目录: {0}",
        ["Date_Today"] = "今天",
        ["Date_Yesterday"] = "昨天",
        ["Date_Mon"] = "周一",
        ["Date_Tue"] = "周二",
        ["Date_Wed"] = "周三",
        ["Date_Thu"] = "周四",
        ["Date_Fri"] = "周五",
        ["Date_Sat"] = "周六",
        ["Date_Sun"] = "周日",

        // Logs
        ["Logs_Title"] = "实时日志",
        ["Logs_Subtitle"] = "实时输出标准输出与错误日志，并按天自动保存到本地文件。",
        ["Logs_ClearView"] = "清空视图",
        ["Logs_ExportLogs"] = "导出日志",
        ["Logs_Exporting"] = "正在打包最新一天日志和报告...",
        ["Logs_ExportDone"] = "已导出日志: {0}（{1:F2} MB）",
        ["Logs_ExportDoneTrimmed"] = "已导出日志: {0}（{1:F2} MB，为保持 20 MB 以内已移除 {2} 份旧报告）",
        ["Logs_ExportNoFiles"] = "未找到可导出的日志或报告文件。",
        ["Logs_ExportFailed"] = "导出日志失败: {0}",
        ["Logs_OpenFolder"] = "打开日志目录",
        ["Logs_ScriptLabel"] = "脚本:",
        ["Logs_LevelLabel"] = "级别:",
        ["Logs_SearchPlaceholder"] = "搜索日志关键词...",
        ["Logs_AutoScroll"] = "自动滚动",
        ["Logs_FilterAll"] = "全部",
        ["Logs_LevelInfo"] = "信息",
        ["Logs_LevelStdOut"] = "标准输出",
        ["Logs_LevelStdErr"] = "标准错误",
        ["Logs_LevelWarning"] = "警告",
        ["Logs_LevelError"] = "错误",

        // Child Session
        ["Child_Title"] = "Windows 子会话",
        ["Child_CheckEnv"] = "检测环境",
        ["Child_RepairEnv"] = "一键修复",
        ["Child_EnvCardTitle"] = "环境检测",
        ["Child_Label64Bit"] = "Windows 64位系统:",
        ["Child_LabelSystemVersion"] = "Windows 版本:",
        ["Child_LabelWts"] = "子会话功能 (WTS):",
        ["Child_LabelRdpHardwareGpu"] = "远程桌面硬件 GPU:",
        ["Child_LabelTermService"] = "远程桌面服务 (TermService):",
        ["Child_LabelScheduleService"] = "任务计划服务 (Schedule):",
        ["Child_LabelActiveSession"] = "当前子会话 ID:",
        ["Child_LabelAgentPipe"] = "子会话代理 (命名管道):",
        ["Child_RdpCardTitle"] = "本地回环 RDP 会话控制",
        ["Child_LabelConnectionState"] = "连接状态:",
        ["Child_LabelResolution"] = "桌面分辨率:",
        ["Child_ConnectBtn"] = "连接子会话",
        ["Child_DisconnectBtn"] = "断开连接",
        ["Child_LogoffOtherSessionsBtn"] = "关闭其他子会话",
        ["Child_NoOtherSessions"] = "当前没有其他可关闭的用户会话。",
        ["Child_LogoffOtherConfirmTitle"] = "确认关闭其他子会话",
        ["Child_LogoffOtherConfirmMsg"] = "检测到以下 {0} 个属于当前用户的其他会话（不含主桌面与系统服务）：\n\n{1}\n\n确认注销这些会话吗？正在其中运行的脚本或程序将被关闭。",
        ["Child_LogoffOtherConfirmBtn"] = "确认注销",
        ["Child_LogoffOtherSuccess"] = "已请求注销 {0} 个会话：{1}。",
        ["Child_LogoffOtherPartial"] = "已请求注销 {0} 个会话，{1} 个失败，请查看日志。",
        ["Child_ShowPreviewBtn"] = "显示预览",
        ["Child_HidePreviewBtn"] = "隐藏预览",
        ["Child_NotChecked"] = "未检测",
        ["Child_InitialStatus"] = "请点击“检测环境”查看子会话就绪状态。",
        ["Child_EnvReady"] = "环境检测通过，可以连接 Windows 子会话。",
        ["Child_EnvNotReady"] = "环境未就绪，请前往「子会话 -> 一键修复」进行修复。",
        ["Child_EnvNotReadyToRun"] = "Windows 子会话环境未就绪，请先前往「子会话 -> 一键修复」。",
        ["Child_RepairPromptTitle"] = "子会话环境需要修复",
        ["Child_RepairPromptMessage"] = "子会话运行失败，当前环境尚未就绪，需要执行「子会话 -> 一键修复」：\n\n{0}\n\n是否立即执行一键修复？",
        ["Child_RepairNowBtn"] = "立即一键修复",
        ["Child_RestartPromptTitle"] = "建议重启电脑",
        ["Child_RestartPromptMessage"] = "子会话一键修复已完成：\n{0}\n\n部分系统策略与远程桌面服务设置需要重启电脑后才能完全生效。是否立即重启电脑？",
        ["Child_RestartNowBtn"] = "立即重启电脑",
        ["Child_RestartFailed"] = "触发系统重启失败: {0}",
        ["Child_SessionIdFmt"] = "会话 #{0}",
        ["Child_Res1080p"] = "1920 x 1080（推荐）",
        ["Child_Res720p"] = "1280 x 720（标清）",
        ["Child_Res720pWarning"] = "大多数游戏无法在 1280 x 720 分辨率下运行，请确认后再选择。",
        ["Child_Res1440p"] = "2560 x 1440（2K）",
        ["Child_ResMatchPrimary"] = "跟随主显示器",
        ["Child_SystemUnsupportedShort"] = "系统不支持",
        ["Child_UnsupportedAlertTitle"] = "当前系统不支持子会话",
        ["Child_UnsupportedAlertMessage"] = "您当前的系统（{0}）不支持 Windows 子会话功能。子会话需要 64 位 Windows 10/11。",
        ["Child_DiagSystemUnsupported"] = "当前系统（{0}）不支持 Windows 子会话功能，需要 64 位 Windows 10/11。",
        ["Child_DiagHomeEdition"] = "{0} 为家庭版。家庭版不能作为远程桌面主机供其他电脑连接，但本机子会话通常仍可使用；如果连接失败，请留意显示的错误码。",
        ["Child_DiagTermServiceDllReplaced"] = "远程桌面服务没有使用 Windows 自带的 termsrv.dll，而是“{0}”，通常是 RDP Wrapper 等补丁留下的。存在该补丁时子会话无法连接：请卸载该补丁，或将 HKLM\\SYSTEM\\CurrentControlSet\\Services\\TermService\\Parameters\\ServiceDll 改回 %SystemRoot%\\System32\\termsrv.dll，然后重启电脑。",
        ["Child_ConnectSocketFailed"] = "子会话无法连接到 Windows 远程桌面服务（错误码 516），这不是密码问题。请确认“远程桌面服务”（TermService）正在运行，且没有被 RDP Wrapper 等工具修改，然后执行一键修复并重启电脑。如果仍然失败，请导出日志发给我们。",
        ["Child_CredCaptionMicrosoft"] = "OK-Manager — Microsoft 账户登录",
        ["Child_CredMessageMicrosoft"] = "请输入您的 Microsoft 账户密码（非 Windows Hello PIN 码）以登录本地子会话。如果无法登录，请在「Windows 设置 → 账户 → 登录选项」中关闭「仅允许对此设备上的 Microsoft 账户使用 Windows Hello 登录」，然后注销并使用 Microsoft 账户密码重新登录一次。",
        ["Child_CredCaptionAzureAd"] = "OK-Manager — 工作或学校账户登录",
        ["Child_CredMessageAzureAd"] = "请输入您的工作或学校账户密码（非 Windows Hello PIN 码）以登录本地子会话。",
        ["Child_CredCaptionLocal"] = "OK-Manager — 本地账户登录",
        ["Child_CredMessageLocal"] = "请输入您的本地 Windows 账户密码（非 Windows Hello PIN 码）以登录本地子会话。",
        ["Child_BlankPasswordBlocked"] = "子会话无法登录：Windows 账户没有密码，且未允许无密码登录。",
        ["Child_BlankPasswordPromptTitle"] = "账户未设置密码",
        ["Child_BlankPasswordPromptMessage"] = "您的 Windows 账户没有设置密码，而 Windows 默认禁止无密码账户通过远程桌面登录，子会话正是使用这种方式登录的。\n\n推荐：设置密码（设置 > 账户 > 登录选项 > 密码）后重新连接。\n\n也可以由 OK-Manager 关闭 Windows 策略“帐户: 使用空密码的本地帐户只允许进行控制台登录”。警告：这会降低安全性，局域网中的其他设备可能无需密码即可登录本机的无密码账户（例如通过文件共享）。之后可随时在“子会话”页面重新开启该策略。\n\n是否允许无密码登录并立即连接？",
        ["Child_BlankPasswordAllowBtn"] = "允许并连接",
        ["Child_BlankPasswordAllowedLog"] = "已按用户要求关闭 Windows 策略“使用空密码的本地帐户只允许进行控制台登录”（LimitBlankPasswordUse = 0）。",
        ["Child_BlankPasswordRestoredLog"] = "已重新开启 Windows 策略“使用空密码的本地帐户只允许进行控制台登录”（LimitBlankPasswordUse = 1）。",
        ["Child_BlankPasswordPolicyFailed"] = "修改空密码登录策略失败：{0}",
        ["Child_BlankPasswordAllowedNotice"] = "本机当前允许无密码账户远程登录（无密码使用子会话所需）。这会降低安全性；设置密码或不再使用子会话后，请重新禁止。",
        ["Child_BlankPasswordRestoreBtn"] = "重新禁止无密码远程登录",

        // Emulator
        ["Emulator_Title"] = "模拟器管理",
        ["Emulator_ScanRefresh"] = "扫描刷新",
        ["Emulator_InstancesTitle"] = "模拟器实例",
        ["Emulator_EmptyHint"] = "未检测到模拟器实例。安装 MuMu 模拟器或雷电模拟器后点击右上角「扫描刷新」。",
        ["Emulator_AutoHideWindow"] = "启动模拟器后自动隐藏窗口",
        ["Emulator_AutoHideWindowDesc"] = "目前支持 MuMu 模拟器 12。启用后，由 OK-Manager 启动的模拟器会自动隐藏窗口到后台，不影响 ADB 截图与脚本运行。",
        ["Emulator_ResolutionPrefix"] = "分辨率: ",
        ["Emulator_StatusOnline"] = "运行中",
        ["Emulator_StatusStarting"] = "启动中...",
        ["Emulator_StatusStartingShort"] = "启动中",
        ["Emulator_StatusStopping"] = "停止中...",
        ["Emulator_StatusStoppingShort"] = "停止中",
        ["Emulator_StatusOffline"] = "已停止",
        ["Emulator_StatusError"] = "异常",
        ["Emulator_InitialStatus"] = "点击「扫描刷新」自动识别本机模拟器实例。",
        ["Emulator_Scanning"] = "正在扫描本机模拟器实例...",
        ["Emulator_NoneDetected"] = "未检测到模拟器实例（支持 MuMu、雷电模拟器）。",
        ["Emulator_DetectedCount"] = "共识别 {0} 个实例（{1} 个运行中）。",
        ["Emulator_ScanFailed"] = "扫描模拟器实例失败: {0}",
        ["Emulator_StartingInstance"] = "正在启动 {0} 实例 #{1}（{2}）...",
        ["Emulator_StartedInstance"] = "{0} 实例 #{1}（{2}）已启动。",
        ["Emulator_StartFailed"] = "启动 {0} 实例 #{1} 失败: {2}",
        ["Emulator_StoppingInstance"] = "正在停止 {0} 实例 #{1}（{2}）...",
        ["Emulator_StoppedInstance"] = "{0} 实例 #{1}（{2}）已停止。",
        ["Emulator_StopFailed"] = "停止 {0} 实例 #{1} 失败: {2}",

        // Settings
        ["Settings_Title"] = "设置",
        ["Settings_Subtitle"] = "全局设置，适用于所有项目",
        ["Settings_LanguageTitle"] = "界面语言",
        ["Settings_LanguageSubtitle"] = "切换应用显示语言（立即生效）",
        ["Settings_LangSystem"] = "跟随系统",
        ["Settings_UpdateTitle"] = "OK脚本管家 更新",
        ["Settings_CheckUpdate"] = "检查更新",
        ["Settings_UpdateAndRestart"] = "更新并重启",
        ["Settings_ViewReleasePage"] = "查看发布页",
        ["Settings_LogonTasksTitle"] = "子会话中不启动",
        ["Settings_LogonTasksDesc"] = "连接子会话会再次触发登录计划任务，可能使 Clash Verge 等程序的窗口弹到前台。勾选的任务会在连接时临时禁用（最多 3 分钟），随后自动恢复。",
        ["Settings_LogonTasksEmpty"] = "未找到当前账户的登录计划任务。",
        ["Settings_LogonTasksFailed"] = "读取登录计划任务失败: {0}",
        ["Settings_AutoStartTitle"] = "开机自启动",
        ["Settings_AutoStartDesc"] = "开机登录系统时自动启动 OK脚本管家（不会在 Windows 子会话中自动启动）。",
        ["Settings_AutoStartSyncFailed"] = "更新开机自启动设置失败: {0}",
        ["Settings_AutoCheckUpdate"] = "启动时自动检查更新",
        ["Settings_RunReportTitle"] = "运行报告",
        ["Settings_RunReportDesc"] = "运行时定时截取程序窗口（无界面时跳过）与游戏窗口，结束后生成报告，重点标出画面卡住、日志停滞与报错。在项目卡片上点「运行报告」查看。",
        ["Settings_ScreenshotInterval"] = "截图间隔",
        ["Settings_StuckThreshold"] = "多久无变化算卡住",
        ["Settings_DailyResetTitle"] = "每日刷新时间",
        ["Settings_DailyResetDesc"] = "按本机时间界定「今日」，用于运行报告按日分组及项目列表显示今日最近一次运行状态（默认每天 05:00 刷新）。",
        ["Settings_ThemeTitle"] = "界面主题",
        ["Settings_ThemeSubtitle"] = "切换深色、浅色或跟随系统",
        ["Settings_ThemeSystem"] = "跟随系统",
        ["Settings_ThemeDark"] = "深色",
        ["Settings_ThemeLight"] = "浅色",
        ["Settings_CdkTitle"] = "Mirror酱 CDK",
        ["Settings_CdkDesc"] = "通过 Mirror酱 下载与更新项目时使用。同一个 CDK 适用于所有项目，仅保存在本机。",
        ["Settings_CurrentVersion"] = "当前版本 v{0}",
        ["Settings_CdkSet"] = "已设置 CDK。",
        ["Settings_CdkNotSet"] = "尚未设置 CDK。",
        ["Settings_CdkSaved"] = "CDK 已保存。",
        ["Settings_CdkCleared"] = "CDK 已清除。",
        ["Settings_CdkValidating"] = "正在验证 CDK...",
        ["Cdk_InvalidAlertTitle"] = "Mirror酱 CDK 无效",
        ["Settings_NewVersionFmt"] = "新版本 {0}",
        ["Settings_EveryNSeconds"] = "每 {0} 秒",
        ["Settings_NMinutes"] = "{0} 分钟",
        ["Settings_CheckingUpdate"] = "正在检查更新...",
        ["Settings_UpToDate"] = "已是最新版本。",
        ["Settings_NoUpdatePackage"] = "该版本没有更新包，请前往发布页下载完整安装包。",
        ["Settings_UpdateFoundFmt"] = "发现新版本 {0}（{1}更新包 {2}）。",
        ["Settings_CheckUpdateFailed"] = "检查更新失败: {0}",
        ["Settings_ConfirmUpdateTitle"] = "更新 OK脚本管家",
        ["Settings_ConfirmUpdateBusy"] = "更新到 {0} 后 OK脚本管家 会自动重启，正在运行的项目和队列将被停止。是否继续？",
        ["Settings_ConfirmUpdateIdle"] = "更新到 {0} 后 OK脚本管家 会自动重启。是否继续？",
        ["Settings_ReplacingFiles"] = "正在替换文件...",
        ["Settings_UpdateRestarting"] = "更新完成，正在重启...",
        ["Settings_UpdateFailed"] = "更新失败: {0}",
        ["Settings_NoReleaseNotes"] = "（此版本没有更新说明）",

        // Install Dialog & Main Runtime
        ["Install_TitleFmt"] = "安装 {0}",
        ["Install_FetchingVersion"] = "正在获取版本信息...",
        ["Install_Failed"] = "安装失败",
        ["Install_Cancelling"] = "正在取消...",
        ["Main_StartedLog"] = "{0} {1} 已启动（{2}），已添加 {3} 个项目。",
        ["Main_DetectedAppOne"] = "自动检测到已安装项目「{0}」。",
        ["Main_DetectedAppMany"] = "自动检测到 {0} 个已安装项目。",
        ["Main_UpdatedFromTo"] = "{0} 已从 v{1} 更新到 v{2}。",
        ["Main_ProjectAdded"] = "已添加项目「{0}」。",
        ["Main_AppUpdateFound"] = "发现 {0} 新版本 {1}，可在「设置」中更新。",
        ["Main_CheckingLatest"] = "正在检查最新版本...",
        ["Main_CheckingProjectUpdate"] = "正在检查「{0}」更新...",
        ["Main_NewVersionDetail"] = "发现新版本: {0}（{1}）",
        ["Main_UpToDateVersion"] = "已是最新版本（{0}）",
        ["Main_CheckUpdateFailedStatus"] = "{0}: 检查更新失败。",
        ["Main_InstallingProject"] = "正在安装「{0}」...",
        ["Main_UpdatingTo"] = "正在更新到 {0}...",
        ["Main_InstallingDeps"] = "正在安装依赖...",
        ["Main_IncrementalUpdatingTo"] = "正在增量更新到 {0}...",
        ["Main_PreparingDownload"] = "准备下载 {0}...",
        ["Main_InstalledVersion"] = "已安装 {0}",
        ["Main_ProjectReady"] = "「{0}」已就绪（{1}）。",
        ["Main_InstallCancelled"] = "已取消安装。",
        ["Main_InstallCancelledStatus"] = "{0}: 已取消安装。",
        ["Main_InstallFailedFmt"] = "安装失败: {0}",
        ["Main_InstallFailedStatus"] = "{0}: 安装失败。",
        ["Main_RunningInMode"] = "正在{0}中运行...",
        ["Main_StartedInMode"] = "已启动「{0}」（{1}）。",
        ["Main_ManuallyStopped"] = "已手动停止。",
        ["Main_ErrorFmt"] = "错误: {0}",
        ["Main_ExitedWithCode"] = "已退出（退出码 {0}）。",
        ["Main_StoppingProcessTree"] = "正在结束进程树...",
        ["Main_QueueAllAlreadyDone"] = "队列中的所有项目均已完成，无需重复执行。",
        ["Main_QueueRunningCount"] = "正在执行队列，共 {0} 个项目...",
        ["Main_QueueSkipBusy"] = "队列跳过：项目正忙或已在运行。",
        ["Main_QueueSkipNotInstalled"] = "队列跳过：项目尚未安装。",
        ["Main_QueueSkipNoTarget"] = "队列跳过：未选择运行目标（请先选择桌面会话或模拟器实例）。",
        ["Main_TargetUnselected"] = "未选择",
        ["Main_QueueTaskPart"] = "任务 {0}，",
        ["Main_QueueTaskResizePart"] = "任务 {0}，分辨率 {1}，",
        ["Main_QueueExecutingItem"] = "队列执行中（{0}{1}{2}）...",
        ["Main_QueueStatusExecuting"] = "正在执行「{0}」（{1}{2}{3}）...",
        ["Main_QueueStartingEmulator"] = "队列执行中（{0}正在启动模拟器 {1}...）",
        ["Main_QueueStatusStartingEmulator"] = "正在启动模拟器 {0}（用于「{1}」）...",
        ["Main_QueueStoppingEmulator"] = "队列执行中（{0}正在关闭模拟器 {1}...）",
        ["Main_ExitCodeFmt"] = "退出码 {0}",
        ["Main_ExecFailedFmt"] = "执行失败（{0}，退出码 {1}）。",
        ["Main_Stopped"] = "已停止。",
        ["Main_CompletedAllTargets"] = "已完成全部 {0} 个运行目标。",
        ["Main_CompletedExit0"] = "已完成（退出码 0）。",
        ["Main_ExecFailed"] = "执行失败。",
        ["Main_QueueTimeoutMsg"] = "运行超过 {0} 分钟，已终止并跳过。",
        ["Main_QueueStopped"] = "队列已停止。",
        ["Main_QueueAllDone"] = "队列已全部执行完成。",
        ["Main_QueuePartialFailed"] = "队列执行完成，部分项目失败。",
        ["Main_QueueStopping"] = "正在停止当前队列任务...",
        ["Main_ChildRepairing"] = "正在修复子会话环境...",
        ["Main_ChildRepairDone"] = "子会话环境修复完成。",
        ["Main_ChildConnecting"] = "正在连接本地回环 RDP 子会话并启动代理...",
        ["Main_ChildConnected"] = "子会话已连接，运行代理已就绪。",
        ["Main_ChildDisconnected"] = "子会话已断开连接。",

        // Notifications
        ["Nav_Notifications"] = "消息通知",
        ["Notify_Title"] = "消息通知",
        ["Notify_Subtitle"] = "运行结束后把结果推送到手机、邮箱或群聊。",
        ["Notify_WhenTitle"] = "何时通知",
        ["Notify_QueueRuns"] = "队列运行结束后",
        ["Notify_SingleRuns"] = "单个项目运行结束后",
        ["Notify_TriggerLabel"] = "发送条件",
        ["Notify_TriggerAlways"] = "每次都发送",
        ["Notify_TriggerProblems"] = "失败或发现问题时",
        ["Notify_TriggerFailures"] = "仅失败时",
        ["Notify_DetailedReport"] = "发送详细报告",
        ["Notify_DetailedReportDesc"] = "邮件和 Discord 会附带每个项目带截图的 HTML 运行报告；PushPlus 发送 HTML 汇总。",
        ["Notify_ChannelsTitle"] = "通知渠道",
        ["Notify_ChannelsDesc"] = "可添加多个渠道。密钥和密码仅保存在本机。",
        ["Notify_AddChannel"] = "添加",
        ["Notify_NoChannels"] = "还没有通知渠道。选择类型后点击「添加」。",
        ["Notify_Test"] = "发送测试",
        ["Notify_Delete"] = "删除",
        ["Notify_Testing"] = "正在发送…",
        ["Notify_TestOk"] = "测试消息已发送。",
        ["Notify_TestFailed"] = "发送失败：{0}",
        ["Notify_TestTitle"] = "{0} 测试通知",
        ["Notify_TestBody"] = "收到这条消息说明通知渠道配置正确。（{0}）",
        ["Notify_SentLog"] = "已推送通知：{0}",
        ["Notify_SendFailedLog"] = "推送通知失败（{0}）：{1}",
        ["Notify_ShowSecrets"] = "显示密钥",
        ["Notify_FieldName"] = "名称",
        ["Notify_FieldUrl"] = "Webhook 地址",
        ["Notify_FieldSendKey"] = "SendKey",
        ["Notify_FieldToken"] = "Token",
        ["Notify_FieldTopic"] = "群组编码（可选）",
        ["Notify_FieldSecret"] = "加签密钥（可选）",
        ["Notify_FieldDeviceKey"] = "设备 Key",
        ["Notify_FieldBarkServer"] = "服务器（可选）",
        ["Notify_FieldSmtpPreset"] = "邮箱类型",
        ["Notify_FieldSmtpHost"] = "SMTP 服务器",
        ["Notify_FieldSmtpPort"] = "端口",
        ["Notify_FieldSmtpUser"] = "发件邮箱",
        ["Notify_FieldSmtpPassword"] = "授权码 / 密码",
        ["Notify_FieldSmtpTo"] = "收件邮箱（留空则发给自己）",
        ["Notify_FieldMethod"] = "请求方法",
        ["Notify_FieldHeaders"] = "请求头（JSON）",
        ["Notify_FieldTemplate"] = "消息模板",
        ["Notify_SmtpPresetQQ"] = "QQ 邮箱",
        ["Notify_SmtpPreset163"] = "163 邮箱",
        ["Notify_SmtpPresetCustom"] = "其他",
        ["Notify_Type_System"] = "系统通知",
        ["Notify_Type_Smtp"] = "邮件（SMTP）",
        ["Notify_Type_ServerChan"] = "Server酱",
        ["Notify_Type_PushPlus"] = "PushPlus",
        ["Notify_Type_WeCom"] = "企业微信机器人",
        ["Notify_Type_DingTalk"] = "钉钉机器人",
        ["Notify_Type_Feishu"] = "飞书机器人",
        ["Notify_Type_Bark"] = "Bark",
        ["Notify_Type_Discord"] = "Discord",
        ["Notify_Type_CustomWebhook"] = "自定义 Webhook",
        ["Notify_Hint_System"] = "在本机弹出 Windows 通知。",
        ["Notify_Hint_Smtp"] = "QQ/163 邮箱需在邮箱设置中开启 SMTP 服务，并填写生成的授权码（不是登录密码）。",
        ["Notify_Hint_ServerChan"] = "在 sct.ftqq.com 获取 SendKey，也支持 Server酱³（sctp 开头）。",
        ["Notify_Hint_PushPlus"] = "在 pushplus.plus 获取 token。",
        ["Notify_Hint_WeCom"] = "群机器人 Webhook 地址：https://qyapi.weixin.qq.com/cgi-bin/webhook/send?key=…",
        ["Notify_Hint_DingTalk"] = "机器人 Webhook 地址。若安全设置选择了「加签」，请填写 SEC 开头的密钥。",
        ["Notify_Hint_Feishu"] = "自定义机器人 Webhook 地址。若开启了签名校验，请填写密钥。",
        ["Notify_Hint_Bark"] = "Bark App 中的设备 Key。服务器留空则使用 https://api.day.app。",
        ["Notify_Hint_Discord"] = "频道设置 → 整合 → Webhook → 复制 Webhook 地址。",
        ["Notify_Hint_CustomWebhook"] = "可用占位符：{title} {content} {markdown} {html} {short} {outcome} {datetime} {date} {time}",

        // Scheduling
        ["Nav_Scheduling"] = "定时计划",
        ["Queue_EditSchedule"] = "定时设置…",
        ["Sched_Title"] = "定时计划",
        ["Sched_Subtitle"] = "在设定时间自动运行队列，到点前唤醒电脑，并选择队列完成后电脑要做什么。",
        ["Sched_NextRunLabel"] = "下次定时运行",
        ["Sched_NoTimes"] = "未开启每天定时运行",
        ["Sched_NoTimesHint"] = "在下方开启「每天定时运行」，或设置启动 OK脚本管家 时自动运行队列。",
        ["Sched_StartupOnlyHint"] = "队列仍会自动运行：{0}。",
        ["Sched_Today"] = "今天",
        ["Sched_Tomorrow"] = "明天",
        ["Sched_DayLong_Monday"] = "周一",
        ["Sched_DayLong_Tuesday"] = "周二",
        ["Sched_DayLong_Wednesday"] = "周三",
        ["Sched_DayLong_Thursday"] = "周四",
        ["Sched_DayLong_Friday"] = "周五",
        ["Sched_DayLong_Saturday"] = "周六",
        ["Sched_DayLong_Sunday"] = "周日",
        ["Sched_InUnderMinute"] = "不到 1 分钟后",
        ["Sched_InMinutes"] = "{0} 分钟后",
        ["Sched_InHoursMinutes"] = "{0} 小时 {1} 分钟后",
        ["Sched_InDaysHours"] = "{0} 天 {1} 小时后",
        ["Sched_DetailWakeAt"] = "{0} 唤醒电脑",
        ["Sched_DetailThen"] = "完成后：{0}",
        ["Sched_DetailThenNothing"] = "完成后电脑保持开启",
        ["Sched_QueueSummaryNext"] = "下次运行：{0}",
        ["Sched_QueueSummaryManual"] = "未设置自动运行",
        ["Sched_QueueSummaryThen"] = "队列完成后：{0}",
        ["Sched_QueueSummaryAuto"] = "自动运行：{0}",
        ["Sched_WarnQueueEmpty"] = "队列为空。请在项目卡片上选择要运行的任务，否则自动运行时无事可做。",
        ["Sched_WarnWakeTimersOff"] = "Windows 唤醒定时器已关闭，电脑不会为定时运行而唤醒。请在下方「唤醒电脑」中开启。",
        ["Sched_WarnNoAutoStart"] = "只有 OK脚本管家 正在运行时定时才会生效。建议开启「开机自启动」，重启后也能自动运行。",
        ["Sched_WarnShutdownWake"] = "关机后的电脑无法被定时唤醒。如需为下次定时运行唤醒，请选择「睡眠」或「休眠」。",
        ["Sched_DailyTimeLabel"] = "运行时间",
        ["Sched_TimesTitle"] = "每天定时运行",
        ["Sched_TimesDesc"] = "每天在下方时间启动队列。错过超过 10 分钟（电脑关机或睡眠）的定时将被跳过。",
        ["Sched_StartupTitle"] = "启动 OK脚本管家 时",
        ["Sched_AutoRunTitle"] = "自动运行队列",
        ["Sched_AutoRunDesc"] = "每天最多一次，一天的开始以设置中的「每日刷新时间」为准。可与上方定时同时使用。",
        ["Sched_WakeTitle"] = "唤醒电脑",
        ["Sched_WakeDesc"] = "在每次定时运行前，把电脑从睡眠或休眠中唤醒。",
        ["Sched_WakeLeadLabel"] = "唤醒时间",
        ["Sched_MinutesBefore"] = "运行前 {0} 分钟",
        ["Sched_WakeTimersOn"] = "✓ 当前电源计划已允许 Windows 唤醒定时器。",
        ["Sched_WakeTimersOff"] = "当前电源计划已关闭 Windows 唤醒定时器，电脑不会被唤醒。",
        ["Sched_WakeTimersImportant"] = "当前电源计划只允许「重要的唤醒定时器」，电脑可能不会被唤醒。",
        ["Sched_WakeTimersUnknown"] = "无法读取 Windows 唤醒定时器设置。",
        ["Sched_WakeTimersEnableBtn"] = "允许唤醒定时器",
        ["Sched_WakeTimersEnableFailed"] = "无法开启唤醒定时器: {0}",
        ["Sched_WakeSyncFailed"] = "无法设置唤醒任务: {0}",
        ["Sched_WakeNote"] = "在已登录 Windows 时，可从睡眠和休眠中唤醒；已关机的电脑无法唤醒。部分电脑还需在 BIOS 中允许定时唤醒。",
        ["Sched_AfterTitle"] = "队列完成后",
        ["Sched_AfterDesc"] = "队列中的所有项目运行完毕后，电脑要做什么。",
        ["Sched_Power_None"] = "不操作",
        ["Sched_Power_Sleep"] = "睡眠",
        ["Sched_Power_Hibernate"] = "休眠",
        ["Sched_Power_Shutdown"] = "关机",
        ["Sched_HintSleep"] = "低功耗，几秒即可恢复。搭配「唤醒电脑」可在下次定时自动唤醒运行。",
        ["Sched_HintSleepUnavailable"] = "这台电脑未报告支持睡眠，可能无法进入睡眠。",
        ["Sched_HintModernStandby"] = "这台电脑使用新式待机：将关闭屏幕并进入待机。",
        ["Sched_HintHibernate"] = "把当前状态保存到硬盘后断电；仍可为下次定时运行唤醒。",
        ["Sched_HintHibernateUnavailable"] = "这台电脑未开启休眠（以管理员身份运行「powercfg /hibernate on」开启），操作可能失败。",
        ["Sched_HintShutdown"] = "关闭所有程序并关闭电脑。",
        ["Sched_CountdownLabel"] = "执行前等待",
        ["Sched_Seconds"] = "{0} 秒",
        ["Sched_Minutes"] = "{0} 分钟",
        ["Sched_OnlyAfterAuto"] = "仅在自动运行后执行",
        ["Sched_OnlyAfterAutoDesc"] = "手动启动队列时不执行此操作，避免关掉你正在使用的电脑。",
        ["Sched_KeepAwake"] = "队列运行时阻止电脑睡眠",
        ["Sched_KeepAwakeDesc"] = "防止运行途中电脑睡眠或关闭屏幕。不会修改电源设置。",
        ["Sched_CountdownTitle"] = "队列已完成 · {0}",
        ["Sched_CountdownText"] = "电脑将在 {1} 秒后{0}。",
        ["Sched_CountdownRunNow"] = "立即{0}",
        ["Sched_PowerCancelledLog"] = "已取消队列完成后的{0}。",
        ["Sched_PowerCountdownLog"] = "队列已完成，{1} 秒后{0}（可取消）。",
        ["Sched_PowerCountdownToast"] = "{1} 秒后{0}。打开 OK脚本管家 可取消。",
        ["Sched_PowerSkippedBusy"] = "已跳过电源操作：倒计时期间有任务开始运行。",
        ["Sched_PowerExecutingLog"] = "正在执行电源操作：{0}。",
        ["Sched_PowerFailed"] = "{0}失败: {1}",
        ["Sched_SkippedBusyLog"] = "已跳过 {0} 的定时运行：队列或项目正在运行。",
        ["Sched_SkippedEmptyLog"] = "已跳过 {0} 的定时运行：队列为空。",
        ["Sched_SkippedDoneLog"] = "已跳过 {0} 的定时运行：队列中的项目今天都已完成。",
        ["Sched_TriggeredLog"] = "开始定时运行队列（{0}）。",
    };
}
