using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GifMaker
{
    internal sealed class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private uint _hkModifiers;
        private uint _hkKey;

        private TextBox _hotkeyBox;
        private ComboBox _fpsBox;
        private NumericUpDown _durationBox;
        private ComboBox _soundBox;
        private TextBox _outputBox;
        private Label _status;

        public bool Saved { get; private set; }

        public SettingsForm(AppSettings settings)
        {
            _settings = settings;
            _hkModifiers = settings.HotkeyModifiers;
            _hkKey = settings.HotkeyKey;

            Text = "GifMaker Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.Manual;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            ClientSize = new Size(520, 390);

            Label lblHotkey = new Label();
            lblHotkey.Text = "Record hotkey:";
            lblHotkey.Left = 12;
            lblHotkey.Top = 18;
            lblHotkey.Width = 130;

            _hotkeyBox = new TextBox();
            _hotkeyBox.Left = 150;
            _hotkeyBox.Top = 15;
            _hotkeyBox.Width = 260;
            _hotkeyBox.ReadOnly = true;
            _hotkeyBox.Text = AppSettings.HotkeyText(_hkModifiers, _hkKey);
            _hotkeyBox.KeyDown += HotkeyBox_KeyDown;

            Label lblHotkeyHint = new Label();
            lblHotkeyHint.Text = "Click the box and press a key combo (e.g. Ctrl+Shift+R).";
            lblHotkeyHint.Left = 150;
            lblHotkeyHint.Top = 40;
            lblHotkeyHint.Width = 270;
            lblHotkeyHint.Height = 30;
            lblHotkeyHint.ForeColor = Color.DimGray;

            Label lblFps = new Label();
            lblFps.Text = "Recording FPS:";
            lblFps.Left = 12;
            lblFps.Top = 85;
            lblFps.Width = 130;

            _fpsBox = new ComboBox();
            _fpsBox.Left = 150;
            _fpsBox.Top = 82;
            _fpsBox.Width = 100;
            _fpsBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _fpsBox.Items.Add("10");
            _fpsBox.Items.Add("15");
            _fpsBox.Items.Add("24");
            _fpsBox.Items.Add("30");
            _fpsBox.Items.Add("60");
            SelectFps(settings.Fps);

            Label lblFpsHint = new Label();
            lblFpsHint.Text = "30 fps is a good default. 60 fps = smoother but larger files.";
            lblFpsHint.Left = 150;
            lblFpsHint.Top = 110;
            lblFpsHint.Width = 280;
            lblFpsHint.Height = 20;
            lblFpsHint.ForeColor = Color.DimGray;

            Label lblDur = new Label();
            lblDur.Text = "Max recording time:";
            lblDur.Left = 12;
            lblDur.Top = 145;
            lblDur.Width = 130;

            _durationBox = new NumericUpDown();
            _durationBox.Left = 150;
            _durationBox.Top = 142;
            _durationBox.Width = 100;
            _durationBox.Minimum = 1;
            _durationBox.Maximum = 600;
            _durationBox.Value = Math.Max(1, Math.Min(600, settings.MaxDurationSeconds));

            Label lblDurSec = new Label();
            lblDurSec.Text = "seconds";
            lblDurSec.Left = 255;
            lblDurSec.Top = 145;
            lblDurSec.Width = 70;

            Label lblDurHint = new Label();
            lblDurHint.Text = "Auto-stops capturing at this limit (you can still save).";
            lblDurHint.Left = 150;
            lblDurHint.Top = 168;
            lblDurHint.Width = 280;
            lblDurHint.Height = 20;
            lblDurHint.ForeColor = Color.DimGray;

            Label lblSound = new Label();
            lblSound.Text = "Notification sound:";
            lblSound.Left = 12;
            lblSound.Top = 205;
            lblSound.Width = 130;

            _soundBox = new ComboBox();
            _soundBox.Left = 150;
            _soundBox.Top = 202;
            _soundBox.Width = 140;
            _soundBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _soundBox.Items.Add("None");
            _soundBox.Items.Add("SoftPop");
            _soundBox.Items.Add("SoftChime");
            _soundBox.Items.Add("Asterisk");
            _soundBox.Items.Add("Beep");
            SelectSound(_settings.NotificationSound);

            Button btnTestSound = new Button();
            btnTestSound.Text = "Test";
            btnTestSound.Left = 300;
            btnTestSound.Top = 201;
            btnTestSound.Width = 60;
            btnTestSound.Click += (s, e) =>
            {
                try { NotificationSoundPlayer.Play(_soundBox.SelectedItem != null ? _soundBox.SelectedItem.ToString() : "None"); } catch { }
            };

            Label lblOut = new Label();
            lblOut.Text = "GIF save folder:";
            lblOut.Left = 12;
            lblOut.Top = 245;
            lblOut.Width = 130;

            _outputBox = new TextBox();
            _outputBox.Left = 150;
            _outputBox.Top = 242;
            _outputBox.Width = 260;
            _outputBox.Text = _settings.ResolveOutputFolder();

            Button btnBrowse = new Button();
            btnBrowse.Text = "Browse...";
            btnBrowse.Left = 420;
            btnBrowse.Top = 241;
            btnBrowse.Width = 75;
            btnBrowse.Click += (s, e) => BrowseOutputFolder();

            Label lblOutHint = new Label();
            lblOutHint.Text = "All recordings are saved here (shared across versions if you set the same folder).";
            lblOutHint.Left = 150;
            lblOutHint.Top = 268;
            lblOutHint.Width = 355;
            lblOutHint.Height = 20;
            lblOutHint.ForeColor = Color.DimGray;

            _status = new Label();
            _status.Left = 12;
            _status.Top = 300;
            _status.Width = 490;
            _status.Height = 20;
            _status.ForeColor = Color.DarkRed;
            _status.Text = "";

            Button btnSave = new Button();
            btnSave.Text = "Save";
            btnSave.Left = 330;
            btnSave.Top = 340;
            btnSave.Width = 80;
            btnSave.Click += (s, e) => SaveSettings();

            Button btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Left = 420;
            btnCancel.Top = 340;
            btnCancel.Width = 80;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(lblHotkey);
            Controls.Add(_hotkeyBox);
            Controls.Add(lblHotkeyHint);
            Controls.Add(lblFps);
            Controls.Add(_fpsBox);
            Controls.Add(lblFpsHint);
            Controls.Add(lblDur);
            Controls.Add(_durationBox);
            Controls.Add(lblDurSec);
            Controls.Add(lblDurHint);
            Controls.Add(lblSound);
            Controls.Add(_soundBox);
            Controls.Add(btnTestSound);
            Controls.Add(lblOut);
            Controls.Add(_outputBox);
            Controls.Add(btnBrowse);
            Controls.Add(lblOutHint);
            Controls.Add(_status);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            PositionOnCurrentMonitor();
        }

        private void PositionOnCurrentMonitor()
        {
            try
            {
                Point cursor = Cursor.Position;
                Screen screen = Screen.FromPoint(cursor);
                Rectangle wa = screen.WorkingArea;
                int x = wa.Left + (wa.Width - Width) / 2;
                int y = wa.Top + (wa.Height - Height) / 2;
                Location = new Point(x, y);
            }
            catch
            {
                StartPosition = FormStartPosition.CenterScreen;
            }
        }

        private void SelectFps(int fps)
        {
            string target = fps.ToString();
            for (int i = 0; i < _fpsBox.Items.Count; i++)
            {
                if (string.Equals(_fpsBox.Items[i].ToString(), target, StringComparison.Ordinal))
                {
                    _fpsBox.SelectedIndex = i;
                    return;
                }
            }
            _fpsBox.Items.Insert(0, target);
            _fpsBox.SelectedIndex = 0;
        }

        private void SelectSound(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "SoftPop";
            for (int i = 0; i < _soundBox.Items.Count; i++)
            {
                if (string.Equals(_soundBox.Items[i].ToString(), name, StringComparison.OrdinalIgnoreCase))
                {
                    _soundBox.SelectedIndex = i;
                    return;
                }
            }
            _soundBox.SelectedIndex = 1; // SoftPop
        }

        private void HotkeyBox_KeyDown(object sender, KeyEventArgs e)
        {
            e.SuppressKeyPress = true;

            Keys key = e.KeyCode;
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin)
                return;

            uint mods = 0;
            if (e.Control) mods |= 0x0002;
            if (e.Shift) mods |= 0x0004;
            if (e.Alt) mods |= 0x0001;

            if (mods == 0)
            {
                _status.Text = "Please include at least one modifier (Ctrl, Shift, or Alt).";
                return;
            }

            _hkModifiers = mods;
            _hkKey = (uint)key;
            _hotkeyBox.Text = AppSettings.HotkeyText(_hkModifiers, _hkKey);
            _status.Text = "";
        }

        private void BrowseOutputFolder()
        {
            try
            {
                using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Choose where GIFs will be saved";
                    string current = _outputBox.Text.Trim();
                    if (!string.IsNullOrEmpty(current) && Directory.Exists(current))
                        dlg.SelectedPath = current;
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _outputBox.Text = dlg.SelectedPath;
                    }
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            if (_hkKey == 0)
            {
                _status.Text = "Please set a hotkey.";
                return;
            }

            int fps = 30;
            try { fps = Convert.ToInt32(_fpsBox.SelectedItem.ToString()); } catch { fps = 30; }
            int maxDur = (int)_durationBox.Value;
            string sound = _soundBox.SelectedItem != null ? _soundBox.SelectedItem.ToString() : "SoftPop";
            string outFolder = _outputBox.Text.Trim();

            _settings.HotkeyModifiers = _hkModifiers;
            _settings.HotkeyKey = _hkKey;
            _settings.Fps = fps;
            _settings.MaxDurationSeconds = maxDur;
            _settings.NotificationSound = sound;
            _settings.OutputFolder = outFolder;
            _settings.Normalize();
            _settings.Save();

            try { Directory.CreateDirectory(_settings.ResolveOutputFolder()); } catch { }

            Saved = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
