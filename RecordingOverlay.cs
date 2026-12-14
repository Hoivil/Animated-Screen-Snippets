using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GifMaker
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

        public void ShowOverlay()
        {
            Show();
            _border.Show();
            _border.BringToFront();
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
        private Rectangle _handleRectLocal;
        private bool _dragging;
        private Point _dragStartScreen;
        private Rectangle _dragStartRect;
        private readonly int _pad = 4;
        private static readonly Color KeyColor = Color.FromArgb(1, 0, 1);

        public event Action<Rectangle> RecordingAreaMoved;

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

            SyncToRect();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // No erase
        }

        private void SyncToRect()
        {
            int extraTop = 28; // room for handle above frame
            Rectangle outer = new Rectangle(
                _recordRectScreen.X - _pad,
                _recordRectScreen.Y - _pad - extraTop,
                _recordRectScreen.Width + _pad * 2,
                _recordRectScreen.Height + _pad * 2 + extraTop);

            Bounds = outer;
            _recordRectLocal = new Rectangle(_pad, _pad + extraTop, _recordRectScreen.Width, _recordRectScreen.Height);

            int hs = 24;
            int hx = _recordRectLocal.Left + (_recordRectLocal.Width - hs) / 2;
            int hy = _recordRectLocal.Top - hs - 2;
            if (hy < 0) hy = 0;
            _handleRectLocal = new Rectangle(hx, hy, hs, hs);

            Region outerR = new Region(new Rectangle(0, 0, Width, Height));
            Region innerR = new Region(new Rectangle(_recordRectLocal.X, _recordRectLocal.Y, _recordRectLocal.Width, _recordRectLocal.Height));
            outerR.Exclude(innerR);
            outerR.Union(_handleRectLocal);
            Region old = Region;
            Region = outerR;
            if (old != null) old.Dispose();
            innerR.Dispose();

            Invalidate();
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

            using (Pen pen = new Pen(Color.FromArgb(230, 255, 60, 60), 2))
            {
                g.DrawRectangle(pen, r.Left - 2, r.Top - 2, r.Width + 3, r.Height + 3);
            }

            string label = "REC";
            using (Font f = new Font("Segoe UI", 8, FontStyle.Bold))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(200, 180, 30, 30)))
            using (SolidBrush fg = new SolidBrush(Color.White))
            {
                SizeF sz = g.MeasureString(label, f);
                float lx = r.Left;
                float ly = r.Top - sz.Height - 2;
                if (ly < 2) ly = 2;
                g.FillRectangle(bg, lx, ly, sz.Width + 6, sz.Height + 2);
                g.DrawString(label, f, fg, lx + 3, ly + 1);
            }

            DrawMoveHandle(g, _handleRectLocal);
        }

        private static void DrawMoveHandle(Graphics g, Rectangle hr)
        {
            if (hr.Width <= 0 || hr.Height <= 0) return;

            using (SolidBrush bg = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
            using (Pen border = new Pen(Color.FromArgb(120, 255, 255, 255), 1))
            {
                int radius = 5;
                using (GraphicsPath path = RoundedRect(hr, radius))
                {
                    g.FillPath(bg, path);
                    g.DrawPath(border, path);
                }
            }

            int cx = hr.Left + hr.Width / 2;
            int cy = hr.Top + hr.Height / 2;
            int arm = 7;
            int head = 3;

            using (Pen p = new Pen(Color.FromArgb(170, 255, 255, 255), 1.5f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;

                g.DrawLine(p, cx, cy - arm, cx, cy + arm);
                g.DrawLine(p, cx - arm, cy, cx + arm, cy);

                g.DrawLine(p, cx, cy - arm, cx - head, cy - arm + head);
                g.DrawLine(p, cx, cy - arm, cx + head, cy - arm + head);
                g.DrawLine(p, cx, cy + arm, cx - head, cy + arm - head);
                g.DrawLine(p, cx, cy + arm, cx + head, cy + arm - head);
                g.DrawLine(p, cx - arm, cy, cx - arm + head, cy - head);
                g.DrawLine(p, cx - arm, cy, cx - arm + head, cy + head);
                g.DrawLine(p, cx + arm, cy, cx + arm - head, cy - head);
                g.DrawLine(p, cx + arm, cy, cx + arm - head, cy + head);
            }

            using (SolidBrush dot = new SolidBrush(Color.FromArgb(180, 255, 255, 255)))
            {
                g.FillEllipse(dot, cx - 1.5f, cy - 1.5f, 3f, 3f);
            }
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

        protected override bool ShowWithoutActivation { get { return true; } }
    }
}
