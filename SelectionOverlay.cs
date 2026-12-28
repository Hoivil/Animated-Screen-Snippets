using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AnimatedScreenSnippets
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
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Draw darkened background
            g.DrawImageUnscaled(_darkened, 0, 0);

            if (_hasSelection)
            {
                Rectangle r = GetSelectionRect();
                if (r.Width > 0 && r.Height > 0)
                {
                    // Reveal the original (undarkened) area inside selection
                    g.DrawImage(_screenshot, r, r, GraphicsUnit.Pixel);

                    // Border (same style as recording frame, but white while drawing)
                    Rectangle frame = new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1);
                    int cornerLen = 14;
                    int midLen = 10;

                    using (Pen dashPen = new Pen(Color.FromArgb(170, 255, 255, 255), 1))
                    {
                        dashPen.DashStyle = DashStyle.Custom;
                        dashPen.DashPattern = new float[] { 2f, 4f };
                        g.DrawRectangle(dashPen, frame);
                    }

                    using (Pen solidPen = new Pen(Color.FromArgb(235, 255, 255, 255), 2))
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
                        g.DrawLine(solidPen, mx - (midLen / 2), frame.Top, mx + (midLen / 2), frame.Top);
                        g.DrawLine(solidPen, mx - (midLen / 2), frame.Bottom, mx + (midLen / 2), frame.Bottom);
                        g.DrawLine(solidPen, frame.Left, my - (midLen / 2), frame.Left, my + (midLen / 2));
                        g.DrawLine(solidPen, frame.Right, my - (midLen / 2), frame.Right, my + (midLen / 2));
                    }

                    DrawDimensionLabels(g, r, ClientRectangle);
                }
            }
            else
            {
                // Hint text on each monitor (top-middle)
                AppSettings s = null;
                try { s = AppSettings.Load(); } catch { }
                string lang = (s != null) ? s.Language : "en";
                string hint = UiStrings.T(lang, "overlay.hint");
                string hintAlt = UiStrings.T(lang, "overlay.hintAlt");
                string hintFolder = UiStrings.T(lang, "overlay.hintFolder");
                string hintMouse = UiStrings.T(lang, "overlay.hintMouse");
                string folder = (s != null) ? s.ResolveOutputFolder() : "";
                string dither = (s != null && s.Dithering) ? (lang == "ru" ? "вкл" : "on") : (lang == "ru" ? "выкл" : "off");
                string palette = (s != null) ? s.PaletteMode : "Global";
                if (lang == "ru") palette = (palette == "PerFrame") ? "Per-frame" : "Global";
                string current = (s != null)
                    ? string.Format(UiStrings.T(lang, "overlay.hintCurrent"), s.Fps, s.CaptureScalePercent, s.Encoder, dither, palette)
                    : "";
                string maxTimeLine = (s != null)
                    ? string.Format(UiStrings.T(lang, "overlay.hintMaxTime"), s.MaxDurationSeconds)
                    : "";
                string folderLine = string.Format(UiStrings.T(lang, "overlay.hintFolderCurrent"), folder);

                using (Font f = new Font("Segoe UI", 14, FontStyle.Bold))
                using (Font f2 = new Font("Segoe UI", 10, FontStyle.Regular))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
                using (SolidBrush fg = new SolidBrush(Color.White))
                using (SolidBrush fg2 = new SolidBrush(Color.FromArgb(230, 230, 230, 230)))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Near;

                    Rectangle vs = SystemInformation.VirtualScreen;
                    Screen[] screens = Screen.AllScreens;
                    for (int i = 0; i < screens.Length; i++)
                    {
                        Rectangle sb = screens[i].Bounds;
                        Rectangle local = new Rectangle(sb.X - vs.X, sb.Y - vs.Y, sb.Width, sb.Height);

                        string[] lines = new string[] { hintAlt, hintMouse, hintFolder, folderLine, current, maxTimeLine };
                        SizeF szMain = g.MeasureString(hint, f);
                        float maxW = szMain.Width;
                        for (int li = 0; li < lines.Length; li++)
                        {
                            SizeF sz = g.MeasureString(lines[li], f2);
                            if (sz.Width > maxW) maxW = sz.Width;
                        }

                        float padX = 18f;
                        float padY = 10f;
                        float lineGap = 4f;
                        float boxW = maxW + padX * 2;
                        float boxH = padY + szMain.Height + 8 + (lines.Length * (f2.GetHeight(g) + lineGap)) + padY;
                        float boxX = local.Left + (local.Width - boxW) / 2f;
                        float boxY = local.Top + 20;
                        RectangleF box = new RectangleF(boxX, boxY, boxW, boxH);
                        g.FillRectangle(bg, box);

                        float y = boxY + padY;
                        RectangleF mainRect = new RectangleF(boxX, y, boxW, szMain.Height + 2);
                        g.DrawString(hint, f, fg, mainRect, sf);
                        y += szMain.Height + 8;

                        for (int li = 0; li < lines.Length; li++)
                        {
                            RectangleF lineRect = new RectangleF(boxX, y, boxW, f2.GetHeight(g) + 2);
                            g.DrawString(lines[li], f2, fg2, lineRect, sf);
                            y += f2.GetHeight(g) + lineGap;
                        }
                    }
                }
            }
        }

        private static void DrawDimensionLabels(Graphics g, Rectangle r, Rectangle bounds)
        {
            string wText = r.Width.ToString();
            string hText = r.Height.ToString();

            using (Font f = new Font("Segoe UI", 12, FontStyle.Bold))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
            using (SolidBrush fg = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            {
                // Width label (horizontal, top side)
                SizeF wSize = g.MeasureString(wText, f);
                float wx = r.X + (r.Width - wSize.Width) / 2f;
                float wy = r.Y - wSize.Height - 4;
                if (wy < bounds.Top + 2)
                {
                    // Keep it above when possible; don't mash into tiny frame.
                    float above = bounds.Top + 2;
                    wy = above;
                }
                g.FillRectangle(bg, wx - 3, wy - 1, wSize.Width + 6, wSize.Height + 2);
                g.DrawString(wText, f, fg, wx, wy);

                // Height label (vertical, left side)
                SizeF hSize = g.MeasureString(hText, f);
                float hx = r.X - hSize.Height - 6; // left of frame (outside)
                float hy = r.Y + (r.Height + hSize.Width) / 2f; // centered
                if (hx < bounds.Left + 2)
                {
                    // flip to right side (outside) instead of squeezing inside frame
                    float right = r.X + r.Width + 4;
                    if (right + hSize.Height <= bounds.Right - 2) hx = right;
                    else hx = bounds.Left + 2;
                }
                // clamp vertical position only when there's room
                if (hSize.Width <= bounds.Height - 4)
                {
                    if (hy - hSize.Width < bounds.Top + 2) hy = bounds.Top + 2 + hSize.Width;
                    if (hy > bounds.Bottom - 2) hy = bounds.Bottom - 2;
                }

                GraphicsState state = g.Save();
                try
                {
                    g.TranslateTransform(hx, hy);
                    g.RotateTransform(-90f);
                    // Draw at origin after transform
                    // Background
                    g.FillRectangle(bg, -2, -2, hSize.Width + 4, hSize.Height + 2);
                    g.DrawString(hText, f, fg, 0, 0);
                }
                finally
                {
                    g.Restore(state);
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
