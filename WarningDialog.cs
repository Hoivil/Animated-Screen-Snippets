using System;
using System.Drawing;
using System.Windows.Forms;

namespace AnimatedScreenSnippets
{
    internal enum WarningChoice
    {
        Cancel,
        ContinueAnyway,
        LowerFps
    }

    internal sealed class BigAreaWarningDialog : Form
    {
        public WarningChoice Choice { get; private set; }

        public BigAreaWarningDialog(Rectangle rect, int currentFps) : this(rect, currentFps, "en")
        {
        }

        public BigAreaWarningDialog(Rectangle rect, int currentFps, string lang) : this(rect, currentFps, lang, "gif", 30, 100)
        {
        }

        public BigAreaWarningDialog(Rectangle rect, int currentFps, string lang, string outputFormat, int maxDurationSeconds, int scalePercent)
        {
            Choice = WarningChoice.Cancel;

            long pixels = (long)rect.Width * (long)rect.Height;
            double mp = pixels / 1000000.0;
            int scale = Math.Max(1, Math.Min(100, scalePercent));
            long scaledPixels = Math.Max(1, (pixels * scale / 100L * scale / 100L));
            string fmt = AppSettings.NormalizeOutputFormat(outputFormat);
            bool isGif = fmt == "gif";

            // Rough estimates (intentionally conservative/simple)
            double rawMbPerFrame = (pixels * 4.0) / (1024.0 * 1024.0); // RGBA capture buffer
            double rawMbPerSec = rawMbPerFrame * currentFps;
            double tempPngMbPerFrame = (scaledPixels * 0.6) / (1024.0 * 1024.0); // rough PNG temp frame
            double tempPngMbPerSec = tempPngMbPerFrame * currentFps;
            double tempPngTotalMb = tempPngMbPerSec * Math.Max(1, maxDurationSeconds);

            Text = UiStrings.T(lang, "warn.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.Manual;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            ClientSize = new Size(560, 290);

            string extra = "";
            if (pixels >= 3000000)
            {
                extra = (lang == "ru")
                    ? "\r\n\r\nЭто ОЧЕНЬ большая область (например, несколько мониторов). Возможны лаги."
                    : "\r\n\r\nThis is EXTREMELY large (e.g. multiple monitors). Recording may lag.";
            }

            string msg;
            if (lang == "ru")
            {
                if (isGif)
                {
                    msg =
                        "Большая область записи может сильно нагрузить память и дать тяжёлый GIF.\r\n\r\n" +
                        "Формат: GIF\r\n" +
                        "Область: " + rect.Width + " x " + rect.Height + " (" + pixels.ToString("N0") + " px, " + mp.ToString("0.0") + " MP)\r\n" +
                        "При " + currentFps + " fps: ~" + rawMbPerSec.ToString("0.0") + " MB/сек в RAM (оценка захвата)\r\n" +
                        "При 5 fps: ~" + (rawMbPerFrame * 5.0).ToString("0.0") + " MB/сек в RAM\r\n\r\n" +
                        "Совет: уменьши область, FPS, масштаб или длительность." + extra;
                }
                else
                {
                    string fmtName = fmt.ToUpperInvariant();
                    string audioNote = (fmt == "webm" || fmt == "avi") ? " Аудио тоже добавит немного размера." : "";
                    msg =
                        "Большая область записи может занять много места на диске во время записи (временные кадры) и нагружать CPU при экспорте.\r\n\r\n" +
                        "Формат: " + fmtName + "\r\n" +
                        "Область: " + rect.Width + " x " + rect.Height + " (" + pixels.ToString("N0") + " px, " + mp.ToString("0.0") + " MP)\r\n" +
                        "Оценка временных PNG-кадров: ~" + tempPngMbPerSec.ToString("0.0") + " MB/сек на диске\r\n" +
                        "За " + Math.Max(1, maxDurationSeconds) + " сек (лимит): ~" + tempPngTotalMb.ToString("0") + " MB на диске (грубо)\r\n" +
                        "Итоговый файл обычно меньше, чем временные кадры." + audioNote + "\r\n\r\n" +
                        "Совет: уменьши область, FPS, масштаб или длительность." + extra;
                }
            }
            else
            {
                if (isGif)
                {
                    msg =
                        "Large capture area may use a lot of memory and produce a heavy GIF.\r\n\r\n" +
                        "Format: GIF\r\n" +
                        "Area: " + rect.Width + " x " + rect.Height + " (" + pixels.ToString("N0") + " px, " + mp.ToString("0.0") + " MP)\r\n" +
                        "At " + currentFps + " fps: ~" + rawMbPerSec.ToString("0.0") + " MB/sec in RAM (capture estimate)\r\n" +
                        "At 5 fps: ~" + (rawMbPerFrame * 5.0).ToString("0.0") + " MB/sec in RAM\r\n\r\n" +
                        "Tip: reduce area, FPS, scale, or duration." + extra;
                }
                else
                {
                    string fmtName = fmt.ToUpperInvariant();
                    string audioNote = (fmt == "webm" || fmt == "avi") ? " Audio adds a bit more size too." : "";
                    msg =
                        "Large capture area can use a lot of disk space during recording (temporary frames) and CPU during export.\r\n\r\n" +
                        "Format: " + fmtName + "\r\n" +
                        "Area: " + rect.Width + " x " + rect.Height + " (" + pixels.ToString("N0") + " px, " + mp.ToString("0.0") + " MP)\r\n" +
                        "Estimated temp PNG frames: ~" + tempPngMbPerSec.ToString("0.0") + " MB/sec on disk\r\n" +
                        "For " + Math.Max(1, maxDurationSeconds) + " sec (limit): ~" + tempPngTotalMb.ToString("0") + " MB on disk (rough)\r\n" +
                        "Final file is usually smaller than temp frames." + audioNote + "\r\n\r\n" +
                        "Tip: reduce area, FPS, scale, or duration." + extra;
                }
            }

            Label lbl = new Label();
            lbl.AutoSize = false;
            lbl.Left = 12;
            lbl.Top = 12;
            lbl.Width = 536;
            lbl.Height = 205;
            lbl.Text = msg;

            Button btnContinue = new Button();
            btnContinue.Text = UiStrings.T(lang, "warn.continue");
            btnContinue.Width = 150;
            btnContinue.Height = 30;
            btnContinue.Left = 50;
            btnContinue.Top = 235;
            btnContinue.Click += (s, e) => { Choice = WarningChoice.ContinueAnyway; DialogResult = DialogResult.OK; Close(); };

            Button btnLower = new Button();
            btnLower.Text = UiStrings.T(lang, "warn.lowerFps");
            btnLower.Width = 150;
            btnLower.Height = 30;
            btnLower.Left = 210;
            btnLower.Top = 235;
            btnLower.Click += (s, e) => { Choice = WarningChoice.LowerFps; DialogResult = DialogResult.OK; Close(); };

            Button btnCancel = new Button();
            btnCancel.Text = UiStrings.T(lang, "warn.cancel");
            btnCancel.Width = 110;
            btnCancel.Height = 30;
            btnCancel.Left = 370;
            btnCancel.Top = 235;
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Click += (s, e) => { Choice = WarningChoice.Cancel; Close(); };

            Controls.Add(lbl);
            Controls.Add(btnContinue);
            Controls.Add(btnLower);
            Controls.Add(btnCancel);

            AcceptButton = btnLower;
            CancelButton = btnCancel;

            PositionForRect(rect);
        }

        private void PositionForRect(Rectangle rect)
        {
            try
            {
                Screen best = Screen.FromPoint(new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2));
                long bestArea = 0;
                foreach (Screen s in Screen.AllScreens)
                {
                    Rectangle inter = Rectangle.Intersect(s.WorkingArea, rect);
                    long area = (long)inter.Width * (long)inter.Height;
                    if (area > bestArea)
                    {
                        bestArea = area;
                        best = s;
                    }
                }

                Rectangle wa = best.WorkingArea;
                int x = wa.Left + (wa.Width - Width) / 2;
                int y = wa.Top + (wa.Height - Height) / 2;
                Location = new Point(x, y);
            }
            catch
            {
                StartPosition = FormStartPosition.CenterScreen;
            }
        }
    }
}
