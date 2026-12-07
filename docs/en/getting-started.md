# Download and Install

OK-Manager needs 64-bit Windows 10 or Windows 11.

1. Open the [download page](https://github.com/ok-oldking/ok-manager/releases/latest) and, under Assets, download the file ending in **`-setup.exe`**.
2. Run the installer and follow the steps.
3. Start the app. Windows asks for administrator permission each time; choose "Yes".

> Prefer a portable copy? Download the file ending in `-full.7z` and extract it to a normal folder, not Program Files. The `-update.7z` and `-files.json` files are for the built-in updater.

## Quick start

1. **Add a project**: on the "Projects" page, click "+ Add Built-in Project" and choose your game.
2. **Choose a source**: pick GitHub or MirrorChyan (some projects only offer GitHub) to download and install it. If it is already installed, choose "Use Existing Local Install".
3. **Start it once on its own**: finish the first-time setup in the project's own window and confirm that it works.
4. **Add it to the queue**: on the project card, choose the task and where it runs (desktop, child session, or emulator). Drag cards to reorder them.
5. **Start the queue**: click "Start Queue".

## Add a custom script

Besides the built-in projects, you can add your own scripts to the list. They run on their own or in the queue, in a child session, and get run reports, just like built-in projects.

1. On the "Projects" page, click "+ Add Custom Script" and pick a `.exe`, `.bat`, `.cmd`, `.ps1` or `.py` file, or a shortcut to one.
2. The name, arguments and working directory are filled in for you (the working directory is the script's folder, or a shortcut's "Start in" folder). Usually you can just click "Add".
3. Optional: under "Game to track", choose an open game window or browse to the game's program. As with built-in projects, run reports then screenshot the game window, and the run does not wait for the game to close.

A `.py` script runs with the `.venv` or `venv` in its folder (or a folder above it) when there is one, otherwise with the installed Python. Click "Edit" on the card to change the settings; "Remove" only takes the script off the list and never deletes the file.

Next, read about the [queue and run targets](queue.md).
