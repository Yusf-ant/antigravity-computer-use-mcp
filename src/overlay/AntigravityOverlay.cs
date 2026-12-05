using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AntigravityOverlay
{
    static class Native
    {
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int MA_NOACTIVATE = 3;
        public const int WM_NCHITTEST = 0x0084;
        public const int HTTRANSPARENT = -1;

        public const uint WDA_NONE = 0x00000000;
        public const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x02;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_SHOWWINDOW = 0x0040;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int cx, cy; }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd,
            IntPtr hdcDst,
            ref POINT pptDst,
            ref SIZE psize,
            IntPtr hdcSrc,
            ref POINT pptSrc,
            int crKey,
            ref BLENDFUNCTION pblend,
            int dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        public const int SW_HIDE = 0;
        public const int SW_SHOWNA = 8;

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateBitmap(int nWidth, int nHeight, uint cPlanes, uint cBitsPerPel, IntPtr lpvBits);

        [StructLayout(LayoutKind.Sequential)]
        public struct ICONINFO
        {
            public bool fIcon;
            public int xHotspot;
            public int yHotspot;
            public IntPtr hbmMask;
            public IntPtr hbmColor;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CreateIconIndirect(ref ICONINFO piconinfo);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CopyIcon(IntPtr hIcon);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetSystemCursor(IntPtr hcur, uint id);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref RECT pvParam, uint fWinIni);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        public const int SM_CXSCREEN = 0;
        public const int SM_CYSCREEN = 1;
        public const uint SPI_SETWORKAREA = 0x002F;
        public const uint SPI_GETWORKAREA = 0x0030;
        public const uint SPIF_SENDCHANGE = 0x0002;
        public const uint SPI_SETCURSORS = 0x0057;

        public static void RestoreFullWorkAreaIfNarrow()
        {
            try
            {
                int w = GetSystemMetrics(SM_CXSCREEN);
                int h = GetSystemMetrics(SM_CYSCREEN);
                if (w <= 200 || h <= 200) return;
                RECT cur = new RECT();
                if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref cur, 0) && (cur.Right - cur.Left) < w - 120)
                {
                    RECT full = new RECT { Left = 0, Top = 0, Right = w, Bottom = h };
                    SystemParametersInfo(SPI_SETWORKAREA, 0, ref full, SPIF_SENDCHANGE);
                }
            }
            catch { }
        }
        public const uint OCR_NORMAL = 32512;
        public const uint OCR_IBEAM = 32513;
        public const uint OCR_WAIT = 32514;
        public const uint OCR_CROSS = 32515;
        public const uint OCR_UP = 32516;
        public const uint OCR_SIZENWSE = 32642;
        public const uint OCR_SIZENESW = 32643;
        public const uint OCR_SIZEWE = 32644;
        public const uint OCR_SIZENS = 32645;
        public const uint OCR_SIZEALL = 32646;
        public const uint OCR_NO = 32648;
        public const uint OCR_HAND = 32649;
        public const uint OCR_APPSTARTING = 32650;

        public static void ExcludeFromCapture(IntPtr hwnd)
        {
            try
            {
                SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE);
            }
            catch { }
        }
    }

    enum OverlayMode
    {
        None,
        Watching,
        Control,
        Both
    }

    class OverlayState
    {
        public readonly object Sync = new object();
        public bool Watching;
        public bool Control;
        public string WatchingLabel = "";
        public string ControlLabel = "";
        public bool StopRequested;
        public long StopSeq;
        public DateTime LastStopUtc = DateTime.MinValue;
        public bool HasWorkRect;
        public Rectangle WorkRect;

        public OverlayMode GetMode()
        {
            if (Watching && Control) return OverlayMode.Both;
            if (Control) return OverlayMode.Control;
            if (Watching) return OverlayMode.Watching;
            return OverlayMode.None;
        }

        public string GetDisplayText()
        {
            var mode = GetMode();
            if (mode == OverlayMode.Both)
                return "Antigravity  •  İzliyor & Kontrol Ediyor";
            if (mode == OverlayMode.Control)
            {
                if (!string.IsNullOrEmpty(ControlLabel))
                    return "Antigravity  •  " + ControlLabel;
                return "Antigravity  •  Kontrol Ediyor";
            }
            if (mode == OverlayMode.Watching)
            {
                if (!string.IsNullOrEmpty(WatchingLabel))
                    return "Antigravity  •  " + WatchingLabel;
                return "Antigravity  •  İzliyor";
            }
            return "Antigravity";
        }
    }

    /// <summary>
    /// Full-monitor click-through layered window rendering an inward-fading blue edge glow.
    /// Uses a pre-rendered premultiplied ARGB HBITMAP and animates solely via SourceConstantAlpha (near-zero CPU).
    /// </summary>
    class GlowForm : Form
    {
        private readonly Rectangle _screenBounds;
        private readonly bool _isPrimary;
        private Rectangle _bounds;
        private IntPtr _memDc = IntPtr.Zero;
        private IntPtr _hBitmap = IntPtr.Zero;
        private IntPtr _oldBitmap = IntPtr.Zero;
        private OverlayMode _renderedMode = OverlayMode.None;
        private byte _lastAlpha = 0;

        public Rectangle ScreenBounds { get { return _screenBounds; } }
        public bool IsPrimary { get { return _isPrimary; } }

        public GlowForm(Rectangle screenBounds, bool isPrimary)
        {
            _screenBounds = screenBounds;
            _isPrimary = isPrimary;
            _bounds = screenBounds;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = screenBounds;
            TopMost = true;
        }

        public void SetTargetBounds(Rectangle targetBounds)
        {
            if (targetBounds.Width < 100 || targetBounds.Height < 100) return;
            if (targetBounds == _bounds) return;
            _bounds = targetBounds;
            ReleaseCachedBitmap();
            _renderedMode = OverlayMode.None;
            _lastAlpha = 0;
            if (IsHandleCreated)
            {
                Bounds = _bounds;
                if (Visible)
                {
                    Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                        _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height,
                        Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                    Native.ExcludeFromCapture(Handle);
                }
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED
                            | Native.WS_EX_TRANSPARENT
                            | Native.WS_EX_TOPMOST
                            | Native.WS_EX_TOOLWINDOW
                            | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.ExcludeFromCapture(Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)Native.MA_NOACTIVATE;
                return;
            }
            if (m.Msg == Native.WM_NCHITTEST)
            {
                m.Result = (IntPtr)Native.HTTRANSPARENT;
                return;
            }
            if (m.Msg == 0x0112 && (m.WParam.ToInt32() & 0xFFF0) == 0xF020) // WM_SYSCOMMAND / SC_MINIMIZE
            {
                return;
            }
            base.WndProc(ref m);
        }

        public void EnsureTopMost()
        {
            if (!IsHandleCreated || _lastAlpha == 0) return;
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            if (!Visible)
            {
                Show();
            }
            Native.ExcludeFromCapture(Handle);
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height,
                Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        }

        public void EnsureRendered(OverlayMode mode)
        {
            if (mode == OverlayMode.None) return;
            if (mode == _renderedMode && _hBitmap != IntPtr.Zero) return;

            ReleaseCachedBitmap();
            _renderedMode = mode;

            Color primary;
            Color brightEdge;
            int glowDepth;

            if (mode == OverlayMode.Watching)
            {
                // Calm ice blue / sky cyan
                primary = Color.FromArgb(56, 189, 248);     // #38BDF8
                brightEdge = Color.FromArgb(125, 211, 252); // #7DD3FC
                glowDepth = 46;
            }
            else if (mode == OverlayMode.Both)
            {
                // Vivid electric + cyan edge
                primary = Color.FromArgb(37, 99, 235);      // #2563EB
                brightEdge = Color.FromArgb(56, 189, 248);  // #38BDF8
                glowDepth = 56;
            }
            else
            {
                // Control: vibrant electric cobalt blue
                primary = Color.FromArgb(37, 99, 235);      // #2563EB
                brightEdge = Color.FromArgb(96, 165, 250);  // #60A5FA
                glowDepth = 54;
            }

            int w = _bounds.Width;
            int h = _bounds.Height;

            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                ColorBlend blend = new ColorBlend(4);
                blend.Positions = new float[] { 0.0f, 0.18f, 0.55f, 1.0f };
                blend.Colors = new Color[]
                {
                    Color.FromArgb(225, brightEdge.R, brightEdge.G, brightEdge.B),
                    Color.FromArgb(135, primary.R, primary.G, primary.B),
                    Color.FromArgb(42, primary.R, primary.G, primary.B),
                    Color.FromArgb(0, primary.R, primary.G, primary.B)
                };

                // Mitered corner trapezoids prevent harsh double-alpha overlap at corners
                int d = Math.Min(glowDepth, Math.Min(w / 4, h / 4));

                // Top trapezoid
                using (var path = new GraphicsPath())
                using (var br = new LinearGradientBrush(new Point(0, 0), new Point(0, d), Color.White, Color.Transparent))
                {
                    br.InterpolationColors = blend;
                    path.AddPolygon(new Point[]
                    {
                        new Point(0, 0),
                        new Point(w, 0),
                        new Point(w - d, d),
                        new Point(d, d)
                    });
                    g.FillPath(br, path);
                }

                // Bottom trapezoid
                using (var path = new GraphicsPath())
                using (var br = new LinearGradientBrush(new Point(0, h), new Point(0, h - d), Color.White, Color.Transparent))
                {
                    br.InterpolationColors = blend;
                    path.AddPolygon(new Point[]
                    {
                        new Point(0, h),
                        new Point(w, h),
                        new Point(w - d, h - d),
                        new Point(d, h - d)
                    });
                    g.FillPath(br, path);
                }

                // Left trapezoid
                using (var path = new GraphicsPath())
                using (var br = new LinearGradientBrush(new Point(0, 0), new Point(d, 0), Color.White, Color.Transparent))
                {
                    br.InterpolationColors = blend;
                    path.AddPolygon(new Point[]
                    {
                        new Point(0, 0),
                        new Point(0, h),
                        new Point(d, h - d),
                        new Point(d, d)
                    });
                    g.FillPath(br, path);
                }

                // Right trapezoid
                using (var path = new GraphicsPath())
                using (var br = new LinearGradientBrush(new Point(w, 0), new Point(w - d, 0), Color.White, Color.Transparent))
                {
                    br.InterpolationColors = blend;
                    path.AddPolygon(new Point[]
                    {
                        new Point(w, 0),
                        new Point(w, h),
                        new Point(w - d, h - d),
                        new Point(w - d, d)
                    });
                    g.FillPath(br, path);
                }

                // Crisp 2px luminous rim along the very outer edge
                using (var pen = new Pen(Color.FromArgb(245, brightEdge.R, brightEdge.G, brightEdge.B), 2f))
                {
                    g.DrawRectangle(pen, 1, 1, w - 2, h - 2);
                }

                IntPtr screenDc = Native.GetDC(IntPtr.Zero);
                try
                {
                    _memDc = Native.CreateCompatibleDC(screenDc);
                    _hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                    _oldBitmap = Native.SelectObject(_memDc, _hBitmap);
                }
                finally
                {
                    Native.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        public void PresentAlpha(byte alpha)
        {
            if (_memDc == IntPtr.Zero || _hBitmap == IntPtr.Zero) return;
            if (!IsHandleCreated) return;
            if (alpha == _lastAlpha && Visible) return;
            _lastAlpha = alpha;

            if (alpha == 0)
            {
                if (Visible) Hide();
                return;
            }

            bool becameVisible = false;
            if (!Visible)
            {
                Show();
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                    _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height,
                    Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                Native.ExcludeFromCapture(Handle);
                becameVisible = true;
            }

            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            try
            {
                var ptSrc = new Native.POINT { x = 0, y = 0 };
                var ptDst = new Native.POINT { x = _bounds.X, y = _bounds.Y };
                var size = new Native.SIZE { cx = _bounds.Width, cy = _bounds.Height };
                var blend = new Native.BLENDFUNCTION
                {
                    BlendOp = Native.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = alpha,
                    AlphaFormat = Native.AC_SRC_ALPHA
                };
                Native.UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref size, _memDc, ref ptSrc, 0, ref blend, Native.ULW_ALPHA);
                if (becameVisible)
                {
                    Native.ExcludeFromCapture(Handle);
                }
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private void ReleaseCachedBitmap()
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldBitmap != IntPtr.Zero)
                {
                    Native.SelectObject(_memDc, _oldBitmap);
                    _oldBitmap = IntPtr.Zero;
                }
                if (_hBitmap != IntPtr.Zero)
                {
                    Native.DeleteObject(_hBitmap);
                    _hBitmap = IntPtr.Zero;
                }
                Native.DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }
        }

        protected override void Dispose(bool disposing)
        {
            ReleaseCachedBitmap();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Top-center floating glass status pill with live status text and clickable Emergency Stop button.
    /// Excluded from screen capture and non-activating so it never steals keyboard focus.
    /// </summary>
    class PillForm : Form
    {
        public event Action StopClicked;

        private const int PillHeight = 38;
        private int _pillWidth = 310;
        private Rectangle _stopBtnRect;
        private bool _hoverStop;
        private bool _dragging;
        private Point _dragStartMouse;
        private Point _dragStartForm;
        private bool _userMoved;
        private Rectangle _anchorBounds = Screen.PrimaryScreen.Bounds;

        private string _lastText = "";
        private int _cachedTextW = 140;
        private OverlayMode _lastMode = OverlayMode.None;
        private bool _lastHover;
        private byte _lastAlpha;
        private float _lastDotPulse = -1f;

        public PillForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Size = new Size(_pillWidth, PillHeight);
            PositionAtTopCenter();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED
                            | Native.WS_EX_TOPMOST
                            | Native.WS_EX_TOOLWINDOW
                            | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.ExcludeFromCapture(Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)Native.MA_NOACTIVATE;
                return;
            }
            if (m.Msg == 0x0112 && (m.WParam.ToInt32() & 0xFFF0) == 0xF020) // WM_SYSCOMMAND / SC_MINIMIZE
            {
                return;
            }
            base.WndProc(ref m);
        }

        public void EnsureTopMost()
        {
            if (!IsHandleCreated || _lastAlpha == 0) return;
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            if (!Visible)
            {
                Show();
            }
            Native.ExcludeFromCapture(Handle);
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                0, 0, 0, 0,
                Native.SWP_NOACTIVATE | Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_SHOWWINDOW);
        }

        public void SetAnchorBounds(Rectangle anchorBounds)
        {
            if (anchorBounds.Width < 200 || anchorBounds.Height < 100) return;
            if (anchorBounds == _anchorBounds) return;
            _anchorBounds = anchorBounds;
            if (!_userMoved)
            {
                PositionAtTopCenter();
                if (IsHandleCreated && Visible)
                {
                    Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                        Location.X, Location.Y, _pillWidth, PillHeight,
                        Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                    Native.ExcludeFromCapture(Handle);
                }
            }
        }

        public void PositionAtTopCenter()
        {
            if (_userMoved) return;
            var anchor = _anchorBounds.Width >= 200 ? _anchorBounds : Screen.PrimaryScreen.Bounds;
            int x = anchor.X + (anchor.Width - _pillWidth) / 2;
            int y = anchor.Y + 14;
            Location = new Point(x, y);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Point cur = Cursor.Position;
                Location = new Point(
                    _dragStartForm.X + (cur.X - _dragStartMouse.X),
                    _dragStartForm.Y + (cur.Y - _dragStartMouse.Y));
                _userMoved = true;
                return;
            }

            bool nowHover = _stopBtnRect.Contains(e.Location);
            if (nowHover != _hoverStop)
            {
                _hoverStop = nowHover;
                Cursor = _hoverStop ? Cursors.Hand : Cursors.SizeAll;
                Render(_lastMode, _lastText, _lastAlpha, _lastDotPulse, force: true);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverStop)
            {
                _hoverStop = false;
                Cursor = Cursors.Default;
                Render(_lastMode, _lastText, _lastAlpha, _lastDotPulse, force: true);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_stopBtnRect.Contains(e.Location))
            {
                var handler = StopClicked;
                if (handler != null) handler();
            }
            else
            {
                _dragging = true;
                _dragStartMouse = Cursor.Position;
                _dragStartForm = Location;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
        }

        public void Render(OverlayMode mode, string text, byte alpha, float dotPulse, bool force = false)
        {
            if (alpha == 0 || mode == OverlayMode.None)
            {
                _lastAlpha = 0;
                if (Visible) Hide();
                return;
            }

            float quantizedPulse = (float)Math.Round(dotPulse * 12f) / 12f;
            if (!force && Visible && text == _lastText && mode == _lastMode
                && _hoverStop == _lastHover && alpha == _lastAlpha
                && Math.Abs(quantizedPulse - _lastDotPulse) < 0.01f)
            {
                return;
            }

            bool textChanged = text != _lastText;
            _lastText = text;
            _lastMode = mode;
            _lastHover = _hoverStop;
            _lastAlpha = alpha;
            _lastDotPulse = quantizedPulse;

            if (textChanged)
            {
                using (var tmpBmp = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(tmpBmp))
                using (var font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular))
                {
                    var sz = g.MeasureString(text, font);
                    _cachedTextW = (int)Math.Ceiling(sz.Width);
                }
            }
            int textW = _cachedTextW;

            int stopBtnW = 80;
            int newW = Math.Max(260, Math.Min(540, 34 + textW + 18 + stopBtnW + 14));
            if (newW != _pillWidth)
            {
                _pillWidth = newW;
                Size = new Size(_pillWidth, PillHeight);
                PositionAtTopCenter();
            }

            _stopBtnRect = new Rectangle(_pillWidth - stopBtnW - 6, 6, stopBtnW, PillHeight - 12);

            Color accent = mode == OverlayMode.Watching
                ? Color.FromArgb(56, 189, 248)   // Ice blue
                : Color.FromArgb(59, 130, 246);  // Electric blue

            using (var bmp = new Bitmap(_pillWidth, PillHeight, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                // Capsule background
                using (var pillPath = RoundedRect(new RectangleF(1, 1, _pillWidth - 2, PillHeight - 2), (PillHeight - 2) / 2f))
                using (var bgBrush = new SolidBrush(Color.FromArgb(228, 12, 18, 32)))
                using (var borderPen = new Pen(Color.FromArgb(200, accent.R, accent.G, accent.B), 1.5f))
                {
                    g.FillPath(bgBrush, pillPath);
                    g.DrawPath(borderPen, pillPath);
                }

                // Pulsing status dot
                int dotAlpha = (int)(130 + 125 * quantizedPulse);
                float haloSize = 14f + 4f * quantizedPulse;
                float dotCx = 19f;
                float dotCy = PillHeight / 2f;
                using (var haloBrush = new SolidBrush(Color.FromArgb(Math.Min(110, dotAlpha / 2), accent.R, accent.G, accent.B)))
                using (var dotBrush = new SolidBrush(Color.FromArgb(Math.Min(255, dotAlpha), accent.R, accent.G, accent.B)))
                {
                    g.FillEllipse(haloBrush, dotCx - haloSize / 2f, dotCy - haloSize / 2f, haloSize, haloSize);
                    g.FillEllipse(dotBrush, dotCx - 4.5f, dotCy - 4.5f, 9f, 9f);
                }

                // Status text
                using (var font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular))
                using (var txtBrush = new SolidBrush(Color.FromArgb(245, 241, 245, 249)))
                using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                {
                    var textRect = new RectangleF(32, 0, _stopBtnRect.X - 40, PillHeight);
                    g.DrawString(text, font, txtBrush, textRect, sf);
                }

                // Stop button
                Color btnBg = _hoverStop
                    ? Color.FromArgb(240, 220, 38, 38)   // Brighter red on hover
                    : Color.FromArgb(205, 185, 28, 28);  // Deep crimson
                using (var btnPath = RoundedRect(_stopBtnRect, (_stopBtnRect.Height) / 2f))
                using (var btnBrush = new SolidBrush(btnBg))
                using (var btnBorder = new Pen(Color.FromArgb(140, 252, 165, 165), 1f))
                using (var btnFont = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold))
                using (var btnTxtBrush = new SolidBrush(Color.White))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.FillPath(btnBrush, btnPath);
                    g.DrawPath(btnBorder, btnPath);
                    g.DrawString("■ Durdur", btnFont, btnTxtBrush, _stopBtnRect, sf);
                }

                if (!Visible)
                {
                    PresentBitmap(bmp, alpha);
                    Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                        Location.X, Location.Y, _pillWidth, PillHeight,
                        Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                    Native.ExcludeFromCapture(Handle);
                }
                else
                {
                    PresentBitmap(bmp, alpha);
                }
            }
        }

        private void PresentBitmap(Bitmap bmp, byte alpha)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = Native.SelectObject(memDc, hBitmap);
                var ptSrc = new Native.POINT { x = 0, y = 0 };
                var ptDst = new Native.POINT { x = Location.X, y = Location.Y };
                var size = new Native.SIZE { cx = bmp.Width, cy = bmp.Height };
                var blend = new Native.BLENDFUNCTION
                {
                    BlendOp = Native.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = alpha,
                    AlphaFormat = Native.AC_SRC_ALPHA
                };
                Native.UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref size, memDc, ref ptSrc, 0, ref blend, Native.ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero) Native.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) Native.DeleteObject(hBitmap);
                Native.DeleteDC(memDc);
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            if (d > bounds.Width) d = bounds.Width;
            if (d > bounds.Height) d = bounds.Height;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Replaces Windows system cursors with the Gemini sparkle star while Antigravity is active,
    /// and reliably restores default system cursors when inactive or exiting.
    /// </summary>
    class GeminiCursorManager : IDisposable
    {
        private static readonly uint[] CursorIds = new uint[]
        {
            Native.OCR_NORMAL,
            Native.OCR_IBEAM,
            Native.OCR_WAIT,
            Native.OCR_CROSS,
            Native.OCR_UP,
            Native.OCR_SIZENWSE,
            Native.OCR_SIZENESW,
            Native.OCR_SIZEWE,
            Native.OCR_SIZENS,
            Native.OCR_SIZEALL,
            Native.OCR_NO,
            Native.OCR_HAND,
            Native.OCR_APPSTARTING
        };

        private readonly object _sync = new object();
        private IntPtr _masterCursor = IntPtr.Zero;
        private bool _active;

        public bool IsActive { get { lock (_sync) { return _active; } } }

        public GeminiCursorManager()
        {
            _masterCursor = BuildCursorFromAsset();
            OverlayLog.Write("GeminiCursorManager init: master=" + _masterCursor);
        }

        private static IntPtr BuildCursorFromAsset()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string pngPath = Path.Combine(exeDir, "gemini_cursor.png");
            if (!File.Exists(pngPath))
            {
                OverlayLog.Write("gemini_cursor.png not found at " + pngPath);
                return IntPtr.Zero;
            }

            const int size = 44;
            const int pad = 3;
            const int drawSize = size - pad * 2;

            try
            {
                using (var src = new Bitmap(pngPath))
                using (var canvas = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    using (var haloPath = new GraphicsPath())
                    {
                        haloPath.AddEllipse(3, 3, size - 6, size - 6);
                        using (var pgb = new PathGradientBrush(haloPath))
                        {
                            pgb.CenterColor = Color.FromArgb(100, 59, 130, 246);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, 59, 130, 246) };
                            g.FillPath(pgb, haloPath);
                        }
                    }

                    g.DrawImage(src, pad, pad, drawSize, drawSize);

                    IntPtr hColor = canvas.GetHbitmap(Color.FromArgb(0));
                    IntPtr hMask = Native.CreateBitmap(size, size, 1, 1, IntPtr.Zero);
                    try
                    {
                        var ii = new Native.ICONINFO
                        {
                            fIcon = false,
                            xHotspot = size / 2,
                            yHotspot = size / 2,
                            hbmColor = hColor,
                            hbmMask = hMask
                        };
                        return Native.CreateIconIndirect(ref ii);
                    }
                    finally
                    {
                        if (hColor != IntPtr.Zero) Native.DeleteObject(hColor);
                        if (hMask != IntPtr.Zero) Native.DeleteObject(hMask);
                    }
                }
            }
            catch (Exception ex)
            {
                OverlayLog.Write("BuildCursorFromAsset error: " + ex.Message);
                return IntPtr.Zero;
            }
        }

        public void SetActive(bool active)
        {
            lock (_sync)
            {
                if (active == _active) return;
                if (active)
                {
                    if (_masterCursor == IntPtr.Zero) return;
                    bool anySet = false;
                    foreach (uint id in CursorIds)
                    {
                        IntPtr copy = Native.CopyIcon(_masterCursor);
                        if (copy != IntPtr.Zero)
                        {
                            if (Native.SetSystemCursor(copy, id))
                                anySet = true;
                            else
                                Native.DestroyIcon(copy);
                        }
                    }
                    _active = anySet;
                    OverlayLog.Write("GeminiCursor SetActive(true) => " + _active);
                }
                else
                {
                    RestoreLocked();
                }
            }
        }

        public void Restore()
        {
            lock (_sync)
            {
                RestoreLocked();
            }
        }

        private void RestoreLocked()
        {
            bool wasActive = _active;
            _active = false;
            try
            {
                bool ok = Native.SystemParametersInfo(Native.SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                if (wasActive) OverlayLog.Write("GeminiCursor Restore() => " + ok);
            }
            catch (Exception ex)
            {
                OverlayLog.Write("GeminiCursor Restore error: " + ex.Message);
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                RestoreLocked();
                if (_masterCursor != IntPtr.Zero)
                {
                    Native.DestroyIcon(_masterCursor);
                    _masterCursor = IntPtr.Zero;
                }
            }
        }
    }

    static class OverlayLog
    {
        private static readonly object Sync = new object();
        private static readonly string LogPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "overlay_debug.log");

        public static void Write(string msg)
        {
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + " | " + msg + Environment.NewLine);
                }
            }
            catch { }
        }
    }

    /// <summary>
    /// Click-through, capture-excluded per-pixel-alpha Gemini star that smoothly tracks Cursor.Position
    /// whenever the blue overlay is active, ensuring the Gemini symbol is visible even over apps
    /// that set custom window cursors (like Paint's canvas crosshair or Chrome/Spotify cursors).
    /// </summary>
    class CursorFollowerForm : Form
    {
        private const int FollowerSize = 44;
        private IntPtr _memDc = IntPtr.Zero;
        private IntPtr _hBitmap = IntPtr.Zero;
        private IntPtr _oldBitmap = IntPtr.Zero;
        private Point _lastPos = new Point(int.MinValue, int.MinValue);
        private byte _lastAlpha = 0;

        public CursorFollowerForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(FollowerSize, FollowerSize);
            TopMost = true;
            BuildBitmap();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED
                            | Native.WS_EX_TRANSPARENT
                            | Native.WS_EX_TOPMOST
                            | Native.WS_EX_TOOLWINDOW
                            | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.ExcludeFromCapture(Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)Native.MA_NOACTIVATE;
                return;
            }
            if (m.Msg == Native.WM_NCHITTEST)
            {
                m.Result = (IntPtr)Native.HTTRANSPARENT;
                return;
            }
            if (m.Msg == 0x0112 && (m.WParam.ToInt32() & 0xFFF0) == 0xF020) // WM_SYSCOMMAND / SC_MINIMIZE
            {
                return;
            }
            base.WndProc(ref m);
        }

        public void EnsureTopMost()
        {
            if (!IsHandleCreated || _lastAlpha == 0) return;
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            if (!Visible)
            {
                Show();
            }
            Native.ExcludeFromCapture(Handle);
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                0, 0, 0, 0,
                Native.SWP_NOACTIVATE | Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_SHOWWINDOW);
        }

        private void BuildBitmap()
        {
            string pngPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gemini_cursor.png");
            if (!File.Exists(pngPath)) return;

            try
            {
                using (var src = new Bitmap(pngPath))
                using (var bmp = new Bitmap(FollowerSize, FollowerSize, PixelFormat.Format32bppPArgb))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                    using (var haloPath = new GraphicsPath())
                    {
                        haloPath.AddEllipse(2, 2, FollowerSize - 4, FollowerSize - 4);
                        using (var pgb = new PathGradientBrush(haloPath))
                        {
                            pgb.CenterColor = Color.FromArgb(110, 59, 130, 246);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, 59, 130, 246) };
                            g.FillPath(pgb, haloPath);
                        }
                    }

                    g.DrawImage(src, 4, 4, FollowerSize - 8, FollowerSize - 8);

                    IntPtr screenDc = Native.GetDC(IntPtr.Zero);
                    try
                    {
                        _memDc = Native.CreateCompatibleDC(screenDc);
                        _hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                        _oldBitmap = Native.SelectObject(_memDc, _hBitmap);
                    }
                    finally
                    {
                        Native.ReleaseDC(IntPtr.Zero, screenDc);
                    }
                }
            }
            catch (Exception ex)
            {
                OverlayLog.Write("CursorFollowerForm BuildBitmap error: " + ex.Message);
            }
        }

        public void UpdatePosition(byte alpha)
        {
            if (_memDc == IntPtr.Zero || _hBitmap == IntPtr.Zero || !IsHandleCreated) return;
            if (alpha == 0)
            {
                _lastAlpha = 0;
                if (Visible) Hide();
                return;
            }

            Point cur = Cursor.Position;
            Point dst = new Point(cur.X - FollowerSize / 2, cur.Y - FollowerSize / 2);

            if (!Visible)
            {
                Show();
                Native.ExcludeFromCapture(Handle);
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
                    dst.X, dst.Y, FollowerSize, FollowerSize,
                    Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
            }

            if (dst == _lastPos && alpha == _lastAlpha) return;
            _lastPos = dst;
            _lastAlpha = alpha;

            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            try
            {
                var ptSrc = new Native.POINT { x = 0, y = 0 };
                var ptDst = new Native.POINT { x = dst.X, y = dst.Y };
                var size = new Native.SIZE { cx = FollowerSize, cy = FollowerSize };
                var blend = new Native.BLENDFUNCTION
                {
                    BlendOp = Native.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = alpha,
                    AlphaFormat = Native.AC_SRC_ALPHA
                };
                Native.UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref size, _memDc, ref ptSrc, 0, ref blend, Native.ULW_ALPHA);
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldBitmap != IntPtr.Zero) { Native.SelectObject(_memDc, _oldBitmap); _oldBitmap = IntPtr.Zero; }
                if (_hBitmap != IntPtr.Zero) { Native.DeleteObject(_hBitmap); _hBitmap = IntPtr.Zero; }
                Native.DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }
            base.Dispose(disposing);
        }
    }

    class OverlayAppContext : ApplicationContext
    {
        public const int Port = 17428;

        private readonly OverlayState _state = new OverlayState();
        private readonly List<GlowForm> _glowForms = new List<GlowForm>();
        private readonly PillForm _pill;
        private readonly GeminiCursorManager _cursorMgr = new GeminiCursorManager();
        private readonly System.Windows.Forms.Timer _animTimer;

        private TcpListener _listener;
        private Thread _serverThread;
        private volatile bool _shuttingDown;

        private float _fadeFactor = 0f; // 0..1 smooth fade in/out
        private int _topMostTickCounter = 0;
        private OverlayMode _lastActiveMode = OverlayMode.None;
        private string _lastActiveText = "Antigravity";
        private DateTime _startTime = DateTime.UtcNow;
        private DateTime _idleSinceUtc = DateTime.MinValue;
        private volatile bool _captureHidden = false;
        private DateTime _captureHiddenSinceUtc = DateTime.MinValue;
        private readonly List<IntPtr> _captureHiddenHandles = new List<IntPtr>();

        public OverlayAppContext()
        {
            foreach (var scr in Screen.AllScreens)
            {
                var gf = new GlowForm(scr.Bounds, scr.Primary);
                gf.CreateControl();
                var _ = gf.Handle; // Force handle creation & WDA_EXCLUDEFROMCAPTURE
                _glowForms.Add(gf);
            }

            _pill = new PillForm();
            _pill.CreateControl();
            var __ = _pill.Handle;
            _pill.StopClicked += OnEmergencyStop;

            _animTimer = new System.Windows.Forms.Timer { Interval = 33 }; // ~30 FPS
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();

            AppDomain.CurrentDomain.ProcessExit += (s, ev) => _cursorMgr.Restore();
            Application.ApplicationExit += (s, ev) => _cursorMgr.Restore();

            StartHttpServer();
        }

        private void OnEmergencyStop()
        {
            bool hadWorkRect;
            lock (_state.Sync)
            {
                hadWorkRect = _state.HasWorkRect;
                _state.Watching = false;
                _state.Control = false;
                _state.WatchingLabel = "";
                _state.ControlLabel = "";
                _state.HasWorkRect = false;
                _state.StopRequested = true;
                _state.StopSeq++;
                _state.LastStopUtc = DateTime.UtcNow;
            }
            _cursorMgr.Restore();
            if (hadWorkRect)
            {
                Native.RestoreFullWorkAreaIfNarrow();
            }
        }

        private void BeginShutdown()
        {
            if (_shuttingDown) return;
            _shuttingDown = true;
            try { _listener.Stop(); } catch { }
            try
            {
                if (_pill != null && _pill.IsHandleCreated)
                {
                    _pill.BeginInvoke(new Action(() =>
                    {
                        _animTimer.Stop();
                        _cursorMgr.Restore();
                        foreach (var gf in _glowForms) gf.Close();
                        _pill.Close();
                        ExitThread();
                    }));
                }
                else
                {
                    _cursorMgr.Restore();
                    ExitThread();
                }
            }
            catch { }
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (_shuttingDown) return;

            if (_captureHidden)
            {
                // Safety watchdog: never stay hidden for more than 1000ms if caller crashed
                if ((DateTime.UtcNow - _captureHiddenSinceUtc).TotalMilliseconds > 1000)
                {
                    _captureHidden = false;
                }
                else
                {
                    return;
                }
            }

            OverlayMode mode;
            string text;
            bool hasWorkRect;
            Rectangle workRect;
            lock (_state.Sync)
            {
                mode = _state.GetMode();
                text = _state.GetDisplayText();
                hasWorkRect = _state.HasWorkRect;
                workRect = _state.WorkRect;
            }

            bool isActive = mode != OverlayMode.None;
            _cursorMgr.SetActive(isActive);

            if (isActive)
            {
                _idleSinceUtc = DateTime.MinValue;
                _lastActiveMode = mode;
                _lastActiveText = text;
                _fadeFactor = Math.Min(1f, _fadeFactor + 0.14f);
            }
            else
            {
                _fadeFactor = Math.Max(0f, _fadeFactor - 0.14f);
            }

            if (_fadeFactor <= 0.001f)
            {
                foreach (var gf in _glowForms) gf.PresentAlpha(0);
                _pill.Render(OverlayMode.None, "", 0, 0f);

                // Auto-exit overlay process when completely idle so it doesn't linger in the background
                if (!isActive)
                {
                    if (_idleSinceUtc == DateTime.MinValue)
                        _idleSinceUtc = DateTime.UtcNow;

                    bool stopActive;
                    DateTime lastStop;
                    lock (_state.Sync)
                    {
                        stopActive = _state.StopRequested;
                        lastStop = _state.LastStopUtc;
                    }
                    double idleSec = (DateTime.UtcNow - _idleSinceUtc).TotalSeconds;
                    bool canExitAfterStop = !stopActive || (DateTime.UtcNow - lastStop).TotalSeconds >= 60.0;
                    if (idleSec >= 15.0 && canExitAfterStop)
                    {
                        BeginShutdown();
                    }
                }
                return;
            }

            OverlayMode renderMode = isActive ? mode : _lastActiveMode;
            double elapsed = (DateTime.UtcNow - _startTime).TotalSeconds;

            // Calm slow breathing for Watching, livelier pulse for Control/Both
            double period = renderMode == OverlayMode.Watching ? 3.2 : 1.7;
            float wave = (float)(0.5 + 0.5 * Math.Sin(elapsed * (2.0 * Math.PI / period)));

            float minA = renderMode == OverlayMode.Watching ? 115f : 145f;
            float maxA = renderMode == OverlayMode.Watching ? 205f : 245f;
            byte glowAlpha = (byte)Math.Max(0, Math.Min(255, (int)((minA + (maxA - minA) * wave) * _fadeFactor)));
            byte pillAlpha = (byte)Math.Max(0, Math.Min(255, (int)(250f * _fadeFactor)));

            foreach (var gf in _glowForms)
            {
                if (gf.IsPrimary)
                {
                    gf.SetTargetBounds(hasWorkRect ? workRect : gf.ScreenBounds);
                    gf.EnsureRendered(renderMode);
                    gf.PresentAlpha(glowAlpha);
                }
                else
                {
                    if (hasWorkRect)
                    {
                        gf.PresentAlpha(0);
                    }
                    else
                    {
                        gf.SetTargetBounds(gf.ScreenBounds);
                        gf.EnsureRendered(renderMode);
                        gf.PresentAlpha(glowAlpha);
                    }
                }
            }

            _pill.SetAnchorBounds(hasWorkRect ? workRect : Screen.PrimaryScreen.Bounds);
            _pill.Render(renderMode, _lastActiveText, pillAlpha, wave);

            // Periodically re-assert HWND_TOPMOST (~3x/sec) so Win+D / Show Desktop or
            // fullscreen transitions can never push the blue border or pill behind other windows.
            _topMostTickCounter++;
            if (_topMostTickCounter >= 10)
            {
                _topMostTickCounter = 0;
                foreach (var gf in _glowForms) gf.EnsureTopMost();
                _pill.EnsureTopMost();
            }
        }

        private void StartHttpServer()
        {
            _listener = new TcpListener(IPAddress.Loopback, Port);
            _listener.Start();
            _serverThread = new Thread(ServerLoop) { IsBackground = true };
            _serverThread.Start();
        }

        private void ServerLoop()
        {
            while (!_shuttingDown)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => HandleClient(client));
                }
                catch
                {
                    if (_shuttingDown) break;
                    Thread.Sleep(50);
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 2000;
                    client.SendTimeout = 2000;
                    using (var stream = client.GetStream())
                    {
                        var buffer = new byte[8192];
                        int totalRead = 0;
                        int headerEnd = -1;
                        int contentLength = 0;

                        while (totalRead < buffer.Length)
                        {
                            int n = stream.Read(buffer, totalRead, buffer.Length - totalRead);
                            if (n <= 0) break;
                            totalRead += n;

                            if (headerEnd < 0)
                            {
                                string soFar = Encoding.ASCII.GetString(buffer, 0, totalRead);
                                headerEnd = soFar.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                                if (headerEnd >= 0)
                                {
                                    foreach (var line in soFar.Substring(0, headerEnd).Split(new[] { "\r\n" }, StringSplitOptions.None))
                                    {
                                        if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                        {
                                            int.TryParse(line.Substring("Content-Length:".Length).Trim(), out contentLength);
                                        }
                                    }
                                    headerEnd += 4;
                                }
                            }

                            if (headerEnd >= 0 && totalRead >= headerEnd + contentLength)
                                break;
                        }

                        if (headerEnd < 0) return;

                        string headerText = Encoding.ASCII.GetString(buffer, 0, headerEnd);
                        string firstLine = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None)[0];
                        var parts = firstLine.Split(' ');
                        string method = parts.Length > 0 ? parts[0].ToUpperInvariant() : "GET";
                        string path = parts.Length > 1 ? parts[1].Split('?')[0].ToLowerInvariant() : "/";

                        string body = "";
                        if (contentLength > 0 && totalRead >= headerEnd)
                        {
                            int bodyBytes = Math.Min(contentLength, totalRead - headerEnd);
                            body = Encoding.UTF8.GetString(buffer, headerEnd, bodyBytes);
                        }

                        string responseJson = Route(method, path, body);
                        byte[] respBytes = Encoding.UTF8.GetBytes(responseJson);
                        string httpResp = "HTTP/1.1 200 OK\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: "
                            + respBytes.Length + "\r\nConnection: close\r\n\r\n";
                        byte[] headBytes = Encoding.ASCII.GetBytes(httpResp);
                        stream.Write(headBytes, 0, headBytes.Length);
                        stream.Write(respBytes, 0, respBytes.Length);
                        stream.Flush();
                    }
                }
                catch { }
            }
        }

        private string Route(string method, string path, string body)
        {
            if (path == "/health" || path == "/status")
            {
                return SerializeStatus();
            }

            if (path == "/stop")
            {
                OnEmergencyStop();
                return SerializeStatus();
            }

            if (path == "/clear_stop")
            {
                lock (_state.Sync)
                {
                    _state.StopRequested = false;
                }
                return SerializeStatus();
            }

            if (path == "/shutdown")
            {
                BeginShutdown();
                return "{\"ok\":true,\"shutting_down\":true}";
            }

            if (path == "/shutdown_if_idle")
            {
                bool idle;
                lock (_state.Sync)
                {
                    idle = !_state.Watching && !_state.Control;
                }
                if (idle)
                {
                    BeginShutdown();
                    return "{\"ok\":true,\"shutting_down\":true}";
                }
                return "{\"ok\":true,\"shutting_down\":false}";
            }

            if (path == "/capture_hide" && method == "POST")
            {
                bool hidden = false;
                try
                {
                    var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
                    if (d != null && d.ContainsKey("hidden") && d["hidden"] != null)
                        hidden = Convert.ToBoolean(d["hidden"]);
                }
                catch { }

                try
                {
                    if (_pill != null && _pill.IsHandleCreated)
                    {
                        _pill.Invoke(new Action(() =>
                        {
                            _captureHidden = hidden;
                            if (hidden)
                            {
                                _captureHiddenSinceUtc = DateTime.UtcNow;
                                _captureHiddenHandles.Clear();
                                foreach (var gf in _glowForms)
                                {
                                    if (gf.IsHandleCreated && gf.Visible)
                                    {
                                        _captureHiddenHandles.Add(gf.Handle);
                                        Native.ShowWindow(gf.Handle, Native.SW_HIDE);
                                    }
                                }
                                if (_pill.Visible)
                                {
                                    _captureHiddenHandles.Add(_pill.Handle);
                                    Native.ShowWindow(_pill.Handle, Native.SW_HIDE);
                                }
                            }
                            else
                            {
                                foreach (var h in _captureHiddenHandles)
                                {
                                    Native.ShowWindow(h, Native.SW_SHOWNA);
                                }
                                _captureHiddenHandles.Clear();
                            }
                        }));
                    }
                }
                catch { }
                return "{\"ok\":true,\"capture_hidden\":" + (hidden ? "true" : "false") + "}";
            }

            if (path == "/state" && method == "POST")
            {
                try
                {
                    var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
                    if (d != null)
                    {
                        string source = d.ContainsKey("source") && d["source"] != null ? d["source"].ToString().ToLowerInvariant() : "";
                        bool hasActive = d.ContainsKey("active") && d["active"] != null;
                        bool active = hasActive && Convert.ToBoolean(d["active"]);
                        string label = d.ContainsKey("label") && d["label"] != null ? d["label"].ToString() : null;
                        bool clearStop = d.ContainsKey("clear_stop") && d["clear_stop"] != null && Convert.ToBoolean(d["clear_stop"]);
                        bool clearWorkRect = d.ContainsKey("clear_work_rect") && d["clear_work_rect"] != null && Convert.ToBoolean(d["clear_work_rect"]);
                        bool hasWorkRectKey = d.ContainsKey("work_rect");
                        var wrDict = hasWorkRectKey ? d["work_rect"] as Dictionary<string, object> : null;

                        lock (_state.Sync)
                        {
                            if (clearStop)
                                _state.StopRequested = false;

                            if (clearWorkRect || (hasWorkRectKey && wrDict == null))
                            {
                                _state.HasWorkRect = false;
                            }
                            else if (wrDict != null)
                            {
                                int wx = wrDict.ContainsKey("x") && wrDict["x"] != null ? Convert.ToInt32(wrDict["x"]) : 0;
                                int wy = wrDict.ContainsKey("y") && wrDict["y"] != null ? Convert.ToInt32(wrDict["y"]) : 0;
                                int ww = wrDict.ContainsKey("width") && wrDict["width"] != null ? Convert.ToInt32(wrDict["width"]) : 0;
                                int wh = wrDict.ContainsKey("height") && wrDict["height"] != null ? Convert.ToInt32(wrDict["height"]) : 0;
                                if (ww >= 200 && wh >= 200)
                                {
                                    _state.WorkRect = new Rectangle(wx, wy, ww, wh);
                                    _state.HasWorkRect = true;
                                }
                            }

                            if (source == "watching")
                            {
                                if (hasActive) _state.Watching = active;
                                if (label != null) _state.WatchingLabel = label;
                                if (hasActive && !active) _state.WatchingLabel = "";
                            }
                            else if (source == "control")
                            {
                                if (hasActive) _state.Control = active;
                                if (label != null) _state.ControlLabel = label;
                                if (hasActive && !active) _state.ControlLabel = "";
                            }

                            if (!_state.Watching && !_state.Control)
                            {
                                _state.HasWorkRect = false;
                            }
                        }
                    }
                }
                catch { }
                return SerializeStatus();
            }

            return SerializeStatus();
        }

        private string SerializeStatus()
        {
            lock (_state.Sync)
            {
                object workRectObj = null;
                if (_state.HasWorkRect)
                {
                    workRectObj = new Dictionary<string, object>
                    {
                        { "x", _state.WorkRect.X },
                        { "y", _state.WorkRect.Y },
                        { "width", _state.WorkRect.Width },
                        { "height", _state.WorkRect.Height }
                    };
                }
                return new JavaScriptSerializer().Serialize(new Dictionary<string, object>
                {
                    { "ok", true },
                    { "watching", _state.Watching },
                    { "control", _state.Control },
                    { "mode", _state.GetMode().ToString().ToLowerInvariant() },
                    { "watching_label", _state.WatchingLabel },
                    { "control_label", _state.ControlLabel },
                    { "stop_requested", _state.StopRequested },
                    { "stop_seq", _state.StopSeq },
                    { "cursor_active", _cursorMgr.IsActive },
                    { "work_rect", workRectObj }
                });
            }
        }

        protected override void Dispose(bool disposing)
        {
            _shuttingDown = true;
            try { if (_listener != null) _listener.Stop(); } catch { }
            if (disposing)
            {
                _cursorMgr.Dispose();
                _animTimer.Dispose();
                foreach (var gf in _glowForms) gf.Dispose();
                _pill.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\AntigravityOverlayMutex_v1", out createdNew))
            {
                if (!createdNew) return; // Already running

                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new OverlayAppContext());
            }
        }
    }
}
