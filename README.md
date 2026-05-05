# 🌐 Pluto Browser

> A fast, clean, Material 3 browser with built-in ad blocking — built from scratch in C#.

![Version](https://img.shields.io/badge/version-0.1%20Beta-blue)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey)
![Engine](https://img.shields.io/badge/engine-Chromium%20(WebView2)-green)
![License](https://img.shields.io/badge/license-MIT-orange)

---

## Features

- 🛡️ **Built-in ad & tracker blocking** — uBlock Origin installs automatically on first launch
- 🎨 **Material 3 design** — clean, modern UI with dark mode by default
- ☀️ **Dark / Light mode** — toggle anytime from the toolbar
- 🧩 **Chrome extension support** — install extensions directly from the Chrome Web Store
- 📑 **Multi-tab browsing** — full tab management with keyboard shortcuts
- ⭐ **Bookmarks & History** — built-in bookmark manager and searchable history
- 🪟 **Borderless window** — custom title bar that matches the browser chrome
- 💾 **Portable settings** — everything saved locally, no account needed
- 🚫 **No telemetry** — zero data collection, no phoning home

---

## Download

Head to the [**Releases**](../../releases) page and download the latest installer.

```
PlutoBrowser_Setup_0.1_Beta.exe
```

No admin rights required. Pluto Browser installs to your user folder.

> ⚠️ **Antivirus notice:** Some antivirus software may flag Pluto Browser as suspicious on first run. This is a **false positive** — the app is unsigned so it looks unfamiliar to heuristic scanners. Pluto Browser contains no malware. If flagged, restore from quarantine and add an exclusion for `PlutoBrowser.exe`.

---

## System Requirements

| Requirement | Minimum |
|---|---|
| OS | Windows 10 or later (64-bit) |
| RAM | 256 MB |
| Storage | 150 MB |
| Runtime | None — fully self-contained |

---

## Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl + T` | New tab |
| `Ctrl + W` | Close tab |
| `Ctrl + L` | Focus address bar |
| `Ctrl + R` / `F5` | Refresh |
| `Ctrl + D` | Bookmark page |
| `Alt + ←` | Back |
| `Alt + →` | Forward |
| `Escape` | Stop loading |

---

## Building from Source

**Requirements:**
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- Windows 10 or later

**Run locally:**
```bash
git clone https://github.com/dabiggestback/PlutoBrowser
cd PlutoBrowser
dotnet run
```

**Build a release .exe:**
```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

**Build the installer:**
1. Install [Inno Setup](https://jrsoftware.org/isinfo.php)
2. Copy the published `PlutoBrowser.exe` into a `publish\` folder next to `PlutoBrowser_Setup.iss`
3. Open `PlutoBrowser_Setup.iss` in Inno Setup and press `F9`
4. Your installer appears in `installer_output\`

---

## Known Issues (0.1 Beta)

- Extension install dialog says "Add to Microsoft Edge" — WebView2 limitation, doesn't affect functionality
- Newly installed extensions may require restarting the browser to fully activate
- Unsigned binary may trigger antivirus false positives

---

## Roadmap

- [ ] Code signing (eliminates antivirus warnings)
- [ ] Session restore
- [ ] Download manager
- [ ] Custom new tab page
- [ ] macOS / Linux support

---

## Tech Stack

| Component | Technology |
|---|---|
| Language | C# / .NET 8 |
| UI Framework | WinForms (custom painted) |
| Browser Engine | Chromium via WebView2 |
| Ad Blocker | uBlock Origin (auto-installed) |
| Installer | Inno Setup |

---

## License

MIT — do whatever you want with it.

---

<p align="center">Made with 💙 — Pluto Browser 0.1 Beta</p>
HEREDOC
