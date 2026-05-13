# BetterResChanger

Windows tray app for **multi-monitor resolution and layout presets**, optional **NVIDIA scaling**, **hotkeys**, and **rules** that switch presets when specific programs run.

## Download

Get the latest **installer** or **portable .exe** from **[Releases](https://github.com/getstrolled/BetterResChanger/releases)**. Both are self-contained (you do **not** need to install .NET separately).

- **Installer** — installs under Program Files, Start menu, optional desktop shortcut; uninstall from **Settings → Apps**.
- **Portable** — one `.exe` you can run from any folder; no installer.

Requires **64-bit Windows 10** (1809) or newer.

## Using it

After launch, use the **tray icon** (near the clock): pick presets, open settings, or exit. **Double-click** the tray icon to open settings.

Default **hotkeys** (change them in the app): **Ctrl+Alt+1**, **2**, and **0** for quick slots / default.

## Settings file

Your presets and options are stored here:

`%AppData%\BetterResChanger\config.json`

Deleting that file resets the app (it will create a new config from your current monitors). If you used the older **CsResChanger** app, settings are copied from `%AppData%\CsResChanger\config.json` once when the new config is missing.

## AMD, Intel, and NVIDIA

The app works on **AMD and Intel** PCs for normal Windows display changes (presets, hotkeys, rules). **NVIDIA-only scaling** is extra and only applies when you have an NVIDIA GPU and driver. There is **no AMD-specific driver mode** in the app today; if you know a stable, documented way to do something similar for AMD and want to contribute it, pull requests are welcome.

## Notes

Some display changes can be refused by Windows or the driver; the app will show an error if that happens. NVIDIA behavior may not match the Control Panel exactly. Rules match normal desktop apps by process name (about once per second); some store / packaged apps are harder to match.

## License

Uses third-party libraries (including **Vanara** and **NvAPIWrapper.Net** / NVIDIA NVAPI). Follow their licenses if you redistribute binaries.
