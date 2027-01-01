using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AnimatedScreenSnippets
{
    internal enum RecordingOverlayMode
    {
        Recording,
        IdleEdit,
        PendingStart
    }

    internal enum OverlayButton
    {
        None,
        StopSave,
        Settings,
        Redraw,
        Discard,
        Close
    }

    // Dim overlay over the whole screen with a hole for the recording area.
    internal sealed class RecordingOverlay : Form
    {
        private Rectangle _recordRectScreen;
        private Rectangle _recordRectLocal;
        private readonly RecordingBorderForm _border;
        private readonly ClickFxOverlayForm _fxOverlay;
        private RecordingOverlayMode _mode = RecordingOverlayMode.Recording;
        private string _hotkeyText;
        private string _frameHotkeyText = "Space";
        private string _moveModifierText = "Alt";
        private readonly string _lang;

        public event Action<Rectangle> RecordingAreaMoved;
        public event Action StopSaveRequested;
        public event Action DiscardRequested;
        public event Action SettingsRequested;
        public event Action RedrawRequested;
        public event Action CloseRequested;
        public event Action ToggleRequested;

        public RecordingOverlay(Rectangle recordRectScreen, string hotkeyText)
        {
            _recordRectScreen = recordRectScreen;
            _hotkeyText = hotkeyText ?? "Ctrl+Shift+R";
            string lang = "en";
            try { lang = AppSettings.Load().Language; } catch { }
            _lang = lang;
            Rectangle vs = SystemInformation.VirtualScreen;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = vs;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            Opacity = 0.35;
            DoubleBuffered = true;

            UpdateHole();

            _border = new RecordingBorderForm(recordRectScreen, hotkeyText);
            _fxOverlay = new ClickFxOverlayForm(recordRectScreen);
            _border.RecordingAreaMoved += (r) =>
            {
                _recordRectScreen = r;
                UpdateHole();
                var h = RecordingAreaMoved;
                if (h != null) h(r);
            };
            _border.StopSaveRequested += () => { var h = StopSaveRequested; if (h != null) h(); };
            _border.DiscardRequested += () => { var h = DiscardRequested; if (h != null) h(); };
            _border.SettingsRequested += () => { var h = SettingsRequested; if (h != null) h(); };
            _border.RedrawRequested += () => { var h = RedrawRequested; if (h != null) h(); };
            _border.CloseRequested += () => { var h = CloseRequested; if (h != null) h(); };
            _border.ToggleRequested += () => { var h = ToggleRequested; if (h != null) h(); };
        }

        private void UpdateHole()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            _recordRectLocal = new Rectangle(
                _recordRectScreen.X - vs.Left,
                _recordRectScreen.Y - vs.Top,
                _recordRectScreen.Width,
                _recordRectScreen.Height);

            Region full = new Region(new Rectangle(0, 0, Width, Height));
            Region hole = new Region(_recordRectLocal);
            full.Exclude(hole);
            Region old = Region;
            Region = full;
            if (old != null) old.Dispose();
            hole.Dispose();
            Invalidate();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TRANSPARENT = 0x20;
                const int WS_EX_TOOLWINDOW = 0x80;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

        [DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOACTIVATE = 0x0010;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { SetWindowDisplayAffinity(this.Handle, WDA_EXCLUDEFROMCAPTURE); } catch { }
        }

        public void ShowOverlay()
        {
            Show();
            _border.Show();
            _border.BringToFront();
            try { _fxOverlay.Show(); _fxOverlay.BringToFront(); _border.BringToFront(); } catch { }
        }

        public void HideOverlay()
        {
            try { _border.Hide(); } catch { }
            try { _fxOverlay.Hide(); } catch { }
            try { Hide(); } catch { }
        }

        public void SetInsideDragEnabled(bool enabled)
        {
            try { if (_border != null && !_border.IsDisposed) _border.SetInsideDragEnabled(enabled); } catch { }
        }

        public void MoveTo(Rectangle recordRectScreen)
        {
            _recordRectScreen = recordRectScreen;
            UpdateHole();
            try { if (_border != null && !_border.IsDisposed) _border.MoveTo(recordRectScreen); } catch { }
            try { if (_fxOverlay != null && !_fxOverlay.IsDisposed) _fxOverlay.MoveTo(recordRectScreen); } catch { }
        }

        public void SetModeIdleEdit()
        {
            _mode = RecordingOverlayMode.IdleEdit;
            try { if (_border != null && !_border.IsDisposed) _border.SetMode(RecordingOverlayMode.IdleEdit); } catch { }
            Invalidate();
        }

        public void SetModeRecording()
        {
            _mode = RecordingOverlayMode.Recording;
            try { if (_border != null && !_border.IsDisposed) _border.SetMode(RecordingOverlayMode.Recording); } catch { }
            Invalidate();
        }


        public void SetModePendingStart()
        {
            _mode = RecordingOverlayMode.PendingStart;
            try { if (_border != null && !_border.IsDisposed) _border.SetMode(RecordingOverlayMode.PendingStart); } catch { }
        }
        public void SetHotkeyText(string hotkeyText)
        {
            _hotkeyText = hotkeyText ?? _hotkeyText;
            try { if (_border != null && !_border.IsDisposed) _border.SetHotkeyText(hotkeyText); } catch { }
            Invalidate();
        }

        public void SetFrameHotkey(uint modifiers, uint key, bool enabled)
        {
            _frameHotkeyText = enabled ? AppSettings.HotkeyText(modifiers, key) : "";
            try { if (_border != null && !_border.IsDisposed) _border.SetFrameHotkey(modifiers, key, enabled); } catch { }
            Invalidate();
        }
        public void SetMoveModifierText(string text)
        {
            _moveModifierText = string.IsNullOrWhiteSpace(text) ? "Alt" : text.Trim();
            if (IsHandleCreated) Invalidate();
        }


        public void SetShowClickEffects(bool enabled)
        {
            try { if (_fxOverlay != null && !_fxOverlay.IsDisposed) _fxOverlay.SetEnabled(enabled); } catch { }
        }

        public void SetClickEffectColors(Color left, Color right, Color middle)
        {
            try { if (_fxOverlay != null && !_fxOverlay.IsDisposed) _fxOverlay.SetColors(left, right, middle); } catch { }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (_fxOverlay != null && !_fxOverlay.IsDisposed) _fxOverlay.Close(); } catch { }
            try { if (_border != null && !_border.IsDisposed) _border.Close(); } catch { }
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_mode != RecordingOverlayMode.IdleEdit) return;

            try
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                string hint;
            if (!string.IsNullOrEmpty(_frameHotkeyText))
                hint = string.Format(UiStrings.T(_lang, "overlay.standbyHint"), _hotkeyText ?? "Ctrl+Shift+R", _frameHotkeyText);
            else
                hint = string.Equals(_lang, "ru", StringComparison.OrdinalIgnoreCase)
                    ? ("Нажмите " + (_hotkeyText ?? "Ctrl+Shift+R") + " для записи   •   Esc чтобы закрыть")
                    : ("Press " + (_hotkeyText ?? "Ctrl+Shift+R") + " to record   •   Esc to close");

                Rectangle vs = SystemInformation.VirtualScreen;
                foreach (Screen sc in Screen.AllScreens)
                {
                    Rectangle b = sc.Bounds;
                    // convert to local coords
                    Rectangle local = new Rectangle(b.X - vs.Left, b.Y - vs.Top, b.Width, b.Height);

                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;

                        Rectangle hintRect = new Rectangle(local.Left, local.Top + local.Height / 2 - 55, local.Width, 110);

                        using (SolidBrush shadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
                        using (SolidBrush white = new SolidBrush(Color.FromArgb(185, 255, 255, 255)))
                        using (Font hintFont = new Font("Segoe UI", 34, FontStyle.Bold))
                        {
                            g.DrawString(hint, hintFont, shadow, new Rectangle(hintRect.X + 2, hintRect.Y + 2, hintRect.Width, hintRect.Height), sf);
                            g.DrawString(hint, hintFont, white, hintRect, sf);
                        }
                    }
                }
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { if (_fxOverlay != null && !_fxOverlay.IsDisposed) _fxOverlay.Dispose(); } catch { }
                try { if (_border != null && !_border.IsDisposed) _border.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
    }

    // Transparent click-through overlay for live click effect preview (not recorded).
    internal sealed class ClickFxOverlayForm : Form
    {
        private sealed class ClickFx
        {
            public int Button;
            public int X;
            public int Y;
            public long PressMs;
            public long ReleaseMs; // -1 while held
        }
        private readonly System.Collections.Generic.List<ClickFx> _effects = new System.Collections.Generic.List<ClickFx>();
        private readonly Timer _timer;
        private Rectangle _recordRectScreen;
        private bool _enabled;
        private bool _prevLeftDown;
        private bool _prevRightDown;
        private bool _prevMiddleDown;
        private Color _left = Color.FromArgb(0, 255, 70);
        private Color _right = Color.FromArgb(40, 140, 255);
        private Color _middle = Color.FromArgb(255, 220, 80);
        private static readonly Color KeyColor = Color.FromArgb(1, 0, 1);

        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);

        public ClickFxOverlayForm(Rectangle recordRectScreen)
        {
            _recordRectScreen = recordRectScreen;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = KeyColor;
            TransparencyKey = KeyColor;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            _timer = new Timer();
            _timer.Interval = 60;
            _timer.Tick += (s, e) => { try { Poll(); Invalidate(); } catch { } };
        }

        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (!enabled) { _effects.Clear(); try { _timer.Stop(); } catch { } Invalidate(); return; }
            try { _timer.Start(); } catch { }
        }

        public void SetColors(Color left, Color right, Color middle)
        {
            _left = left; _right = right; _middle = middle;
        }

        public void MoveTo(Rectangle recordRectScreen) { _recordRectScreen = recordRectScreen; }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TRANSPARENT = 0x20;
                const int WS_EX_TOOLWINDOW = 0x80;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
        [DllImport("user32.dll")] private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        private static readonly IntPtr HWND_TOPMOST2 = new IntPtr(-1);
        private const uint SWP_NOMOVE2 = 0x0002;
        private const uint SWP_NOSIZE2 = 0x0001;
        private const uint SWP_NOACTIVATE2 = 0x0010;
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { SetWindowDisplayAffinity(this.Handle, WDA_EXCLUDEFROMCAPTURE); } catch { }
        }

        private void Poll()
        {
            if (!_enabled) return;
            bool left = (GetAsyncKeyState(0x01) & 0x8000) != 0;
            bool right = (GetAsyncKeyState(0x02) & 0x8000) != 0;
            bool middle = (GetAsyncKeyState(0x04) & 0x8000) != 0;
            Point p = Cursor.Position;
            long now = Environment.TickCount;
            if (_recordRectScreen.Contains(p))
            {
                if (left && !_prevLeftDown) _effects.Add(new ClickFx { Button = 0, X = p.X, Y = p.Y, PressMs = now, ReleaseMs = -1 });
                if (right && !_prevRightDown) _effects.Add(new ClickFx { Button = 1, X = p.X, Y = p.Y, PressMs = now, ReleaseMs = -1 });
                if (middle && !_prevMiddleDown) _effects.Add(new ClickFx { Button = 2, X = p.X, Y = p.Y, PressMs = now, ReleaseMs = -1 });
            }

            if (!left && _prevLeftDown) MarkRelease(0, now);
            if (!right && _prevRightDown) MarkRelease(1, now);
            if (!middle && _prevMiddleDown) MarkRelease(2, now);

            _prevLeftDown = left; _prevRightDown = right; _prevMiddleDown = middle;

            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                ClickFx fx = _effects[i];
                if (fx.ReleaseMs >= 0 && unchecked(now - fx.ReleaseMs) > 700) _effects.RemoveAt(i);
                else if (fx.ReleaseMs < 0 && unchecked(now - fx.PressMs) > 5000) _effects.RemoveAt(i);
            }
        }

        private void MarkRelease(int button, long nowMs)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                if (_effects[i].Button == button && _effects[i].ReleaseMs < 0)
                {
                    _effects[i].ReleaseMs = nowMs;
                    return;
                }
            }
        }

        private Color GetColor(int button)
        {
            if (button == 0) return _left;
            if (button == 1) return _right;
            return _middle;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(KeyColor);
            if (!_enabled || _effects.Count == 0) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            long now = Environment.TickCount;
            for (int i = 0; i < _effects.Count; i++)
            {
                ClickFx fx = _effects[i];
                Color baseColor = GetColor(fx.Button);
                float x = fx.X - this.Bounds.Left;
                float y = fx.Y - this.Bounds.Top;

                if (fx.ReleaseMs < 0)
                {
                    float age = unchecked(now - fx.PressMs);
                    if (age < 0) age = 0;
                    float t = age / 180f; if (t > 1f) t = 1f;
                    float ease = 1f - (float)Math.Pow(1f - t, 3);
                    float startR = 22f;
                    float holdR = 9f;
                    float r = startR + (holdR - startR) * ease;
                    int ringA = (int)(180 * (1f - t * 0.85f)); if (ringA < 40) ringA = 40;
                    using (Pen p = new Pen(Color.FromArgb(ringA, baseColor), 2f)) g.DrawEllipse(p, x - r, y - r, r * 2f, r * 2f);
                    float pulse = 1f + 0.06f * (float)Math.Sin(age / 120f);
                    float hr = holdR * pulse;
                    using (Pen p2 = new Pen(Color.FromArgb(230, baseColor), 2f)) g.DrawEllipse(p2, x - hr, y - hr, hr * 2f, hr * 2f);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(55, baseColor))) g.FillEllipse(b, x - hr, y - hr, hr * 2f, hr * 2f);
                    using (SolidBrush dot = new SolidBrush(Color.FromArgb(220, Color.White))) g.FillEllipse(dot, x - 2f, y - 2f, 4f, 4f);
                }
                else
                {
                    float ageMs = unchecked(now - fx.ReleaseMs);
                    if (ageMs < 0 || ageMs > 700) continue;
                    float t = ageMs / 650f; if (t > 1f) t = 1f;
                    float ease = 1f - (float)Math.Pow(1f - t, 3);
                    int a = (int)(220f * (1f - t));
                    float radius = 8f + 28f * ease;
                    float stroke = 2.5f - 1.2f * t; if (stroke < 1f) stroke = 1f;
                    using (Pen p = new Pen(Color.FromArgb(a, baseColor), stroke)) g.DrawEllipse(p, x - radius, y - radius, radius * 2f, radius * 2f);
                    int fillA = (int)(70f * (1f - t));
                    if (fillA > 0) { using (SolidBrush b = new SolidBrush(Color.FromArgb(fillA, baseColor))) { float r2 = radius * 0.55f; g.FillEllipse(b, x - r2, y - r2, r2 * 2f, r2 * 2f); } }
                    float t2 = (ageMs - 70f) / 650f;
                    if (t2 > 0f) { if (t2 > 1f) t2 = 1f; float ease2 = 1f - (float)Math.Pow(1f - t2, 3); float radius2 = 6f + 22f * ease2; int a2 = (int)(140f * (1f - t2)); if (a2 > 0) using (Pen p2 = new Pen(Color.FromArgb(a2, baseColor), 1.5f)) g.DrawEllipse(p2, x - radius2, y - radius2, radius2 * 2f, radius2 * 2f); }
                    int dotA = (int)(200f * (1f - t));
                    if (dotA > 0) { using (SolidBrush db = new SolidBrush(Color.FromArgb(dotA, Color.White))) g.FillEllipse(db, x - 2f, y - 2f, 4f, 4f); }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { try { _timer.Stop(); _timer.Dispose(); } catch { } }
            base.Dispose(disposing);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
    }

    // Draggable border around the recording area.
    internal sealed class RecordingBorderForm : Form
    {
        private Rectangle _recordRectScreen;
        private Rectangle _recordRectLocal;
        private bool _dragging;
        private bool _insideDragEnabled;
        private bool _pendingDisableInsideDrag;
        private bool _blinkOn = true;
        private int _animTick;
        private Point _dragStartScreen;
        private Rectangle _dragStartRect;
        private readonly Timer _blinkTimer;
        private readonly int _pad = 4;
        private static readonly Color KeyColor = Color.FromArgb(1, 0, 1);
        private string _moveHintText;
        private string _hotkeyText;
        private string _frameHotkeyText = "Space";
        private string _moveModifierText = "Alt";
        private bool _frameHotkeyEnabled = false;
        private uint _frameHotkeyModifiers;
        private uint _frameHotkeyKey = (uint)Keys.Space;
        private readonly string _lang;

        private RecordingOverlayMode _mode = RecordingOverlayMode.Recording;
        private OverlayButton _hoverButton = OverlayButton.None;
        private OverlayButton _pressedButton = OverlayButton.None;

        // Resize (idle mode)
        private bool _resizing;
        private int _resizeHandle; // 0=none,1=TL,2=TR,3=BR,4=BL
        private Point _resizeStartCursor;
        private Rectangle _resizeStartRect;

        public event Action<Rectangle> RecordingAreaMoved;
        public event Action StopSaveRequested;
        public event Action DiscardRequested;
        public event Action SettingsRequested;
        public event Action RedrawRequested;
        public event Action CloseRequested;
        public event Action ToggleRequested;

        private Rectangle _widthLabelRectLocal;
        private Rectangle _heightLabelRectLocal;

        private const int _btnSizeDefault = 22;
        private const int _btnGapDefault = 4;
        private int _btnSize = _btnSizeDefault;
        private int _btnGap = _btnGapDefault;

        public RecordingBorderForm(Rectangle recordRectScreen, string hotkeyText)
        {
            _recordRectScreen = recordRectScreen;
            _hotkeyText = hotkeyText ?? "Ctrl+Shift+R";

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.Opaque, true);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = KeyColor;
            TransparencyKey = KeyColor;
            DoubleBuffered = true;
            Cursor = Cursors.SizeAll;
            KeyPreview = true;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;

            string lang = "en";
            try { lang = AppSettings.Load().Language; } catch { }
            _lang = lang;
            _moveHintText = UiStrings.T(lang, "overlay.moveHint");

            _blinkTimer = new Timer();
            _blinkTimer.Interval = 60;
            _blinkTimer.Tick += (s, e) =>
            {
                _animTick++;
                if (_animTick % 8 == 0) _blinkOn = !_blinkOn; // blink ~480ms
                if (_animTick % 8 == 0) { try { SetWindowPos(this.Handle, HWND_TOPMOST2, 0, 0, 0, 0, SWP_NOMOVE2 | SWP_NOSIZE2 | SWP_NOACTIVATE2); } catch { } }
                if (!IsDisposed) Invalidate();
            };

            SyncToRect();
            _blinkTimer.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // No erase
        }

        public void SetHotkeyText(string hotkeyText)
        {
            _hotkeyText = hotkeyText ?? _hotkeyText;
            if (!IsDisposed) Invalidate();
        }

        public void SetFrameHotkey(uint modifiers, uint key, bool enabled)
        {
            _frameHotkeyEnabled = enabled;
            _frameHotkeyModifiers = modifiers;
            _frameHotkeyKey = key == 0 ? (uint)Keys.Space : key;
            _frameHotkeyText = enabled ? AppSettings.HotkeyText(_frameHotkeyModifiers, _frameHotkeyKey) : "";
            if (!IsDisposed) Invalidate();
        }
        public void SetMoveModifierText(string text)
        {
            _moveModifierText = string.IsNullOrWhiteSpace(text) ? "Alt" : text.Trim();
            if (IsHandleCreated) Invalidate();
        }


        public void SetMode(RecordingOverlayMode mode)
        {
            _mode = mode;
            _dragging = false;
            _resizing = false;
            _resizeHandle = 0;
            _pressedButton = OverlayButton.None;
            _hoverButton = OverlayButton.None;
            if (_mode == RecordingOverlayMode.IdleEdit)
            {
                _insideDragEnabled = true; // allow moving by dragging inside in idle mode
            }
            else
            {
                _insideDragEnabled = false;
            }
            try { SyncToRect(); } catch { }
            try { Invalidate(); } catch { }
        }

        private enum ButtonDock { Top, Bottom, Left, Right }

        private Rectangle GetButtonRect(OverlayButton b)
        {
            ButtonDock dock = GetButtonDock();
            if (b == OverlayButton.StopSave || b == OverlayButton.Discard)
                return GetMainControlRect(b, dock);
            return GetUtilityButtonRect(b, dock);
        }

        private void UpdateButtonScale()
        {
            _btnSize = _btnSizeDefault;
            _btnGap = _btnGapDefault;
        }

        private ButtonDock GetButtonDock()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            int screenTopLocal = vs.Top - this.Bounds.Top;
            int screenBottomLocal = vs.Bottom - this.Bounds.Top;
            int screenLeftLocal = vs.Left - this.Bounds.Left;
            int screenRightLocal = vs.Right - this.Bounds.Left;

            bool topFree = (_recordRectLocal.Top - _btnSize - 10) >= screenTopLocal + 2;
            bool bottomFree = (_recordRectLocal.Bottom + 10 + _btnSize) <= screenBottomLocal - 2;
            bool leftFree = (_recordRectLocal.Left - _btnSize - 10) >= screenLeftLocal + 2;
            bool rightFree = (_recordRectLocal.Right + 10 + _btnSize) <= screenRightLocal - 2;

            if (topFree) return ButtonDock.Top;
            if (leftFree) return ButtonDock.Left;
            if (rightFree) return ButtonDock.Right;
            if (bottomFree) return ButtonDock.Bottom;
            return ButtonDock.Top;
        }

        private Rectangle GetMainControlRect(OverlayButton b, ButtonDock dock)
        {
            int index = (b == OverlayButton.StopSave) ? 0 : 1;
            Rectangle vs = SystemInformation.VirtualScreen;
            int screenLeftLocal = vs.Left - this.Bounds.Left;
            int screenRightLocal = vs.Right - this.Bounds.Left;

            if (dock == ButtonDock.Top || dock == ButtonDock.Bottom)
            {
                int pairW = _btnSize * 2 + _btnGap;
                int startX = _recordRectLocal.Left + (_recordRectLocal.Width - pairW) / 2;
                int y = (dock == ButtonDock.Top)
                    ? (_recordRectLocal.Top - _btnSize - 10)
                    : (_recordRectLocal.Bottom + 10);

                int utilityW = 3 * (_btnSize + _btnGap) - _btnGap;
                int utilityLeft = _recordRectLocal.Right - utilityW;

                int leftLimit = screenLeftLocal + 2;
                int rightLimit = screenRightLocal - 2;
                if (dock == ButtonDock.Top)
                {
                    bool showBadge = !(_recordRectScreen.Width == 666 && _recordRectScreen.Height == 666 && _mode == RecordingOverlayMode.Recording);
                    int badgeRight = showBadge ? (_recordRectLocal.Left + 95) : _recordRectLocal.Left;
                    leftLimit = Math.Max(leftLimit, badgeRight + 6);
                    rightLimit = Math.Min(rightLimit, utilityLeft - 6);
                }

                int available = rightLimit - leftLimit;
                if (available >= pairW)
                {
                    if (startX < leftLimit) startX = leftLimit;
                    if (startX + pairW > rightLimit) startX = rightLimit - pairW;
                }
                else
                {
                    startX = _recordRectLocal.Left + (_recordRectLocal.Width - pairW) / 2;
                }

                return new Rectangle(startX + index * (_btnSize + _btnGap), y, _btnSize, _btnSize);
            }

            int mainH = _btnSize * 2 + _btnGap;
            int utilityH = 3 * (_btnSize + _btnGap) - _btnGap;
            int mainStartY = _recordRectLocal.Top + (_recordRectLocal.Height - mainH) / 2;
            int utilityEndY = _recordRectLocal.Top + utilityH;
            int minMainY = utilityEndY + 8;
            if (mainStartY < minMainY) mainStartY = minMainY;
            int sx = (dock == ButtonDock.Left) ? (_recordRectLocal.Left - _btnSize - 10) : (_recordRectLocal.Right + 10);
            return new Rectangle(sx, mainStartY + index * (_btnSize + _btnGap), _btnSize, _btnSize);
        }

        private Rectangle GetUtilityButtonRect(OverlayButton b, ButtonDock dock)
        {
            int idx = -1;
            switch (b)
            {
                case OverlayButton.Settings: idx = 0; break;
                case OverlayButton.Redraw: idx = 1; break;
                case OverlayButton.Close: idx = 2; break;
            }
            if (idx < 0) return Rectangle.Empty;
            Rectangle vs = SystemInformation.VirtualScreen;
            int screenLeftLocal = vs.Left - this.Bounds.Left;
            int screenRightLocal = vs.Right - this.Bounds.Left;

            if (dock == ButtonDock.Top || dock == ButtonDock.Bottom)
            {
                int right = _recordRectLocal.Right;
                int x = right - (3 - idx) * (_btnSize + _btnGap) + _btnGap;
                int y = (dock == ButtonDock.Top)
                    ? (_recordRectLocal.Top - _btnSize - 10)
                    : (_recordRectLocal.Bottom + 10);
                int groupW = 3 * (_btnSize + _btnGap) - _btnGap;
                int groupLeft = right - groupW;
                if (groupW <= (screenRightLocal - screenLeftLocal - 4))
                {
                    if (groupLeft < screenLeftLocal + 2) x += (screenLeftLocal + 2) - groupLeft;
                    else if (groupLeft + groupW > screenRightLocal - 2) x -= (groupLeft + groupW) - (screenRightLocal - 2);
                }
                return new Rectangle(x, y, _btnSize, _btnSize);
            }

            int startY = _recordRectLocal.Top;
            int sx = (dock == ButtonDock.Left) ? (_recordRectLocal.Left - _btnSize - 10) : (_recordRectLocal.Right + 10);
            return new Rectangle(sx, startY + idx * (_btnSize + _btnGap), _btnSize, _btnSize);
        }

        private Rectangle[] AllButtonRects()
        {
            return new Rectangle[] {
                GetButtonRect(OverlayButton.StopSave),
                GetButtonRect(OverlayButton.Settings),
                GetButtonRect(OverlayButton.Redraw),
                GetButtonRect(OverlayButton.Discard),
                GetButtonRect(OverlayButton.Close)
            };
        }

        private OverlayButton HitTestButton(Point p)
        {
            if (GetButtonRect(OverlayButton.StopSave).Contains(p)) return OverlayButton.StopSave;
            if (GetButtonRect(OverlayButton.Settings).Contains(p)) return OverlayButton.Settings;
            if (GetButtonRect(OverlayButton.Redraw).Contains(p)) return OverlayButton.Redraw;
            if (GetButtonRect(OverlayButton.Discard).Contains(p) && (_mode == RecordingOverlayMode.Recording || _mode == RecordingOverlayMode.PendingStart)) return OverlayButton.Discard;
            if (GetButtonRect(OverlayButton.Close).Contains(p)) return OverlayButton.Close;
            return OverlayButton.None;
        }

        private bool IsDisabledButtonAt(Point p)
        {
            return !(_mode == RecordingOverlayMode.Recording || _mode == RecordingOverlayMode.PendingStart) && GetButtonRect(OverlayButton.Discard).Contains(p);
        }

        private int HitTestResizeHandle(Point p)
        {
            if (_mode != RecordingOverlayMode.IdleEdit) return 0;
            int hs = 10;
            Rectangle tl = new Rectangle(_recordRectLocal.Left - hs, _recordRectLocal.Top - hs, hs * 2, hs * 2);
            Rectangle tr = new Rectangle(_recordRectLocal.Right - hs, _recordRectLocal.Top - hs, hs * 2, hs * 2);
            Rectangle br = new Rectangle(_recordRectLocal.Right - hs, _recordRectLocal.Bottom - hs, hs * 2, hs * 2);
            Rectangle bl = new Rectangle(_recordRectLocal.Left - hs, _recordRectLocal.Bottom - hs, hs * 2, hs * 2);
            if (tl.Contains(p)) return 1;
            if (tr.Contains(p)) return 2;
            if (br.Contains(p)) return 3;
            if (bl.Contains(p)) return 4;
            return 0;
        }

        private Cursor CursorForHandle(int h)
        {
            switch (h)
            {
                case 1: return Cursors.SizeNWSE;
                case 2: return Cursors.SizeNESW;
                case 3: return Cursors.SizeNWSE;
                case 4: return Cursors.SizeNESW;
                default: return Cursors.SizeAll;
            }
        }

        private void SyncToRect()
        {
            UpdateButtonScale();
            Rectangle vs = SystemInformation.VirtualScreen;
            if (Bounds != vs) Bounds = vs;

            _recordRectLocal = new Rectangle(
                _recordRectScreen.X - vs.X,
                _recordRectScreen.Y - vs.Y,
                _recordRectScreen.Width,
                _recordRectScreen.Height);

            // Width label rect (above frame, centered)
            int wLabelW = 160;
            _widthLabelRectLocal = new Rectangle(_recordRectLocal.Left + (_recordRectLocal.Width / 2) - (wLabelW / 2), _recordRectLocal.Top - 26, wLabelW, 22);
            if (_widthLabelRectLocal.Y < 0) _widthLabelRectLocal = new Rectangle(_widthLabelRectLocal.X, _recordRectLocal.Top + 2, wLabelW, 22);

            // Height label rect (left or right of frame)
            int hLabelX = _recordRectLocal.Left - 56;
            if (hLabelX < 2)
            {
                hLabelX = _recordRectLocal.Right + 6;
            }
            _heightLabelRectLocal = new Rectangle(hLabelX, _recordRectLocal.Top + (_recordRectLocal.Height / 2) - 30, 54, 60);

            Rectangle borderOuter = new Rectangle(_recordRectLocal.X - _pad, _recordRectLocal.Y - _pad, _recordRectLocal.Width + _pad * 2, _recordRectLocal.Height + _pad * 2);
            Rectangle inner = new Rectangle(_recordRectLocal.X, _recordRectLocal.Y, _recordRectLocal.Width, _recordRectLocal.Height);
            int hintW = Math.Min(620, Math.Max(260, _recordRectLocal.Width + 120));
            int hintH = 28;
            int hintX = _recordRectLocal.Left + (_recordRectLocal.Width - hintW) / 2;
            Rectangle hintRect = new Rectangle(hintX, _recordRectLocal.Bottom + 4, hintW, hintH);

            Region rgn = new Region(borderOuter);
            rgn.Exclude(inner);
            rgn.Union(_widthLabelRectLocal);
            rgn.Union(_heightLabelRectLocal);
            if (!_dragging && !_resizing)
                rgn.Union(hintRect);

            // Button row (skip during drag/resize to reduce jitter)
            if (!_dragging && !_resizing)
            {
                foreach (Rectangle br in AllButtonRects())
                {
                    Rectangle rr = br;
                    rr.Inflate(2, 2);
                    rgn.Union(rr);
                }
            }

            // Skip extra decorative/interactive regions during drag/resize to reduce flicker.
            if (!_dragging && !_resizing)
            {
                // Areas for move arrows (shown when Alt held)
                int cx = _recordRectLocal.Left + _recordRectLocal.Width / 2;
                int cy = _recordRectLocal.Top + _recordRectLocal.Height / 2;
                rgn.Union(new Rectangle(cx - 14, _recordRectLocal.Top - 34, 28, 24));      // up
                rgn.Union(new Rectangle(cx - 14, _recordRectLocal.Bottom + 10, 28, 24));   // down
                rgn.Union(new Rectangle(_recordRectLocal.Left - 34, cy - 14, 24, 28));     // left
                rgn.Union(new Rectangle(_recordRectLocal.Right + 10, cy - 14, 24, 28));    // right

                // Horns area (666x666 easter egg)
                rgn.Union(new Rectangle(_recordRectLocal.Left + 4, _recordRectLocal.Top - 28, 28, 30));
                rgn.Union(new Rectangle(_recordRectLocal.Right - 32, _recordRectLocal.Top - 28, 28, 30));
                rgn.Union(new Rectangle(_recordRectLocal.Left - 4, _recordRectLocal.Top - 50, 120, 48));
            }

            // Corner resize handles in idle mode
            if (_mode == RecordingOverlayMode.IdleEdit)
            {
                int hs = 12;
                rgn.Union(new Rectangle(_recordRectLocal.Left - hs, _recordRectLocal.Top - hs, hs * 2, hs * 2));
                rgn.Union(new Rectangle(_recordRectLocal.Right - hs, _recordRectLocal.Top - hs, hs * 2, hs * 2));
                rgn.Union(new Rectangle(_recordRectLocal.Right - hs, _recordRectLocal.Bottom - hs, hs * 2, hs * 2));
                rgn.Union(new Rectangle(_recordRectLocal.Left - hs, _recordRectLocal.Bottom - hs, hs * 2, hs * 2));
            }

            // When Alt is held (recording) or idle mode, allow grabbing inside the frame.
            if (_insideDragEnabled || _mode == RecordingOverlayMode.IdleEdit)
            {
                // During resize, avoid unioning the whole interior (big flickering region).
                if (!_resizing)
                    rgn.Union(inner);
                if (!_dragging && !_resizing)
                {
                    rgn.Union(new Rectangle(_recordRectLocal.Left, _recordRectLocal.Bottom + 2, Math.Max(120, _recordRectLocal.Width), 28));
                    rgn.Union(new Rectangle(_recordRectLocal.Left, _recordRectLocal.Top - 30, Math.Max(120, _recordRectLocal.Width), 28));
                }
            }

            Region old = Region;
            Region = rgn;
            if (old != null) old.Dispose();

            Invalidate();
        }

        public void SetInsideDragEnabled(bool enabled)
        {
            if (!enabled && _dragging)
            {
                _pendingDisableInsideDrag = true;
                return;
            }
            _pendingDisableInsideDrag = false;
            if (_insideDragEnabled == enabled) return;
            _insideDragEnabled = enabled;
            if (IsDisposed) return;
            try { SyncToRect(); if (enabled) BringToFront(); } catch { }
        }

        public void MoveTo(Rectangle recordRectScreen)
        {
            if (IsDisposed) return;
            _recordRectScreen = recordRectScreen;
            SyncToRect();
        }

        public void SetShowClickEffects(bool enabled)
        {
            // live preview handled elsewhere
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOOLWINDOW = 0x80;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
        [DllImport("user32.dll")] private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        private static readonly IntPtr HWND_TOPMOST2 = new IntPtr(-1);
        private const uint SWP_NOMOVE2 = 0x0002;
        private const uint SWP_NOSIZE2 = 0x0001;
        private const uint SWP_NOACTIVATE2 = 0x0010;
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { SetWindowDisplayAffinity(this.Handle, WDA_EXCLUDEFROMCAPTURE); } catch { }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            try { if (CanFocus) Focus(); } catch { }
            if (e.Button != MouseButtons.Left) return;

            OverlayButton btn = HitTestButton(e.Location);
            if (btn != OverlayButton.None) { _pressedButton = btn; Capture = true; Invalidate(); return; }
            if (IsDisabledButtonAt(e.Location)) { return; }

            int handle = HitTestResizeHandle(e.Location);
            if (handle != 0 && _mode == RecordingOverlayMode.IdleEdit)
            {
                _resizing = true; _resizeHandle = handle; _resizeStartCursor = Cursor.Position; _resizeStartRect = _recordRectScreen; Capture = true; return;
            }

            _dragging = true; _dragStartScreen = Cursor.Position; _dragStartRect = _recordRectScreen; Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (!_dragging && !_resizing)
            {
                OverlayButton hb = HitTestButton(e.Location);
                int handle = HitTestResizeHandle(e.Location);
                if (hb != _hoverButton) { _hoverButton = hb; Invalidate(); }
                if (hb != OverlayButton.None) Cursor = Cursors.Hand;
                else if (IsDisabledButtonAt(e.Location)) Cursor = Cursors.Default;
                else if (handle != 0) Cursor = CursorForHandle(handle);
                else Cursor = Cursors.SizeAll;
                return;
            }

            if (_resizing && _mode == RecordingOverlayMode.IdleEdit)
            {
                Point p = Cursor.Position; int dx = p.X - _resizeStartCursor.X; int dy = p.Y - _resizeStartCursor.Y;
                Rectangle nr = _resizeStartRect;
                switch (_resizeHandle)
                {
                    case 1: nr = new Rectangle(_resizeStartRect.X + dx, _resizeStartRect.Y + dy, _resizeStartRect.Width - dx, _resizeStartRect.Height - dy); break;
                    case 2: nr = new Rectangle(_resizeStartRect.X, _resizeStartRect.Y + dy, _resizeStartRect.Width + dx, _resizeStartRect.Height - dy); break;
                    case 3: nr = new Rectangle(_resizeStartRect.X, _resizeStartRect.Y, _resizeStartRect.Width + dx, _resizeStartRect.Height + dy); break;
                    case 4: nr = new Rectangle(_resizeStartRect.X + dx, _resizeStartRect.Y, _resizeStartRect.Width - dx, _resizeStartRect.Height + dy); break;
                }
                nr = NormalizeRect(nr, _resizeHandle);
                nr = ClampToVirtualScreen(nr);
                if (nr.Width < 20) nr.Width = 20;
                if (nr.Height < 20) nr.Height = 20;
                if (nr.Equals(_recordRectScreen)) return;
                _recordRectScreen = nr; SyncToRect(); var h = RecordingAreaMoved; if (h != null) h(_recordRectScreen);
                return;
            }

            if (!_dragging) return;
            Point p2 = Cursor.Position;
            int dx2 = p2.X - _dragStartScreen.X;
            int dy2 = p2.Y - _dragStartScreen.Y;
            Rectangle nr2 = new Rectangle(_dragStartRect.X + dx2, _dragStartRect.Y + dy2, _dragStartRect.Width, _dragStartRect.Height);
            nr2 = ClampToVirtualScreen(nr2);
            if (nr2.Location == _recordRectScreen.Location) return;
            _recordRectScreen = nr2; SyncToRect(); var h2 = RecordingAreaMoved; if (h2 != null) h2(_recordRectScreen);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            try
            {
                uint mods = 0;
                if (e.Control) mods |= 0x0002;
                if (e.Shift) mods |= 0x0004;
                if (e.Alt) mods |= 0x0001;

                if (_frameHotkeyEnabled && (uint)e.KeyCode == _frameHotkeyKey && mods == _frameHotkeyModifiers)
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    var h = ToggleRequested;
                    if (h != null) h();
                    return;
                }
            }
            catch { }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            if (_pressedButton != OverlayButton.None)
            {
                OverlayButton btn = _pressedButton; _pressedButton = OverlayButton.None; Capture = false; Invalidate();
                if (HitTestButton(e.Location) == btn) FireButton(btn);
                return;
            }
            if (_resizing) { _resizing = false; _resizeHandle = 0; Capture = false; SyncToRect(); Invalidate(); return; }
            if (_dragging)
            {
                _dragging = false; Capture = false;
                if (_pendingDisableInsideDrag) { _pendingDisableInsideDrag = false; SetInsideDragEnabled(false); }
                SyncToRect(); Invalidate();
            }
        }

        private void FireButton(OverlayButton btn)
        {
            try
            {
                switch (btn)
                {
                    case OverlayButton.StopSave: if (StopSaveRequested != null) StopSaveRequested(); break;
                    case OverlayButton.Discard: if (DiscardRequested != null) DiscardRequested(); break;
                    case OverlayButton.Settings: if (SettingsRequested != null) SettingsRequested(); break;
                    case OverlayButton.Redraw: if (RedrawRequested != null) RedrawRequested(); break;
                    case OverlayButton.Close: if (CloseRequested != null) CloseRequested(); break;
                }
            }
            catch { }
        }

        private static Rectangle NormalizeRect(Rectangle r, int handle)
        {
            int minW = 20, minH = 20;
            int left = r.Left, top = r.Top, right = r.Right, bottom = r.Bottom;
            if (r.Width < minW) { if (handle == 1 || handle == 4) left = right - minW; else right = left + minW; }
            if (r.Height < minH) { if (handle == 1 || handle == 2) top = bottom - minH; else bottom = top + minH; }
            return Rectangle.FromLTRB(left, top, right, bottom);
        }

        private static Rectangle ClampToVirtualScreen(Rectangle r)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            if (r.Width > vs.Width) r.Width = vs.Width;
            if (r.Height > vs.Height) r.Height = vs.Height;
            int x = r.X; int y = r.Y;
            if (x < vs.Left) x = vs.Left;
            if (y < vs.Top) y = vs.Top;
            if (x + r.Width > vs.Right) x = vs.Right - r.Width;
            if (y + r.Height > vs.Bottom) y = vs.Bottom - r.Height;
            if (x < vs.Left) x = vs.Left;
            if (y < vs.Top) y = vs.Top;
            return new Rectangle(x, y, r.Width, r.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(KeyColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle r = _recordRectLocal;
            bool idle = (_mode == RecordingOverlayMode.IdleEdit);
            bool demonMode = (!idle && _recordRectScreen.Width == 666 && _recordRectScreen.Height == 666);

            Rectangle frame = new Rectangle(r.Left - 2, r.Top - 2, r.Width + 3, r.Height + 3);
            int cornerLen = 14;
            int midLen = 10;
            Color accent = idle ? Color.FromArgb(235, 245, 245, 245) : GetFrameAccentColor();
            Color dashColor = idle ? Color.FromArgb(170, 255, 255, 255) : Color.FromArgb(170, accent.R, accent.G, accent.B);

            using (Pen dashPen = new Pen(dashColor, 1))
            {
                dashPen.DashStyle = DashStyle.Custom;
                dashPen.DashPattern = new float[] { 2f, 4f };
                g.DrawRectangle(dashPen, frame);
            }

            using (Pen solidPen = new Pen(accent, 2))
            {
                g.DrawLine(solidPen, frame.Left, frame.Top, frame.Left + cornerLen, frame.Top);
                g.DrawLine(solidPen, frame.Left, frame.Top, frame.Left, frame.Top + cornerLen);
                g.DrawLine(solidPen, frame.Right - cornerLen, frame.Top, frame.Right, frame.Top);
                g.DrawLine(solidPen, frame.Right, frame.Top, frame.Right, frame.Top + cornerLen);
                g.DrawLine(solidPen, frame.Right - cornerLen, frame.Bottom, frame.Right, frame.Bottom);
                g.DrawLine(solidPen, frame.Right, frame.Bottom - cornerLen, frame.Right, frame.Bottom);
                g.DrawLine(solidPen, frame.Left, frame.Bottom, frame.Left + cornerLen, frame.Bottom);
                g.DrawLine(solidPen, frame.Left, frame.Bottom - cornerLen, frame.Left, frame.Bottom);

                int mx = frame.Left + frame.Width / 2;
                int my = frame.Top + frame.Height / 2;
                g.DrawLine(solidPen, mx - (midLen / 2), frame.Top, mx + (midLen / 2), frame.Top);
                g.DrawLine(solidPen, mx - (midLen / 2), frame.Bottom, mx + (midLen / 2), frame.Bottom);
                g.DrawLine(solidPen, frame.Left, my - (midLen / 2), frame.Left, my + (midLen / 2));
                g.DrawLine(solidPen, frame.Right, my - (midLen / 2), frame.Right, my + (midLen / 2));
            }

            if (idle)
            {
                DrawResizeHandle(g, frame.Left, frame.Top, true, true);
                DrawResizeHandle(g, frame.Right, frame.Top, false, true);
                DrawResizeHandle(g, frame.Right, frame.Bottom, false, false);
                DrawResizeHandle(g, frame.Left, frame.Bottom, true, false);
            }

            if (demonMode)
            {
                using (SolidBrush hornFill = new SolidBrush(Color.FromArgb(230, 255, 40, 40)))
                using (Pen hornPen = new Pen(Color.FromArgb(255, 255, 120, 120), 1))
                {
                    Point[] leftHorn = new Point[] { new Point(r.Left + 10, r.Top - 2), new Point(r.Left + 24, r.Top - 2), new Point(r.Left + 8, r.Top - 24) };
                    Point[] rightHorn = new Point[] { new Point(r.Right - 24, r.Top - 2), new Point(r.Right - 10, r.Top - 2), new Point(r.Right - 8, r.Top - 24) };
                    g.FillPolygon(hornFill, leftHorn);
                    g.DrawPolygon(hornPen, leftHorn);
                    g.FillPolygon(hornFill, rightHorn);
                    g.DrawPolygon(hornPen, rightHorn);
                }
            }

            if (!demonMode && !idle)
            {
                bool pending = (_mode == RecordingOverlayMode.PendingStart);
                string label = pending ? "WAIT" : "REC";
                string dimLabel = _recordRectScreen.Width.ToString() + " x " + _recordRectScreen.Height.ToString();
                using (Font f = new Font("Segoe UI", 8, FontStyle.Bold))
                using (Font dimFont = new Font("Segoe UI", 7, FontStyle.Regular))
                using (SolidBrush bg = new SolidBrush(pending ? Color.FromArgb(220, 210, 120, 20) : Color.FromArgb(210, 180, 30, 30)))
                using (SolidBrush fg = new SolidBrush(Color.White))
                using (SolidBrush dimFg = new SolidBrush(Color.FromArgb(220, 255, 220, 220)))
                using (SolidBrush dotBrush = new SolidBrush(pending ? Color.FromArgb(220, 255, 245, 200) : Color.FromArgb(_blinkOn ? 255 : 60, 255, 255, 255)))
                using (Pen badgeBorder = new Pen(pending ? Color.FromArgb(180, 255, 210, 120) : Color.FromArgb(160, 255, 120, 120), 1))
                {
                    SizeF sz = g.MeasureString(label, f);
                    SizeF dimSz = g.MeasureString(dimLabel, dimFont);
                    int dotSize = 7;
                    float padX = 6;
                    float padY = 3;
                    float totalW = padX + dotSize + 5 + sz.Width + padX;
                    float totalH = sz.Height + padY;
                    float lx = r.Left;
                    float ly = r.Top - totalH - 6;
                    if (ly < dimSz.Height + 4) ly = dimSz.Height + 4;

                    float dimX = lx;
                    float dimY = ly - dimSz.Height - 2;
                    if (dimY < 1) dimY = 1;
                    using (SolidBrush dimBg = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
                    {
                        g.FillRectangle(dimBg, dimX - 2, dimY - 1, dimSz.Width + 4, dimSz.Height + 2);
                    }
                    g.DrawString(dimLabel, dimFont, dimFg, dimX, dimY);

                    RectangleF badge = new RectangleF(lx, ly, totalW, totalH);
                    int radius = 4;
                    using (GraphicsPath path = RoundedRect(new Rectangle((int)badge.X, (int)badge.Y, (int)badge.Width, (int)badge.Height), radius))
                    {
                        g.FillPath(bg, path);
                        g.DrawPath(badgeBorder, path);
                    }

                    float dotX = lx + padX;
                    float dotY = ly + (totalH - dotSize) / 2f;
                    g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
                    g.DrawString(label, f, fg, dotX + dotSize + 5, ly + (padY / 2f));
                }
            }
            else if (idle)
            {
                string dimLabel = _recordRectScreen.Width.ToString() + " x " + _recordRectScreen.Height.ToString();
                using (Font dimFont = new Font("Segoe UI", 8, FontStyle.Regular))
                using (SolidBrush dimFg = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
                using (SolidBrush dimBg = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
                {
                    SizeF dimSz = g.MeasureString(dimLabel, dimFont);
                    float dimX = r.Left;
                    float dimY = r.Top - dimSz.Height - 8;
                    if (dimY < 1) dimY = 1;
                    g.FillRectangle(dimBg, dimX - 2, dimY - 1, dimSz.Width + 4, dimSz.Height + 2);
                    g.DrawString(dimLabel, dimFont, dimFg, dimX, dimY);
                }
            }

            DrawButtons(g);
            DrawHint(g, r, idle);
        }

        private void DrawResizeHandle(Graphics g, int cx, int cy, bool left, bool top)
        {
            int len = 12;
            int ox = left ? 1 : -1;
            int oy = top ? 1 : -1;
            using (Pen p = new Pen(Color.FromArgb(240, 70, 220, 90), 2))
            {
                g.DrawLine(p, cx, cy, cx + ox * len, cy);
                g.DrawLine(p, cx, cy, cx, cy + oy * len);
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 70, 220, 90)))
            {
                g.FillRectangle(b, cx - 2, cy - 2, 4, 4);
            }
        }

        private void DrawButtons(Graphics g)
        {
            if (_dragging || _resizing) return;
            DrawButton(g, OverlayButton.StopSave);
            DrawButton(g, OverlayButton.Settings);
            DrawButton(g, OverlayButton.Redraw);
            DrawButton(g, OverlayButton.Discard);
            DrawButton(g, OverlayButton.Close);
        }

        private void DrawButton(Graphics g, OverlayButton btn)
        {
            Rectangle r = GetButtonRect(btn);
            if (r.IsEmpty) return;
            bool disabled = (btn == OverlayButton.Discard && !(_mode == RecordingOverlayMode.Recording || _mode == RecordingOverlayMode.PendingStart));
            bool hover = (!disabled && _hoverButton == btn);
            bool pressed = (!disabled && _pressedButton == btn);
            int alpha = disabled ? 90 : (hover ? 245 : 200);

            Color baseBg = Color.FromArgb(20, 20, 20);
            Color hoverBg = Color.FromArgb(70, 70, 70);
            Color borderColor = Color.FromArgb(255, 255, 255);

            if (btn == OverlayButton.StopSave && _mode == RecordingOverlayMode.Recording)
            {
                baseBg = Color.FromArgb(35, 120, 55);
                hoverBg = Color.FromArgb(50, 155, 70);
                borderColor = Color.FromArgb(170, 255, 190);
            }
            else if (btn == OverlayButton.StopSave && _mode == RecordingOverlayMode.PendingStart)
            {
                baseBg = Color.FromArgb(170, 100, 20);
                hoverBg = Color.FromArgb(200, 130, 35);
                borderColor = Color.FromArgb(255, 210, 140);
            }
            else if (btn == OverlayButton.Discard)
            {
                baseBg = Color.FromArgb(135, 40, 40);
                hoverBg = Color.FromArgb(170, 55, 55);
                borderColor = Color.FromArgb(255, 170, 170);
            }

            Color bg = disabled ? Color.FromArgb(alpha, 20, 20, 20) : (hover ? Color.FromArgb(alpha, hoverBg.R, hoverBg.G, hoverBg.B) : Color.FromArgb(alpha, baseBg.R, baseBg.G, baseBg.B));
            Color border = Color.FromArgb(disabled ? 60 : (hover ? 255 : 140), borderColor.R, borderColor.G, borderColor.B);

            using (GraphicsPath path = RoundedRect(new Rectangle(r.X, r.Y, r.Width, r.Height), 5))
            using (SolidBrush b = new SolidBrush(bg))
            using (Pen p = new Pen(border, 1))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }

            int cx = r.Left + r.Width / 2;
            int cy = r.Top + r.Height / 2;
            Color iconColor = disabled ? Color.FromArgb(90, 160, 160, 160) : Color.White;
            using (Pen wp = new Pen(iconColor, 1.8f))
            using (SolidBrush wb = new SolidBrush(iconColor))
            {
                switch (btn)
                {
                    case OverlayButton.StopSave:
                        if (_mode == RecordingOverlayMode.IdleEdit)
                        {
                            using (SolidBrush red = new SolidBrush(Color.FromArgb(235, 220, 50, 50)))
                            using (Pen ring = new Pen(Color.FromArgb(255, 255, 255, 255), 1.2f))
                            {
                                g.FillEllipse(red, cx - 5, cy - 5, 10, 10);
                                g.DrawEllipse(ring, cx - 6, cy - 6, 12, 12);
                            }
                        }
                        else
                        {
                            int s = 12;
                            Rectangle sq = new Rectangle(cx - s / 2, cy - s / 2, s, s);
                            using (GraphicsPath sp = RoundedRect(sq, 2)) { g.FillPath(wb, sp); }
                        }
                        break;
                    case OverlayButton.Settings:
                        DrawGear(g, cx, cy, 5, wp, wb);
                        break;
                    case OverlayButton.Redraw:
                        {
                            int s = 10;
                            int left = cx - s / 2; int top = cy - s / 2; int right = left + s; int bottom = top + s;
                            using (Pen dp = new Pen(iconColor, 1.4f)) { dp.DashStyle = DashStyle.Custom; dp.DashPattern = new float[] { 1.5f, 1.5f }; g.DrawRectangle(dp, new Rectangle(left, top, s, s)); }
                            using (Pen ap = new Pen(iconColor, 1.2f))
                            {
                                int ay = top - 3; g.DrawLine(ap, left, ay, right, ay); g.DrawLine(ap, left, ay, left + 2, ay - 1); g.DrawLine(ap, left, ay, left + 2, ay + 1); g.DrawLine(ap, right, ay, right - 2, ay - 1); g.DrawLine(ap, right, ay, right - 2, ay + 1);
                                int ax = right + 3; g.DrawLine(ap, ax, top, ax, bottom); g.DrawLine(ap, ax, top, ax - 1, top + 2); g.DrawLine(ap, ax, top, ax + 1, top + 2); g.DrawLine(ap, ax, bottom, ax - 1, bottom - 2); g.DrawLine(ap, ax, bottom, ax + 1, bottom - 2);
                            }
                        }
                        break;
                    case OverlayButton.Discard:
                        {
                            int s = 5;
                            using (Pen xp = new Pen(iconColor, 1.8f))
                            {
                                g.DrawLine(xp, cx - s, cy - s, cx + s, cy + s);
                                g.DrawLine(xp, cx - s, cy + s, cx + s, cy - s);
                            }
                        }
                        break;
                    case OverlayButton.Close:
                        {
                            int s = 5;
                            using (Pen xp = new Pen(iconColor, 1.6f))
                            {
                                g.DrawLine(xp, cx - s, cy - s, cx + s, cy + s);
                                g.DrawLine(xp, cx - s, cy + s, cx + s, cy - s);
                            }
                        }
                        break;
                }
            }
        }

        private static void DrawGear(Graphics g, int cx, int cy, int r, Pen pen, Brush fill)
        {
            for (int i = 0; i < 6; i++)
            {
                double a = (Math.PI * 2.0 * i) / 6.0;
                float x1 = cx + (float)Math.Cos(a) * (r - 1);
                float y1 = cy + (float)Math.Sin(a) * (r - 1);
                float x2 = cx + (float)Math.Cos(a) * (r + 2);
                float y2 = cy + (float)Math.Sin(a) * (r + 2);
                g.DrawLine(pen, x1, y1, x2, y2);
            }
            g.DrawEllipse(pen, cx - (r - 1), cy - (r - 1), (r - 1) * 2, (r - 1) * 2);
            g.FillEllipse(fill, cx - 1.5f, cy - 1.5f, 3f, 3f);
        }

        private void DrawHint(Graphics g, Rectangle r, bool idle)
        {
            bool altHeld = _insideDragEnabled && !idle;
            if (altHeld)
            {
                using (SolidBrush arrowBrush = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                {
                    int cx = r.Left + r.Width / 2;
                    int cy = r.Top + r.Height / 2;
                    int s = 10; int o = 18;
                    Point[] up = new Point[] { new Point(cx, r.Top - o - s), new Point(cx - s, r.Top - o + s), new Point(cx + s, r.Top - o + s) };
                    Point[] down = new Point[] { new Point(cx, r.Bottom + o + s), new Point(cx - s, r.Bottom + o - s), new Point(cx + s, r.Bottom + o - s) };
                    Point[] leftArr = new Point[] { new Point(r.Left - o - s, cy), new Point(r.Left - o + s, cy - s), new Point(r.Left - o + s, cy + s) };
                    Point[] rightArr = new Point[] { new Point(r.Right + o + s, cy), new Point(r.Right + o - s, cy - s), new Point(r.Right + o - s, cy + s) };
                    g.FillPolygon(arrowBrush, up); g.FillPolygon(arrowBrush, down); g.FillPolygon(arrowBrush, leftArr); g.FillPolygon(arrowBrush, rightArr);
                }
                return;
            }

            string hint;
            if (_recordRectScreen.Width == 42 && _recordRectScreen.Height == 42)
                hint = (_lang == "ru") ? "Без паники" : "Don't Panic";
            else if (idle)
            {
                if (!string.IsNullOrEmpty(_frameHotkeyText))
                    hint = string.Format(UiStrings.T(_lang, "overlay.idleHint"), _hotkeyText, _frameHotkeyText);
                else
                    hint = string.Equals(_lang, "ru", StringComparison.OrdinalIgnoreCase)
                        ? ("Нажмите " + _hotkeyText + " для записи. Тяните зелёные углы для изменения размера. Esc — закрыть.")
                        : ("Press " + _hotkeyText + " to record. Drag green corners to resize. Esc to close.");
            }
            else
            {
                string move = string.IsNullOrWhiteSpace(_moveModifierText) ? "Alt" : _moveModifierText;
                if (string.Equals(_lang, "ru", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(_frameHotkeyText))
                        hint = string.Format("Enter или {1} = сохранить  |  Esc = отмена  |  {0} = стоп/сохранить  |  Удерживайте {2} + перетащить", _hotkeyText, _frameHotkeyText, move);
                    else
                        hint = string.Format("Enter = сохранить  |  Esc = отмена  |  {0} = стоп/сохранить  |  Удерживайте {1} + перетащить", _hotkeyText, move);
                }
                else
                {
                    if (!string.IsNullOrEmpty(_frameHotkeyText))
                        hint = string.Format("Enter or {1} = save  |  Esc = cancel  |  {0} = stop/save  |  Hold {2} + drag to move", _hotkeyText, _frameHotkeyText, move);
                    else
                        hint = string.Format("Enter = save  |  Esc = cancel  |  {0} = stop/save  |  Hold {1} + drag to move", _hotkeyText, move);
                }
            }

            using (Font hf = new Font("Segoe UI", 9, FontStyle.Bold))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(32, 32, 32)))
            using (Pen border = new Pen(Color.FromArgb(90, 90, 90)))
            {
                Size ts = TextRenderer.MeasureText(hint, hf, new Size(1200, 200), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                float padX = 10f; float padY = 5f;
                float textW = ts.Width + 2f; float textH = ts.Height + 2f;
                float hx2 = r.Left + (r.Width - textW) / 2f;
                float hy2 = r.Bottom + 8;
                float boxW = textW + padX * 2; float boxH = textH + padY * 2;
                if (hy2 + boxH > Height - 2) hy2 = r.Top - boxH - 8;
                if (hx2 - padX < 2) hx2 = 2 + padX;
                if (hx2 + textW + padX > Width - 2) hx2 = Width - 2 - textW - padX;
                Rectangle box = new Rectangle((int)(hx2 - padX), (int)(hy2 - padY), (int)boxW, (int)boxH);
                g.FillRectangle(bg, box);
                g.DrawRectangle(border, box);
                Rectangle textRect = new Rectangle((int)hx2, (int)hy2, (int)textW + 2, (int)textH + 2);
                TextRenderer.DrawText(g, hint, hf, textRect, Color.FromArgb(245, 255, 255, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
            }
        }

        private Color GetFrameAccentColor()
        {
            if (_mode == RecordingOverlayMode.PendingStart)
                return Color.FromArgb(245, 255, 160, 40);
            if (_recordRectScreen.Width == 666 && _recordRectScreen.Height == 666)
                return Color.FromArgb(245, 255, 40, 40);
            if ((_recordRectScreen.Width == 420 && _recordRectScreen.Height == 420) || (_recordRectScreen.Width == 228 && _recordRectScreen.Height == 228))
            {
                Color[] colors = new Color[]
                {
                    Color.FromArgb(235, 190, 70, 255),
                    Color.FromArgb(235, 255, 60, 80),
                    Color.FromArgb(235, 70, 255, 120)
                };
                double speed = 0.02;
                double p = (_animTick * speed) % colors.Length;
                int i = (int)Math.Floor(p);
                int j = (i + 1) % colors.Length;
                double t = p - i;
                t = t * t * (3 - 2 * t);
                int r = (int)(colors[i].R + (colors[j].R - colors[i].R) * t);
                int g = (int)(colors[i].G + (colors[j].G - colors[i].G) * t);
                int b = (int)(colors[i].B + (colors[j].B - colors[i].B) * t);
                return Color.FromArgb(235, r, g, b);
            }
            return Color.FromArgb(235, 255, 60, 60);
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            Rectangle arc = new Rectangle(r.X, r.Y, d, d);
            path.AddArc(arc, 180, 90);
            arc.X = r.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = r.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = r.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { if (_blinkTimer != null) { _blinkTimer.Stop(); _blinkTimer.Dispose(); } } catch { }
            }
            base.Dispose(disposing);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
    }
}
