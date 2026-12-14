using System;
using System.Drawing;
using System.Windows.Forms;

namespace GifMaker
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

        public BigAreaWarningDialog(Rectangle rect, int currentFps)
        {
            Choice = WarningChoice.Cancel;

            long pixels = (long)rect.Width * (long)rect.Height;
            double mbPerFrame = (pixels * 4.0) / (1024.0 * 1024.0); // 32bpp bitmap in RAM
            double mbPerSec = mbPerFrame * currentFps;

            Text = "GifMaker - Large area warning";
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
                extra = "\r\n\r\nThis is EXTREMELY large (e.g. multiple monitors). Recording may freeze or crash the app.";
            }

            string msg =
                "The selected area is very large and may use a lot of memory / produce a huge GIF.\r\n\r\n" +
                "Area: " + rect.Width + " x " + rect.Height + " (" + pixels.ToString("N0") + " pixels)\r\n" +
                "At " + currentFps + " fps: ~" + mbPerSec.ToString("0.0") + " MB/sec in RAM (uncompressed frames)\r\n" +
                "At 5 fps: ~" + (mbPerFrame * 5.0).ToString("0.0") + " MB/sec in RAM\r\n\r\n" +
                "For big areas, lower FPS or pick a smaller region." + extra;

            Label lbl = new Label();
            lbl.AutoSize = false;
            lbl.Left = 12;
            lbl.Top = 12;
            lbl.Width = 516;
            lbl.Height = 185;
            lbl.Text = msg;

            Button btnContinue = new Button();
            btnContinue.Text = "Continue anyway";
            btnContinue.Width = 140;
            btnContinue.Height = 30;
            btnContinue.Left = 50;
            btnContinue.Top = 215;
            btnContinue.Click += (s, e) => { Choice = WarningChoice.ContinueAnyway; DialogResult = DialogResult.OK; Close(); };

            Button btnLower = new Button();
            btnLower.Text = "Lower FPS (5 fps)";
            btnLower.Width = 140;
            btnLower.Height = 30;
            btnLower.Left = 200;
            btnLower.Top = 215;
            btnLower.Click += (s, e) => { Choice = WarningChoice.LowerFps; DialogResult = DialogResult.OK; Close(); };

            Button btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Width = 100;
            btnCancel.Height = 30;
            btnCancel.Left = 350;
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
