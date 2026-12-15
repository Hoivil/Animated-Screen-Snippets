using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GifRec
{
    // Dim overlay over the whole screen with a hole for the recording area.
    internal sealed class RecordingOverlay : Form
    {
        private Rectangle _recordRectScreen;
        private Rectangle _recordRectLocal;
        private readonly RecordingBorderForm _border;

        public event Action<Rectangle> RecordingAreaMoved;

        public RecordingOverlay(Rectangle recordRectScreen)
        {
            _recordRectScreen = recordRectScreen;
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

            _border = new RecordingBorderForm(recordRectScreen);
            _border.RecordingAreaMoved += (r) =>
            {
                _recordRectScreen = r;
                UpdateHole();
                var h = RecordingAreaMoved;
                if (h != null) h(r);
            };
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
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (_border != null && !_border.IsDisposed) _border.Close(); } catch { }
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { if (_border != null && !_border.IsDisposed) _border.Dispose(); } catch { }
            }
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
        private readonly string _moveHintText;
        private readonly string _lang;

        public event Action<Rectangle> RecordingAreaMoved;

        private Rectangle _widthLabelRectLocal;
        private Rectangle _heightLabelRectLocal;

        public RecordingBorderForm(Rectangle recordRectScreen)
        {
            _recordRectScreen = recordRectScreen;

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
                if (!IsDisposed) Invalidate();
            };

            SyncToRect();
            _blinkTimer.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // No erase
        }

        private void SyncToRect()
        {
            int extraTop = 64; // room for width label above frame
            int extraBottom = 64; // room for hint below frame
            int extraSides = Math.Max(50, (760 - _recordRectScreen.Width) / 2); // ensure hint fits regardless of frame size
            Rectangle outer = new Rectangle(
                _recordRectScreen.X - _pad - extraSides,
                _recordRectScreen.Y - _pad - extraTop,
                _recordRectScreen.Width + (_pad + extraSides) * 2,
                _recordRectScreen.Height + _pad * 2 + extraTop + extraBottom);

            Bounds = outer;
            _recordRectLocal = new Rectangle(_pad + extraSides, _pad + extraTop, _recordRectScreen.Width, _recordRectScreen.Height);

            // Width label rect (above frame, centered)
            _widthLabelRectLocal = new Rectangle(_recordRectLocal.Left + (_recordRectLocal.Width / 2) - 40, _recordRectLocal.Top - 26, 80, 22);
            if (_widthLabelRectLocal.Y < 0) _widthLabelRectLocal = new Rectangle(_widthLabelRectLocal.X, _recordRectLocal.Top + 2, 80, 22);

            // Height label rect (left or right of frame)
            int hLabelX = _recordRectLocal.Left - 42;
            if (hLabelX < 2)
            {
                hLabelX = _recordRectLocal.Right + 6;
            }
            _heightLabelRectLocal = new Rectangle(hLabelX, _recordRectLocal.Top + (_recordRectLocal.Height / 2) - 30, 40, 60);

            Rectangle borderOuter = new Rectangle(_recordRectLocal.X - _pad, _recordRectLocal.Y - _pad, _recordRectLocal.Width + _pad * 2, _recordRectLocal.Height + _pad * 2);
            Rectangle inner = new Rectangle(_recordRectLocal.X, _recordRectLocal.Y, _recordRectLocal.Width, _recordRectLocal.Height);
            int hintW = 700;
            int hintH = 56;
            int hintX = _recordRectLocal.Left + (_recordRectLocal.Width - hintW) / 2;
            Rectangle hintRect = new Rectangle(hintX, _recordRectLocal.Bottom + 2, hintW, hintH);

            Region rgn = new Region(borderOuter);
            rgn.Exclude(inner);
            rgn.Union(_widthLabelRectLocal);
            rgn.Union(_heightLabelRectLocal);
            rgn.Union(hintRect);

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

            // When Alt is held, allow grabbing anywhere inside the frame.
            if (_insideDragEnabled)
            {
                rgn.Union(inner);
                rgn.Union(new Rectangle(_recordRectLocal.Left, _recordRectLocal.Bottom + 2, Math.Max(120, _recordRectLocal.Width), 28));
                rgn.Union(new Rectangle(_recordRectLocal.Left, _recordRectLocal.Top - 30, Math.Max(120, _recordRectLocal.Width), 28));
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
            try
            {
                SyncToRect();
                if (enabled) BringToFront();
            }
            catch { }
        }

        public void MoveTo(Rectangle recordRectScreen)
        {
            if (IsDisposed) return;
            _recordRectScreen = recordRectScreen;
            SyncToRect();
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

        [DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { SetWindowDisplayAffinity(this.Handle, WDA_EXCLUDEFROMCAPTURE); } catch { }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragStartScreen = Cursor.Position;
                _dragStartRect = _recordRectScreen;
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging) return;

            Point p = Cursor.Position;
            int dx = p.X - _dragStartScreen.X;
            int dy = p.Y - _dragStartScreen.Y;

            Rectangle nr = new Rectangle(_dragStartRect.X + dx, _dragStartRect.Y + dy, _dragStartRect.Width, _dragStartRect.Height);
            nr = ClampToVirtualScreen(nr);
            if (nr.Location == _recordRectScreen.Location) return;

            _recordRectScreen = nr;
            SyncToRect();
            var h = RecordingAreaMoved;
            if (h != null) h(_recordRectScreen);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = false;
                Capture = false;
                if (_pendingDisableInsideDrag)
                {
                    _pendingDisableInsideDrag = false;
                    SetInsideDragEnabled(false);
                }
            }
        }

        private static Rectangle ClampToVirtualScreen(Rectangle r)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            int x = r.X;
            int y = r.Y;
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

            Rectangle frame = new Rectangle(r.Left - 2, r.Top - 2, r.Width + 3, r.Height + 3);
            int cornerLen = 14;
            int midLen = 10;
            Color accent = GetFrameAccentColor();
            Color dashColor = Color.FromArgb(170, accent.R, accent.G, accent.B);

            // Dotted/dashed base lines
            using (Pen dashPen = new Pen(dashColor, 1))
            {
                dashPen.DashStyle = DashStyle.Custom;
                dashPen.DashPattern = new float[] { 2f, 4f };
                g.DrawRectangle(dashPen, frame);
            }

            // Solid corners and mid-side marks
            using (Pen solidPen = new Pen(accent, 2))
            {
                // Top-left
                g.DrawLine(solidPen, frame.Left, frame.Top, frame.Left + cornerLen, frame.Top);
                g.DrawLine(solidPen, frame.Left, frame.Top, frame.Left, frame.Top + cornerLen);
                // Top-right
                g.DrawLine(solidPen, frame.Right - cornerLen, frame.Top, frame.Right, frame.Top);
                g.DrawLine(solidPen, frame.Right, frame.Top, frame.Right, frame.Top + cornerLen);
                // Bottom-right
                g.DrawLine(solidPen, frame.Right - cornerLen, frame.Bottom, frame.Right, frame.Bottom);
                g.DrawLine(solidPen, frame.Right, frame.Bottom - cornerLen, frame.Right, frame.Bottom);
                // Bottom-left
                g.DrawLine(solidPen, frame.Left, frame.Bottom, frame.Left + cornerLen, frame.Bottom);
                g.DrawLine(solidPen, frame.Left, frame.Bottom - cornerLen, frame.Left, frame.Bottom);

                // Mid marks
                int mx = frame.Left + frame.Width / 2;
                int my = frame.Top + frame.Height / 2;
                g.DrawLine(solidPen, mx - (midLen / 2), frame.Top, mx + (midLen / 2), frame.Top);       // top middle
                g.DrawLine(solidPen, mx - (midLen / 2), frame.Bottom, mx + (midLen / 2), frame.Bottom); // bottom middle
                g.DrawLine(solidPen, frame.Left, my - (midLen / 2), frame.Left, my + (midLen / 2));     // left middle
                g.DrawLine(solidPen, frame.Right, my - (midLen / 2), frame.Right, my + (midLen / 2));   // right middle
            }



            bool demonMode = (_recordRectScreen.Width == 666 && _recordRectScreen.Height == 666);
            if (demonMode)
            {
                // Little horns on top corners
                using (SolidBrush hornFill = new SolidBrush(Color.FromArgb(230, 255, 40, 40)))
                using (Pen hornPen = new Pen(Color.FromArgb(255, 255, 120, 120), 1))
                {
                    Point[] leftHorn = new Point[]
                    {
                        new Point(r.Left + 10, r.Top - 2),
                        new Point(r.Left + 24, r.Top - 2),
                        new Point(r.Left + 8, r.Top - 24)
                    };
                    Point[] rightHorn = new Point[]
                    {
                        new Point(r.Right - 24, r.Top - 2),
                        new Point(r.Right - 10, r.Top - 2),
                        new Point(r.Right - 8, r.Top - 24)
                    };
                    g.FillPolygon(hornFill, leftHorn);
                    g.DrawPolygon(hornPen, leftHorn);
                    g.FillPolygon(hornFill, rightHorn);
                    g.DrawPolygon(hornPen, rightHorn);
                }
            }

            // REC badge with blinking dot + small dimensions (hidden in demon mode)
            if (!demonMode)
            {
            string label = "REC";
            string dimLabel = _recordRectScreen.Width.ToString() + " x " + _recordRectScreen.Height.ToString();
            using (Font f = new Font("Segoe UI", 8, FontStyle.Bold))
            using (Font dimFont = new Font("Segoe UI", 7, FontStyle.Regular))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(210, 180, 30, 30)))
            using (SolidBrush fg = new SolidBrush(Color.White))
            using (SolidBrush dimFg = new SolidBrush(Color.FromArgb(220, 255, 220, 220)))
            using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(_blinkOn ? 255 : 60, 255, 255, 255)))
            using (Pen badgeBorder = new Pen(Color.FromArgb(160, 255, 120, 120), 1))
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

                // small dimensions above badge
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

            // Show hint before Alt is held; hide when Alt is held.
            if (!_insideDragEnabled)
            {
                string hint = _moveHintText ?? "Hold ALT + left mouse button, then drag inside the frame to move";
                if (_recordRectScreen.Width == 42 && _recordRectScreen.Height == 42)
                {
                    hint = (_lang == "ru") ? "Без паники" : "Don't Panic";
                }
                using (Font hf = new Font("Segoe UI", 9, FontStyle.Bold))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
                {
                    Size ts = TextRenderer.MeasureText(hint, hf, new Size(1200, 200), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                    float padX = 12f;
                    float padY = 6f;
                    float textW = ts.Width + 2f;
                    float textH = ts.Height + 2f;
                    float hx2 = r.Left + (r.Width - textW) / 2f;
                    float hy2 = r.Bottom + 8;
                    float boxW = textW + padX * 2;
                    float boxH = textH + padY * 2;
                    if (hy2 + boxH > Height - 2) hy2 = r.Top - boxH - 8; // flip above if no space
                    if (hx2 - padX < 2) hx2 = 2 + padX;
                    if (hx2 + textW + padX > Width - 2) hx2 = Width - 2 - textW - padX;
                    g.FillRectangle(bg, hx2 - padX, hy2 - padY, boxW, boxH);
                    Rectangle textRect = new Rectangle((int)hx2, (int)hy2, (int)textW + 2, (int)textH + 2);
                    TextRenderer.DrawText(g, hint, hf, textRect, Color.FromArgb(230, 255, 255, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
                }
            }
            else
            {
                // White transparent arrows outside the frame sides when Alt is held.
                using (SolidBrush arrowBrush = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                {
                    int cx = r.Left + r.Width / 2;
                    int cy = r.Top + r.Height / 2;
                    int s = 10;   // arrow size
                    int o = 18;   // offset outside frame

                    // Up
                    Point[] up = new Point[] {
                        new Point(cx, r.Top - o - s),
                        new Point(cx - s, r.Top - o + s),
                        new Point(cx + s, r.Top - o + s)
                    };
                    // Down
                    Point[] down = new Point[] {
                        new Point(cx, r.Bottom + o + s),
                        new Point(cx - s, r.Bottom + o - s),
                        new Point(cx + s, r.Bottom + o - s)
                    };
                    // Left
                    Point[] leftArr = new Point[] {
                        new Point(r.Left - o - s, cy),
                        new Point(r.Left - o + s, cy - s),
                        new Point(r.Left - o + s, cy + s)
                    };
                    // Right
                    Point[] rightArr = new Point[] {
                        new Point(r.Right + o + s, cy),
                        new Point(r.Right + o - s, cy - s),
                        new Point(r.Right + o - s, cy + s)
                    };

                    g.FillPolygon(arrowBrush, up);
                    g.FillPolygon(arrowBrush, down);
                    g.FillPolygon(arrowBrush, leftArr);
                    g.FillPolygon(arrowBrush, rightArr);
                }
            }
        }

        private Color GetFrameAccentColor()
        {
            if (_recordRectScreen.Width == 666 && _recordRectScreen.Height == 666)
            {
                return Color.FromArgb(245, 255, 40, 40);
            }
            if ((_recordRectScreen.Width == 420 && _recordRectScreen.Height == 420) || (_recordRectScreen.Width == 228 && _recordRectScreen.Height == 228))
            {
                // Slow smooth cycle: violet -> red -> green -> violet
                Color[] colors = new Color[]
                {
                    Color.FromArgb(235, 190, 70, 255), // violet
                    Color.FromArgb(235, 255, 60, 80),  // red
                    Color.FromArgb(235, 70, 255, 120)  // green
                };
                double speed = 0.02;
                double p = (_animTick * speed) % colors.Length;
                int i = (int)Math.Floor(p);
                int j = (i + 1) % colors.Length;
                double t = p - i;
                // smoothstep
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
