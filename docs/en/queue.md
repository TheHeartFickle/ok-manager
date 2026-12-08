# Queue and Run Targets

## Run queue

Click "Start Queue" to run the queued projects in card order. Projects already completed today are skipped. Each card has its own task and run target, and you can drag cards to reorder them.

- **Run timeout**: enter minutes (1–10080) in the "Timeout (min)" box on a project card; leave it empty for no limit. On timeout the project's process tree is terminated, the project is marked failed and skipped, and the queue moves on — so one stuck project cannot block the rest.

- **Scheduling tab**: automatic runs and the power action are set on the **Scheduling** page (the queue bar shows a one-line summary and a link to it):
  - **Run every day**: one time of day (in 10-minute steps), switched on or off. A run missed by more than 10 minutes (PC off or asleep) is skipped.
  - **When OK-Manager starts**: Start with Windows, and running the queue after the app starts or after the PC has been idle for 15 minutes (at most once a day).
  - **Wake this PC**: wakes the PC from sleep or hibernation a few minutes before each scheduled run. Windows wake timers must be allowed; the page shows whether they are and can turn them on. A PC that is shut down cannot be woken.
  - **After the queue finishes**: do nothing, sleep, hibernate or shut down, after a countdown you can cancel. It can be limited to automatic runs, so a queue you start yourself never turns the PC off.
- **Tray icon**: closing the window minimizes the app to the tray, where you can show the window, start or stop the queue, or exit.
- **Start with Windows**: on by default; turn it off in "Settings".

## Child session

A child session is a separate desktop on the same PC, so scripts can run there while you keep using yours.

1. Open the "Child Session" page and click "Check Environment".
2. If the environment is not ready, click "One-Click Repair".
3. Once it passes, click "Connect".
4. Click "Show Preview" to see what is happening inside.

Every project except M9A, NIKKEAutoScript, ALAS, AALC and BAAH can run in a child session. MAA can use the child session when it runs the Arknights PC client (OK-Manager finds Arknights.exe installed by the Hypergryph Launcher and fills it into MAA's startup settings so MAA opens the game; if it is not found, select it in MAA).

## Android emulators

The "Emulators" page detects MuMu Player and LDPlayer instances. Click "Scan & Refresh" after adding one. MAA can run on several instances in turn.

## Run reports

Each run can produce a report with screenshots that marks frozen screens, stalled logs, and errors. The "Reports" page keeps the last 7 days. You can turn reports off in "Settings".
