# antigravity-computer-use-mcp

> Native Windows Computer Use for Google Antigravity — zero dependencies, sub-millisecond overlay, 21 desktop tools.

[Türkçe](README.tr.md) · [MIT](LICENSE) · Windows 10/11 · Zero dependencies

Give Antigravity eyes, mouse, keyboard, and Windows UI Automation on your PC — **without installing Python, Node.js, or Git.** It compiles directly with the `.NET Framework 4.0` C# compiler (`csc.exe`) already built into Windows.

<!-- Record a short ~20s demo GIF (e.g. split-screen + Spotify + Notepad + blue overlay) and uncomment:
![antigravity-computer-use-mcp running](docs/demo.gif)
-->

## Install

### Paste into Antigravity (Recommended)

Send this single line to Antigravity:

```
Install https://github.com/Yusf-ant/antigravity-computer-use-mcp on my Windows PC
```

*(Agent instruction: run the one-line PowerShell command below to download, compile, and register the MCP server automatically, then ask the user to restart Antigravity.)*

### Or run directly in PowerShell

```powershell
irm https://raw.githubusercontent.com/Yusf-ant/antigravity-computer-use-mcp/main/setup.ps1 | iex
```

Restart Antigravity. It installs into `%USERPROFILE%\.gemini\antigravity\mcp-servers\antigravity-computer-use-mcp` and registers itself in `%USERPROFILE%\.gemini\config\mcp_config.json` without touching your other MCP servers.

---

## Why native C# instead of Python/Node?

Most computer-use MCP servers ask you to install Python, a virtual environment, `pyautogui`, `pillow`, `pywinauto`, or Node.js — and still stall between every single click.

This server is a single portable C# codebase compiled with Windows' own `csc.exe`:

- **Instant cold start** (~50ms) and **zero runtime installs**.
- **Single-call `batch_actions`:** Chains `open` → `wait_for_window` → `focus` → `paste` → `key` → `click` → `screenshot` in one MCP round-trip (cuts multi-step tasks from 10+ LLM turns down to 1–2).
- **Sub-millisecond overlay IPC:** Raw `TcpClient` loopback (`NoDelay = true`, no `Expect: 100-continue` stalls) — 350× faster than standard `.NET HttpWebRequest`.

## Precision clicking without guesswork

Vision-only agents miss buttons because of DPI scaling and mental pixel math. This MCP attacks that from two angles:

- **`0–1000` Normalized Grid (`draw_grid: true`):** Overlays a crisp, labeled `0–1000` coordinate grid and cursor crosshair (`draw_cursor: true`) on fast JPEG screenshots. Mouse tools accept `coord_space: "normalized"` directly — zero scaling math.
- **Windows UI Automation (`get_ui_elements`, `click_element`):** Uses UIA `CacheRequest` to read buttons, inputs, tabs, and menus with exact center coordinates in milliseconds.

## Split-screen & emergency stop built in

You shouldn't have to fight your AI for the screen or panic when it clicks the wrong window.

- **`configure_split_screen`:** Docks Antigravity on one side of your monitor while the agent operates apps in the remaining workspace.
- **Live Blue-Edge Overlay (`AntigravityOverlay.exe`):** Shows a glowing blue border and live status pill whenever the agent is controlling your PC.
- **One-Click Emergency Stop (`Durdur`):** Clicking Stop immediately locks out all agent actions until you explicitly confirm and the agent calls `resume_control`.

## The 21 tools

| Category | Tools | What it does |
| :--- | :--- | :--- |
| **Screen & Vision** | `screenshot` | Fast JPEG/PNG desktop, active-window, or region capture with optional `draw_grid` (`0–1000`) and `draw_cursor`. |
| **UI Automation** | `get_ui_elements`, `click_element` | Fast `CacheRequest`-powered Windows UIA tree inspection and exact center-point clicking by name/type. |
| **Batch Engine** | `batch_actions` | Runs ordered sequences of clicks, waits, typing, hotkeys, window ops (`op`), and screenshots in one round-trip. |
| **Mouse** | `mouse_click`, `mouse_move`, `mouse_drag`, `mouse_scroll` | Supports `screen` pixels and `0–1000` `normalized` coordinates; smooth interpolated drag-and-drop. |
| **Keyboard & Clipboard** | `type_text`, `paste_text`, `press_key`, `clipboard_get`, `clipboard_set` | Full Unicode typing (`SendInput`), instant clipboard paste, shortcuts (`ctrl+l`, `alt+tab`), and media/volume keys. |
| **Windows & Apps** | `open_app`, `list_windows`, `focus_window`, `window_action`, `wait_for_window` | Launch apps/files/URIs, focus by `process_name`/`hwnd`, close with closure verification, and console-excluding window waits. |
| **Session & Safety** | `configure_split_screen`, `end_control_session`, `resume_control` | Dock Antigravity in split-screen, turn off the overlay when done, and clear emergency-stop locks. |

## Requirements

| What | Required | Note |
| :--- | :--- | :--- |
| Windows 10 or 11 (64-bit) | ✅ | Uses built-in `.NET Framework 4.0` (`csc.exe`) and Win32 APIs. |
| Google Antigravity | ✅ | Or any stdio-compatible MCP client. |
| Python / Node.js / Git | ❌ | Not required at all. |

## Manual build & install

If you prefer cloning or downloading the ZIP yourself:

```powershell
git clone https://github.com/Yusf-ant/antigravity-computer-use-mcp.git
cd antigravity-computer-use-mcp
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

Or simply double-click **`install.bat`**.

## Known limitations

- **UAC & Lock Screen:** Windows security prevents non-elevated processes from clicking Administrator (UAC) prompts or the lock screen.
- **UIA on GPU/Web Apps:** OpenGL/CEF apps (like Blender or Spotify) expose minimal Win32 frame elements to UI Automation — the agent automatically falls back to `screenshot` (`draw_grid: true`) + normalized clicking and hotkeys.
- **Shared Cursor:** Operates on your active desktop cursor while executing actions; click **Durdur / Stop** on the top overlay at any time to take back control.
