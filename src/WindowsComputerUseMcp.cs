using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using System.Windows.Forms;

namespace WindowsComputerUseMcp
{
    class Program
    {
        // --- Win32 P/Invoke ---
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        static extern void mouse_event(uint dwFlags, int dx, int dy, int dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        const uint SWP_NOSIZE = 0x0001;
        const uint SWP_NOMOVE = 0x0002;
        const uint SWP_NOACTIVATE = 0x0010;
        const uint SWP_SHOWWINDOW = 0x0040;

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr hObject);

        delegate bool ConsoleCtrlDelegate(uint ctrlType);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetConsoleCtrlHandler(ConsoleCtrlDelegate handler, bool add);
        static ConsoleCtrlDelegate _ctrlHandler;
        static int _cleanupDone = 0;
        static int _inFlightCalls = 0;
        static long _lastActivityTicksUtc = DateTime.UtcNow.Ticks;
        static volatile bool _shuttingDown = false;
        static Thread _watchdogThread;

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        static extern int DwmFlush();

        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", SetLastError = true)]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        const uint GW_OWNER = 4;
        const int GWL_STYLE = -16;
        const int GWL_EXSTYLE = -20;
        const int WS_THICKFRAME = 0x00040000;
        const int WS_EX_TOOLWINDOW = 0x00000080;

        [DllImport("gdi32.dll", SetLastError = true)]
        static extern IntPtr CreateBitmap(int nWidth, int nHeight, uint cPlanes, uint cBitsPerPel, IntPtr lpvBits);

        [DllImport("gdi32.dll", SetLastError = true)]
        static extern bool DeleteObject(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        struct ICONINFO
        {
            public bool fIcon;
            public int xHotspot;
            public int yHotspot;
            public IntPtr hbmMask;
            public IntPtr hbmColor;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr CreateIconIndirect(ref ICONINFO piconinfo);

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr CopyIcon(IntPtr hIcon);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetSystemCursor(IntPtr hcur, uint id);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref RECT pvParam, uint fWinIni);

        const uint SPI_SETWORKAREA = 0x002F;
        const uint SPI_GETWORKAREA = 0x0030;
        const uint SPI_SETCURSORS = 0x0057;
        const uint SPIF_SENDCHANGE = 0x0002;
        const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        const uint OCR_NORMAL = 32512;
        const uint OCR_IBEAM = 32513;
        const uint OCR_CROSS = 32515;
        const uint OCR_HAND = 32649;
        const uint OCR_APPSTARTING = 32650;

        const int SM_CXSCREEN = 0;
        const int SM_CYSCREEN = 1;
        const int SW_MAXIMIZE = 3;
        const int SW_MINIMIZE = 6;
        const int SW_RESTORE = 9;
        const uint WM_CLOSE = 0x0010;
        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        const int DWMWA_CLOAKED = 14;

        const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        const uint MOUSEEVENTF_LEFTUP = 0x0004;
        const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        const uint MOUSEEVENTF_WHEEL = 0x0800;

        const uint INPUT_KEYBOARD = 1;
        const uint KEYEVENTF_KEYUP = 0x0002;
        const uint KEYEVENTF_UNICODE = 0x0004;

        [StructLayout(LayoutKind.Sequential)]
        struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public InputUnion U; }

        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT
        {
            public int dx, dy;
            public uint mouseData, dwFlags, time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT
        {
            public ushort wVk, wScan;
            public uint dwFlags, time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL, wParamH;
        }

        class WindowInfo
        {
            public IntPtr Handle;
            public string Title;
            public string ClassName;
            public string ProcessName;
            public RECT Rect;
            public string State;
        }

        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static readonly ImageCodecInfo JpegEncoder = FindEncoder(ImageFormat.Jpeg);

        [STAThread]
        static void Main(string[] args)
        {
            SetProcessDPIAware();
            Console.InputEncoding = new UTF8Encoding(false);
            Console.OutputEncoding = new UTF8Encoding(false);

            // Recover immediately if a previous session crashed/was force-killed leaving SPI_SETWORKAREA shrunk
            try { SplitScreenManager.RecoverStaleWorkAreaOnStartup(); } catch { }

            _ctrlHandler = ctrlType =>
            {
                CleanupAll();
                return false;
            };
            try { SetConsoleCtrlHandler(_ctrlHandler, true); } catch { }
            AppDomain.CurrentDomain.ProcessExit += (s, e) => CleanupAll();

            StartWatchdog();

            try
            {
                using (var reader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false)))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        line = line.TrimStart('\uFEFF').Trim();
                        if (string.IsNullOrEmpty(line)) continue;
                        try
                        {
                            var req = Json.Deserialize<Dictionary<string, object>>(line);
                            if (req == null) continue;
                            HandleRequest(req);
                        }
                        catch (Exception ex)
                        {
                            SendError(null, -32700, "Parse error: " + ex.Message);
                        }
                    }
                }
            }
            finally
            {
                CleanupAll();
            }
        }

        static void TouchActivity()
        {
            Interlocked.Exchange(ref _lastActivityTicksUtc, DateTime.UtcNow.Ticks);
        }

        static void CleanupAll()
        {
            _shuttingDown = true;
            if (Interlocked.Exchange(ref _cleanupDone, 1) != 0) return;
            try { SplitScreenManager.RestoreAll(); } catch { }
            try { GeminiCursor.Restore(); } catch { }
            try { OverlayClient.SetControlSync(false, "", clearWorkRect: true); } catch { }
            try { OverlayClient.ShutdownIfIdle(); } catch { }
        }

        static void StartWatchdog()
        {
            _watchdogThread = new Thread(() =>
            {
                while (!_shuttingDown)
                {
                    Thread.Sleep(500);
                    if (_shuttingDown) break;
                    if (!SplitScreenManager.IsActive) continue;
                    if (Volatile.Read(ref _inFlightCalls) > 0) continue;

                    try
                    {
                        // 1) If user clicked "Durdur" (emergency stop) while no tool call is running, restore immediately!
                        if (OverlayClient.IsStopRequested())
                        {
                            SplitScreenManager.RestoreAll();
                            GeminiCursor.Restore();
                            OverlayClient.SetControlSync(false, "", clearWorkRect: true);
                            continue;
                        }

                        // 2) Auto-restore after inactivity timeout so windows & SPI_SETWORKAREA never stay stuck
                        int idleSec = SplitScreenManager.IdleTimeoutSeconds;
                        if (idleSec > 0)
                        {
                            long lastTicks = Interlocked.Read(ref _lastActivityTicksUtc);
                            double elapsedSec = (DateTime.UtcNow - new DateTime(lastTicks, DateTimeKind.Utc)).TotalSeconds;
                            if (elapsedSec >= idleSec && Volatile.Read(ref _inFlightCalls) == 0)
                            {
                                SplitScreenManager.RestoreAll();
                                GeminiCursor.Restore();
                                OverlayClient.SetControlSync(false, "", clearWorkRect: true);
                                OverlayClient.ShutdownIfIdle();
                            }
                        }
                    }
                    catch { }
                }
            })
            {
                IsBackground = true,
                Name = "ControlSessionWatchdog"
            };
            _watchdogThread.Start();
        }

        static void HandleRequest(Dictionary<string, object> req)
        {
            object id = req.ContainsKey("id") ? req["id"] : null;
            string method = req.ContainsKey("method") ? req["method"] as string : null;
            var p = req.ContainsKey("params") ? req["params"] as Dictionary<string, object> : null;

            if (string.IsNullOrEmpty(method))
            {
                if (id != null) SendError(id, -32600, "Invalid Request");
                return;
            }

            if (id == null) return;

            switch (method)
            {
                case "initialize":
                    SendResult(id, new Dictionary<string, object>
                    {
                        { "protocolVersion", "2024-11-05" },
                        { "capabilities", new Dictionary<string, object> { { "tools", new Dictionary<string, object>() } } },
                        { "serverInfo", new Dictionary<string, object> { { "name", "windows-computer-use" }, { "version", "6.1.0" } } }
                    });
                    break;

                case "ping":
                    SendResult(id, new Dictionary<string, object>());
                    break;

                case "tools/list":
                    SendResult(id, new Dictionary<string, object> { { "tools", GetToolsSchema() } });
                    break;

                case "tools/call":
                    HandleToolCall(id, p);
                    break;

                default:
                    SendError(id, -32601, "Method not found: " + method);
                    break;
            }
        }

        static List<object> GetToolsSchema()
        {
            return new List<object>
            {
                Tool("screenshot", "Capture a screenshot of the workspace (or full Windows desktop when full_screen=true), active window, or a region. Supports fast JPEG, cursor overlay, and 0-1000 coordinate grid.",
                    Props(
                        Prop("max_width", "integer", "Max output image width (default 1280)."),
                        Prop("format", "string", "Image format: jpeg (default, fast) or png"),
                        Prop("quality", "integer", "JPEG quality 10-100 (default 80)"),
                        Prop("active_window", "boolean", "If true, capture only the currently focused foreground window"),
                        Prop("full_screen", "boolean", "If true, capture the entire monitor even when split-screen mode is active (default false: workspace only)"),
                        Prop("region", "object", "Optional crop rectangle {x, y, width, height} in screen pixels"),
                        Prop("draw_cursor", "boolean", "If true, draw a red/white crosshair marker at the current mouse cursor position"),
                        Prop("draw_grid", "boolean", "If true, overlay a crisp 0-1000 normalized coordinate grid (every 100 units) mapped to the active workspace (or full screen)")
                    )),
                Tool("get_ui_elements", "Inspect interactive Windows UI Automation elements (buttons, text boxes, tabs, menu items, etc.) with exact screen and 0-1000 normalized center coordinates (uses fast CacheRequest).",
                    Props(
                        Prop("process_name", "string", "Optional process name (e.g. 'Spotify', 'chrome', 'POWERPNT'). Defaults to foreground window."),
                        Prop("title_contains", "string", "Optional window title substring"),
                        Prop("hwnd", "integer", "Optional window handle"),
                        Prop("filter_text", "string", "Optional case-insensitive filter on element name or AutomationId"),
                        Prop("max_elements", "integer", "Max elements to return (default 80)"),
                        Prop("max_depth", "integer", "Max UI tree depth (default 8)")
                    )),
                Tool("click_element", "Find a Windows UI Automation element by name and click its exact center coordinate.",
                    Props(
                        Prop("name_contains", "string", "Case-insensitive substring of the UI element's name or AutomationId"),
                        Prop("control_type", "string", "Optional UIA control type filter (e.g. 'Button', 'Edit', 'TabItem', 'MenuItem', 'ListItem')"),
                        Prop("process_name", "string", "Optional target window process name (defaults to foreground window)"),
                        Prop("title_contains", "string", "Optional target window title substring"),
                        Prop("button", "string", "Mouse button: left, right, or middle (default left)"),
                        Prop("clicks", "integer", "Number of clicks (default 1)")
                    ), "name_contains"),
                Tool("batch_actions", "Execute multiple desktop actions sequentially in a single call to minimize round-trips. Supported actions: click, move, drag, scroll, type, paste, key, wait, wait_for_window, focus, window_action (pass op: 'maximize'|'minimize'|'restore'|'close'|'move_resize'), open, list_windows, get_ui_elements, click_element, clipboard_get, clipboard_set, screenshot.",
                    new Dictionary<string, object>
                    {
                        { "actions", new Dictionary<string, object> {
                            { "type", "array" },
                            { "items", new Dictionary<string, object> { { "type", "object" } } },
                            { "description", "Ordered list of action objects, each with an 'action' key and its parameters. For window_action, specify 'op' (e.g. {action:'window_action', op:'close', process_name:'blender'})." }
                        }}
                    }, "actions"),
                Tool("open_app", "Launch an application, file, folder, or URI directly (e.g. 'spotify:', 'notepad.exe', 'calc.exe', 'https://google.com').",
                    Props(
                        Prop("target", "string", "Executable name, file/folder path, or URI"),
                        Prop("arguments", "string", "Optional command-line arguments"),
                        Prop("wait_ms", "integer", "Milliseconds to wait after launching (default 200)")
                    ), "target"),
                Tool("mouse_click", "Click the mouse at (x, y). Supports screen pixels (default) or 0-1000 normalized coordinates.",
                    Props(
                        Prop("x", "integer", "X coordinate"),
                        Prop("y", "integer", "Y coordinate"),
                        Prop("coord_space", "string", "'screen' (default, actual pixels) or 'normalized' (0-1000 scale)"),
                        Prop("button", "string", "Mouse button: left, right, or middle (default left)"),
                        Prop("clicks", "integer", "Number of clicks, e.g. 1 or 2 (default 1)")
                    ), "x", "y"),
                Tool("mouse_move", "Move the mouse cursor to (x, y).",
                    Props(
                        Prop("x", "integer", "X coordinate"),
                        Prop("y", "integer", "Y coordinate"),
                        Prop("coord_space", "string", "'screen' (default) or 'normalized' (0-1000)")
                    ), "x", "y"),
                Tool("mouse_drag", "Smoothly drag the mouse from (start_x, start_y) to (end_x, end_y).",
                    Props(
                        Prop("start_x", "integer", "Start X coordinate"),
                        Prop("start_y", "integer", "Start Y coordinate"),
                        Prop("end_x", "integer", "End X coordinate"),
                        Prop("end_y", "integer", "End Y coordinate"),
                        Prop("coord_space", "string", "'screen' (default) or 'normalized' (0-1000)"),
                        Prop("button", "string", "Mouse button: left or right (default left)")
                    ), "start_x", "start_y", "end_x", "end_y"),
                Tool("mouse_scroll", "Scroll the mouse wheel at (x, y). Positive delta scrolls up, negative scrolls down.",
                    Props(
                        Prop("x", "integer", "X coordinate"),
                        Prop("y", "integer", "Y coordinate"),
                        Prop("delta", "integer", "Scroll amount in wheel notches (e.g. 3 up, -3 down)"),
                        Prop("coord_space", "string", "'screen' (default) or 'normalized' (0-1000)")
                    ), "x", "y", "delta"),
                Tool("type_text", "Type Unicode text at the current cursor focus (supports Turkish and special characters).",
                    Props(
                        Prop("text", "string", "Text to type")
                    ), "text"),
                Tool("paste_text", "Instantly paste text via clipboard + Ctrl+V (much faster than type_text for long text).",
                    Props(
                        Prop("text", "string", "Text to paste")
                    ), "text"),
                Tool("clipboard_get", "Read current text from the Windows clipboard.", Props()),
                Tool("clipboard_set", "Write text to the Windows clipboard.",
                    Props(
                        Prop("text", "string", "Text to copy to clipboard")
                    ), "text"),
                Tool("press_key", "Press a key or key combination, e.g. ['ctrl','c'], ['alt','tab'], ['enter'], ['media_play_pause'], ['volume_up'].",
                    new Dictionary<string, object>
                    {
                        { "keys", new Dictionary<string, object> {
                            { "type", "array" },
                            { "items", new Dictionary<string, object> { { "type", "string" } } },
                            { "description", "List of keys to press together" }
                        }}
                    }, "keys"),
                Tool("list_windows", "List visible, non-cloaked top-level windows with hwnd, process_name, state, title, and bounding box.", Props()),
                Tool("focus_window", "Bring a window to the foreground by process_name, title_contains, or hwnd.",
                    Props(
                        Prop("process_name", "string", "Process name without .exe (e.g. 'Spotify', 'chrome', 'POWERPNT')"),
                        Prop("title_contains", "string", "Substring of the window title (case-insensitive)"),
                        Prop("hwnd", "integer", "Window handle ID from list_windows")
                    )),
                Tool("window_action", "Perform maximize, minimize, restore, close (with closure verification), or move_resize on a window.",
                    Props(
                        Prop("action", "string", "maximize, minimize, restore, close, or move_resize (alias: op)"),
                        Prop("op", "string", "Alias for action (recommended inside batch_actions)"),
                        Prop("process_name", "string", "Process name (e.g. 'Spotify')"),
                        Prop("title_contains", "string", "Title substring"),
                        Prop("hwnd", "integer", "Window handle ID"),
                        Prop("x", "integer", "X position for move_resize"),
                        Prop("y", "integer", "Y position for move_resize"),
                        Prop("width", "integer", "Width for move_resize"),
                        Prop("height", "integer", "Height for move_resize"),
                        Prop("wait_ms", "integer", "Max ms to verify window closure on 'close' (default 250)")
                    )),
                Tool("wait_for_window", "Wait until a GUI window matching process_name or title_contains appears (ignores transient console stubs by default).",
                    Props(
                        Prop("process_name", "string", "Process name to wait for"),
                        Prop("title_contains", "string", "Title substring to wait for"),
                        Prop("exclude_console", "boolean", "Ignore ConsoleWindowClass/PseudoConsoleWindow stubs (default true)"),
                        Prop("min_width", "integer", "Minimum window width in pixels (default 100)"),
                        Prop("min_height", "integer", "Minimum window height in pixels (default 60)"),
                        Prop("timeout_ms", "integer", "Maximum wait time in ms (default 5000)")
                    )),
                Tool("end_control_session", "Turn off the blue screen-edge computer-control overlay and restore Antigravity and workspace windows from split-screen mode when finished controlling the computer. Call this at the end of a computer-use task.", Props()),
                Tool("resume_control", "Clear the user's emergency stop lock after the user explicitly asks to resume computer control.", Props()),
                Tool("configure_split_screen", "Configure split-screen mode that keeps the Antigravity chat window docked on one side while computer-use operates in the remaining workspace.",
                    Props(
                        Prop("enabled", "boolean", "Enable or disable split-screen mode (default true)"),
                        Prop("chat_width_percent", "integer", "Width percentage of screen reserved for Antigravity chat panel (15-55, default 28)"),
                        Prop("side", "string", "Side for Antigravity chat panel: 'right' (default) or 'left'"),
                        Prop("always_on_top", "boolean", "Keep Antigravity chat panel always-on-top while controlling (default true)"),
                        Prop("idle_timeout_sec", "integer", "Auto-restore split-screen and close idle overlay after N seconds of inactivity (10-600, 0 disables, default 45)")
                    ))
            };
        }

        static Dictionary<string, object> Tool(string name, string desc, Dictionary<string, object> props, params string[] required)
        {
            var schema = new Dictionary<string, object>
            {
                { "type", "object" },
                { "properties", props }
            };
            if (required != null && required.Length > 0)
                schema["required"] = required;

            return new Dictionary<string, object>
            {
                { "name", name },
                { "description", desc },
                { "inputSchema", schema }
            };
        }

        static Dictionary<string, object> Props(params KeyValuePair<string, object>[] items)
        {
            var d = new Dictionary<string, object>();
            foreach (var kv in items) d[kv.Key] = kv.Value;
            return d;
        }

        static KeyValuePair<string, object> Prop(string name, string type, string desc)
        {
            return new KeyValuePair<string, object>(name, new Dictionary<string, object>
            {
                { "type", type },
                { "description", desc }
            });
        }

        static void HandleToolCall(object id, Dictionary<string, object> p)
        {
            if (p == null || !p.ContainsKey("name"))
            {
                SendError(id, -32602, "Missing tool name");
                return;
            }

            string name = p["name"] as string;
            var args = p.ContainsKey("arguments") ? p["arguments"] as Dictionary<string, object> : new Dictionary<string, object>();
            if (args == null) args = new Dictionary<string, object>();

            try
            {
                if (name == "end_control_session")
                {
                    SplitScreenManager.RestoreAll();
                    GeminiCursor.Restore();
                    OverlayClient.SetControlSync(false, "", clearWorkRect: true);
                    OverlayClient.ShutdownIfIdle();
                    SendResult(id, ToolResult(TextContent("Control session ended; blue overlay closed and split-screen/work-area restored."), false));
                    return;
                }

                if (name == "resume_control")
                {
                    OverlayClient.ClearStop();
                    TouchActivity();
                    SendResult(id, ToolResult(TextContent("Emergency stop cleared; computer control resumed."), false));
                    return;
                }

                if (name == "configure_split_screen")
                {
                    string summary = SplitScreenManager.Configure(args);
                    SendResult(id, ToolResult(TextContent(summary), false));
                    return;
                }

                // Check emergency stop BEFORE activating split-screen so a stopped session never re-shrinks work area!
                if (OverlayClient.IsStopRequested())
                {
                    SplitScreenManager.RestoreAll();
                    GeminiCursor.Restore();
                    SendResult(id, ToolResult(TextContent("Acil durdurma (Durdur butonu) kullanıcı tarafından tetiklendi. Bilgisayar kontrolü durduruldu ve ekran düzeni geri yüklendi. Devam etmek için kullanıcıdan onay alın ve ardından 'resume_control' aracını çağırın."), true));
                    return;
                }

                Interlocked.Increment(ref _inFlightCalls);
                TouchActivity();
                try
                {
                    // Activate split-screen (dock Antigravity on right ~28%, workspace on left ~72%) before sending overlay state
                    SplitScreenManager.EnsureActive();

                    // Single fast <1ms TcpClient call sets overlay state (+ work_rect) AND checks stop_requested in one round-trip!
                    if (OverlayClient.SetControlAndCheckStop(FriendlyToolLabel(name), SplitScreenManager.GetWorkRectPayload()))
                    {
                        SplitScreenManager.RestoreAll();
                        GeminiCursor.Restore();
                        OverlayClient.SetControlSync(false, "", clearWorkRect: true);
                        SendResult(id, ToolResult(TextContent("Acil durdurma (Durdur butonu) kullanıcı tarafından tetiklendi. Bilgisayar kontrolü durduruldu ve ekran düzeni geri yüklendi. Devam etmek için kullanıcıdan onay alın ve ardından 'resume_control' aracını çağırın."), true));
                        return;
                    }

                    List<object> content = ExecuteSingleTool(name, args);

                    if (content == null)
                    {
                        SendResult(id, ToolResult(TextContent("Unknown tool: " + name), true));
                        return;
                    }
                    SendResult(id, ToolResult(content, false));
                }
                finally
                {
                    TouchActivity();
                    Interlocked.Decrement(ref _inFlightCalls);
                }
            }
            catch (Exception ex)
            {
                SendResult(id, ToolResult(TextContent("Tool error: " + ex.Message), true));
            }
        }

        static List<object> ExecuteSingleTool(string name, Dictionary<string, object> args)
        {
            switch (name)
            {
                case "screenshot":
                    return DoScreenshot(args);
                case "get_ui_elements":
                    return DoGetUiElements(args);
                case "click_element":
                    return DoClickElement(args);
                case "batch_actions":
                    return DoBatchActions(args.ContainsKey("actions") ? args["actions"] as IEnumerable : null);
                case "open_app":
                case "open":
                    return DoOpenApp(GetStr(args, "target", ""), GetStr(args, "arguments", ""), GetInt(args, "wait_ms", 200));
                case "mouse_click":
                case "click":
                    {
                        int x, y;
                        ResolveCoords(GetInt(args, "x", 0), GetInt(args, "y", 0), GetStr(args, "coord_space", "screen"), out x, out y);
                        return DoMouseClick(x, y, GetStr(args, "button", "left"), GetInt(args, "clicks", 1));
                    }
                case "mouse_move":
                case "move":
                    {
                        int x, y;
                        ResolveCoords(GetInt(args, "x", 0), GetInt(args, "y", 0), GetStr(args, "coord_space", "screen"), out x, out y);
                        SmoothMoveCursor(x, y);
                        return TextContent(string.Format("Moved mouse to ({0}, {1}).", x, y));
                    }
                case "mouse_drag":
                case "drag":
                    {
                        string cs = GetStr(args, "coord_space", "screen");
                        int sx, sy, ex, ey;
                        ResolveCoords(GetInt(args, "start_x", 0), GetInt(args, "start_y", 0), cs, out sx, out sy);
                        ResolveCoords(GetInt(args, "end_x", 0), GetInt(args, "end_y", 0), cs, out ex, out ey);
                        return DoMouseDrag(sx, sy, ex, ey, GetStr(args, "button", "left"));
                    }
                case "mouse_scroll":
                case "scroll":
                    {
                        int x, y;
                        ResolveCoords(GetInt(args, "x", 0), GetInt(args, "y", 0), GetStr(args, "coord_space", "screen"), out x, out y);
                        return DoMouseScroll(x, y, GetInt(args, "delta", 0));
                    }
                case "type_text":
                case "type":
                    return DoTypeText(GetStr(args, "text", ""));
                case "paste_text":
                case "paste":
                    return DoPasteText(GetStr(args, "text", ""));
                case "clipboard_get":
                    return TextContent(GetClipboardText());
                case "clipboard_set":
                    SetClipboardText(GetStr(args, "text", ""));
                    return TextContent("Clipboard updated.");
                case "press_key":
                case "key":
                    return DoPressKey(args.ContainsKey("keys") ? args["keys"] as IEnumerable : null);
                case "list_windows":
                    return DoListWindows();
                case "focus_window":
                case "focus":
                    return DoFocusWindow(args);
                case "window_action":
                    return DoWindowAction(args);
                case "wait_for_window":
                    return DoWaitForWindow(args);
                default:
                    return null;
            }
        }

        static void ResolveCoords(int x, int y, string coordSpace, out int sx, out int sy)
        {
            if (string.Equals(coordSpace, "normalized", StringComparison.OrdinalIgnoreCase))
            {
                if (SplitScreenManager.IsActive)
                {
                    var wr = SplitScreenManager.WorkRect;
                    int clampedX = Math.Max(0, Math.Min(1000, x));
                    int clampedY = Math.Max(0, Math.Min(1000, y));
                    sx = wr.X + (int)Math.Round(clampedX * wr.Width / 1000.0);
                    sy = wr.Y + (int)Math.Round(clampedY * wr.Height / 1000.0);
                    // Keep strictly inside workspace bounds
                    if (sx >= wr.Right) sx = wr.Right - 1;
                    if (sy >= wr.Bottom) sy = wr.Bottom - 1;
                }
                else
                {
                    int w = GetSystemMetrics(SM_CXSCREEN);
                    int h = GetSystemMetrics(SM_CYSCREEN);
                    sx = (int)Math.Round(x * w / 1000.0);
                    sy = (int)Math.Round(y * h / 1000.0);
                }
            }
            else
            {
                sx = x;
                sy = y;
            }
            SplitScreenManager.AssertNotInChatPanel(sx, sy);
        }

        static List<object> DoBatchActions(IEnumerable actionsObj)
        {
            if (actionsObj == null) throw new ArgumentException("actions array is required");
            var log = new List<string>();
            var images = new List<object>();
            var stopCheckTimer = Stopwatch.StartNew();
            bool pendingUiSettle = false;

            foreach (var item in actionsObj)
            {
                // Throttle emergency-stop checks to at most once every 250ms inside a batch
                if (stopCheckTimer.ElapsedMilliseconds >= 250)
                {
                    stopCheckTimer.Restart();
                    TouchActivity();
                    if (OverlayClient.IsStopRequested())
                    {
                        SplitScreenManager.RestoreAll();
                        GeminiCursor.Restore();
                        OverlayClient.SetControlSync(false, "", clearWorkRect: true);
                        log.Add("STOPPED: Acil durdurma (Durdur butonu) kullanıcı tarafından tetiklendi ve ekran düzeni geri yüklendi.");
                        break;
                    }
                }

                var step = item as Dictionary<string, object>;
                if (step == null) continue;
                string act = GetStr(step, "action", "").ToLowerInvariant();
                if (string.IsNullOrEmpty(act)) throw new ArgumentException("Each action item must have an 'action' field");

                if (act == "wait")
                {
                    int ms = Math.Max(0, Math.Min(30000, GetInt(step, "ms", 200)));
                    int waited = 0;
                    while (waited < ms)
                    {
                        int chunk = Math.Min(200, ms - waited);
                        Thread.Sleep(chunk);
                        waited += chunk;
                        if (OverlayClient.IsStopRequested())
                        {
                            SplitScreenManager.RestoreAll();
                            GeminiCursor.Restore();
                            OverlayClient.SetControlSync(false, "", clearWorkRect: true);
                            log.Add("STOPPED during wait: Acil durdurma kullanıcı tarafından tetiklendi ve ekran düzeni geri yüklendi.");
                            var stopContent = new List<object>();
                            stopContent.Add(new Dictionary<string, object> { { "type", "text" }, { "text", string.Join("\n", log.ToArray()) } });
                            stopContent.AddRange(images);
                            return stopContent;
                        }
                    }
                    stopCheckTimer.Restart();
                    pendingUiSettle = false;
                    log.Add("Waited " + ms + "ms.");
                    continue;
                }

                // Auto-settle briefly before screenshot if a preceding input/UI action hasn't repainted yet
                if (act == "screenshot" && pendingUiSettle)
                {
                    int settleMs = Math.Max(0, Math.Min(1000, GetInt(step, "settle_ms", 70)));
                    if (settleMs > 0) Thread.Sleep(settleMs);
                    pendingUiSettle = false;
                }

                // Resolve window_action op aliases cleanly inside batch_actions
                if (act == "window_action")
                {
                    string subOp = GetStr(step, "op", "");
                    if (string.IsNullOrEmpty(subOp)) subOp = GetStr(step, "window_cmd", "");
                    if (string.IsNullOrEmpty(subOp)) subOp = GetStr(step, "action_type", "");
                    if (string.IsNullOrEmpty(subOp)) subOp = GetStr(step, "command", "");
                    if (!string.IsNullOrEmpty(subOp))
                    {
                        var clone = new Dictionary<string, object>(step);
                        clone["op"] = subOp;
                        step = clone;
                    }
                }

                var res = ExecuteSingleTool(act, step);
                if (res == null) throw new ArgumentException("Unknown batch action: " + act);

                if (act == "type" || act == "type_text" || act == "paste" || act == "paste_text" ||
                    act == "key" || act == "press_key" || act == "click" || act == "mouse_click" ||
                    act == "click_element" || act == "focus" || act == "focus_window" ||
                    act == "window_action" || act == "scroll" || act == "mouse_scroll" ||
                    act == "drag" || act == "mouse_drag")
                {
                    pendingUiSettle = true;
                }

                foreach (var c in res)
                {
                    var dict = c as Dictionary<string, object>;
                    if (dict == null) continue;
                    string ctype = dict.ContainsKey("type") ? dict["type"] as string : "";
                    if (ctype == "text") log.Add(dict["text"] as string);
                    else if (ctype == "image") images.Add(dict);
                }
            }

            var finalContent = new List<object>();
            finalContent.Add(new Dictionary<string, object> { { "type", "text" }, { "text", string.Join("\n", log.ToArray()) } });
            finalContent.AddRange(images);
            return finalContent;
        }

        static List<object> DoOpenApp(string target, string arguments, int waitMs)
        {
            if (string.IsNullOrEmpty(target)) throw new ArgumentException("target is required");
            IntPtr prevFg = GetForegroundWindow();
            var psi = new ProcessStartInfo
            {
                FileName = target,
                Arguments = arguments ?? "",
                UseShellExecute = true
            };
            Process.Start(psi);

            int totalWait = Math.Max(0, Math.Min(waitMs, 10000));
            if (SplitScreenManager.IsActive)
            {
                // Poll every 40ms so newly spawned/activated windows snap into WorkRect immediately (~40ms) instead of flashing full-screen
                var sw = Stopwatch.StartNew();
                IntPtr lastFitted = IntPtr.Zero;
                while (sw.ElapsedMilliseconds < totalWait)
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg != IntPtr.Zero && fg != SplitScreenManager.AntigravityHwnd && (fg != prevFg || fg != lastFitted))
                    {
                        SplitScreenManager.FitWindowToWorkspace(fg, false);
                        lastFitted = fg;
                    }
                    int remaining = totalWait - (int)sw.ElapsedMilliseconds;
                    if (remaining <= 0) break;
                    Thread.Sleep(Math.Min(40, remaining));
                }
                IntPtr finalFg = GetForegroundWindow();
                if (finalFg != IntPtr.Zero && finalFg != SplitScreenManager.AntigravityHwnd)
                {
                    SplitScreenManager.FitWindowToWorkspace(finalFg, false);
                }
            }
            else if (totalWait > 0)
            {
                Thread.Sleep(totalWait);
            }
            return TextContent("Launched: " + target + (string.IsNullOrEmpty(arguments) ? "" : " " + arguments));
        }

        // --- Fast Screenshot with cached encoder, proper disposal, post-resize crisp grid/cursor ---
        static List<object> DoScreenshot(Dictionary<string, object> args)
        {
            int maxWidth = GetInt(args, "max_width", 1280);
            string format = GetStr(args, "format", "jpeg");
            int quality = GetInt(args, "quality", 80);
            bool activeWindow = GetBool(args, "active_window", false);
            bool fullScreen = GetBool(args, "full_screen", false);
            bool drawCursor = GetBool(args, "draw_cursor", false);
            bool drawGrid = GetBool(args, "draw_grid", false);
            var regionDict = args.ContainsKey("region") ? args["region"] as Dictionary<string, object> : null;

            int screenW = GetSystemMetrics(SM_CXSCREEN);
            int screenH = GetSystemMetrics(SM_CYSCREEN);
            int capX = 0, capY = 0, capW = screenW, capH = screenH;
            bool usingWorkRect = false;

            if (activeWindow)
            {
                IntPtr fg = GetForegroundWindow();
                RECT r;
                if (fg != IntPtr.Zero && GetWindowRect(fg, out r))
                {
                    capX = Math.Max(0, r.Left);
                    capY = Math.Max(0, r.Top);
                    int right = Math.Min(screenW, r.Right);
                    int bottom = Math.Min(screenH, r.Bottom);
                    if (right > capX && bottom > capY)
                    {
                        capW = right - capX;
                        capH = bottom - capY;
                    }
                }
            }
            else if (regionDict != null)
            {
                capX = Math.Max(0, GetInt(regionDict, "x", 0));
                capY = Math.Max(0, GetInt(regionDict, "y", 0));
                capW = Math.Max(1, Math.Min(screenW - capX, GetInt(regionDict, "width", screenW)));
                capH = Math.Max(1, Math.Min(screenH - capY, GetInt(regionDict, "height", screenH)));
            }
            else if (!fullScreen && SplitScreenManager.IsActive)
            {
                var wr = SplitScreenManager.WorkRect;
                capX = Math.Max(0, wr.X);
                capY = Math.Max(0, wr.Y);
                capW = Math.Max(1, Math.Min(screenW - capX, wr.Width));
                capH = Math.Max(1, Math.Min(screenH - capY, wr.Height));
                usingWorkRect = true;
            }

            POINT cur;
            GetCursorPos(out cur);
            bool usePng = string.Equals(format, "png", StringComparison.OrdinalIgnoreCase);

            using (var bmp = new Bitmap(capW, capH, PixelFormat.Format32bppRgb))
            {
                bool hidOverlay = OverlayClient.SetCaptureHidden(true);
                try
                {
                    if (hidOverlay)
                    {
                        try { DwmFlush(); DwmFlush(); } catch { Thread.Sleep(32); }
                    }
                    using (var g = Graphics.FromImage(bmp))
                        g.CopyFromScreen(capX, capY, 0, 0, new Size(capW, capH), CopyPixelOperation.SourceCopy);
                }
                finally
                {
                    if (hidOverlay) OverlayClient.SetCaptureHidden(false);
                }

                Bitmap outputBmp = bmp;
                bool resized = false;
                if (maxWidth > 0 && capW > maxWidth)
                {
                    int newW = maxWidth;
                    int newH = Math.Max(1, (int)Math.Round(capH * ((double)newW / capW)));
                    outputBmp = new Bitmap(newW, newH, PixelFormat.Format32bppRgb);
                    using (var rg = Graphics.FromImage(outputBmp))
                    {
                        rg.InterpolationMode = InterpolationMode.Bilinear;
                        rg.CompositingQuality = CompositingQuality.HighSpeed;
                        rg.PixelOffsetMode = PixelOffsetMode.Half;
                        rg.DrawImage(bmp, 0, 0, newW, newH);
                    }
                    resized = true;
                }

                try
                {
                    if (drawGrid || drawCursor)
                    {
                        double scaleX = (double)outputBmp.Width / capW;
                        double scaleY = (double)outputBmp.Height / capH;
                        using (var og = Graphics.FromImage(outputBmp))
                        {
                            if (drawGrid)
                            {
                                using (var pen = new Pen(Color.FromArgb(90, 0, 255, 255), 1))
                                using (var font = new Font("Consolas", 9, FontStyle.Bold))
                                using (var bgBrush = new SolidBrush(Color.FromArgb(165, 0, 0, 0)))
                                using (var fgBrush = new SolidBrush(Color.Cyan))
                                {
                                    int refX = SplitScreenManager.IsActive ? SplitScreenManager.WorkRect.X : 0;
                                    int refY = SplitScreenManager.IsActive ? SplitScreenManager.WorkRect.Y : 0;
                                    int refW = SplitScreenManager.IsActive ? SplitScreenManager.WorkRect.Width : screenW;
                                    int refH = SplitScreenManager.IsActive ? SplitScreenManager.WorkRect.Height : screenH;
                                    for (int n = 100; n < 1000; n += 100)
                                    {
                                        int screenGx = refX + (int)Math.Round(n * refW / 1000.0);
                                        int screenGy = refY + (int)Math.Round(n * refH / 1000.0);
                                        if (screenGx >= capX && screenGx <= capX + capW)
                                        {
                                            int gx = (int)Math.Round((screenGx - capX) * scaleX);
                                            og.DrawLine(pen, gx, 0, gx, outputBmp.Height);
                                            og.FillRectangle(bgBrush, gx + 2, 2, 28, 15);
                                            og.DrawString(n.ToString(), font, fgBrush, gx + 3, 2);
                                        }
                                        if (screenGy >= capY && screenGy <= capY + capH)
                                        {
                                            int gy = (int)Math.Round((screenGy - capY) * scaleY);
                                            og.DrawLine(pen, 0, gy, outputBmp.Width, gy);
                                            og.FillRectangle(bgBrush, 2, gy + 2, 28, 15);
                                            og.DrawString(n.ToString(), font, fgBrush, 3, gy + 2);
                                        }
                                    }
                                }
                            }

                            if (drawCursor)
                            {
                                int rx = (int)Math.Round((cur.X - capX) * scaleX);
                                int ry = (int)Math.Round((cur.Y - capY) * scaleY);
                                if (rx >= 0 && rx < outputBmp.Width && ry >= 0 && ry < outputBmp.Height)
                                {
                                    using (var outer = new Pen(Color.White, 3))
                                    using (var inner = new Pen(Color.Red, 2))
                                    {
                                        og.DrawEllipse(outer, rx - 8, ry - 8, 16, 16);
                                        og.DrawEllipse(inner, rx - 8, ry - 8, 16, 16);
                                        og.DrawLine(inner, rx - 12, ry, rx + 12, ry);
                                        og.DrawLine(inner, rx, ry - 12, rx, ry + 12);
                                    }
                                }
                            }
                        }
                    }

                    using (var ms = new MemoryStream(131072))
                    {
                        string mime;
                        if (usePng || JpegEncoder == null)
                        {
                            outputBmp.Save(ms, ImageFormat.Png);
                            mime = "image/png";
                        }
                        else
                        {
                            using (var encParams = new EncoderParameters(1))
                            using (var qualParam = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)Math.Max(10, Math.Min(100, quality))))
                            {
                                encParams.Param[0] = qualParam;
                                outputBmp.Save(ms, JpegEncoder, encParams);
                            }
                            mime = "image/jpeg";
                        }
                        string b64 = Convert.ToBase64String(ms.GetBuffer(), 0, (int)ms.Length);
                        string splitMode = usingWorkRect
                            ? "workspace"
                            : (fullScreen ? "full_screen" : (activeWindow ? "active_window" : "custom"));
                        string splitInfo = SplitScreenManager.IsActive
                            ? string.Format(" | SplitScreen: active ({0}, WorkRect={1},{2} {3}x{4})",
                                splitMode,
                                SplitScreenManager.WorkRect.X, SplitScreenManager.WorkRect.Y,
                                SplitScreenManager.WorkRect.Width, SplitScreenManager.WorkRect.Height)
                            : "";
                        return new List<object>
                        {
                            new Dictionary<string, object> {
                                { "type", "text" },
                                { "text", string.Format("Screen: {0}x{1} | CaptureRect: ({2},{3} {4}x{5}) | Image: {6}x{7} ({8}) | Cursor: ({9},{10}){11}",
                                    screenW, screenH, capX, capY, capW, capH, outputBmp.Width, outputBmp.Height, mime, cur.X, cur.Y, splitInfo) }
                            },
                            new Dictionary<string, object> {
                                { "type", "image" },
                                { "data", b64 },
                                { "mimeType", mime }
                            }
                        };
                    }
                }
                finally
                {
                    if (resized) outputBmp.Dispose();
                }
            }
        }

        static ImageCodecInfo FindEncoder(ImageFormat format)
        {
            foreach (var codec in ImageCodecInfo.GetImageEncoders())
            {
                if (codec.FormatID == format.Guid) return codec;
            }
            return null;
        }

        // --- Fast UI Automation with CacheRequest ---
        static IntPtr ResolveTargetWindow(Dictionary<string, object> args, bool fallbackToForeground, bool excludeConsole = false, int minW = 0, int minH = 0)
        {
            long hwndVal = GetLong(args, "hwnd", 0);
            if (hwndVal != 0) return new IntPtr(hwndVal);

            string proc = GetStr(args, "process_name", "");
            string title = GetStr(args, "title_contains", "");

            if (!string.IsNullOrEmpty(proc) || !string.IsNullOrEmpty(title))
            {
                var wins = EnumerateVisibleWindows();
                IntPtr bestMain = IntPtr.Zero;
                long bestMainArea = -1;
                IntPtr fallbackMatch = IntPtr.Zero;

                foreach (var w in wins)
                {
                    if (excludeConsole && (w.ClassName == "ConsoleWindowClass" || w.ClassName == "PseudoConsoleWindow"))
                        continue;
                    int width = w.Rect.Right - w.Rect.Left;
                    int height = w.Rect.Bottom - w.Rect.Top;
                    if (minW > 0 && width < minW) continue;
                    if (minH > 0 && height < minH) continue;

                    bool procOk = string.IsNullOrEmpty(proc) || string.Equals(w.ProcessName, proc, StringComparison.OrdinalIgnoreCase) ||
                                  w.ProcessName.IndexOf(proc, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool titleOk = string.IsNullOrEmpty(title) || w.Title.IndexOf(title, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!procOk || !titleOk) continue;

                    IntPtr owner = GetWindow(w.Handle, GW_OWNER);
                    int style = GetWindowLong(w.Handle, GWL_STYLE);
                    int exStyle = GetWindowLong(w.Handle, GWL_EXSTYLE);
                    bool isMainWindow = (owner == IntPtr.Zero)
                                     && ((exStyle & WS_EX_TOOLWINDOW) == 0)
                                     && ((style & WS_THICKFRAME) != 0);

                    if (isMainWindow)
                    {
                        long area = Math.Max(0, (long)width) * Math.Max(0, (long)height);
                        if (area > bestMainArea)
                        {
                            bestMainArea = area;
                            bestMain = w.Handle;
                        }
                    }
                    else if (fallbackMatch == IntPtr.Zero)
                    {
                        fallbackMatch = w.Handle;
                    }
                }
                return bestMain != IntPtr.Zero ? bestMain : fallbackMatch;
            }

            return fallbackToForeground ? GetForegroundWindow() : IntPtr.Zero;
        }

        static CacheRequest BuildUiCacheRequest()
        {
            var cr = new CacheRequest();
            cr.TreeScope = TreeScope.Element | TreeScope.Children;
            cr.Add(AutomationElement.NameProperty);
            cr.Add(AutomationElement.AutomationIdProperty);
            cr.Add(AutomationElement.ControlTypeProperty);
            cr.Add(AutomationElement.BoundingRectangleProperty);
            cr.Add(AutomationElement.IsOffscreenProperty);
            return cr;
        }

        static List<object> DoGetUiElements(Dictionary<string, object> args)
        {
            IntPtr hwnd = ResolveTargetWindow(args, true);
            if (hwnd == IntPtr.Zero) return TextContent("No target window found.");

            string filter = GetStr(args, "filter_text", "");
            int maxElements = Math.Max(1, Math.Min(300, GetInt(args, "max_elements", 80)));
            int maxDepth = Math.Max(1, Math.Min(15, GetInt(args, "max_depth", 8)));

            int screenW = GetSystemMetrics(SM_CXSCREEN);
            int screenH = GetSystemMetrics(SM_CYSCREEN);

            var sb = new StringBuilder();
            var sw = Stopwatch.StartNew();
            int count = 0;

            var cr = BuildUiCacheRequest();
            using (cr.Activate())
            {
                var root = AutomationElement.FromHandle(hwnd);
                if (root == null) return TextContent("Could not attach UI Automation to window.");

                var queue = new Queue<KeyValuePair<AutomationElement, int>>();
                queue.Enqueue(new KeyValuePair<AutomationElement, int>(root, 0));

                while (queue.Count > 0 && count < maxElements && sw.ElapsedMilliseconds < 2000)
                {
                    var pair = queue.Dequeue();
                    var el = pair.Key;
                    int depth = pair.Value;

                    try
                    {
                        if (depth > 0 && !el.Cached.IsOffscreen)
                        {
                            var rect = el.Cached.BoundingRectangle;
                            if (!rect.IsEmpty && rect.Width >= 4 && rect.Height >= 4)
                            {
                                string ct = el.Cached.ControlType != null ? el.Cached.ControlType.ProgrammaticName.Replace("ControlType.", "") : "";
                                string nm = (el.Cached.Name ?? "").Trim();
                                string aid = (el.Cached.AutomationId ?? "").Trim();

                                bool interesting = IsInteractiveControlType(ct) || !string.IsNullOrEmpty(nm);
                                bool matchFilter = string.IsNullOrEmpty(filter) ||
                                                   nm.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                   aid.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                   ct.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

                                if (interesting && matchFilter && (!string.IsNullOrEmpty(nm) || !string.IsNullOrEmpty(aid)))
                                {
                                    int cx = (int)Math.Round(rect.Left + rect.Width / 2.0);
                                    int cy = (int)Math.Round(rect.Top + rect.Height / 2.0);
                                    int nx, ny;
                                    if (SplitScreenManager.IsActive)
                                    {
                                        var wr = SplitScreenManager.WorkRect;
                                        nx = (int)Math.Round((cx - wr.X) * 1000.0 / wr.Width);
                                        ny = (int)Math.Round((cy - wr.Y) * 1000.0 / wr.Height);
                                    }
                                    else
                                    {
                                        nx = (int)Math.Round(cx * 1000.0 / screenW);
                                        ny = (int)Math.Round(cy * 1000.0 / screenH);
                                    }
                                    string label = nm.Length > 60 ? nm.Substring(0, 60) + "..." : nm;
                                    sb.AppendFormat("[{0}] \"{1}\"{2} | center=({3},{4}) | norm=({5},{6})\n",
                                        ct, label.Replace("\r", " ").Replace("\n", " "),
                                        string.IsNullOrEmpty(aid) ? "" : " id=" + aid,
                                        cx, cy, nx, ny);
                                    count++;
                                }
                            }
                        }

                        if (depth < maxDepth)
                        {
                            AutomationElementCollection children = null;
                            try { children = el.CachedChildren; } catch { }
                            if (children == null || children.Count == 0)
                                children = el.FindAll(TreeScope.Children, Condition.TrueCondition);

                            if (children != null)
                            {
                                int limit = Math.Min(children.Count, 100);
                                for (int i = 0; i < limit && sw.ElapsedMilliseconds < 2000; i++)
                                    queue.Enqueue(new KeyValuePair<AutomationElement, int>(children[i], depth + 1));
                            }
                        }
                    }
                    catch { }
                }
            }

            if (count == 0) return TextContent("No matching UI elements found.");
            return TextContent(string.Format("Found {0} UI elements ({1}ms):\n{2}", count, sw.ElapsedMilliseconds, sb.ToString().TrimEnd()));
        }

        static bool IsInteractiveControlType(string ct)
        {
            switch (ct)
            {
                case "Button":
                case "Edit":
                case "Hyperlink":
                case "MenuItem":
                case "TabItem":
                case "ListItem":
                case "CheckBox":
                case "RadioButton":
                case "ComboBox":
                case "TreeItem":
                case "DataItem":
                case "Slider":
                    return true;
                default:
                    return false;
            }
        }

        static List<object> DoClickElement(Dictionary<string, object> args)
        {
            string nameContains = GetStr(args, "name_contains", "");
            if (string.IsNullOrEmpty(nameContains)) throw new ArgumentException("name_contains is required");
            string controlType = GetStr(args, "control_type", "");
            string button = GetStr(args, "button", "left");
            int clicks = GetInt(args, "clicks", 1);

            IntPtr hwnd = ResolveTargetWindow(args, true);
            if (hwnd == IntPtr.Zero) return TextContent("No target window found.");

            if (GetForegroundWindow() != hwnd)
            {
                ForceForeground(hwnd);
                Thread.Sleep(15);
            }

            var sw = Stopwatch.StartNew();

            // Fast-path: exact AutomationId match via native UIA FindFirst (~5-15ms, skips full BFS)
            try
            {
                var fastCr = new CacheRequest();
                fastCr.TreeScope = TreeScope.Element;
                fastCr.AutomationElementMode = AutomationElementMode.None;
                fastCr.Add(AutomationElement.NameProperty);
                fastCr.Add(AutomationElement.ControlTypeProperty);
                fastCr.Add(AutomationElement.BoundingRectangleProperty);
                fastCr.Add(AutomationElement.IsOffscreenProperty);

                using (fastCr.Activate())
                {
                    var fastRoot = AutomationElement.FromHandle(hwnd);
                    if (fastRoot != null)
                    {
                        var found = fastRoot.FindFirst(TreeScope.Descendants,
                            new PropertyCondition(AutomationElement.AutomationIdProperty, nameContains));
                        if (found != null && !found.Cached.IsOffscreen)
                        {
                            var rect = found.Cached.BoundingRectangle;
                            string ct = found.Cached.ControlType != null ? found.Cached.ControlType.ProgrammaticName.Replace("ControlType.", "") : "";
                            bool typeOk = string.IsNullOrEmpty(controlType) || string.Equals(ct, controlType, StringComparison.OrdinalIgnoreCase);
                            if (typeOk && !rect.IsEmpty && rect.Width >= 2 && rect.Height >= 2)
                            {
                                int cx = (int)Math.Round(rect.Left + rect.Width / 2.0);
                                int cy = (int)Math.Round(rect.Top + rect.Height / 2.0);
                                DoMouseClick(cx, cy, button, clicks);
                                return TextContent(string.Format("Clicked UI element [{0}] \"{1}\" at ({2}, {3}) in {4}ms.", ct, (found.Cached.Name ?? "").Trim(), cx, cy, sw.ElapsedMilliseconds));
                            }
                        }
                    }
                }
            }
            catch { }

            var cr = BuildUiCacheRequest();
            using (cr.Activate())
            {
                var root = AutomationElement.FromHandle(hwnd);
                if (root == null) return TextContent("Could not attach UI Automation to window.");

                var queue = new Queue<KeyValuePair<AutomationElement, int>>();
                queue.Enqueue(new KeyValuePair<AutomationElement, int>(root, 0));

                while (queue.Count > 0 && sw.ElapsedMilliseconds < 2000)
                {
                    var pair = queue.Dequeue();
                    var el = pair.Key;
                    int depth = pair.Value;

                    try
                    {
                        if (depth > 0 && !el.Cached.IsOffscreen)
                        {
                            var rect = el.Cached.BoundingRectangle;
                            if (!rect.IsEmpty && rect.Width >= 2 && rect.Height >= 2)
                            {
                                string ct = el.Cached.ControlType != null ? el.Cached.ControlType.ProgrammaticName.Replace("ControlType.", "") : "";
                                string nm = (el.Cached.Name ?? "").Trim();
                                string aid = (el.Cached.AutomationId ?? "").Trim();

                                bool typeOk = string.IsNullOrEmpty(controlType) || string.Equals(ct, controlType, StringComparison.OrdinalIgnoreCase);
                                bool nameOk = nm.IndexOf(nameContains, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              aid.IndexOf(nameContains, StringComparison.OrdinalIgnoreCase) >= 0;

                                if (typeOk && nameOk)
                                {
                                    int cx = (int)Math.Round(rect.Left + rect.Width / 2.0);
                                    int cy = (int)Math.Round(rect.Top + rect.Height / 2.0);
                                    DoMouseClick(cx, cy, button, clicks);
                                    return TextContent(string.Format("Clicked UI element [{0}] \"{1}\" at ({2}, {3}) in {4}ms.", ct, nm, cx, cy, sw.ElapsedMilliseconds));
                                }
                            }
                        }

                        if (depth < 10)
                        {
                            AutomationElementCollection children = null;
                            try { children = el.CachedChildren; } catch { }
                            if (children == null || children.Count == 0)
                                children = el.FindAll(TreeScope.Children, Condition.TrueCondition);

                            if (children != null)
                            {
                                int limit = Math.Min(children.Count, 100);
                                for (int i = 0; i < limit && sw.ElapsedMilliseconds < 2000; i++)
                                    queue.Enqueue(new KeyValuePair<AutomationElement, int>(children[i], depth + 1));
                            }
                        }
                    }
                    catch { }
                }
            }

            return TextContent("UI element not found matching: " + nameContains);
        }

        // --- Mouse & Keyboard ---
        static void SmoothMoveCursor(int targetX, int targetY)
        {
            POINT start;
            if (!GetCursorPos(out start))
            {
                SetCursorPos(targetX, targetY);
                return;
            }

            double dx = targetX - start.X;
            double dy = targetY - start.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < 12.0)
            {
                SetCursorPos(targetX, targetY);
                return;
            }

            // Snappy, fluid cubic ease-out glide (~30-80ms) with subtle arc
            int durationMs = (int)Math.Max(30, Math.Min(80, 20 + dist * 0.05));
            int steps = Math.Max(6, durationMs / 8);

            double arcMag = Math.Min(12.0, dist * 0.03);
            double nx = -dy / dist;
            double ny = dx / dist;

            var sw = Stopwatch.StartNew();
            for (int i = 1; i <= steps; i++)
            {
                double t = (double)i / steps;
                double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
                double arc = Math.Sin(t * Math.PI) * arcMag;
                int cx = (int)Math.Round(start.X + dx * ease + nx * arc);
                int cy = (int)Math.Round(start.Y + dy * ease + ny * arc);
                SetCursorPos(cx, cy);

                int targetElapsed = (int)Math.Round(durationMs * t);
                int sleepMs = targetElapsed - (int)sw.ElapsedMilliseconds;
                if (sleepMs > 0) Thread.Sleep(sleepMs);
            }
            SetCursorPos(targetX, targetY);
        }

        static List<object> DoMouseClick(int x, int y, string button, int clicks)
        {
            SplitScreenManager.AssertNotInChatPanel(x, y);
            SmoothMoveCursor(x, y);
            Thread.Sleep(5);
            uint down, up;
            GetMouseButtonFlags(button, out down, out up);
            for (int i = 0; i < Math.Max(1, clicks); i++)
            {
                mouse_event(down, 0, 0, 0, UIntPtr.Zero);
                mouse_event(up, 0, 0, 0, UIntPtr.Zero);
                if (i + 1 < clicks) Thread.Sleep(30);
            }
            return TextContent(string.Format("Clicked {0} ({1}x) at ({2}, {3}).", button, clicks, x, y));
        }

        static List<object> DoMouseDrag(int sx, int sy, int ex, int ey, string button)
        {
            SplitScreenManager.AssertNotInChatPanel(sx, sy);
            SplitScreenManager.AssertNotInChatPanel(ex, ey);
            uint down, up;
            GetMouseButtonFlags(button, out down, out up);
            SmoothMoveCursor(sx, sy);
            Thread.Sleep(10);
            mouse_event(down, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(15);
            SmoothMoveCursor(ex, ey);
            Thread.Sleep(10);
            mouse_event(up, 0, 0, 0, UIntPtr.Zero);
            return TextContent(string.Format("Dragged {0} from ({1}, {2}) to ({3}, {4}).", button, sx, sy, ex, ey));
        }

        static List<object> DoMouseScroll(int x, int y, int delta)
        {
            SplitScreenManager.AssertNotInChatPanel(x, y);
            SmoothMoveCursor(x, y);
            Thread.Sleep(5);
            mouse_event(MOUSEEVENTF_WHEEL, 0, 0, delta * 120, UIntPtr.Zero);
            return TextContent(string.Format("Scrolled {0} notches at ({1}, {2}).", delta, x, y));
        }

        static void GetMouseButtonFlags(string button, out uint down, out uint up)
        {
            switch ((button ?? "left").ToLowerInvariant())
            {
                case "right": down = MOUSEEVENTF_RIGHTDOWN; up = MOUSEEVENTF_RIGHTUP; break;
                case "middle": down = MOUSEEVENTF_MIDDLEDOWN; up = MOUSEEVENTF_MIDDLEUP; break;
                default: down = MOUSEEVENTF_LEFTDOWN; up = MOUSEEVENTF_LEFTUP; break;
            }
        }

        static List<object> DoTypeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return TextContent("Empty text, nothing typed.");
            var inputs = new List<INPUT>(text.Length * 2);
            foreach (char c in text)
            {
                inputs.Add(new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE } } });
                inputs.Add(new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP } } });
            }
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
            return TextContent("Typed " + text.Length + " characters.");
        }

        static List<object> DoPasteText(string text)
        {
            SetClipboardText(text ?? "");
            Thread.Sleep(20);
            DoPressKey(new string[] { "ctrl", "v" });
            return TextContent("Pasted " + (text ?? "").Length + " characters.");
        }

        // Main() is [STAThread] — direct clipboard access with retry avoids OS thread spawn overhead
        static string GetClipboardText()
        {
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    return Clipboard.ContainsText() ? Clipboard.GetText() : "";
                }
                catch
                {
                    if (i == 2) throw;
                    Thread.Sleep(15);
                }
            }
            return "";
        }

        static void SetClipboardText(string text)
        {
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    if (string.IsNullOrEmpty(text)) Clipboard.Clear();
                    else Clipboard.SetText(text);
                    return;
                }
                catch
                {
                    if (i == 2) throw;
                    Thread.Sleep(15);
                }
            }
        }

        static List<object> DoPressKey(IEnumerable keysObj)
        {
            if (keysObj == null) throw new ArgumentException("keys is required");
            var vks = new List<ushort>();
            var names = new List<string>();
            foreach (var item in keysObj)
            {
                string k = (item ?? "").ToString().Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(k)) continue;
                vks.Add(MapVirtualKey(k));
                names.Add(k);
            }
            if (vks.Count == 0) throw new ArgumentException("No valid keys specified");

            var inputs = new List<INPUT>(vks.Count * 2);
            foreach (ushort vk in vks)
                inputs.Add(new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = vk } } });
            for (int i = vks.Count - 1; i >= 0; i--)
                inputs.Add(new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = vks[i], dwFlags = KEYEVENTF_KEYUP } } });

            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
            return TextContent("Pressed: " + string.Join("+", names.ToArray()));
        }

        static ushort MapVirtualKey(string key)
        {
            switch (key)
            {
                case "ctrl": case "control": return 0x11;
                case "alt": return 0x12;
                case "shift": return 0x10;
                case "win": case "lwin": case "meta": return 0x5B;
                case "enter": case "return": return 0x0D;
                case "tab": return 0x09;
                case "esc": case "escape": return 0x1B;
                case "space": return 0x20;
                case "backspace": return 0x08;
                case "delete": case "del": return 0x2E;
                case "insert": return 0x2D;
                case "home": return 0x24;
                case "end": return 0x23;
                case "pageup": return 0x21;
                case "pagedown": return 0x22;
                case "left": return 0x25;
                case "up": return 0x26;
                case "right": return 0x27;
                case "down": return 0x28;
                case "printscreen": return 0x2C;
                case "capslock": return 0x14;
                case "numlock": return 0x90;
                case "apps": case "menu": return 0x5D;
                case "mute": case "volume_mute": return 0xAD;
                case "volume_down": return 0xAE;
                case "volume_up": return 0xAF;
                case "media_next": return 0xB0;
                case "media_prev": return 0xB1;
                case "media_stop": return 0xB2;
                case "media_play_pause": return 0xB3;
            }
            if (key.Length == 1)
            {
                char c = char.ToUpperInvariant(key[0]);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                    return (ushort)c;
            }
            if (key.StartsWith("f"))
            {
                int fn;
                if (int.TryParse(key.Substring(1), out fn) && fn >= 1 && fn <= 24)
                    return (ushort)(0x6F + fn);
            }
            throw new ArgumentException("Unknown key: " + key);
        }

        // --- Fast Window Management (PID cache + cloaked/zero-size filtering) ---
        static string GetProcessNameFast(uint pid, Dictionary<uint, string> cache)
        {
            string cached;
            if (cache.TryGetValue(pid, out cached)) return cached;
            string name = "";
            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc != IntPtr.Zero)
            {
                try
                {
                    var sb = new StringBuilder(260);
                    int cap = sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref cap))
                        name = Path.GetFileNameWithoutExtension(sb.ToString());
                }
                finally
                {
                    CloseHandle(hProc);
                }
            }
            cache[pid] = name;
            return name;
        }

        static bool IsWindowCloaked(IntPtr hWnd)
        {
            int cloaked = 0;
            try
            {
                if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int))) == 0)
                    return cloaked != 0;
            }
            catch { }
            return false;
        }

        static List<WindowInfo> EnumerateVisibleWindows()
        {
            var list = new List<WindowInfo>();
            var pidCache = new Dictionary<uint, string>();
            var classBuf = new StringBuilder(128);

            EnumWindows((hWnd, lParam) =>
            {
                if (!IsWindowVisible(hWnd)) return true;
                int len = GetWindowTextLength(hWnd);
                if (len <= 0) return true;
                if (IsWindowCloaked(hWnd)) return true;

                RECT r;
                GetWindowRect(hWnd, out r);
                bool minimized = IsIconic(hWnd);
                if (!minimized && (r.Right - r.Left <= 0 || r.Bottom - r.Top <= 0)) return true;

                var title = new StringBuilder(len + 1);
                GetWindowText(hWnd, title, title.Capacity);

                classBuf.Length = 0;
                GetClassName(hWnd, classBuf, classBuf.Capacity);

                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                string procName = GetProcessNameFast(pid, pidCache);

                string state = minimized ? "minimized" : (IsZoomed(hWnd) ? "maximized" : "normal");
                list.Add(new WindowInfo
                {
                    Handle = hWnd,
                    Title = title.ToString(),
                    ClassName = classBuf.ToString(),
                    ProcessName = procName,
                    Rect = r,
                    State = state
                });
                return true;
            }, IntPtr.Zero);
            return list;
        }

        static List<object> DoListWindows()
        {
            var wins = EnumerateVisibleWindows();
            if (wins.Count == 0) return TextContent("No visible windows found.");
            var sb = new StringBuilder();
            foreach (var w in wins)
            {
                sb.AppendFormat("[{0}] ({1}, {2}) {3} | rect=({4},{5} {6}x{7})\n",
                    w.Handle, w.ProcessName, w.State, w.Title,
                    w.Rect.Left, w.Rect.Top, w.Rect.Right - w.Rect.Left, w.Rect.Bottom - w.Rect.Top);
            }
            return TextContent(sb.ToString().TrimEnd());
        }

        static void ForceForeground(IntPtr hWnd)
        {
            if (IsIconic(hWnd)) ShowWindow(hWnd, SW_RESTORE);
            IntPtr fg = GetForegroundWindow();
            if (fg == hWnd) return;
            uint pid;
            uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out pid) : 0;
            uint curThread = GetCurrentThreadId();
            bool attached = false;
            if (fgThread != 0 && fgThread != curThread)
                attached = AttachThreadInput(curThread, fgThread, true);
            try
            {
                BringWindowToTop(hWnd);
                SetForegroundWindow(hWnd);
            }
            finally
            {
                if (attached) AttachThreadInput(curThread, fgThread, false);
            }
        }

        static List<object> DoFocusWindow(Dictionary<string, object> args)
        {
            IntPtr hwnd = ResolveTargetWindow(args, false);
            if (hwnd == IntPtr.Zero) return TextContent("No matching window found.");
            ForceForeground(hwnd);
            SplitScreenManager.FitWindowToWorkspace(hwnd, false);
            int len = GetWindowTextLength(hwnd);
            var sb = new StringBuilder(len + 1);
            GetWindowText(hwnd, sb, sb.Capacity);
            return TextContent("Focused window: " + sb.ToString());
        }

        static List<object> DoWindowAction(Dictionary<string, object> args)
        {
            string act = GetStr(args, "op", "").ToLowerInvariant();
            if (string.IsNullOrEmpty(act)) act = GetStr(args, "window_cmd", "").ToLowerInvariant();
            if (string.IsNullOrEmpty(act)) act = GetStr(args, "action_type", "").ToLowerInvariant();
            if (string.IsNullOrEmpty(act)) act = GetStr(args, "command", "").ToLowerInvariant();
            if (string.IsNullOrEmpty(act)) act = GetStr(args, "action", "").ToLowerInvariant();

            IntPtr hwnd = ResolveTargetWindow(args, true);
            if (hwnd == IntPtr.Zero) return TextContent("No matching window found.");

            switch (act)
            {
                case "maximize":
                    if (SplitScreenManager.IsActive && hwnd != SplitScreenManager.AntigravityHwnd)
                    {
                        SplitScreenManager.FitWindowToWorkspace(hwnd, true);
                        var wr = SplitScreenManager.WorkRect;
                        return TextContent(string.Format("Fitted window {0} to split-screen workspace ({1},{2} {3}x{4}).", hwnd, wr.X, wr.Y, wr.Width, wr.Height));
                    }
                    ShowWindow(hwnd, SW_MAXIMIZE);
                    return TextContent("Maximized window " + hwnd);
                case "minimize":
                    ShowWindow(hwnd, SW_MINIMIZE);
                    return TextContent("Minimized window " + hwnd);
                case "restore":
                    ShowWindow(hwnd, SW_RESTORE);
                    return TextContent("Restored window " + hwnd);
                case "close":
                    PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    int waitMs = Math.Max(0, Math.Min(3000, GetInt(args, "wait_ms", 250)));
                    var sw = Stopwatch.StartNew();
                    while (sw.ElapsedMilliseconds < waitMs)
                    {
                        if (!IsWindow(hwnd) || !IsWindowVisible(hwnd))
                            return TextContent(string.Format("Closed window {0} ({1}ms).", hwnd, sw.ElapsedMilliseconds));
                        Thread.Sleep(25);
                    }
                    if (!IsWindow(hwnd) || !IsWindowVisible(hwnd))
                        return TextContent("Closed window " + hwnd);
                    return TextContent("Close signal sent to window " + hwnd + ", but window is still open (may have a save/confirm dialog).");
                case "move_resize":
                    int x = GetInt(args, "x", 0);
                    int y = GetInt(args, "y", 0);
                    int w = GetInt(args, "width", 1000);
                    int h = GetInt(args, "height", 750);
                    if (IsIconic(hwnd) || IsZoomed(hwnd)) ShowWindow(hwnd, SW_RESTORE);
                    MoveWindow(hwnd, x, y, w, h, true);
                    return TextContent(string.Format("Moved/resized window {0} to ({1},{2} {3}x{4}).", hwnd, x, y, w, h));
                default:
                    throw new ArgumentException("Unknown window_action op: " + act);
            }
        }

        static List<object> DoWaitForWindow(Dictionary<string, object> args)
        {
            int timeoutMs = Math.Max(100, Math.Min(30000, GetInt(args, "timeout_ms", 5000)));
            bool excludeConsole = GetBool(args, "exclude_console", true);
            int minW = GetInt(args, "min_width", 100);
            int minH = GetInt(args, "min_height", 60);

            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                IntPtr hwnd = ResolveTargetWindow(args, false, excludeConsole, minW, minH);
                if (hwnd != IntPtr.Zero)
                {
                    SplitScreenManager.FitWindowToWorkspace(hwnd, false);
                    int len = GetWindowTextLength(hwnd);
                    var sb = new StringBuilder(len + 1);
                    GetWindowText(hwnd, sb, sb.Capacity);
                    return TextContent(string.Format("Window ready in {0}ms: [{1}] {2}", sw.ElapsedMilliseconds, hwnd, sb));
                }
                Thread.Sleep(20);
            }
            return TextContent("Timed out waiting for window after " + timeoutMs + "ms.");
        }

        // --- Helpers ---
        static int GetInt(Dictionary<string, object> d, string k, int def)
        {
            if (!d.ContainsKey(k) || d[k] == null) return def;
            return Convert.ToInt32(d[k]);
        }

        static long GetLong(Dictionary<string, object> d, string k, long def)
        {
            if (!d.ContainsKey(k) || d[k] == null) return def;
            return Convert.ToInt64(d[k]);
        }

        static bool GetBool(Dictionary<string, object> d, string k, bool def)
        {
            if (!d.ContainsKey(k) || d[k] == null) return def;
            return Convert.ToBoolean(d[k]);
        }

        static string GetStr(Dictionary<string, object> d, string k, string def)
        {
            if (!d.ContainsKey(k) || d[k] == null) return def;
            return d[k].ToString();
        }

        static List<object> TextContent(string text)
        {
            return new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", text } } };
        }

        static Dictionary<string, object> ToolResult(List<object> content, bool isError)
        {
            return new Dictionary<string, object> { { "content", content }, { "isError", isError } };
        }

        static void SendResult(object id, object result)
        {
            WriteJson(new Dictionary<string, object> { { "jsonrpc", "2.0" }, { "id", id }, { "result", result } });
        }

        static void SendError(object id, int code, string message)
        {
            WriteJson(new Dictionary<string, object>
            {
                { "jsonrpc", "2.0" },
                { "id", id },
                { "error", new Dictionary<string, object> { { "code", code }, { "message", message } } }
            });
        }

        static void WriteJson(object obj)
        {
            Console.WriteLine(Json.Serialize(obj));
            Console.Out.Flush();
        }

        static bool IsMouseControlTool(string name)
        {
            switch (name)
            {
                case "mouse_click":
                case "click":
                case "mouse_move":
                case "move":
                case "mouse_drag":
                case "drag":
                case "mouse_scroll":
                case "scroll":
                case "click_element":
                case "batch_actions":
                    return true;
                default:
                    return false;
            }
        }

        static class GeminiCursor
        {
            static string ResolveAssetPath()
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidates = new string[]
                {
                    Path.Combine(baseDir, "gemini_cursor.png"),
                    Path.Combine(baseDir, "overlay", "gemini_cursor.png"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "antigravity", "scratch", "antigravity-overlay", "gemini_cursor.png")
                };
                foreach (string c in candidates)
                    if (File.Exists(c)) return c;
                return candidates[0];
            }
            static readonly string AssetPath = ResolveAssetPath();
            static readonly uint[] CursorIds = new uint[]
            {
                OCR_NORMAL, OCR_IBEAM, OCR_CROSS, OCR_HAND, OCR_APPSTARTING
            };
            static IntPtr _master = IntPtr.Zero;
            static bool _loaded = false;
            static int _depth = 0;

            static void EnsureLoaded()
            {
                if (_loaded) return;
                _loaded = true;
                if (!File.Exists(AssetPath)) return;

                const int size = 40;
                const int pad = 3;
                const int drawSize = size - pad * 2;
                try
                {
                    using (var src = new Bitmap(AssetPath))
                    using (var canvas = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                    using (var g = Graphics.FromImage(canvas))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                        using (var haloPath = new GraphicsPath())
                        {
                            haloPath.AddEllipse(4, 4, size - 8, size - 8);
                            using (var pgb = new PathGradientBrush(haloPath))
                            {
                                pgb.CenterColor = Color.FromArgb(95, 59, 130, 246);
                                pgb.SurroundColors = new Color[] { Color.FromArgb(0, 59, 130, 246) };
                                g.FillPath(pgb, haloPath);
                            }
                        }

                        g.DrawImage(src, pad, pad, drawSize, drawSize);

                        IntPtr hColor = canvas.GetHbitmap();
                        IntPtr hMask = CreateBitmap(size, size, 1, 1, IntPtr.Zero);
                        try
                        {
                            var ii = new ICONINFO
                            {
                                fIcon = false,
                                xHotspot = size / 2,
                                yHotspot = size / 2,
                                hbmColor = hColor,
                                hbmMask = hMask
                            };
                            _master = CreateIconIndirect(ref ii);
                        }
                        finally
                        {
                            if (hColor != IntPtr.Zero) DeleteObject(hColor);
                            if (hMask != IntPtr.Zero) DeleteObject(hMask);
                        }
                    }
                }
                catch { }
            }

            public static void Push()
            {
                _depth++;
                if (_depth > 1) return;
                EnsureLoaded();
                if (_master == IntPtr.Zero) return;
                foreach (uint id in CursorIds)
                {
                    IntPtr copy = CopyIcon(_master);
                    if (copy != IntPtr.Zero)
                    {
                        if (!SetSystemCursor(copy, id))
                            DestroyIcon(copy);
                    }
                }
            }

            public static void Pop()
            {
                if (_depth <= 0) return;
                _depth--;
                if (_depth == 0)
                {
                    Restore();
                }
            }

            public static void Restore()
            {
                _depth = 0;
                try
                {
                    // fWinIni=0 restores live cursor table in <2ms without synchronous WM_SETTINGCHANGE broadcast stall
                    SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                }
                catch { }
            }
        }

        static class SplitScreenManager
        {
            struct SavedWinState
            {
                public RECT Rect;
                public bool WasMaximized;
            }

            static readonly object _sync = new object();
            static readonly string StateFilePath = Path.Combine(Path.GetTempPath(), "windows_computer_use_workarea.json");

            public static bool Enabled = true;
            public static int ChatWidthPercent = 28;
            public static string ChatSide = "right"; // "right" or "left"
            public static bool KeepChatOnTop = true;
            public static int IdleTimeoutSeconds = 45;

            public static bool IsActive { get; private set; }
            public static IntPtr AntigravityHwnd { get; private set; }
            public static Rectangle WorkRect { get; private set; }
            public static Rectangle ChatRect { get; private set; }

            static bool _hasSavedAntigravity = false;
            static SavedWinState _savedAntigravity;
            static bool _hasSavedSystemWorkArea = false;
            static RECT _savedSystemWorkArea;
            static readonly Dictionary<IntPtr, SavedWinState> _savedApps = new Dictionary<IntPtr, SavedWinState>();

            static bool IsWorkAreaSuspiciouslyNarrow(RECT wa)
            {
                int screenW = GetSystemMetrics(SM_CXSCREEN);
                if (screenW <= 0) return false;
                int waW = wa.Right - wa.Left;
                return waW > 0 && waW < screenW - 120;
            }

            static void ResetSystemWorkAreaToFullScreen()
            {
                int screenW = GetSystemMetrics(SM_CXSCREEN);
                int screenH = GetSystemMetrics(SM_CYSCREEN);
                if (screenW <= 200 || screenH <= 200) return;
                RECT full = new RECT { Left = 0, Top = 0, Right = screenW, Bottom = screenH };
                // Passing full primary screen rect with SPIF_SENDCHANGE lets Windows Explorer preserve the taskbar height automatically
                SystemParametersInfo(SPI_SETWORKAREA, 0, ref full, SPIF_SENDCHANGE);
            }

            static void SaveStateFile(RECT orig)
            {
                try
                {
                    var d = new Dictionary<string, object>
                    {
                        { "pid", Process.GetCurrentProcess().Id },
                        { "active", true },
                        { "left", orig.Left },
                        { "top", orig.Top },
                        { "right", orig.Right },
                        { "bottom", orig.Bottom }
                    };
                    File.WriteAllText(StateFilePath, Json.Serialize(d), new UTF8Encoding(false));
                }
                catch { }
            }

            static void ClearStateFile()
            {
                try
                {
                    if (File.Exists(StateFilePath)) File.Delete(StateFilePath);
                }
                catch { }
            }

            public static void RecoverStaleWorkAreaOnStartup()
            {
                lock (_sync)
                {
                    bool recovered = false;
                    if (File.Exists(StateFilePath))
                    {
                        try
                        {
                            string raw = File.ReadAllText(StateFilePath, new UTF8Encoding(false));
                            var d = Json.Deserialize<Dictionary<string, object>>(raw);
                            if (d != null && d.ContainsKey("active") && Convert.ToBoolean(d["active"]))
                            {
                                int ownerPid = d.ContainsKey("pid") && d["pid"] != null ? Convert.ToInt32(d["pid"]) : 0;
                                bool ownerAlive = false;
                                if (ownerPid > 0 && ownerPid != Process.GetCurrentProcess().Id)
                                {
                                    try
                                    {
                                        var p = Process.GetProcessById(ownerPid);
                                        ownerAlive = !p.HasExited && p.ProcessName.IndexOf("WindowsComputerUseMcp", StringComparison.OrdinalIgnoreCase) >= 0;
                                    }
                                    catch { ownerAlive = false; }
                                }
                                if (!ownerAlive)
                                {
                                    RECT orig = new RECT
                                    {
                                        Left = GetInt(d, "left", 0),
                                        Top = GetInt(d, "top", 0),
                                        Right = GetInt(d, "right", 0),
                                        Bottom = GetInt(d, "bottom", 0)
                                    };
                                    if (orig.Right > orig.Left + 200 && orig.Bottom > orig.Top + 200 && !IsWorkAreaSuspiciouslyNarrow(orig))
                                    {
                                        SystemParametersInfo(SPI_SETWORKAREA, 0, ref orig, SPIF_SENDCHANGE);
                                    }
                                    else
                                    {
                                        ResetSystemWorkAreaToFullScreen();
                                    }
                                    ClearStateFile();
                                    recovered = true;
                                }
                            }
                        }
                        catch
                        {
                            ClearStateFile();
                        }
                    }

                    if (!recovered)
                    {
                        RECT cur = new RECT();
                        if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref cur, 0) && IsWorkAreaSuspiciouslyNarrow(cur))
                        {
                            ResetSystemWorkAreaToFullScreen();
                        }
                    }
                }
            }

            static Rectangle GetBaseWorkingArea()
            {
                if (_hasSavedSystemWorkArea)
                {
                    return new Rectangle(
                        _savedSystemWorkArea.Left,
                        _savedSystemWorkArea.Top,
                        _savedSystemWorkArea.Right - _savedSystemWorkArea.Left,
                        _savedSystemWorkArea.Bottom - _savedSystemWorkArea.Top);
                }
                RECT waRect = new RECT();
                if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref waRect, 0) &&
                    waRect.Right > waRect.Left + 200 && waRect.Bottom > waRect.Top + 200)
                {
                    // Guard against an already-shrunk work area from a previous crash
                    if (IsWorkAreaSuspiciouslyNarrow(waRect))
                    {
                        ResetSystemWorkAreaToFullScreen();
                        SystemParametersInfo(SPI_GETWORKAREA, 0, ref waRect, 0);
                    }
                    return new Rectangle(waRect.Left, waRect.Top, waRect.Right - waRect.Left, waRect.Bottom - waRect.Top);
                }
                return Screen.PrimaryScreen.WorkingArea;
            }

            static void ApplySystemWorkArea(Rectangle wr)
            {
                if (!_hasSavedSystemWorkArea)
                {
                    RECT orig = new RECT();
                    if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref orig, 0) &&
                        orig.Right > orig.Left + 200 && orig.Bottom > orig.Top + 200)
                    {
                        if (IsWorkAreaSuspiciouslyNarrow(orig))
                        {
                            ResetSystemWorkAreaToFullScreen();
                            SystemParametersInfo(SPI_GETWORKAREA, 0, ref orig, 0);
                        }
                        _savedSystemWorkArea = orig;
                        _hasSavedSystemWorkArea = true;
                        SaveStateFile(orig);
                    }
                }
                if (_hasSavedSystemWorkArea)
                {
                    RECT newWa = new RECT
                    {
                        Left = wr.Left,
                        Top = wr.Top,
                        Right = wr.Right,
                        Bottom = wr.Bottom
                    };
                    // fWinIni = 0 updates kernel rcWork immediately for all new/maximized apps without shuffling desktop icons
                    SystemParametersInfo(SPI_SETWORKAREA, 0, ref newWa, 0);
                }
            }

            static void RestoreSystemWorkArea()
            {
                if (_hasSavedSystemWorkArea)
                {
                    RECT orig = _savedSystemWorkArea;
                    if (IsWorkAreaSuspiciouslyNarrow(orig))
                    {
                        ResetSystemWorkAreaToFullScreen();
                    }
                    else
                    {
                        SystemParametersInfo(SPI_SETWORKAREA, 0, ref orig, SPIF_SENDCHANGE);
                    }
                    _hasSavedSystemWorkArea = false;
                }
                else
                {
                    RECT cur = new RECT();
                    if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref cur, 0) && IsWorkAreaSuspiciouslyNarrow(cur))
                    {
                        ResetSystemWorkAreaToFullScreen();
                    }
                }
                ClearStateFile();
            }

            static void GetDwmBorderPadding(IntPtr hwnd, out int padL, out int padT, out int padR, out int padB)
            {
                padL = padT = padR = padB = 0;
                RECT raw, vis;
                if (GetWindowRect(hwnd, out raw) &&
                    DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out vis, Marshal.SizeOf(typeof(RECT))) == 0)
                {
                    int l = vis.Left - raw.Left;
                    int t = vis.Top - raw.Top;
                    int r = raw.Right - vis.Right;
                    int b = raw.Bottom - vis.Bottom;
                    if (l >= 0 && l <= 24) padL = l;
                    if (t >= 0 && t <= 24) padT = t;
                    if (r >= 0 && r <= 24) padR = r;
                    if (b >= 0 && b <= 24) padB = b;
                }
            }

            static RECT GetVisibleRect(IntPtr hwnd, RECT fallbackRaw)
            {
                RECT vis;
                if (DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out vis, Marshal.SizeOf(typeof(RECT))) == 0 &&
                    vis.Right > vis.Left && vis.Bottom > vis.Top)
                {
                    return vis;
                }
                return fallbackRaw;
            }

            static void MoveWindowFlush(IntPtr hwnd, Rectangle target, bool applyZOrder, IntPtr zOrder)
            {
                int padL, padT, padR, padB;
                GetDwmBorderPadding(hwnd, out padL, out padT, out padR, out padB);
                int x = target.X - padL;
                int y = target.Y - padT;
                int w = target.Width + padL + padR;
                int h = target.Height + padT + padB;
                MoveWindow(hwnd, x, y, w, h, true);
                if (applyZOrder)
                {
                    SetWindowPos(hwnd, zOrder, x, y, w, h, SWP_NOACTIVATE | SWP_SHOWWINDOW);
                }
            }

            static void ComputeRects()
            {
                Rectangle wa = GetBaseWorkingArea();
                int pct = Math.Max(15, Math.Min(55, ChatWidthPercent));
                int chatW = (int)Math.Round(wa.Width * (pct / 100.0));
                chatW = Math.Max(320, Math.Min(wa.Width - 400, chatW));
                int workW = wa.Width - chatW;

                if (string.Equals(ChatSide, "left", StringComparison.OrdinalIgnoreCase))
                {
                    ChatRect = new Rectangle(wa.X, wa.Y, chatW, wa.Height);
                    WorkRect = new Rectangle(wa.X + chatW, wa.Y, workW, wa.Height);
                }
                else
                {
                    WorkRect = new Rectangle(wa.X, wa.Y, workW, wa.Height);
                    ChatRect = new Rectangle(wa.X + workW, wa.Y, chatW, wa.Height);
                }
            }

            static IntPtr FindAntigravityWindow()
            {
                var wins = EnumerateVisibleWindows();
                IntPtr best = IntPtr.Zero;
                long bestArea = -1;

                // Pass 1: Match by process name 'Antigravity'
                foreach (var w in wins)
                {
                    bool procMatch = string.Equals(w.ProcessName, "Antigravity", StringComparison.OrdinalIgnoreCase)
                                  || (!string.IsNullOrEmpty(w.ProcessName) && w.ProcessName.IndexOf("antigravity", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!procMatch) continue;
                    int width = w.Rect.Right - w.Rect.Left;
                    int height = w.Rect.Bottom - w.Rect.Top;
                    if (w.State != "minimized" && (width < 200 || height < 200)) continue;
                    long area = w.State == "minimized" ? 1 : (long)width * height;
                    if (area > bestArea)
                    {
                        bestArea = area;
                        best = w.Handle;
                    }
                }
                if (best != IntPtr.Zero) return best;

                // Pass 2: Fallback by window title containing 'Antigravity'
                foreach (var w in wins)
                {
                    if (string.IsNullOrEmpty(w.Title) || w.Title.IndexOf("antigravity", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    int width = w.Rect.Right - w.Rect.Left;
                    int height = w.Rect.Bottom - w.Rect.Top;
                    if (w.State != "minimized" && (width < 200 || height < 200)) continue;
                    long area = w.State == "minimized" ? 1 : (long)width * height;
                    if (area > bestArea)
                    {
                        bestArea = area;
                        best = w.Handle;
                    }
                }
                return best;
            }

            static void DockAntigravityWindow(IntPtr hwnd)
            {
                if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
                if (IsIconic(hwnd) || IsZoomed(hwnd))
                    ShowWindow(hwnd, SW_RESTORE);

                IntPtr zOrder = KeepChatOnTop ? HWND_TOPMOST : HWND_NOTOPMOST;
                MoveWindowFlush(hwnd, ChatRect, true, zOrder);

                // Respect Antigravity's enforced minimum VISIBLE window width (WM_GETMINMAXINFO) so it sits flush with zero clipping
                RECT raw;
                if (GetWindowRect(hwnd, out raw))
                {
                    RECT vis = GetVisibleRect(hwnd, raw);
                    int actualVisW = vis.Right - vis.Left;
                    if (actualVisW > ChatRect.Width)
                    {
                        Rectangle wa = GetBaseWorkingArea();
                        int clampedChatW = Math.Min(wa.Width - 400, actualVisW);
                        if (string.Equals(ChatSide, "left", StringComparison.OrdinalIgnoreCase))
                        {
                            ChatRect = new Rectangle(wa.X, wa.Y, clampedChatW, wa.Height);
                            WorkRect = new Rectangle(wa.X + clampedChatW, wa.Y, wa.Width - clampedChatW, wa.Height);
                        }
                        else
                        {
                            int newWorkW = Math.Max(400, wa.Width - clampedChatW);
                            WorkRect = new Rectangle(wa.X, wa.Y, newWorkW, wa.Height);
                            ChatRect = new Rectangle(wa.X + newWorkW, wa.Y, wa.Width - newWorkW, wa.Height);
                        }
                        MoveWindowFlush(hwnd, ChatRect, true, zOrder);
                    }
                }

                // Make Windows natively treat WorkRect as the desktop monitor area for all launched/maximized apps!
                ApplySystemWorkArea(WorkRect);
            }

            public static void EnsureActive()
            {
                lock (_sync)
                {
                    if (!Enabled) return;

                    if (IsActive && AntigravityHwnd != IntPtr.Zero && IsWindow(AntigravityHwnd))
                    {
                        // Keep Antigravity pinned flush to ChatRect if Electron ever self-clamped on focus
                        RECT curRaw;
                        if (GetWindowRect(AntigravityHwnd, out curRaw))
                        {
                            RECT curVis = GetVisibleRect(AntigravityHwnd, curRaw);
                            if (Math.Abs(curVis.Left - ChatRect.X) > 20 || Math.Abs(curVis.Top - ChatRect.Y) > 20)
                            {
                                IntPtr zOrder = KeepChatOnTop ? HWND_TOPMOST : HWND_NOTOPMOST;
                                MoveWindowFlush(AntigravityHwnd, ChatRect, true, zOrder);
                            }
                        }
                        return;
                    }

                    ComputeRects();

                    IntPtr agHwnd = FindAntigravityWindow();
                    if (agHwnd == IntPtr.Zero)
                    {
                        IsActive = false;
                        return;
                    }

                    AntigravityHwnd = agHwnd;
                    if (!_hasSavedAntigravity)
                    {
                        RECT orig;
                        GetWindowRect(agHwnd, out orig);
                        _savedAntigravity = new SavedWinState
                        {
                            Rect = orig,
                            WasMaximized = IsZoomed(agHwnd)
                        };
                        _hasSavedAntigravity = true;
                    }

                    DockAntigravityWindow(agHwnd);
                    IsActive = true;

                    // Also fit the currently active foreground window (if it's not Antigravity) into the workspace
                    IntPtr fg = GetForegroundWindow();
                    if (fg != IntPtr.Zero && fg != agHwnd)
                    {
                        FitWindowToWorkspaceInternal(fg, false);
                    }
                }
            }

            public static void FitWindowToWorkspace(IntPtr hwnd, bool force)
            {
                lock (_sync)
                {
                    FitWindowToWorkspaceInternal(hwnd, force);
                }
            }

            static void FitWindowToWorkspaceInternal(IntPtr hwnd, bool force)
            {
                if (!IsActive || hwnd == IntPtr.Zero || hwnd == AntigravityHwnd || !IsWindow(hwnd)) return;

                // Never stretch transient owned popups (e.g. Chrome Translate bubble); fit their owner window instead
                IntPtr owner = GetWindow(hwnd, GW_OWNER);
                if (owner != IntPtr.Zero && owner != hwnd)
                {
                    FitWindowToWorkspaceInternal(owner, force);
                    return;
                }

                // Skip non-resizable dialogs / tool windows
                int style = GetWindowLong(hwnd, GWL_STYLE);
                int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                if ((exStyle & WS_EX_TOOLWINDOW) != 0 || (style & WS_THICKFRAME) == 0)
                    return;

                var classBuf = new StringBuilder(64);
                GetClassName(hwnd, classBuf, classBuf.Capacity);
                string cls = classBuf.ToString();
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                    return;

                bool zoomed = IsZoomed(hwnd);
                RECT r;
                if (!GetWindowRect(hwnd, out r)) return;
                RECT vis = GetVisibleRect(hwnd, r);

                bool overlapsChat = false;
                if (string.Equals(ChatSide, "left", StringComparison.OrdinalIgnoreCase))
                    overlapsChat = vis.Left < WorkRect.Left - 4;
                else
                    overlapsChat = vis.Right > WorkRect.Right + 4;

                if (!force && !overlapsChat) return;

                if (!_savedApps.ContainsKey(hwnd))
                {
                    _savedApps[hwnd] = new SavedWinState
                    {
                        Rect = r,
                        WasMaximized = zoomed
                    };
                }

                if (zoomed)
                {
                    // Re-maximize natively inside the updated SPI_SETWORKAREA so it sits 100% flush with zero borders!
                    ShowWindow(hwnd, SW_RESTORE);
                    ShowWindow(hwnd, SW_MAXIMIZE);
                }
                else
                {
                    if (IsIconic(hwnd))
                        ShowWindow(hwnd, SW_RESTORE);
                    MoveWindowFlush(hwnd, WorkRect, false, IntPtr.Zero);
                }
            }

            public static void AssertNotInChatPanel(int x, int y)
            {
                if (!IsActive) return;
                if (ChatRect.Contains(x, y))
                {
                    throw new InvalidOperationException(string.Format(
                        "Target coordinate ({0}, {1}) is inside the protected Antigravity chat panel ({2},{3} {4}x{5}). Click only inside the workspace ({6},{7} {8}x{9}).",
                        x, y, ChatRect.X, ChatRect.Y, ChatRect.Width, ChatRect.Height,
                        WorkRect.X, WorkRect.Y, WorkRect.Width, WorkRect.Height));
                }
            }

            public static Dictionary<string, object> GetWorkRectPayload()
            {
                if (!IsActive) return null;
                return new Dictionary<string, object>
                {
                    { "x", WorkRect.X },
                    { "y", WorkRect.Y },
                    { "width", WorkRect.Width },
                    { "height", WorkRect.Height }
                };
            }

            public static void RestoreAll()
            {
                lock (_sync)
                {
                    // Restore original Windows work area FIRST so SW_MAXIMIZE restores to the full monitor!
                    RestoreSystemWorkArea();

                    if (AntigravityHwnd != IntPtr.Zero && IsWindow(AntigravityHwnd))
                    {
                        SetWindowPos(AntigravityHwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                        if (_hasSavedAntigravity)
                        {
                            if (IsZoomed(AntigravityHwnd)) ShowWindow(AntigravityHwnd, SW_RESTORE);
                            var r = _savedAntigravity.Rect;
                            int w = Math.Max(400, r.Right - r.Left);
                            int h = Math.Max(300, r.Bottom - r.Top);
                            MoveWindow(AntigravityHwnd, r.Left, r.Top, w, h, true);
                            if (_savedAntigravity.WasMaximized)
                                ShowWindow(AntigravityHwnd, SW_MAXIMIZE);
                        }
                    }

                    foreach (var kv in _savedApps)
                    {
                        IntPtr h = kv.Key;
                        if (!IsWindow(h)) continue;
                        var st = kv.Value;
                        if (IsZoomed(h)) ShowWindow(h, SW_RESTORE);
                        int w = Math.Max(200, st.Rect.Right - st.Rect.Left);
                        int hgt = Math.Max(150, st.Rect.Bottom - st.Rect.Top);
                        MoveWindow(h, st.Rect.Left, st.Rect.Top, w, hgt, true);
                        if (st.WasMaximized)
                            ShowWindow(h, SW_MAXIMIZE);
                    }

                    _savedApps.Clear();
                    _hasSavedAntigravity = false;
                    IsActive = false;
                    AntigravityHwnd = IntPtr.Zero;
                }
            }

            public static string Configure(Dictionary<string, object> args)
            {
                lock (_sync)
                {
                    if (args.ContainsKey("enabled") && args["enabled"] != null)
                        Enabled = Convert.ToBoolean(args["enabled"]);
                    if (args.ContainsKey("chat_width_percent") && args["chat_width_percent"] != null)
                        ChatWidthPercent = Math.Max(15, Math.Min(55, Convert.ToInt32(args["chat_width_percent"])));
                    if (args.ContainsKey("side") && args["side"] != null)
                    {
                        string s = args["side"].ToString().ToLowerInvariant();
                        if (s == "left" || s == "right") ChatSide = s;
                    }
                    if (args.ContainsKey("always_on_top") && args["always_on_top"] != null)
                        KeepChatOnTop = Convert.ToBoolean(args["always_on_top"]);
                    if (args.ContainsKey("idle_timeout_sec") && args["idle_timeout_sec"] != null)
                    {
                        int v = Convert.ToInt32(args["idle_timeout_sec"]);
                        IdleTimeoutSeconds = v <= 0 ? 0 : Math.Max(5, Math.Min(600, v));
                    }

                    if (!Enabled)
                    {
                        RestoreAll();
                        OverlayClient.SetControlSync(false, "", clearWorkRect: true);
                        OverlayClient.ShutdownIfIdle();
                        return "Split-screen mode disabled and windows/work-area restored.";
                    }

                    ComputeRects();
                    if (IsActive && AntigravityHwnd != IntPtr.Zero && IsWindow(AntigravityHwnd))
                    {
                        DockAntigravityWindow(AntigravityHwnd);
                        OverlayClient.SetControlAndCheckStop("Kontrol Ediyor", GetWorkRectPayload());
                    }

                    return string.Format("Split-screen configured: enabled={0}, side={1}, chat_width={2}%, always_on_top={3}, idle_timeout_sec={4}, WorkRect=({5},{6} {7}x{8}), ChatRect=({9},{10} {11}x{12}).",
                        Enabled, ChatSide, ChatWidthPercent, KeepChatOnTop, IdleTimeoutSeconds,
                        WorkRect.X, WorkRect.Y, WorkRect.Width, WorkRect.Height,
                        ChatRect.X, ChatRect.Y, ChatRect.Width, ChatRect.Height);
                }
            }
        }

        static string FriendlyToolLabel(string toolName)
        {
            switch (toolName)
            {
                case "screenshot": return "Kontrol Ediyor • Ekran Görüntüsü";
                case "get_ui_elements": return "Kontrol Ediyor • Arayüz İnceleniyor";
                case "click_element":
                case "mouse_click": return "Kontrol Ediyor • Tıklama";
                case "mouse_move": return "Kontrol Ediyor • Fare Hareketi";
                case "mouse_drag": return "Kontrol Ediyor • Sürükleme";
                case "mouse_scroll": return "Kontrol Ediyor • Kaydırma";
                case "type_text":
                case "paste_text": return "Kontrol Ediyor • Yazma";
                case "press_key": return "Kontrol Ediyor • Tuş Komutu";
                case "batch_actions": return "Kontrol Ediyor • Toplu İşlem";
                case "open_app": return "Kontrol Ediyor • Uygulama Açılıyor";
                case "focus_window":
                case "window_action":
                case "wait_for_window":
                case "list_windows": return "Kontrol Ediyor • Pencere Yönetimi";
                default: return "Kontrol Ediyor";
            }
        }
    }

    // Ultra-fast raw TcpClient HTTP client (No Expect: 100-continue stall, NoDelay=true, <1ms loopback!)
    static class OverlayClient
    {
        const string Host = "127.0.0.1";
        const int Port = 17428;
        static string ResolveOverlayExe()
        {
            string envPath = Environment.GetEnvironmentVariable("ANTIGRAVITY_OVERLAY_EXE");
            if (!string.IsNullOrEmpty(envPath) && File.Exists(envPath)) return envPath;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.Combine(baseDir, "AntigravityOverlay.exe"),
                Path.Combine(baseDir, "overlay", "AntigravityOverlay.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "antigravity", "scratch", "antigravity-overlay", "AntigravityOverlay.exe")
            };
            foreach (string c in candidates)
                if (File.Exists(c)) return c;
            return candidates[0];
        }
        static readonly string OverlayExe = ResolveOverlayExe();
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        static DateTime _lastLaunchAttemptUtc = DateTime.MinValue;

        static Dictionary<string, object> FastRequest(string method, string path, object payload, int timeoutMs)
        {
            try
            {
                var json = new JavaScriptSerializer();
                using (var client = new TcpClient())
                {
                    client.NoDelay = true;
                    var ar = client.BeginConnect(Host, Port, null, null);
                    using (var wh = ar.AsyncWaitHandle)
                    {
                        if (!wh.WaitOne(timeoutMs, false)) return null;
                    }
                    client.EndConnect(ar);

                    client.SendTimeout = timeoutMs;
                    client.ReceiveTimeout = timeoutMs;

                    byte[] bodyBytes = payload != null ? Utf8.GetBytes(json.Serialize(payload)) : new byte[0];
                    var header = new StringBuilder(160);
                    header.Append(method).Append(' ').Append(path).Append(" HTTP/1.1\r\n");
                    header.Append("Host: 127.0.0.1:17428\r\n");
                    header.Append("Connection: close\r\n");
                    if (bodyBytes.Length > 0)
                    {
                        header.Append("Content-Type: application/json; charset=utf-8\r\n");
                        header.Append("Content-Length: ").Append(bodyBytes.Length).Append("\r\n");
                    }
                    header.Append("\r\n");

                    byte[] headerBytes = Encoding.ASCII.GetBytes(header.ToString());
                    using (var ns = client.GetStream())
                    {
                        ns.Write(headerBytes, 0, headerBytes.Length);
                        if (bodyBytes.Length > 0) ns.Write(bodyBytes, 0, bodyBytes.Length);
                        ns.Flush();

                        using (var ms = new MemoryStream(512))
                        {
                            byte[] buf = new byte[1024];
                            int read;
                            while ((read = ns.Read(buf, 0, buf.Length)) > 0)
                                ms.Write(buf, 0, read);

                            string raw = Utf8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
                            int idx = raw.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                            if (idx >= 0)
                            {
                                string jsonBody = raw.Substring(idx + 4).Trim();
                                if (!string.IsNullOrEmpty(jsonBody))
                                    return json.Deserialize<Dictionary<string, object>>(jsonBody);
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        static bool EnsureRunning()
        {
            if ((DateTime.UtcNow - _lastLaunchAttemptUtc).TotalSeconds < 3.0) return false;
            _lastLaunchAttemptUtc = DateTime.UtcNow;
            if (!File.Exists(OverlayExe)) return false;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = OverlayExe,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi);
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 1200)
                {
                    if (FastRequest("GET", "/status", null, 80) != null)
                        return true;
                    Thread.Sleep(50);
                }
            }
            catch { }
            return false;
        }

        static bool ParseStop(Dictionary<string, object> resp)
        {
            if (resp != null && resp.ContainsKey("stop_requested") && resp["stop_requested"] != null)
            {
                try { return Convert.ToBoolean(resp["stop_requested"]); }
                catch { }
            }
            return false;
        }

        // Single round-trip: updates overlay state (+ optional work_rect) AND returns stop_requested!
        // Auto-relaunches overlay if it was restarted or exited (rate-limited by 3s cooldown).
        public static bool SetControlAndCheckStop(string label, Dictionary<string, object> workRect = null)
        {
            var payload = new Dictionary<string, object>
            {
                { "source", "control" },
                { "active", true },
                { "label", label ?? "" }
            };
            if (workRect != null)
                payload["work_rect"] = workRect;
            var resp = FastRequest("POST", "/state", payload, 35);
            if (resp == null && EnsureRunning())
            {
                resp = FastRequest("POST", "/state", payload, 35);
            }
            return ParseStop(resp);
        }

        public static bool IsStopRequested()
        {
            return ParseStop(FastRequest("GET", "/status", null, 30));
        }

        public static void SetControlSync(bool active, string label, bool clearWorkRect = false)
        {
            var payload = new Dictionary<string, object>
            {
                { "source", "control" },
                { "active", active },
                { "label", label ?? "" }
            };
            if (clearWorkRect)
                payload["clear_work_rect"] = true;
            FastRequest("POST", "/state", payload, 150);
        }

        public static void ClearStop()
        {
            var resp = FastRequest("POST", "/clear_stop", new Dictionary<string, object>(), 120);
            if (resp == null && EnsureRunning())
                FastRequest("POST", "/clear_stop", new Dictionary<string, object>(), 120);
        }

        public static bool SetCaptureHidden(bool hidden)
        {
            var payload = new Dictionary<string, object> { { "hidden", hidden } };
            var resp = FastRequest("POST", "/capture_hide", payload, 120);
            return resp != null;
        }

        public static void ShutdownIfIdle()
        {
            FastRequest("POST", "/shutdown_if_idle", new Dictionary<string, object>(), 150);
            _lastLaunchAttemptUtc = DateTime.MinValue;
        }
    }
}
