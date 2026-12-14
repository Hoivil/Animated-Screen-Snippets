using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GifMaker
{
    internal sealed class SelectionOverlay : Form
    {
        public event EventHandler SelectionCancelled;
        public event EventHandler SelectionCompleted;

        private readonly Bitmap _screenshot;
        private readonly Bitmap _darkened;
        private Point _dragStart;
        private Point _dragCurrent;
        private bool _dragging;
        private bool _hasSelection;

        public Rectangle SelectedRegion { get; private set; }

        public SelectionOverlay()
        {
            Rectangle vs = SystemInformation.VirtualScreen;

            _screenshot = new Bitmap(vs.Width, vs.Height);
            using (Graphics g = Graphics.FromImage(_screenshot))
            {
                g.CopyFromScreen(vs.Left, vs.Top, 0, 0, _screenshot.Size, CopyPixelOperation.SourceCopy);
            }

            _darkened = new Bitmap(vs.Width, vs.Height);
            using (Graphics g = Graphics.FromImage(_darkened))
            {
                g.DrawImageUnscaled(_screenshot, 0, 0);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(165, 0, 0, 0)))
                {
                    g.FillRectangle(b, 0, 0, _darkened.Width, _darkened.Height);
                }
            }

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = vs;
            TopMost = true;
            ShowInTaskbar = false;
            Cursor = Cursors.Cross;
            DoubleBuffered = true;
            BackColor = Color.Black;
            KeyPreview = true;
        }

        public void ShowOverlay()
        {
            Show();
            Activate();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                CancelSelection();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                CancelSelection();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _hasSelection = false;
                _dragStart = e.Location;
                _dragCurrent = e.Location;
                Capture = true;
                Invalidate();
            }
            else if (e.Button == MouseButtons.Right)
            {
                CancelSelection();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                _dragCurrent = e.Location;
                _hasSelection = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging && e.Button == MouseButtons.Left)
            {
                _dragging = false;
                Capture = false;
                _dragCurrent = e.Location;
                _hasSelection = true;

                Rectangle r = GetSelectionRect();
                if (r.Width < 2 || r.Height < 2)
                {
                    // Too small, treat as cancel.
                    CancelSelection();
                    return;
                }

                // Convert to screen coordinates (virtual screen may have negative origin).
                Rectangle vs = SystemInformation.VirtualScreen;
                SelectedRegion = new Rectangle(r.Left + vs.Left, r.Top + vs.Top, r.Width, r.Height);

                var handler = SelectionCompleted;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        private void CancelSelection()
        {
            if (IsDisposed) return;
            var handler = SelectionCancelled;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private Rectangle GetSelectionRect()
        {
            int x1 = Math.Min(_dragStart.X, _dragCurrent.X);
            int y1 = Math.Min(_dragStart.Y, _dragCurrent.Y);
            int x2 = Math.Max(_dragStart.X, _dragCurrent.X);
            int y2 = Math.Max(_dragStart.Y, _dragCurrent.Y);

            // Clamp to bounds
            x1 = Math.Max(0, Math.Min(x1, _darkened.Width - 1));
            y1 = Math.Max(0, Math.Min(y1, _darkened.Height - 1));
            x2 = Math.Max(0, Math.Min(x2, _darkened.Width));
            y2 = Math.Max(0, Math.Min(y2, _darkened.Height));

            return new Rectangle(x1, y1, Math.Max(0, x2 - x1), Math.Max(0, y2 - y1));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            // Draw darkened background
            g.DrawImageUnscaled(_darkened, 0, 0);

            if (_hasSelection)
            {
                Rectangle r = GetSelectionRect();
                if (r.Width > 0 && r.Height > 0)
                {
                    // Reveal the original (undarkened) area inside selection
                    g.DrawImage(_screenshot, r, r, GraphicsUnit.Pixel);

                    // Border
                    using (Pen pen = new Pen(Color.FromArgb(255, 255, 80, 80), 2))
                    {
                        g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
                    }

                    // Size label
                    string label = r.Width + " x " + r.Height;
                    using (Font f = new Font("Segoe UI", 10, FontStyle.Bold))
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
                    using (SolidBrush fg = new SolidBrush(Color.White))
                    {
                        SizeF sz = g.MeasureString(label, f);
                        float lx = r.X;
                        float ly = r.Y - sz.Height - 4;
                        if (ly < 0) ly = r.Y + 4;
                        g.FillRectangle(bg, lx, ly, sz.Width + 6, sz.Height + 2);
                        g.DrawString(label, f, fg, lx + 3, ly + 1);
                    }
                }
            }
            else
            {
                // Hint text
                string hint = "Drag to select area. Esc to cancel.";
                using (Font f = new Font("Segoe UI", 14, FontStyle.Bold))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
                using (SolidBrush fg = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    Rectangle rc = ClientRectangle;
                    SizeF sz = g.MeasureString(hint, f);
                    RectangleF box = new RectangleF((rc.Width - sz.Width) / 2 - 10, 20, sz.Width + 20, sz.Height + 10);
                    g.FillRectangle(bg, box);
                    g.DrawString(hint, f, fg, box, sf);
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            try { _screenshot.Dispose(); } catch { }
            try { _darkened.Dispose(); } catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { if (_screenshot != null) _screenshot.Dispose(); } catch { }
                try { if (_darkened != null) _darkened.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
