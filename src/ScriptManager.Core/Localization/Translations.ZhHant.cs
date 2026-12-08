namespace ScriptManager.Core.Localization;

internal static partial class Translations
{
    public static readonly IReadOnlyDictionary<string, string> ZhHant = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // App & Navigation
        ["App_Name"] = "OK腳本管家",
        ["App_Subtitle"] = "腳本管理與子工作階段隔離",
        ["App_WindowTitle"] = "OK腳本管家 v{0}",
        ["Nav_Scripts"] = "專案管理",
        ["Nav_Reports"] = "執行報告",
        ["Nav_Logs"] = "即時日誌",
        ["Nav_ChildSession"] = "子工作階段",
        ["Nav_Emulator"] = "模擬器",
        ["Nav_Settings"] = "設定",
        ["Nav_NewVersionBadge"] = "有新版本",

        ["Nav_About"] = "關於",

        ["About_Title"] = "關於",

        ["About_Subtitle"] = "版本、官網與社群",

        ["About_Version"] = "版本",

        ["About_LinksTitle"] = "連結",

        ["About_Website"] = "官網與文件",

        ["About_Community"] = "社群",

        ["About_GitHub"] = "GitHub 原始碼",

        ["About_Sponsor"] = "愛發電贊助",

        // Common
        ["Common_Ready"] = "就緒",
        ["Common_Ok"] = "確定",
        ["Common_Cancel"] = "取消",
        ["Common_Close"] = "關閉",
        ["Common_Save"] = "儲存",
        ["Common_Clear"] = "清除",
        ["Common_Refresh"] = "重新整理",
        ["Common_Back"] = "返回",
        ["Common_Select"] = "選擇",
        ["Common_Enable"] = "啟用",
        ["Common_Start"] = "啟動",
        ["Common_Stop"] = "停止",
        ["Common_Unknown"] = "未知",
        ["Common_None"] = "無",
        ["Common_Yes64Bit"] = "是（64位元）",
        ["Common_No"] = "否",
        ["Common_Enabled"] = "已啟用",
        ["Common_Disabled"] = "未啟用",
        ["Common_Connected"] = "已連線",
        ["Common_Disconnected"] = "未連線",
        ["Common_Connecting"] = "連線中...",
        ["Common_ConnectionError"] = "連線錯誤",
        ["Common_MainDesktop"] = "主桌面",
        ["Common_ChildSession"] = "子工作階段",
        ["Common_System"] = "系統",

        // Projects / Scripts
        ["Scripts_Title"] = "專案管理",
        ["Scripts_AddProjectBtn"] = "+ 新增內建專案",
        ["Scripts_AddBtn"] = "新增專案",
        ["Scripts_AddBuiltInItem"] = "內建專案…",
        ["Scripts_AddCustomItem"] = "自訂腳本…",
        ["Scripts_GroupQueued"] = "佇列中 · {0}",
        ["Scripts_GroupNotQueued"] = "未加入佇列 · {0}",
        ["Scripts_GroupDragHint"] = "拖曳卡片可在同一組內調整順序；用卡片右側的開關在兩組之間移動",
        ["Scripts_QueueToggleName"] = "加入佇列",
        ["Scripts_CheckAllUpdates"] = "檢查全部更新",
        ["Scripts_UpdateAllFmt"] = "全部更新 ({0})",
        ["Scripts_Loading"] = "正在載入專案...",
        ["Scripts_EmptyTitle"] = "尚未新增任何專案",
        ["Scripts_EmptyHint"] = "新增內建專案即可下載安裝並啟動它，也可以新增你自己的腳本。",
        ["Scripts_BannerEmpty"] = "尚未新增任何專案",
        ["Scripts_BannerCount"] = "已新增 {0} 個專案",
        ["Scripts_BannerCountWithWarnings"] = "已新增 {0} 個專案，載入設定時發現 {1} 條警告。",
        ["Scripts_QueueToggleTooltip"] = "切換是否將此專案加入執行佇列",
        ["Scripts_QueueTaskTooltip"] = "佇列中執行的任務",
        ["Scripts_ResolutionTooltip"] = "執行任務前調整遊戲解析度",
        ["Scripts_SessionModeTooltip"] = "選擇執行工作階段模式",
        ["Scripts_DesktopSessionSingle"] = "PC 桌面工作階段（單選）",
        ["Scripts_EmulatorInstancesMulti"] = "模擬器執行個體（可多選，依序執行）",
        ["Scripts_NoEmulatorOptionsHint"] = "未偵測到模擬器執行個體，請在「模擬器」頁面或點擊重新整理掃描。",
        ["Scripts_RunReport"] = "執行報告",
        ["Scripts_RunReportTooltip"] = "開啟最近一次執行的報告：定時截圖，重點標示卡住與錯誤",
        ["Scripts_NoReportYet"] = "還沒有執行報告：專案執行後產生",
        ["Scripts_Uninstall"] = "解除安裝",
        ["Scripts_UninstallTooltip"] = "刪除已安裝的檔案並從清單中移除",
        ["Scripts_AddDialogTitle"] = "新增內建專案",
        ["Scripts_AddDialogSubtitle"] = "OK腳本管家可以為你下載、安裝與更新的專案",
        ["Scripts_SearchProjectsPlaceholder"] = "搜尋專案名稱或簡介...",
        ["Scripts_NoMatchingProjects"] = "沒有找到相符的專案。",
        ["Scripts_AllProjectsAdded"] = "所有可用專案都已新增。",
        ["Scripts_ChooseSourceTitle"] = "選擇來源",
        ["Scripts_ChooseSourceSubtitle"] = "{0} 從哪裡取得？選擇下載來源後會立即開始下載安裝。",
        ["Scripts_CdkDialogTitle"] = "填寫 Mirror醬 CDK",
        ["Scripts_CdkDialogSubtitle"] = "{0} 透過 Mirror醬 下載與更新，需要有效的 CDK。同一個 CDK 適用於所有 Mirror醬 專案，僅儲存在本機。",
        ["Scripts_CdkPlaceholder"] = "請輸入 CDK",
        ["Scripts_ShowCdk"] = "顯示 CDK",
        ["Scripts_GetCdkLink"] = "還沒有 CDK？前往 Mirror醬 取得",
        ["Scripts_QueueNotQueued"] = "不執行",
        ["Scripts_QueueRunProject"] = "執行",
        ["Scripts_NoResize"] = "不調整解析度",
        ["Scripts_TargetSelect"] = "選擇執行目標",
        ["Scripts_TargetNone"] = "尚未選擇執行目標",
        ["Scripts_TargetEmulatorsCount"] = "{0} 個模擬器",
        ["Scripts_TargetDesktopAndEmulators"] = "{0} + {1} 個模擬器",
        ["Scripts_TargetOrder"] = "執行順序: {0}",
        ["Scripts_InstallBtn"] = "安裝",
        ["Scripts_UpdateBtn"] = "更新",
        ["Scripts_ReinstallBtn"] = "重新安裝",
        ["Scripts_BadgeRunning"] = "執行中",
        ["Scripts_BadgeInstalling"] = "安裝中...",
        ["Scripts_BadgeChecking"] = "檢查中...",
        ["Scripts_BadgeStopping"] = "正在停止...",
        ["Scripts_BadgeUninstalling"] = "解除安裝中...",
        ["Scripts_BadgeError"] = "錯誤",
        ["Scripts_BadgeInstalled"] = "已安裝",
        ["Scripts_BadgeNotInstalled"] = "未安裝",
        ["Scripts_QueueBadgeRunning"] = "執行中",
        ["Scripts_QueueBadgeSucceeded"] = "已完成",
        ["Scripts_QueueBadgeFailed"] = "執行失敗",
        ["Scripts_QueueBadgeCancelled"] = "已取消",
        ["Scripts_QueueBadgeQueued"] = "已加入佇列",
        ["Scripts_LocalLabel"] = "本機",
        ["Scripts_InstalledLocal"] = "已安裝（本機）",
        ["Scripts_LatestVersionFmt"] = "{0}  ->  最新版本: {1}",
        ["Scripts_CatalogBadgeGameHasApp"] = "該遊戲已有專案",
        ["Scripts_CatalogBadgeGameDetected"] = "已偵測到遊戲",
        ["Scripts_CatalogSourcesPrefix"] = "可選來源: {0}",
        ["Scripts_CatalogLocalInstall"] = "本機安裝",
        ["Source_Title_MirrorChyan"] = "從 Mirror醬 下載",
        ["Source_Title_Netdisk"] = "從網盤下載",
        ["Source_ShareBaidu"] = "開啟百度網盤",
        ["Source_ShareQuark"] = "開啟夸克網盤",
        ["Source_Title_GitHub"] = "從 GitHub 下載",
        ["Source_Title_DirectUrl"] = "從直連下載",
        ["Source_Title_GitCheckout"] = "使用本機 Git Clone",
        ["Source_Title_Local"] = "使用本機已有安裝",
        ["Source_Desc_MirrorChyan"] = "高速下載，支援線上更新，需要 Mirror醬 CDK。",
        ["Source_Desc_Netdisk"] = "從網盤下載手動安裝後，再點擊使用本機已有安裝。",
        ["Source_Desc_GitHub_OkScript"] = "從 GitHub Releases（{0}）免費下載完整安裝包，之後透過 git 增量更新。",
        ["Source_Desc_GitHub_Other"] = "從 GitHub Releases（{0}）免費下載完整安裝包，更新時重新下載。",
        ["Source_Desc_GitCheckout"] = "選擇 git clone 下來的原始碼儲存庫，用 git 拉取更新、pip 安裝相依套件（需要 Git 與 Python）。",
        ["Source_Desc_Local"] = "選擇電腦上已安裝的資料夾（如網盤下載安裝或解壓的安裝包），不重新下載，支援線上更新。",
        ["Source_Action_Netdisk"] = "從網盤下載",
        ["Source_Action_Local"] = "選擇資料夾",
        ["Source_Action_GitCheckout"] = "選擇儲存庫",
        ["Source_Action_Download"] = "新增並下載",
        ["Source_Short_MirrorChyan"] = "Mirror醬",
        ["Source_Short_GitHub"] = "GitHub",
        ["Source_Short_DirectUrl"] = "直連",
        ["Source_Short_GitCheckout"] = "Git Clone",
        ["Source_Short_Local"] = "本機",
        ["Source_Describe_MirrorChyan"] = "Mirror醬: {0}",
        ["Source_Describe_Local"] = "本機已有安裝",
        ["Source_Describe_GitCheckout"] = "本機 Git Clone",
        ["Source_Describe_GitHub"] = "GitHub 儲存庫: {0}",
        ["Source_Describe_DirectUrl"] = "直連下載: {0}",
        ["Scripts_PickGitFolder"] = "選擇 {0} 的 git 儲存庫資料夾",
        ["Scripts_PickInstallFolder"] = "選擇 {0} 的安裝資料夾",
        ["Scripts_LocalExeNotFound"] = "在「{0}」中未找到 {1}，請選擇 {2} 的安裝資料夾。",
        ["Scripts_DownloadCancelledRetry"] = "已取消下載，可重新選擇來源。",
        ["Scripts_DownloadFailedFmt"] = "下載安裝失敗: {0}",
        ["Scripts_UninstallUnsafeFmt"] = "無法解除安裝: {0}",
        ["Scripts_UninstallConfirmFiles"] = "將永久刪除「{0}」的安裝資料夾及其中的所有檔案（包含設定），且無法復原：\n\n{1}",
        ["Scripts_UninstallConfirmGit"] = "將從清單中移除「{0}」。git 儲存庫中的檔案不會被刪除：\n\n{1}",
        ["Custom_AddScriptBtn"] = "+ 新增自訂腳本",
        ["Custom_AddScriptTooltip"] = "執行你自己的 .exe、.bat、.cmd、.ps1、.py 檔案或它們的捷徑",
        ["Scripts_AddProjectTooltip"] = "從 OK腳本管家可下載、安裝與更新的專案中選擇",
        ["Custom_AddTitle"] = "新增自訂腳本",
        ["Custom_EditTitle"] = "編輯自訂腳本",
        ["Custom_AddButton"] = "新增",
        ["Custom_FormSubtitle"] = "已依據檔案自動填寫，一般直接點選「新增」即可。",
        ["Custom_NameLabel"] = "名稱",
        ["Custom_ScriptLabel"] = "腳本",
        ["Custom_Change"] = "更換…",
        ["Custom_ArgumentsLabel"] = "啟動參數",
        ["Custom_ArgumentsPlaceholder"] = "選填",
        ["Custom_WorkingDirLabel"] = "工作目錄",
        ["Custom_Browse"] = "瀏覽…",
        ["Custom_GameLabel"] = "追蹤的遊戲（選填）",
        ["Custom_GameHint"] = "與內建專案相同：執行報告會擷取遊戲視窗，腳本結束後不會等待遊戲結束。",
        ["Custom_GamePlaceholder"] = "遊戲處理程序，例如 StarRail.exe",
        ["Custom_GameChoose"] = "選擇…",
        ["Custom_GameNoSuggestions"] = "未找到已開啟的遊戲視窗。請先啟動遊戲，或點選「瀏覽」選擇遊戲程式。",
        ["Custom_GameBrowseTooltip"] = "選擇遊戲的 .exe",
        ["Custom_GameClear"] = "清除",
        ["Custom_GameRunningFmt"] = "{0} — 已開啟：{1}",
        ["Custom_GameInstalledFmt"] = "{0} — 已安裝，{1} 使用",
        ["Custom_GameKnownFmt"] = "{0} — {1} 使用",
        ["Custom_Advanced"] = "進階",
        ["Custom_GameTitleLabel"] = "遊戲視窗標題",
        ["Custom_GameTitlePlaceholder"] = "選填，多個以 | 分隔",
        ["Custom_CompletionLabel"] = "輸出符合時視為完成",
        ["Custom_CompletionHint"] = "適用於不會自行結束的腳本：佇列執行時輸出的某一行符合此正規表示式後，即結束腳本並視為成功。",
        ["Custom_CompletionPlaceholder"] = "選填，正規表示式",
        ["Custom_PickScript"] = "選擇要執行的腳本",
        ["Custom_PickWorkingDir"] = "選擇工作目錄",
        ["Custom_PickGame"] = "選擇遊戲程式",
        ["Custom_Edit"] = "編輯",
        ["Custom_EditTooltip"] = "修改此自訂腳本的設定",
        ["Custom_EditWhileRunning"] = "請先停止執行或佇列再編輯。",
        ["Custom_Remove"] = "移除",
        ["Custom_RemoveTooltip"] = "從清單移除，不會刪除腳本檔案",
        ["Custom_RemoveDialogTitle"] = "移除 {0}",
        ["Custom_RemoveConfirm"] = "將從清單中移除「{0}」。腳本檔案不會被刪除：\n\n{1}",
        ["Custom_SourceSummary"] = "自訂腳本：{0}",
        ["Custom_FileNotFound"] = "找不到檔案：{0}",
        ["Custom_ShortcutUnreadable"] = "無法找到此捷徑指向的程式：{0}",
        ["Custom_UnsupportedType"] = "無法將 {0} 作為腳本執行。支援：{1}",
        ["Custom_NameRequired"] = "請填寫名稱。",
        ["Custom_WorkingDirNotFound"] = "找不到工作目錄：{0}",
        ["Custom_BadPattern"] = "正規表示式無效：{0}",
        ["Custom_PythonNotFound"] = "找不到執行 {0} 所需的 Python。請安裝 Python，或在腳本旁建立 .venv 虛擬環境。",
        ["Scripts_UninstallConfirmNoFiles"] = "「{0}」沒有已安裝的檔案，將從清單中移除。",
        ["Scripts_UninstallDialogTitle"] = "解除安裝 {0}",
        ["Scripts_DeletingFiles"] = "正在刪除安裝檔案...",
        ["Scripts_UninstallFailedFmt"] = "解除安裝失敗: {0}（請確認程式已關閉）",
        ["Scripts_DailyCompletedIssues"] = "今日 {0} 已完成（發現 {1} 個問題）",
        ["Scripts_DailyCompleted"] = "今日 {0} 已完成",
        ["Scripts_DailyFailedCode"] = "今日 {0} 失敗（結束碼 {1}）",
        ["Scripts_DailyFailedMsg"] = "今日 {0} 失敗: {1}",
        ["Scripts_DailyStopped"] = "今日 {0} 已停止",
        ["Scripts_OpenReportFailed"] = "無法開啟執行報告: {0}",

        // Queue
        ["Queue_Title"] = "執行佇列",
        ["Scripts_RunAlone"] = "開啟",
        ["Scripts_RunAloneTip"] = "僅開啟{0}，不執行任務",
        ["Scripts_QueueTimeoutWatermark"] = "逾時(分鐘)",
        ["Scripts_QueueTimeoutTooltip"] = "佇列執行逾時分鐘數（1–10080）；留空表示不限時。逾時後終止該專案並繼續佇列。",
        ["Scripts_QueueTimeoutInvalid"] = "請輸入 1–10080 的整數分鐘，或留空表示不限時。",
        ["Scripts_More"] = "更多",
        ["Scripts_OpenHomepage"] = "在 GitHub 上開啟專案主頁",
        ["Queue_StopBtn"] = "停止佇列",
        ["Queue_StoppingBtn"] = "正在停止…",
        ["Queue_StartTip"] = "按清單順序執行下方所有已開啟「執行」的專案",        ["Queue_ViewChildSession"] = "檢視子工作階段",        ["Queue_ViewChildSessionTip"] = "顯示子工作階段預覽視窗，查看正在執行的專案",
        ["Queue_StartBtn"] = "開始佇列",
        ["Queue_Idle"] = "佇列閒置",
        ["Queue_EmptyHint"] = "在專案卡片上選擇要執行的任務即可加入佇列",
        ["Queue_AllCompleted"] = "{0} 個專案 · 今日已全部完成",
        ["Queue_PendingAndSkipped"] = "{0} 個專案 · {1} 個待執行 · {2} 個今日已完成",
        ["Queue_QueuedOrder"] = "{0} 個專案 · 依清單順序執行",
        ["Queue_AutoRun_Never"] = "從不",
        ["Queue_AutoRun_Immediate"] = "啟動後立即執行",
        ["Queue_AutoRun_After15Min"] = "啟動 15 分鐘後",
        ["Queue_AutoRun_After1Hour"] = "啟動 1 小時後",
        ["Queue_AutoRun_After15MinIdle"] = "電腦閒置 15 分鐘後",
        ["Queue_AutoRunTriggeredLog"] = "已觸發自動執行佇列（{0}）。",

        // Tray
        ["Tray_ShowWindow"] = "顯示主視窗",
        ["Tray_StartQueue"] = "開始佇列",
        ["Tray_StopQueue"] = "停止佇列",
        ["Tray_Exit"] = "結束",
        ["Close_DialogTitle"] = "關閉提示",
        ["Close_DialogMessage"] = "是否最小化到系統匣？預設將直接結束程式。",
        ["Close_MinimizeToTray"] = "最小化到系統匣",
        ["Close_ExitApp"] = "結束程式",
        ["Close_DontAskAgain"] = "不再提示",
        ["Close_RunningTasksTitle"] = "仍有執行中的任務",
        ["Close_RunningTasksMessage"] = "目前仍有任務正在執行，結束程式將停止所有執行中的任務。確定要停止並結束嗎？",
        ["Close_StopAndExit"] = "停止並結束",

        // Reports
        ["Reports_Title"] = "執行報告",
        ["Reports_OpenFolder"] = "開啟報告資料夾",
        ["Reports_EmptyTitle"] = "最近 7 天還沒有執行記錄",
        ["Reports_EmptyHint"] = "在「專案管理」中執行單個專案或執行佇列後，這裡會按日彙總每次執行結果並支援展開查看各專案報告。",
        ["Reports_ViewReport"] = "查看報告",
        ["Reports_SubtitleEmpty"] = "每天 {0} 重新整理日期，保留最近 7 天的執行記錄，執行後可在此查看每次執行的彙總與各專案報告。",
        ["Reports_SubtitleCount"] = "最近 7 天共 {0} 次執行（每天 {1} 重新整理日期），點擊任意一次執行可展開查看各專案報告。",
        ["Reports_Expand"] = "展開詳情",
        ["Reports_Collapse"] = "收合",
        ["Reports_QueueRun"] = "佇列執行",
        ["Reports_SingleRun"] = "單項執行",
        ["Reports_QueueRunTitle"] = "佇列執行 · {0} 個專案",
        ["Reports_OutcomeSucceeded"] = "已完成",
        ["Reports_OutcomePartialFailed"] = "部分失敗",
        ["Reports_OutcomeFailed"] = "失敗",
        ["Reports_OutcomeCancelled"] = "已停止",
        ["Reports_ItemSucceeded"] = "成功",
        ["Reports_ItemFailed"] = "失敗",
        ["Reports_ItemCancelled"] = "已取消",
        ["Reports_IssueFound"] = "發現 {0} 個問題",
        ["Reports_NoIssues"] = "無問題",
        ["Reports_DayRuns"] = "{0} 次執行",
        ["Reports_DayOk"] = "{0} 成功",
        ["Reports_DayFail"] = "{0} 失敗",
        ["Reports_DayStop"] = "{0} 已停止",
        ["Reports_DurationHms"] = "{0} 小時 {1} 分 {2} 秒",
        ["Reports_DurationMs"] = "{0} 分 {1} 秒",
        ["Reports_DurationS"] = "{0} 秒",
        ["Reports_FileNotFound"] = "未找到該專案的執行報告檔案（可能已被清理或未開啟報告）。",
        ["Reports_OpenFailed"] = "無法開啟執行報告: {0}",
        ["Reports_OpenFolderFailed"] = "無法開啟報告資料夾: {0}",
        ["Date_Today"] = "今天",
        ["Date_Yesterday"] = "昨天",
        ["Date_Mon"] = "週一",
        ["Date_Tue"] = "週二",
        ["Date_Wed"] = "週三",
        ["Date_Thu"] = "週四",
        ["Date_Fri"] = "週五",
        ["Date_Sat"] = "週六",
        ["Date_Sun"] = "週日",

        // Logs
        ["Logs_Title"] = "即時日誌",
        ["Logs_Subtitle"] = "即時輸出標準輸出與錯誤日誌，並按天自動儲存至本機檔案。",
        ["Logs_ClearView"] = "清空檢視",
        ["Logs_ExportLogs"] = "匯出日誌",
        ["Logs_Exporting"] = "正在封裝最新一天日誌與報告...",
        ["Logs_ExportDone"] = "已匯出日誌: {0}（{1:F2} MB）",
        ["Logs_ExportDoneTrimmed"] = "已匯出日誌: {0}（{1:F2} MB，為保持 20 MB 以內已移除 {2} 份舊報告）",
        ["Logs_ExportNoFiles"] = "未找到可匯出的日誌或報告檔案。",
        ["Logs_ExportFailed"] = "匯出日誌失敗: {0}",
        ["Logs_OpenFolder"] = "開啟日誌資料夾",
        ["Logs_ScriptLabel"] = "腳本:",
        ["Logs_LevelLabel"] = "層級:",
        ["Logs_SearchPlaceholder"] = "搜尋日誌關鍵字...",
        ["Logs_AutoScroll"] = "自動捲動",
        ["Logs_FilterAll"] = "全部",
        ["Logs_LevelInfo"] = "資訊",
        ["Logs_LevelStdOut"] = "標準輸出",
        ["Logs_LevelStdErr"] = "標準錯誤",
        ["Logs_LevelWarning"] = "警告",
        ["Logs_LevelError"] = "錯誤",

        // Child Session
        ["Child_Title"] = "Windows 子工作階段",
        ["Child_CheckEnv"] = "偵測環境",
        ["Child_RepairEnv"] = "一鍵修復",
        ["Child_EnvCardTitle"] = "環境偵測",
        ["Child_Label64Bit"] = "Windows 64位元系統:",
        ["Child_LabelSystemVersion"] = "Windows 版本:",
        ["Child_LabelWts"] = "子工作階段功能 (WTS):",
        ["Child_LabelRdpHardwareGpu"] = "遠端桌面硬體 GPU:",
        ["Child_LabelTermService"] = "遠端桌面服務 (TermService):",
        ["Child_LabelScheduleService"] = "工作排程服務 (Schedule):",
        ["Child_LabelActiveSession"] = "目前子工作階段 ID:",
        ["Child_LabelAgentPipe"] = "子工作階段代理 (具名管道):",
        ["Child_RdpCardTitle"] = "本機迴路 RDP 工作階段控制",
        ["Child_LabelConnectionState"] = "連線狀態:",
        ["Child_LabelResolution"] = "桌面解析度:",
        ["Child_ConnectBtn"] = "連線子工作階段",
        ["Child_DisconnectBtn"] = "中斷連線",
        ["Child_LogoffOtherSessionsBtn"] = "關閉其他子工作階段",
        ["Child_NoOtherSessions"] = "目前沒有其他可關閉的使用者工作階段。",
        ["Child_LogoffOtherConfirmTitle"] = "確認關閉其他子工作階段",
        ["Child_LogoffOtherConfirmMsg"] = "偵測到以下 {0} 個屬於目前使用者的其他工作階段（不含主桌面與系統服務）：\n\n{1}\n\n確認登出這些工作階段嗎？其中執行中的腳本或程式將會關閉。",
        ["Child_LogoffOtherConfirmBtn"] = "確認登出",
        ["Child_LogoffOtherSuccess"] = "已請求登出 {0} 個工作階段：{1}。",
        ["Child_LogoffOtherPartial"] = "已請求登出 {0} 個工作階段，{1} 個失敗，請查看日誌。",
        ["Child_ShowPreviewBtn"] = "顯示預覽",
        ["Child_HidePreviewBtn"] = "隱藏預覽",
        ["Child_NotChecked"] = "未偵測",
        ["Child_InitialStatus"] = "請點擊「偵測環境」查看子工作階段就緒狀態。",
        ["Child_EnvReady"] = "環境偵測通過，可以連線 Windows 子工作階段。",
        ["Child_EnvNotReady"] = "環境未就緒，請前往「子工作階段 -> 一鍵修復」進行修復。",
        ["Child_EnvNotReadyToRun"] = "Windows 子工作階段環境未就緒，請先前往「子工作階段 -> 一鍵修復」。",
        ["Child_RepairPromptTitle"] = "子工作階段環境需要修復",
        ["Child_RepairPromptMessage"] = "子工作階段執行失敗，目前環境尚未就緒，需要執行「子工作階段 -> 一鍵修復」：\n\n{0}\n\n是否立即執行一鍵修復？",
        ["Child_RepairNowBtn"] = "立即一鍵修復",
        ["Child_RestartPromptTitle"] = "建議重新啟動電腦",
        ["Child_RestartPromptMessage"] = "子工作階段一鍵修復已完成：\n{0}\n\n部分系統原則與遠端桌面服務設定需要重新啟動電腦後才能完全生效。是否立即重新啟動電腦？",
        ["Child_RestartNowBtn"] = "立即重新啟動",
        ["Child_RestartFailed"] = "觸發系統重新啟動失敗: {0}",
        ["Child_SessionIdFmt"] = "工作階段 #{0}",
        ["Child_Res1080p"] = "1920 x 1080（建議）",
        ["Child_Res720p"] = "1280 x 720（高畫質）",
        ["Child_Res720pWarning"] = "大多數遊戲無法在 1280 x 720 解析度下執行，請確認後再選擇。",
        ["Child_Res1440p"] = "2560 x 1440（2K）",
        ["Child_ResMatchPrimary"] = "跟隨主顯示器",
        ["Child_SystemUnsupportedShort"] = "系統不支援",
        ["Child_UnsupportedAlertTitle"] = "目前系統不支援子工作階段",
        ["Child_UnsupportedAlertMessage"] = "您目前的系統（{0}）不支援 Windows 子工作階段功能。子工作階段需要 64 位元 Windows 10/11。",
        ["Child_DiagSystemUnsupported"] = "目前系統（{0}）不支援 Windows 子工作階段功能，需要 64 位元 Windows 10/11。",
        ["Child_DiagHomeEdition"] = "{0} 為家用版。家用版不能作為遠端桌面主機供其他電腦連線，但本機子工作階段通常仍可使用；如果連線失敗，請留意顯示的錯誤碼。",
        ["Child_DiagTermServiceDllReplaced"] = "遠端桌面服務沒有使用 Windows 內建的 termsrv.dll，而是「{0}」，通常是 RDP Wrapper 等修補程式留下的。存在該修補程式時子工作階段無法連線：請解除安裝該修補程式，或將 HKLM\\SYSTEM\\CurrentControlSet\\Services\\TermService\\Parameters\\ServiceDll 改回 %SystemRoot%\\System32\\termsrv.dll，然後重新啟動電腦。",
        ["Child_ConnectSocketFailed"] = "子工作階段無法連線到 Windows 遠端桌面服務（錯誤碼 516），這不是密碼問題。請確認「遠端桌面服務」（TermService）正在執行，且沒有被 RDP Wrapper 等工具修改，然後執行一鍵修復並重新啟動電腦。如果仍然失敗，請匯出日誌傳送給我們。",
        ["Child_CredCaptionMicrosoft"] = "OK-Manager — Microsoft 帳戶登入",
        ["Child_CredMessageMicrosoft"] = "請輸入您的 Microsoft 帳戶密碼（非 Windows Hello PIN 碼）以登入本機子工作階段。如果無法登入，請在「Windows 設定 → 帳戶 → 登入選項」中關閉「僅允許對此裝置上的 Microsoft 帳戶使用 Windows Hello 登入」，然後登出並使用 Microsoft 帳戶密碼重新登入一次。",
        ["Child_CredCaptionAzureAd"] = "OK-Manager — 公司或學校帳戶登入",
        ["Child_CredMessageAzureAd"] = "請輸入您的公司或學校帳戶密碼（非 Windows Hello PIN 碼）以登入本機子工作階段。",
        ["Child_CredCaptionLocal"] = "OK-Manager — 本機帳戶登入",
        ["Child_CredMessageLocal"] = "請輸入您的本機 Windows 帳戶密碼（非 Windows Hello PIN 碼）以登入本機子工作階段。",
        ["Child_BlankPasswordBlocked"] = "子工作階段無法登入：Windows 帳戶沒有密碼，且未允許無密碼登入。",
        ["Child_BlankPasswordPromptTitle"] = "帳戶未設定密碼",
        ["Child_BlankPasswordPromptMessage"] = "您的 Windows 帳戶沒有設定密碼，而 Windows 預設禁止無密碼帳戶透過遠端桌面登入，子工作階段正是使用這種方式登入的。\n\n建議：設定密碼（設定 > 帳戶 > 登入選項 > 密碼）後重新連線。\n\n也可以由 OK-Manager 關閉 Windows 原則「帳戶: 限制使用空白密碼的本機帳戶僅能登入到主控台」。警告：這會降低安全性，區域網路中的其他裝置可能無需密碼即可登入本機的無密碼帳戶（例如透過檔案共用）。之後可隨時在「子工作階段」頁面重新開啟該原則。\n\n是否允許無密碼登入並立即連線？",
        ["Child_BlankPasswordAllowBtn"] = "允許並連線",
        ["Child_BlankPasswordAllowedLog"] = "已依使用者要求關閉 Windows 原則「限制使用空白密碼的本機帳戶僅能登入到主控台」（LimitBlankPasswordUse = 0）。",
        ["Child_BlankPasswordRestoredLog"] = "已重新開啟 Windows 原則「限制使用空白密碼的本機帳戶僅能登入到主控台」（LimitBlankPasswordUse = 1）。",
        ["Child_BlankPasswordPolicyFailed"] = "修改空白密碼登入原則失敗：{0}",
        ["Child_BlankPasswordAllowedNotice"] = "本機目前允許無密碼帳戶遠端登入（無密碼使用子工作階段所需）。這會降低安全性；設定密碼或不再使用子工作階段後，請重新禁止。",
        ["Child_BlankPasswordRestoreBtn"] = "重新禁止無密碼遠端登入",

        // Emulator
        ["Emulator_Title"] = "模擬器管理",
        ["Emulator_ScanRefresh"] = "掃描重新整理",
        ["Emulator_InstancesTitle"] = "模擬器執行個體",
        ["Emulator_EmptyHint"] = "未偵測到模擬器執行個體。安裝 MuMu 模擬器或雷電模擬器後點擊右上角「掃描重新整理」。",
        ["Emulator_AutoHideWindow"] = "啟動模擬器後自動隱藏視窗",
        ["Emulator_AutoHideWindowDesc"] = "目前支援 MuMu 模擬器 12。啟用後，由 OK-Manager 啟動的模擬器會自動隱藏視窗到背景，不影響 ADB 截圖與腳本執行。",
        ["Emulator_ResolutionPrefix"] = "解析度: ",
        ["Emulator_StatusOnline"] = "執行中",
        ["Emulator_StatusStarting"] = "啟動中...",
        ["Emulator_StatusStartingShort"] = "啟動中",
        ["Emulator_StatusStopping"] = "停止中...",
        ["Emulator_StatusStoppingShort"] = "停止中",
        ["Emulator_StatusOffline"] = "已停止",
        ["Emulator_StatusError"] = "異常",
        ["Emulator_InitialStatus"] = "點擊「掃描重新整理」自動識別本機模擬器執行個體。",
        ["Emulator_Scanning"] = "正在掃描本機模擬器執行個體...",
        ["Emulator_NoneDetected"] = "未偵測到模擬器執行個體（支援 MuMu、雷電模擬器）。",
        ["Emulator_DetectedCount"] = "共識別 {0} 個執行個體（{1} 個執行中）。",
        ["Emulator_ScanFailed"] = "掃描模擬器執行個體失敗: {0}",
        ["Emulator_StartingInstance"] = "正在啟動 {0} 執行個體 #{1}（{2}）...",
        ["Emulator_StartedInstance"] = "{0} 執行個體 #{1}（{2}）已啟動。",
        ["Emulator_StartFailed"] = "啟動 {0} 執行個體 #{1} 失敗: {2}",
        ["Emulator_StoppingInstance"] = "正在停止 {0} 執行個體 #{1}（{2}）...",
        ["Emulator_StoppedInstance"] = "{0} 執行個體 #{1}（{2}）已停止。",
        ["Emulator_StopFailed"] = "停止 {0} 執行個體 #{1} 失敗: {2}",

        // Settings
        ["Settings_Title"] = "設定",
        ["Settings_Subtitle"] = "全域設定，適用於所有專案",
        ["Settings_LanguageTitle"] = "介面語言",
        ["Settings_LanguageSubtitle"] = "切換應用程式顯示語言（立即生效）",
        ["Settings_LangSystem"] = "跟隨系統",
        ["Settings_UpdateTitle"] = "OK腳本管家 更新",
        ["Settings_CheckUpdate"] = "檢查更新",
        ["Settings_UpdateAndRestart"] = "更新並重啟",
        ["Settings_ViewReleasePage"] = "查看發布頁",
        ["Settings_LogonTasksTitle"] = "子會話中不啟動",
        ["Settings_LogonTasksDesc"] = "連接子會話會再次觸發登入排程工作，可能使 Clash Verge 等程式的視窗彈到前景。勾選的工作會在連接時暫時停用（最多 3 分鐘），隨後自動恢復。",
        ["Settings_LogonTasksEmpty"] = "找不到目前帳戶的登入排程工作。",
        ["Settings_LogonTasksFailed"] = "讀取登入排程工作失敗: {0}",
        ["Settings_AutoStartTitle"] = "開機自動啟動",
        ["Settings_AutoStartDesc"] = "開機登入系統時自動啟動 OK腳本管家（不會在 Windows 子會話中自動啟動）。",
        ["Settings_AutoStartSyncFailed"] = "更新開機自動啟動設定失敗: {0}",
        ["Settings_AutoCheckUpdate"] = "啟動時自動檢查更新",
        ["Settings_RunReportTitle"] = "執行報告",
        ["Settings_RunReportDesc"] = "執行時定時擷取程式視窗（無介面時略過）與遊戲視窗，結束後產生報告，重點標示畫面卡住、日誌停滯與錯誤。在專案卡片上點擊「執行報告」查看。",
        ["Settings_ScreenshotInterval"] = "截圖間隔",
        ["Settings_StuckThreshold"] = "多久無變化算卡住",
        ["Settings_DailyResetTitle"] = "每日重新整理時間",
        ["Settings_DailyResetDesc"] = "依本機時間界定「今日」，用於執行報告按日分組及專案清單顯示今日最近一次執行狀態（預設每天 05:00 重新整理）。",
        ["Settings_ThemeTitle"] = "介面主題",
        ["Settings_ThemeSubtitle"] = "切換深色、淺色或跟隨系統",
        ["Settings_ThemeSystem"] = "跟隨系統",
        ["Settings_ThemeDark"] = "深色",
        ["Settings_ThemeLight"] = "淺色",
        ["Settings_CdkTitle"] = "Mirror醬 CDK",
        ["Settings_CdkDesc"] = "透過 Mirror醬 下載與更新專案時使用。同一個 CDK 適用於所有專案，僅儲存在本機。",
        ["Settings_CurrentVersion"] = "目前版本 v{0}",
        ["Settings_CdkSet"] = "已設定 CDK。",
        ["Settings_CdkNotSet"] = "尚未設定 CDK。",
        ["Settings_CdkSaved"] = "CDK 已儲存。",
        ["Settings_CdkCleared"] = "CDK 已清除。",
        ["Settings_CdkValidating"] = "正在驗證 CDK...",
        ["Cdk_InvalidAlertTitle"] = "Mirror醬 CDK 無效",
        ["Settings_NewVersionFmt"] = "新版本 {0}",
        ["Settings_EveryNSeconds"] = "每 {0} 秒",
        ["Settings_NMinutes"] = "{0} 分鐘",
        ["Settings_CheckingUpdate"] = "正在檢查更新...",
        ["Settings_UpToDate"] = "已是最新版本。",
        ["Settings_NoUpdatePackage"] = "該版本沒有更新包，請前往發布頁下載完整安裝包。",
        ["Settings_UpdateFoundFmt"] = "發現新版本 {0}（{1}更新包 {2}）。",
        ["Settings_CheckUpdateFailed"] = "檢查更新失敗: {0}",
        ["Settings_ConfirmUpdateTitle"] = "更新 OK腳本管家",
        ["Settings_ConfirmUpdateBusy"] = "更新到 {0} 後 OK腳本管家 會自動重啟，正在執行的專案和佇列將被停止。是否繼續？",
        ["Settings_ConfirmUpdateIdle"] = "更新到 {0} 後 OK腳本管家 會自動重啟。是否繼續？",
        ["Settings_ReplacingFiles"] = "正在取代檔案...",
        ["Settings_UpdateRestarting"] = "更新完成，正在重啟...",
        ["Settings_UpdateFailed"] = "更新失敗: {0}",
        ["Settings_NoReleaseNotes"] = "（此版本沒有更新說明）",

        // Install Dialog & Main Runtime
        ["Install_TitleFmt"] = "安裝 {0}",
        ["Install_FetchingVersion"] = "正在取得版本資訊...",
        ["Install_Failed"] = "安裝失敗",
        ["Install_Cancelling"] = "正在取消...",
        ["Main_StartedLog"] = "{0} {1} 已啟動（{2}），已新增 {3} 個專案。",
        ["Main_DetectedAppOne"] = "自動偵測到已安裝專案「{0}」。",
        ["Main_DetectedAppMany"] = "自動偵測到 {0} 個已安裝專案。",
        ["Main_UpdatedFromTo"] = "{0} 已從 v{1} 更新到 v{2}。",
        ["Main_ProjectAdded"] = "已新增專案「{0}」。",
        ["Main_AppUpdateFound"] = "發現 {0} 新版本 {1}，可在「設定」中更新。",
        ["Main_CheckingLatest"] = "正在檢查最新版本...",
        ["Main_CheckingProjectUpdate"] = "正在檢查「{0}」更新...",
        ["Main_NewVersionDetail"] = "發現新版本: {0}（{1}）",
        ["Main_UpToDateVersion"] = "已是最新版本（{0}）",
        ["Main_CheckUpdateFailedStatus"] = "{0}: 檢查更新失敗。",
        ["Main_InstallingProject"] = "正在安裝「{0}」...",
        ["Main_UpdatingTo"] = "正在更新到 {0}...",
        ["Main_InstallingDeps"] = "正在安裝相依套件...",
        ["Main_IncrementalUpdatingTo"] = "正在增量更新到 {0}...",
        ["Main_PreparingDownload"] = "準備下載 {0}...",
        ["Main_InstalledVersion"] = "已安裝 {0}",
        ["Main_ProjectReady"] = "「{0}」已就緒（{1}）。",
        ["Main_InstallCancelled"] = "已取消安裝。",
        ["Main_InstallCancelledStatus"] = "{0}: 已取消安裝。",
        ["Main_InstallFailedFmt"] = "安裝失敗: {0}",
        ["Main_InstallFailedStatus"] = "{0}: 安裝失敗。",
        ["Main_RunningInMode"] = "正在{0}中執行...",
        ["Main_StartedInMode"] = "已啟動「{0}」（{1}）。",
        ["Main_ManuallyStopped"] = "已手動停止。",
        ["Main_ErrorFmt"] = "錯誤: {0}",
        ["Main_ExitedWithCode"] = "已結束（結束碼 {0}）。",
        ["Main_StoppingProcessTree"] = "正在結束處理程序樹...",
        ["Main_QueueAllAlreadyDone"] = "佇列中的所有專案均已完成，無需重複執行。",
        ["Main_QueueRunningCount"] = "正在執行佇列，共 {0} 個專案...",
        ["Main_QueueSkipBusy"] = "佇列略過：專案正忙或已在執行。",
        ["Main_QueueSkipNotInstalled"] = "佇列略過：專案尚未安裝。",
        ["Main_QueueSkipNoTarget"] = "佇列略過：未選擇執行目標（請先選擇桌面工作階段或模擬器執行個體）。",
        ["Main_TargetUnselected"] = "未選擇",
        ["Main_QueueTaskPart"] = "任務 {0}，",
        ["Main_QueueTaskResizePart"] = "任務 {0}，解析度 {1}，",
        ["Main_QueueExecutingItem"] = "佇列執行中（{0}{1}{2}）...",
        ["Main_QueueStatusExecuting"] = "正在執行「{0}」（{1}{2}{3}）...",
        ["Main_QueueStartingEmulator"] = "佇列執行中（{0}正在啟動模擬器 {1}...）",
        ["Main_QueueStatusStartingEmulator"] = "正在啟動模擬器 {0}（用於「{1}」）...",
        ["Main_QueueStoppingEmulator"] = "佇列執行中（{0}正在關閉模擬器 {1}...）",
        ["Main_ExitCodeFmt"] = "結束碼 {0}",
        ["Main_ExecFailedFmt"] = "執行失敗（{0}，結束碼 {1}）。",
        ["Main_Stopped"] = "已停止。",
        ["Main_CompletedAllTargets"] = "已完成全部 {0} 個執行目標。",
        ["Main_CompletedExit0"] = "已完成（結束碼 0）。",
        ["Main_ExecFailed"] = "執行失敗。",
        ["Main_QueueTimeoutMsg"] = "執行超過 {0} 分鐘，已終止並跳過。",
        ["Main_QueueStopped"] = "佇列已停止。",
        ["Main_QueueAllDone"] = "佇列已全部執行完成。",
        ["Main_QueuePartialFailed"] = "佇列執行完成，部分專案失敗。",
        ["Main_QueueStopping"] = "正在停止目前佇列任務...",
        ["Main_ChildRepairing"] = "正在修復子工作階段環境...",
        ["Main_ChildRepairDone"] = "子工作階段環境修復完成。",
        ["Main_ChildConnecting"] = "正在連線本機迴路 RDP 子工作階段並啟動代理...",
        ["Main_ChildConnected"] = "子工作階段已連線，執行代理已就緒。",
        ["Main_ChildDisconnected"] = "子工作階段已中斷連線。",

        // Notifications
        ["Nav_Notifications"] = "訊息通知",
        ["Notify_Title"] = "訊息通知",
        ["Notify_Subtitle"] = "執行結束後把結果推送到手機、信箱或群組。",
        ["Notify_WhenTitle"] = "何時通知",
        ["Notify_QueueRuns"] = "佇列執行結束後",
        ["Notify_SingleRuns"] = "單個專案執行結束後",
        ["Notify_TriggerLabel"] = "發送條件",
        ["Notify_TriggerAlways"] = "每次都發送",
        ["Notify_TriggerProblems"] = "失敗或發現問題時",
        ["Notify_TriggerFailures"] = "僅失敗時",
        ["Notify_DetailedReport"] = "發送詳細報告",
        ["Notify_DetailedReportDesc"] = "郵件和 Discord 會附帶每個專案帶截圖的 HTML 執行報告；PushPlus 發送 HTML 匯總。",
        ["Notify_ChannelsTitle"] = "通知管道",
        ["Notify_ChannelsDesc"] = "可新增多個管道。金鑰和密碼僅儲存在本機。",
        ["Notify_AddChannel"] = "新增",
        ["Notify_NoChannels"] = "還沒有通知管道。選擇類型後點擊「新增」。",
        ["Notify_Test"] = "發送測試",
        ["Notify_Delete"] = "刪除",
        ["Notify_Testing"] = "正在發送…",
        ["Notify_TestOk"] = "測試訊息已發送。",
        ["Notify_TestFailed"] = "發送失敗：{0}",
        ["Notify_TestTitle"] = "{0} 測試通知",
        ["Notify_TestBody"] = "收到這則訊息說明通知管道設定正確。（{0}）",
        ["Notify_SentLog"] = "已推送通知：{0}",
        ["Notify_SendFailedLog"] = "推送通知失敗（{0}）：{1}",
        ["Notify_ShowSecrets"] = "顯示金鑰",
        ["Notify_FieldName"] = "名稱",
        ["Notify_FieldUrl"] = "Webhook 位址",
        ["Notify_FieldSendKey"] = "SendKey",
        ["Notify_FieldToken"] = "Token",
        ["Notify_FieldTopic"] = "群組編碼（選填）",
        ["Notify_FieldSecret"] = "加簽金鑰（選填）",
        ["Notify_FieldDeviceKey"] = "裝置 Key",
        ["Notify_FieldBarkServer"] = "伺服器（選填）",
        ["Notify_FieldSmtpPreset"] = "信箱類型",
        ["Notify_FieldSmtpHost"] = "SMTP 伺服器",
        ["Notify_FieldSmtpPort"] = "連接埠",
        ["Notify_FieldSmtpUser"] = "寄件信箱",
        ["Notify_FieldSmtpPassword"] = "授權碼 / 密碼",
        ["Notify_FieldSmtpTo"] = "收件信箱（留空則寄給自己）",
        ["Notify_FieldMethod"] = "請求方法",
        ["Notify_FieldHeaders"] = "請求標頭（JSON）",
        ["Notify_FieldTemplate"] = "訊息範本",
        ["Notify_SmtpPresetQQ"] = "QQ 信箱",
        ["Notify_SmtpPreset163"] = "163 信箱",
        ["Notify_SmtpPresetCustom"] = "其他",
        ["Notify_Type_System"] = "系統通知",
        ["Notify_Type_Smtp"] = "郵件（SMTP）",
        ["Notify_Type_ServerChan"] = "Server醬",
        ["Notify_Type_PushPlus"] = "PushPlus",
        ["Notify_Type_WeCom"] = "企業微信機器人",
        ["Notify_Type_DingTalk"] = "釘釘機器人",
        ["Notify_Type_Feishu"] = "飛書機器人",
        ["Notify_Type_Bark"] = "Bark",
        ["Notify_Type_Discord"] = "Discord",
        ["Notify_Type_CustomWebhook"] = "自訂 Webhook",
        ["Notify_Hint_System"] = "在本機彈出 Windows 通知。",
        ["Notify_Hint_Smtp"] = "QQ/163 信箱需在信箱設定中開啟 SMTP 服務，並填寫產生的授權碼（不是登入密碼）。",
        ["Notify_Hint_ServerChan"] = "在 sct.ftqq.com 取得 SendKey，也支援 Server醬³（sctp 開頭）。",
        ["Notify_Hint_PushPlus"] = "在 pushplus.plus 取得 token。",
        ["Notify_Hint_WeCom"] = "群組機器人 Webhook 位址：https://qyapi.weixin.qq.com/cgi-bin/webhook/send?key=…",
        ["Notify_Hint_DingTalk"] = "機器人 Webhook 位址。若安全設定選擇了「加簽」，請填寫 SEC 開頭的金鑰。",
        ["Notify_Hint_Feishu"] = "自訂機器人 Webhook 位址。若開啟了簽名校驗，請填寫金鑰。",
        ["Notify_Hint_Bark"] = "Bark App 中的裝置 Key。伺服器留空則使用 https://api.day.app。",
        ["Notify_Hint_Discord"] = "頻道設定 → 整合 → Webhook → 複製 Webhook 位址。",
        ["Notify_Hint_CustomWebhook"] = "可用佔位符：{title} {content} {markdown} {html} {short} {outcome} {datetime} {date} {time}",

        // Scheduling
        ["Nav_Scheduling"] = "定時排程",
        ["Queue_EditSchedule"] = "定時設定…",
        ["Sched_Title"] = "定時排程",
        ["Sched_Subtitle"] = "在設定時間自動執行佇列，到點前喚醒電腦，並選擇佇列完成後電腦要做什麼。",
        ["Sched_NextRunLabel"] = "下次定時執行",
        ["Sched_NoTimes"] = "未開啟每天定時執行",
        ["Sched_NoTimesHint"] = "在下方開啟「每天定時執行」，或設定啟動 OK腳本管家 時自動執行佇列。",
        ["Sched_StartupOnlyHint"] = "佇列仍會自動執行：{0}。",
        ["Sched_Today"] = "今天",
        ["Sched_Tomorrow"] = "明天",
        ["Sched_DayLong_Monday"] = "週一",
        ["Sched_DayLong_Tuesday"] = "週二",
        ["Sched_DayLong_Wednesday"] = "週三",
        ["Sched_DayLong_Thursday"] = "週四",
        ["Sched_DayLong_Friday"] = "週五",
        ["Sched_DayLong_Saturday"] = "週六",
        ["Sched_DayLong_Sunday"] = "週日",
        ["Sched_InUnderMinute"] = "不到 1 分鐘後",
        ["Sched_InMinutes"] = "{0} 分鐘後",
        ["Sched_InHoursMinutes"] = "{0} 小時 {1} 分鐘後",
        ["Sched_InDaysHours"] = "{0} 天 {1} 小時後",
        ["Sched_DetailWakeAt"] = "{0} 喚醒電腦",
        ["Sched_DetailThen"] = "完成後：{0}",
        ["Sched_DetailThenNothing"] = "完成後電腦保持開啟",
        ["Sched_QueueSummaryNext"] = "下次執行：{0}",
        ["Sched_QueueSummaryManual"] = "未設定自動執行",
        ["Sched_QueueSummaryThen"] = "佇列完成後：{0}",
        ["Sched_QueueSummaryAuto"] = "自動執行：{0}",
        ["Sched_WarnQueueEmpty"] = "佇列為空。請在專案卡片上選擇要執行的任務，否則自動執行時無事可做。",
        ["Sched_WarnWakeTimersOff"] = "Windows 喚醒計時器已關閉，電腦不會為定時執行而喚醒。請在下方「喚醒電腦」中開啟。",
        ["Sched_WarnNoAutoStart"] = "只有 OK腳本管家 正在執行時定時才會生效。建議開啟「開機自動啟動」，重新開機後也能自動執行。",
        ["Sched_WarnShutdownWake"] = "關機後的電腦無法被定時喚醒。如需為下次定時執行喚醒，請選擇「睡眠」或「休眠」。",
        ["Sched_DailyTimeLabel"] = "執行時間",
        ["Sched_TimesTitle"] = "每天定時執行",
        ["Sched_TimesDesc"] = "每天在下方時間啟動佇列。錯過超過 10 分鐘（電腦關機或睡眠）的定時將被略過。",
        ["Sched_StartupTitle"] = "啟動 OK腳本管家 時",
        ["Sched_AutoRunTitle"] = "自動執行佇列",
        ["Sched_AutoRunDesc"] = "每天最多一次，一天的開始以設定中的「每日重新整理時間」為準。可與上方定時同時使用。",
        ["Sched_WakeTitle"] = "喚醒電腦",
        ["Sched_WakeDesc"] = "在每次定時執行前，把電腦從睡眠或休眠中喚醒。",
        ["Sched_WakeLeadLabel"] = "喚醒時間",
        ["Sched_MinutesBefore"] = "執行前 {0} 分鐘",
        ["Sched_WakeTimersOn"] = "✓ 目前電源計劃已允許 Windows 喚醒計時器。",
        ["Sched_WakeTimersOff"] = "目前電源計劃已關閉 Windows 喚醒計時器，電腦不會被喚醒。",
        ["Sched_WakeTimersImportant"] = "目前電源計劃只允許「重要的喚醒計時器」，電腦可能不會被喚醒。",
        ["Sched_WakeTimersUnknown"] = "無法讀取 Windows 喚醒計時器設定。",
        ["Sched_WakeTimersEnableBtn"] = "允許喚醒計時器",
        ["Sched_WakeTimersEnableFailed"] = "無法開啟喚醒計時器: {0}",
        ["Sched_WakeSyncFailed"] = "無法設定喚醒任務: {0}",
        ["Sched_WakeNote"] = "在已登入 Windows 時，可從睡眠和休眠中喚醒；已關機的電腦無法喚醒。部分電腦還需在 BIOS 中允許定時喚醒。",
        ["Sched_AfterTitle"] = "佇列完成後",
        ["Sched_AfterDesc"] = "佇列中的所有專案執行完畢後，電腦要做什麼。",
        ["Sched_Power_None"] = "不操作",
        ["Sched_Power_Sleep"] = "睡眠",
        ["Sched_Power_Hibernate"] = "休眠",
        ["Sched_Power_Shutdown"] = "關機",
        ["Sched_HintSleep"] = "低耗電，幾秒即可恢復。搭配「喚醒電腦」可在下次定時自動喚醒執行。",
        ["Sched_HintSleepUnavailable"] = "這台電腦未回報支援睡眠，可能無法進入睡眠。",
        ["Sched_HintModernStandby"] = "這台電腦使用新式待命：將關閉螢幕並進入待命。",
        ["Sched_HintHibernate"] = "把目前狀態儲存到硬碟後斷電；仍可為下次定時執行喚醒。",
        ["Sched_HintHibernateUnavailable"] = "這台電腦未開啟休眠（以系統管理員身分執行「powercfg /hibernate on」開啟），操作可能失敗。",
        ["Sched_HintShutdown"] = "關閉所有程式並關閉電腦。",
        ["Sched_CountdownLabel"] = "執行前等待",
        ["Sched_Seconds"] = "{0} 秒",
        ["Sched_Minutes"] = "{0} 分鐘",
        ["Sched_OnlyAfterAuto"] = "僅在自動執行後進行",
        ["Sched_OnlyAfterAutoDesc"] = "手動啟動佇列時不進行此操作，避免關掉你正在使用的電腦。",
        ["Sched_KeepAwake"] = "佇列執行時阻止電腦睡眠",
        ["Sched_KeepAwakeDesc"] = "防止執行途中電腦睡眠或關閉螢幕。不會修改電源設定。",
        ["Sched_CountdownTitle"] = "佇列已完成 · {0}",
        ["Sched_CountdownText"] = "電腦將在 {1} 秒後{0}。",
        ["Sched_CountdownRunNow"] = "立即{0}",
        ["Sched_PowerCancelledLog"] = "已取消佇列完成後的{0}。",
        ["Sched_PowerCountdownLog"] = "佇列已完成，{1} 秒後{0}（可取消）。",
        ["Sched_PowerCountdownToast"] = "{1} 秒後{0}。開啟 OK腳本管家 可取消。",
        ["Sched_PowerSkippedBusy"] = "已略過電源操作：倒數期間有任務開始執行。",
        ["Sched_PowerExecutingLog"] = "正在進行電源操作：{0}。",
        ["Sched_PowerFailed"] = "{0}失敗: {1}",
        ["Sched_SkippedBusyLog"] = "已略過 {0} 的定時執行：佇列或專案正在執行。",
        ["Sched_SkippedEmptyLog"] = "已略過 {0} 的定時執行：佇列為空。",
        ["Sched_SkippedDoneLog"] = "已略過 {0} 的定時執行：佇列中的專案今天都已完成。",
        ["Sched_TriggeredLog"] = "開始定時執行佇列（{0}）。",
    };
}
