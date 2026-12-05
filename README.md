# Antigravity Computer Use MCP (Windows)

A **zero-dependency, native Windows Computer Use MCP server** built for **Google Antigravity** (and any stdio MCP client).

Give your AI agent fast, accurate, visual & structural control over your Windows desktop — **no Python, no Node.js, no pip/npm installs required.** Compiles directly using the `.NET Framework 4.0` C# compiler (`csc.exe`) built into every Windows 10/11 PC.

---

## Key Features

- **Zero External Dependencies:** Pure C# using built-in Win32 APIs, `System.Drawing`, and `UIAutomationClient`.
- **Ultra-Fast `batch_actions`:** Chain multiple steps (`open` → `wait_for_window` → `focus` → `paste` → `key` → `click` → `screenshot`) in a **single MCP call**, cutting LLM round-trips by 3–5×.
- **Precision Clicking (`0–1000` Grid + UI Automation):**
  - `screenshot` supports fast JPEG output, active-window/region cropping, cursor crosshair (`draw_cursor`), and a crisp `0–1000` normalized coordinate grid (`draw_grid`).
  - `get_ui_elements` & `click_element` inspect Windows UI Automation trees with `CacheRequest` for sub-100ms exact button/input clicking.
- **Split-Screen Workspace Mode (`configure_split_screen`):** Keeps the Antigravity chat window docked on one side of your monitor while the agent operates apps in the remaining workspace.
- **Live Visual Overlay & Emergency Stop (`AntigravityOverlay.exe`):**
  - Displays a glowing blue screen-edge indicator and live status pill whenever the agent is controlling your PC.
  - Includes a one-click **Stop (`Durdur`)** emergency button that immediately halts agent actions until you explicitly resume (`resume_control`).
  - Communicates over raw `TcpClient` loopback (`< 1ms` overhead).
- **Unicode & Media Keys:** Full Unicode typing (`SendInput`, supports Turkish/international characters), instant clipboard paste (`paste_text`), and media/volume keys (`media_play_pause`, `volume_up`, `mute`).

---

## 1-Minute Quick Start (Windows 10 / 11)

Open **PowerShell** and run:

```powershell
git clone https://github.com/Yusf-ant/antigravity-computer-use-mcp.git
cd antigravity-computer-use-mcp
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

*(Or simply download the ZIP and double-click **`install.bat`**.)*

Then **restart Google Antigravity** (or refresh MCP Servers under **Skills & Customizations → MCP Servers**).

### What `install.ps1` Does
1. Compiles `src\WindowsComputerUseMcp.cs` → `dist\WindowsComputerUseMcp.exe` using Windows' built-in `csc.exe`.
2. Compiles `src\overlay\AntigravityOverlay.cs` → `dist\AntigravityOverlay.exe` and copies `gemini_cursor.png`.
3. Safely registers `"windows-computer-use"` in `%USERPROFILE%\.gemini\config\mcp_config.json` without overwriting your other MCP servers.

### Manual Configuration (`mcp_config.json`)
If you prefer to run `.\build.ps1` and configure manually, add this to `C:\Users\<YOU>\.gemini\config\mcp_config.json`:

```json
{
  "mcpServers": {
    "windows-computer-use": {
      "command": "C:\\path\\to\\antigravity-computer-use-mcp\\dist\\WindowsComputerUseMcp.exe",
      "args": []
    }
  }
}
```

---

## Available Tools (21)

| Category | Tools | Description |
| :--- | :--- | :--- |
| **Screen & Vision** | `screenshot` | Fast JPEG/PNG desktop, active-window, or region capture with optional `draw_grid` (`0–1000`) and `draw_cursor`. |
| **UI Automation** | `get_ui_elements`, `click_element` | Fast `CacheRequest`-powered Windows UIA tree inspection and exact center-point clicking by name/type. |
| **Batch Engine** | `batch_actions` | Run ordered sequences of clicks, waits, typing, hotkeys, window ops, and screenshots in one round-trip. |
| **Mouse** | `mouse_click`, `mouse_move`, `mouse_drag`, `mouse_scroll` | Supports both `screen` pixels and `0–1000` `normalized` coordinates; smooth interpolated dragging. |
| **Keyboard & Clipboard** | `type_text`, `paste_text`, `press_key`, `clipboard_get`, `clipboard_set` | Unicode typing, instant clipboard paste, shortcuts (`ctrl+l`, `alt+tab`), and media/volume keys. |
| **Windows & Apps** | `open_app`, `list_windows`, `focus_window`, `window_action`, `wait_for_window` | Launch apps/files/URIs, focus by `process_name` or `hwnd`, maximize/minimize/close (with close verification), and smart console-excluding window waits. |
| **Session & Safety** | `configure_split_screen`, `end_control_session`, `resume_control` | Dock Antigravity in split-screen, turn off the control overlay when done, and clear emergency-stop locks. |

---

## Türkçe Hızlı Kurulum

Harici Python veya Node.js kurmadan, Windows'un kendi `.NET Framework` derleyicisiyle 1 dakikada kurabilirsiniz:

```powershell
git clone https://github.com/Yusf-ant/antigravity-computer-use-mcp.git
cd antigravity-computer-use-mcp
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

*(Veya ZIP indirip doğrudan **`install.bat`** dosyasına çift tıklayabilirsiniz.)*

Kurulum tamamlandıktan sonra **Antigravity** uygulamasını kapatıp tekrar açın. Artık *"Spotify'ı aç ve şu şarkıyı çal"* veya *"Not Defteri'ni açıp şu metni yaz"* gibi masaüstü komutlarını doğrudan verebilirsiniz.

---

## Safety & Limitations

- **Emergency Stop:** While the agent is controlling your PC, click the **Durdur / Stop** button on the top overlay bar at any time to immediately halt all actions.
- **UAC & Lock Screen:** Standard Windows security prevents non-elevated processes from interacting with Administrator (UAC) prompts or the Windows lock screen.
- **Shared Cursor:** The agent uses your desktop cursor while executing actions; use `configure_split_screen` to keep Antigravity visible alongside the workspace.

## License

MIT — see [LICENSE](LICENSE).
