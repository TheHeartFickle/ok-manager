# Changelog

Each release has a `## vX.Y.Z (YYYY-MM-DD)` section. The release workflow copies the section of the
tagged version into the GitHub release notes, and OK-Manager shows it as the update notes.

## v0.1.31 (2026-12-08)
- Fixed a race where launching OK-Manager again could fail to bring the running window forward: the running instance now confirms it received the request.
- Includes the v0.1.30 changes (About page, Child Session resolution notes), whose release build failed.

## v0.1.30 (2026-12-08)
- Added an About page with the app version and links to the website, community, GitHub source and sponsor page.
- Child Session resolution: 1920 x 1080 is now marked as recommended, and selecting 1280 x 720 shows a warning that most games don't work at that resolution.

## v0.1.29 (2026-12-08)
- Enforced a single running instance per user across sessions: launching again activates the existing window, while `--wake` and `--autostart` exit cleanly instead of opening duplicate instances and firing scheduled slots twice (#26).
- If today's queue has already completed and OK-Manager was exited, Windows auto-start on the same logical day now exits immediately.
- Moved the "Do not start in Child Session" logon-task suppression setting from Settings to the Child Session page.
- Disabled PyAppify self-update checks and launcher interactions (`OK_DISABLE_PYAPPIFY=1`, `PYAPPIFY_VERSION=0`) when launching `ok-script` projects directly.
- Logged app version and Windows edition/build on startup, and added Windows edition, `fEnableWinStation`, active RDP port listener, and `localhost` resolution diagnostics on Child Session connection failures.

## v0.1.28 (2026-12-08)
- Added MAA_Punish (Punishing: Gray Raven) and enabled Windows Child Session support for MaaEnd and Whimbox (#15, #18, #23).
- Automatically clean up orphaned Child Sessions and added a "Log Off Other Sessions" button on the Child Session page (#25).
- Redesigned the project page (queued projects grouped first under "In queue" / "Not in queue" headers, unified "Add Project" menu, aligned card actions and queue bar) and polished UI across sidebar, status bar, scheduling, notifications, reports, and settings pages.
- Disabled the "Stop Queue" button while the queue is stopping (displaying "Stopping…") to prevent repeated clicks.
- Updated Baidu and Quark download share links.

## v0.1.27 (2026-12-08)
- Fixed queues hanging on game launchers (such as OK-NTE's `NTEGame.exe` and its web helpers) when the parent-child process chain breaks or the game runs outside the JobObject (#16).
- Omitted `--headless` for `ok-script` queue runs inside the Child Session so `ok-nte` / `ok-ww` do not freeze before `LauncherTask` starts when no game window exists yet (#21).
- Added a CLI `schtasks` retry and a temporary one-shot LocalSystem Windows Service fallback when launching `ChildAgent` fails with Task Scheduler XML errors (#19).
- Enabled Child Session support for AALC with automatic Steam handoff: checks for active Steam games, gracefully shuts down main-desktop Steam (`steam.exe -shutdown`) without force-killing, closes child-session Steam after the run, and silently restores main-desktop Steam (`steam.exe -silent`) if it was previously running (#13).

## v0.1.26 (2026-12-07)
- Added custom scripts: add your own `.exe`, `.bat`, `.cmd`, `.ps1`, or `.py` script as a project and run it in the queue.
- Fixed PyAppify incremental updates failing when an incomplete `repo` directory or stray file already exists.
- Ignored IME background helper processes (such as `SogouCloud.exe`) when waiting for script processes to exit, preventing runs from hanging after the script closes.
- When you cancel the Windows Child Session login prompt during a queue run, remaining Child Session items are now skipped without re-prompting.
- Kept the Child Session desktop awake while scripts run inside `ChildAgent` to avoid idle screen-lock `Access Denied` errors on window activation and input simulation.

## v0.1.25 (2026-12-07)
- MAA can now run on the Arknights PC client, in a Child Session or on the main desktop (tick it under the project's run targets). OK-Manager finds Arknights.exe installed by the Hypergryph Launcher and fills it into MAA's startup settings so MAA opens the game; emulator runs are unchanged.
- When a run cannot sign in to the Child Session because the Windows account has no password, OK-Manager now asks right away to allow passwordless sign-in and continues the run, instead of failing with a warning.
- Added a "View Child Session" button to the run queue bar while the Child Session is connected.
- Run Report and Uninstall are now shown directly on the project card instead of in a "⋯" menu.

## v0.1.24 (2026-12-07)
- Added MaaEnd (Arknights: Endfield, with MirrorChyan and GitHub sources) and Whimbox (Infinity Nikki). GitHub update checks now look back through recent releases when the latest release does not contain a matching package.
- Added an option on the Emulators tab to automatically hide MuMu Player 12 windows in the background after OK-Manager launches them.
- Toggling unexecuted tasks off or adding new tasks while the queue is running now takes effect immediately.
- Fixed update checks falsely offering a downgrade when the installed version is newer than the latest release, and enabled MirrorChyan incremental updates for locally imported projects.
- Renamed the project card's "Run now" button to "Open" with a clearer tooltip ("Open {app} only, without running tasks"), and capped the game resolution selector so it does not exceed the Child Session's resolution.

## v0.1.23 (2026-12-07)
- Added AALC (AhabAssistantLimbusCompany, Limbus Company). The queue starts the tasks selected in AALC, then closes the game and AALC when done.
- Added BAAH (Blue Archive Auto Helper). The queue runs every task of the most recently saved BAAH config and ends the run when it finishes.
- Added the `environmentVariables` manifest field: environment variables set for the project's program.
- Redesigned the project page: Start Queue is on the right of the queue panel; each card shows Run now, a new GitHub button and "⋯" next to its queue switch, and its queue options only while the project is in the queue.
- The window and the project page open faster: release builds are now precompiled (ReadyToRun), and the project list fades in once loaded.
- Updating a project from MirrorChyan now downloads an incremental package when one is available, instead of the full package every time.
- Fixed updates failing with "Access to the path is denied" on hidden, system or read-only files (such as ALAS's `toolkit\Git\dev\fd`).
- The install progress window no longer blocks the main window, so it can be moved or minimized during a long download.
- The Child Session is no longer blocked on Windows Home editions.
- When the Windows account has no password and Windows blocks blank-password sign-ins, Connect offers to allow them (with a warning) and shows a button to turn this back off.
- Fixed the queue waiting forever after a script closed its game but left the game launcher running (OK-NTE), or left an adb server running (ALAS).
- Run reports capture only the game window. Scripts in the Child Session start once its desktop is ready.
- Fixed garbled logs for ALAS and ZenlessZoneZero-OneDragon.
- Child Session error 516 now explains that the Remote Desktop service could not be reached, and names a replaced Remote Desktop service DLL (such as RDP Wrapper).
- OK-WW installed with pyappify no longer fails every update check when git is not installed.

## v0.1.22 (2026-12-06)
- Added a Scheduling tab: run the queue every day at a set time, and wake the PC from sleep or hibernation shortly before it (the page checks Windows' "Allow wake timers" setting and can turn it on).
- After the queue finishes, the PC can sleep, hibernate or shut down after a countdown you can cancel; this can be limited to automatic runs. The old "Shutdown PC after all tasks done" setting carries over as Shut down.
- The PC is kept awake while the queue runs.
- Start with Windows and the queue's auto-run options moved to the Scheduling tab.
- The project page now puts the queue first: a large Start Queue button at the top. Starting a single project is now a smaller "Run now" button, and Run report and Uninstall moved to the "⋯" menu.

## v0.1.21 (2026-12-06)
- Added a Notifications tab: after a queue run (and optionally a single-project run), OK-Manager sends a summary to Windows notifications, email (SMTP, with QQ and 163 presets), Server酱, PushPlus, WeCom, DingTalk, Feishu, Bark, Discord or a custom webhook. You can limit it to runs with problems or failures, and test each channel.
- Email and Discord also attach each project's run report as an HTML file with its screenshots.

## v0.1.20 (2026-12-06)
- Added ALAS (AzurLaneAutoScript, Azur Lane). The queue runs every due task and ends the run once the scheduler goes idle.
- Fixed MAA still showing an update after it updated itself in its own app: the installed version is now read from MAA's files.
- Child Session sign-in now stops with a clear message when the Windows account has no password and Windows blocks blank-password logons; when allowed, a blank password is passed through.

## v0.1.19 (2026-12-06)
- Added M9A (Reverse: 1999). The queue runs the current instance's tasks with `--autostart --quit-after-run` and exits when done.
- Added NIKKEAutoScript (NKAS, GODDESS OF VICTORY: NIKKE). The queue runs every due task and ends the run once the scheduler goes idle.
- Added the `queueCompletionPattern` manifest field: on a queue run, an output line matching it stops the program and counts the run as successful.
- Updated the Baidu Netdisk and Quark Netdisk links for the projects and for the OK-Manager installer.

## v0.1.18 (2026-12-05)
- Added a restart confirmation dialog after Child Session One-Click Repair succeeds, allowing users to restart Windows immediately.
- Prompt to run One-Click Repair automatically on the first Child Session failure when environment repair is needed, and clarified repair hints to explicitly point to "Child Session -> One-Click Repair".
- Added an "Export Logs" button on the Logs tab that packages the latest day's logs and run reports into a `.7z` archive (kept within 20 MB by trimming older reports first), exports it to the user's Downloads folder (or system temp folder if unavailable), and opens it in File Explorer.

## v0.1.17 (2026-12-05)
- Added China download links (MirrorChyan, Baidu Netdisk, Quark Netdisk) to the README and to the Chinese part of the GitHub release notes.

## v0.1.16 (2026-12-05)
- Fixed Child Session RDP `COMException` ("Unexpected HRESULT has been returned from a call to a COM component") when reconnecting over an already-connected or mid-handshake ActiveX control.
- Replaced RDP username pre-fill with a native Windows Security credential prompt (`CredUIPromptForWindowsCredentialsW`) that locks the username to the current account, clearly specifies Microsoft account vs. local/work password (including Windows Hello guidance), never times out while waiting for login, and saves credentials to Windows Credential Manager after a successful connection.

## v0.1.15 (2026-12-04)
- Pre-fill the current Windows user name (including Microsoft Account `MicrosoftAccount\<email>`, Entra ID `AzureAD\<UPN>`, and local/domain accounts) when connecting to a Child Session without saved credentials, so the Windows Security dialog only asks for the password.

## v0.1.14 (2026-12-03)
- The Child Session page now shows whether the Remote Desktop hardware GPU policy (`bEnumerateHWBeforeSW`) is enabled, and the one-click repair turns it on. A restart is recommended afterwards.

## v0.1.13 (2026-12-03)
- Auto-detect ok-script projects installed via the pyappify installer (supporting both `.exe` setup versions such as `ok-ww.exe` and `.cmd` portable versions, nested pyappify shortcuts, and Windows Uninstall registry entries).
- Launch pyappify-installed ok-script projects directly with their bundled Python and main script instead of going through the wrapper `.exe`/`.cmd` launcher (with automatic fallback if bundled Python is not present).
- Updated `ok-nte` queue arguments to `-t DailyRoutineTask -e --auto-start true`.

## v0.1.12 (2026-12-03)
- Startup apps are now kept from starting in the child session for up to 3 minutes while it logs on, including Startup folder items that could raise UAC prompts there. Original settings are restored afterwards, also after a crash.
- Added a "Don't start in child session" list in Settings: selected logon tasks of your account (such as Clash Verge) are disabled temporarily while connecting, so they no longer pop up on the main desktop.
- Fixed the child session agent sometimes running as SYSTEM instead of the current user. The log now shows the agent's account and warns when it is not your account or lacks administrator rights.
- Child Session now checks whether the Windows version supports it and prompts to upgrade when it does not.
- "Check All Updates" changes to a highlighted "Update All (N)" button when updates are found.
- Redesigned the queue toggle as a switch, restyled the confirmation dialogs, and added a "Don't ask again" option to the close prompt.

## v0.1.11 (2026-12-03)
- Added a "Download from Netdisk" option (Baidu & Quark Netdisk links) in the Choose Source dialog, and sized the dialog to fit all options without a scrollbar.
- Implemented online updates for "Use Existing Local Install" projects (incremental git updates for ok-script pyappify apps, and MirrorChyan/GitHub updates for other projects).
- Added missing MirrorChyan download sources for OK-GF2, OK-KES, and OK-Onmyoji.
- Clicking the window close button now prompts whether to minimize to the system tray or exit (default: exit), and asks for confirmation to stop running tasks before exiting.

## v0.1.10 (2026-12-03)
- Added ZenlessZoneZero-OneDragon (`zzz-od`) support with dual-launcher fallback.
- Added Start with Windows setting (enabled by default; never auto-starts inside a Windows Child Session).
- Added a system tray icon with quick Show Window, Start/Stop Queue, and Exit actions (closing the window minimizes to the tray).
- Added a queue auto-run schedule dropdown (Never, Immediately after app starts, 15 minutes after app starts, 1 hour after app starts, or after 15 minutes computer is idle), running at most once per day respecting the Daily Reset Hour.
- Added a "Shutdown PC after all tasks done" checkbox to the run queue (default off).

## v0.1.8 (2026-12-02)
- Added English, Simplified Chinese and Traditional Chinese interface languages, switchable in Settings. The Chinese app name is now OK脚本管家.
- New OK tiger icon for the app, its windows and the installer.
- Added search to the Add Project dialog.
- MirrorChyan CDKs are now validated before they are saved, with a clear error message when a CDK is invalid.
- Auto-discovery now also recognizes desktop/Start Menu shortcuts that point to a git source checkout.
- Rewrote the README as a user guide; developer documentation moved to docs/DEVELOPMENT.md.

## v0.1.7 (2026-12-02)
- Added support for all game automation projects from ok-script.com (OK-NTE, OK-EndField, OK-GF2, OK-AP, OK-BD2, OK-KES, OK-Star-Resonance, OK-Onmyoji, OK-DNA) with project icons, MirrorChyan/GitHub sources, and ok-script task integration.
- Added Emulator tab and MAA / MaaFramework run adapters for sequential multi-target execution across desktop sessions and Android emulator instances.
- Added async startup loading, desktop/Start Menu shortcut discovery, and game-aware project prioritization in the Add Project picker.
- Added day-grouped Reports tab with 7-day run history and automatic daily status refresh on project cards.
- Improved queue execution: prioritizes child-session reuse, skips projects already completed today when starting the queue, and refines status indicators.
- Improved UI polish: elevated modal dialog border/shadow contrast and added right padding so scrollbars no longer overlap project card borders.

## v0.1.6 (2026-12-01)
- OK-Manager self-update now checks and downloads from MirrorChyan first when a CDK is configured, falling back to GitHub Releases on error or when a full package is needed.

## v0.1.5 (2026-12-01)
- Added March7thAssistant and BetterGI support (MirrorChyan and GitHub sources, including Windows child-session execution and wrapped Kachina installer packages).
- Added run reports (retained for up to 7 days), per-card queue task selection (including console-mode ok-script tasks), and drag-to-reorder project cards.
- Simplified project cards with MirrorChyan icons, removed the separate git sync-dependencies button, and stopped waiting on the game when a script leaves it running.
- Added MirrorChyan release distribution and release-note sync to CI.

## v0.1.4 (2026-11-28)
- The window title shows the running version.
- After an update, the first start says "OK-Manager updated from vX to vY" in the status bar and the log.

## v0.1.3 (2026-11-28)
- In-app updates download only the files changed since the previous release: about 0.3 MB instead of about 60 MB. Unchanged files such as the .NET runtime are no longer downloaded again; when versions were skipped and local files differ, the full package is used instead.
- Release packages are 7z: `-update.7z` (update) and `-full.7z` (the whole app, also usable as a portable copy). v0.1.2 and earlier cannot read the new format; upgrade once with the installer.

## v0.1.2 (2026-11-28)
- The sidebar shows the running version under the title.

## v0.1.1 (2026-11-28)
- First release: install, update and run automation projects (OK-WW, MAA) on the main desktop or in a Windows child session.
- Full installer (`OK-Manager-vX.Y.Z-setup.exe`) and an update-only package (`OK-Manager-vX.Y.Z-update.zip`).
- In-app update: Settings → "Check for updates" downloads the update package, applies it and restarts OK-Manager.
