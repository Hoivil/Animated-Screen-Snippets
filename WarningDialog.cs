using System;
using System.Drawing;
using System.Windows.Forms;

namespace GifRec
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

        public BigAreaWarningDialog(Rectangle rect, int currentFps, string lang)
        {
            Choice = WarningChoice.Cancel;

            long pixels = (long)rect.Width * (long)rect.Height;
            double mp = pixels / 1000000.0;
            double mbPerFrame = (pixels * 4.0) / (1024.0 * 1024.0);
            double mbPerSec = mbPerFrame * currentFps;

            Text = UiStrings.T(lang, "warn.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.Manual;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            ClientSize = new Size(540, 270);

            string extra = "";
            if (pixels >= 3000000)
            {
                extra = (lang == "ru")
                    ? "\r\n\r\nЭто ОЧЕНЬ большая область (например, несколько мониторов). Запись может подвиснуть или завершиться с ошибкой."
                    : "\r\n\r\nThis is EXTREMELY large (e.g. multiple monitors). Recording may freeze or crash the app.";
            }

            string msg;
            if (lang == "ru")
            {
                msg =
                    "Выбранная область очень большая — это может занять много памяти / сделать огромный GIF.\r\n\r\n" +
                    "Область: " + rect.Width + " x " + rect.Height + " (" + pixels.ToString("N0") + " пикс.)\r\n" +
                    "При " + currentFps + " fps: ~" + mbPerSec.ToString("0.0") + " МБ/сек в RAM (несжатые кадры)\r\n" +
                    "При 5 fps: ~" + (mbPerFrame * 5.0).ToString("0.0") + " МБ/сек в RAM\r\n\r\n" +
                    "Для больших областей лучше снизить FPS или выбрать меньшую область." + extra;
            }
            else
            {
                msg =
                    "The selected area is very large and may use a lot of memory / produce a huge GIF.\r\n\r\n" +
                    "Area: " + rect.Width + " x " + rect.Height + " (" + pixels.ToString("N0") + " pixels)\r\n" +
                    "At " + currentFps + " fps: ~" + mbPerSec.ToString("0.0") + " MB/sec in RAM (uncompressed frames)\r\n" +
                    "At 5 fps: ~" + (mbPerFrame * 5.0).ToString("0.0") + " MB/sec in RAM\r\n\r\n" +
                    "For big areas, lower FPS or pick a smaller region." + extra;
            }

            Label lbl = new Label();
            lbl.AutoSize = false;
            lbl.Left = 12;
            lbl.Top = 12;
            lbl.Width = 516;
            lbl.Height = 185;
            lbl.Text = msg;

            Button btnContinue = new Button();
            btnContinue.Text = UiStrings.T(lang, "warn.continue");
            btnContinue.Width = 150;
            btnContinue.Height = 30;
            btnContinue.Left = 40;
            btnContinue.Top = 215;
            btnContinue.Click += (s, e) => { Choice = WarningChoice.ContinueAnyway; DialogResult = DialogResult.OK; Close(); };

            Button btnLower = new Button();
            btnLower.Text = UiStrings.T(lang, "warn.lowerFps");
            btnLower.Width = 150;
            btnLower.Height = 30;
            btnLower.Left = 200;
            btnLower.Top = 215;
            btnLower.Click += (s, e) => { Choice = WarningChoice.LowerFps; DialogResult = DialogResult.OK; Close(); };

            Button btnCancel = new Button();
            btnCancel.Text = UiStrings.T(lang, "warn.cancel");
            btnCancel.Width = 110;
            btnCancel.Height = 30;
            btnCancel.Left = 360;
            btnCancel.Top = 215;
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
