# WinRust Lite

Experimental Windows x64 fork of [WinRust](https://github.com/HuhDept/WinRust/tree/47298c57f7f01f537eb24c3124a0242c00eba6c4). Test in a disposable Windows VM with a standard account first. Unsigned software. Keep Defender and SmartScreen enabled. Stop if blocked or unexpectedly asked for elevation.

## Run

1. Open [Lite Windows builds](https://github.com/Anisbk00/WinRust-Lite/actions/workflows/build.yml), select a successful main run and download **WinRust-Lite-x64** under Artifacts while signed into GitHub.
2. Extract into a fresh user-owned folder. Keep all three executables together. Do not mix with an existing WinRust install.
3. Open **WinRust-Lite.exe** normally. Drag the dock by its title bar. Exit or press Esc with the dock focused. Close Files and Photos separately. Delete the extracted folder to remove the programs.

No upstream installer, updater, scheduled tasks, plugin store, search service or shell replacement is shipped. The original taskbar stays visible. No watchdog, startup entry or global shortcuts are required. The root installer entry point is disabled. Upstream documentation and scripts elsewhere in this fork may still describe the full installer. Do not run them for Lite.

## Tools and limits

- **Files** opens the Rust file manager with desktop mode and automatic pin import disabled. Normal file operations can change or delete actual files. Some upstream features require unavailable services.
- **Photos** opens a selected image in the Rust viewer. Both Rust tools reject elevated launch and can retain per-user preferences outside this folder.
- **Find** searches local file names recursively (first 500 matches). **Disk** shows logical file sizes and the largest 100 files. Links and inaccessible entries may be skipped. Close the results window to cancel.
- **Processes** shows a read-only PID and memory snapshot. Click Refresh to update.

The dock and read-only views use Windows Forms. No custom shell or background index is installed. This is portable deployment, not a sandbox. Upstream file handling, shell actions and dependencies have not been comprehensively audited. The included checksums help detect file changes, not authenticate a publisher.

## Build from the repository root

Use Windows x64 with .NET Framework 4.8, stable Rust MSVC, Visual Studio C++ Build Tools, Windows SDK and Python 3. Run **python lite/check.py** followed by **.\\lite\\build.ps1** from PowerShell. Use a fresh output directory. The script runs scanner tests and builds only the two selected Rust binaries with the pinned lockfile. Output goes to Lite-out.

## VM acceptance checks

Open a disposable folder in Files, open a local PNG, find a known filename, compare its size in Disk and refresh Processes. Close the dock abruptly and confirm Windows Start, Search and Explorer still work. Check that no WinRust tasks or startup entries appeared. These manual checks are separate from CI.

Upstream code remains under its original licenses. Lite changes are offered under MIT OR Apache-2.0.
