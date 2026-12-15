using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GifRec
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
        private ComboBox _scaleBox;
        private ComboBox _colorBox;
        private ComboBox _encoderBox;
        private ComboBox _paletteModeBox;
        private CheckBox _ditherBox;
        private CheckBox _captureCursorBox;
        private ComboBox _languageBox;
        private TextBox _outputBox;
        private TextBox _trayIconBox;
        private Panel _advancedPanel;
        private CheckBox _showAdvancedBox;
        private Label _heartLabel;
        private Timer _heartTimer;
        private int _heartTick;
        private Label _status;
        private Button _btnSave;
        private Button _btnCancel;
        private string _keyBuffer = "";

        public bool Saved { get; private set; }

        public SettingsForm(AppSettings settings)
        {
            _settings = settings;
            _hkModifiers = settings.HotkeyModifiers;
            _hkKey = settings.HotkeyKey;

            Text = UiStrings.T(_settings.Language, "settings.title");
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.Manual;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScroll = true;
            ClientSize = new Size(540, 640);

            Label lblHotkey = new Label();
            lblHotkey.Text = UiStrings.T(_settings.Language, "settings.hotkey");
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
            lblHotkeyHint.Text = UiStrings.T(_settings.Language, "settings.hotkeyHint");
            lblHotkeyHint.Left = 150;
            lblHotkeyHint.Top = 40;
            lblHotkeyHint.Width = 270;
            lblHotkeyHint.Height = 30;
            lblHotkeyHint.ForeColor = Color.DimGray;

            Label lblFps = new Label();
            lblFps.Text = UiStrings.T(_settings.Language, "settings.fps");
            lblFps.Left = 12;
            lblFps.Top = 115;
            lblFps.Width = 130;

            _fpsBox = new ComboBox();
            _fpsBox.Left = 150;
            _fpsBox.Top = 112;
            _fpsBox.Width = 100;
            _fpsBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _fpsBox.Items.Add("10");
            _fpsBox.Items.Add("15");
            _fpsBox.Items.Add("24");
            _fpsBox.Items.Add("30");
            _fpsBox.Items.Add("60");
            SelectFps(settings.Fps);

            Label lblFpsHint = new Label();
            lblFpsHint.Text = UiStrings.T(_settings.Language, "settings.fpsHint");
            lblFpsHint.Left = 150;
            lblFpsHint.Top = 140;
            lblFpsHint.Width = 280;
            lblFpsHint.Height = 20;
            lblFpsHint.ForeColor = Color.DimGray;

            Label lblDur = new Label();
            lblDur.Text = UiStrings.T(_settings.Language, "settings.maxTime");
            lblDur.Left = 12;
            lblDur.Top = 175;
            lblDur.Width = 130;

            _durationBox = new NumericUpDown();
            _durationBox.Left = 150;
            _durationBox.Top = 172;
            _durationBox.Width = 100;
            _durationBox.Minimum = 1;
            _durationBox.Maximum = 600;
            _durationBox.Value = Math.Max(1, Math.Min(600, settings.MaxDurationSeconds));

            Label lblDurSec = new Label();
            lblDurSec.Text = UiStrings.T(_settings.Language, "settings.seconds");
            lblDurSec.Left = 255;
            lblDurSec.Top = 175;
            lblDurSec.Width = 70;

            Label lblDurHint = new Label();
            lblDurHint.Text = UiStrings.T(_settings.Language, "settings.maxTimeHint");
            lblDurHint.Left = 150;
            lblDurHint.Top = 198;
            lblDurHint.Width = 280;
            lblDurHint.Height = 20;
            lblDurHint.ForeColor = Color.DimGray;

            Label lblScale = new Label();
            lblScale.Text = UiStrings.T(_settings.Language, "settings.scale");
            lblScale.Left = 12;
            lblScale.Top = 235;
            lblScale.Width = 130;

            _scaleBox = new ComboBox();
            _scaleBox.Left = 150;
            _scaleBox.Top = 232;
            _scaleBox.Width = 120;
            _scaleBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _scaleBox.Items.Add("100% (default)");
            _scaleBox.Items.Add("75%");
            _scaleBox.Items.Add("50%");
            _scaleBox.Items.Add("25%");
            SelectScale(_settings.CaptureScalePercent);

            Label lblColor = new Label();
            lblColor.Text = "Colors:";
            lblColor.Left = 285;
            lblColor.Top = 235;
            lblColor.Width = 45;

            _colorBox = new ComboBox();
            _colorBox.Left = 330;
            _colorBox.Top = 232;
            _colorBox.Width = 120;
            _colorBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _colorBox.Items.Add("256 (max)");
            _colorBox.Items.Add("128");
            _colorBox.Items.Add("64");
            _colorBox.Items.Add("32");
            _colorBox.Items.Add("16");
            SelectGifColors(_settings.GifColors);

            Label lblEncoder = new Label();
            lblEncoder.Text = "GIF encoder:";
            lblEncoder.Left = 12;
            lblEncoder.Top = 270;
            lblEncoder.Width = 130;

            _encoderBox = new ComboBox();
            _encoderBox.Left = 150;
            _encoderBox.Top = 267;
            _encoderBox.Width = 180;
            _encoderBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _encoderBox.Items.Add("Custom (default)");
            _encoderBox.Items.Add("GDI+ (built-in)");
            SelectEncoder(_settings.Encoder);

            Label lblEncHint = new Label();
            lblEncHint.Text = "GDI+ is simpler but no color/palette control.";
            lblEncHint.Left = 340;
            lblEncHint.Top = 270;
            lblEncHint.Width = 170;
            lblEncHint.Height = 20;
            lblEncHint.ForeColor = Color.DimGray;

            Label lblPalette = new Label();
            lblPalette.Text = "Palette mode:";
            lblPalette.Left = 12;
            lblPalette.Top = 302;
            lblPalette.Width = 130;

            _paletteModeBox = new ComboBox();
            _paletteModeBox.Left = 150;
            _paletteModeBox.Top = 299;
            _paletteModeBox.Width = 180;
            _paletteModeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _paletteModeBox.Items.Add("Global (stable)");
            _paletteModeBox.Items.Add("Per-frame (more accurate)");
            SelectPaletteMode(_settings.PaletteMode);

            _ditherBox = new CheckBox();
            _ditherBox.Text = (_settings.Language == "ru" ? "Дизеринг" : "Dithering");
            _ditherBox.Left = 340;
            _ditherBox.Top = 300;
            _ditherBox.Width = 90;
            _ditherBox.Checked = _settings.Dithering;

            _captureCursorBox = new CheckBox();
            _captureCursorBox.Text = UiStrings.T(_settings.Language, "settings.captureCursor");
            _captureCursorBox.Left = 150;
            _captureCursorBox.Top = 72;
            _captureCursorBox.Width = 170;
            _captureCursorBox.Checked = _settings.CaptureCursor;

            Label lblLang = new Label();
            lblLang.Text = UiStrings.T(_settings.Language, "settings.language");
            lblLang.Left = 340;
            lblLang.Top = 74;
            lblLang.Width = 60;

            _languageBox = new ComboBox();
            _languageBox.Left = 405;
            _languageBox.Top = 71;
            _languageBox.Width = 120;
            _languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _languageBox.Items.Add("English");
            _languageBox.Items.Add("Русский");
            _languageBox.SelectedIndex = string.Equals(_settings.Language, "ru", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

            Label lblPalHint = new Label();
            lblPalHint.Text = UiStrings.T(_settings.Language, "settings.paletteHint");
            lblPalHint.Left = 320;
            lblPalHint.Top = 327;
            lblPalHint.Width = 190;
            lblPalHint.Height = 20;
            lblPalHint.ForeColor = Color.DimGray;

            _encoderBox.SelectedIndexChanged += (s, e) => UpdateEncoderOptionState();

            Label lblSound = new Label();
            lblSound.Text = UiStrings.T(_settings.Language, "settings.sound");
            lblSound.Left = 12;
            lblSound.Top = 355;
            lblSound.Width = 130;

            _soundBox = new ComboBox();
            _soundBox.Left = 150;
            _soundBox.Top = 352;
            _soundBox.Width = 140;
            _soundBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _soundBox.Items.Add("None");
            _soundBox.Items.Add("SoftPop");
            _soundBox.Items.Add("SoftChime");
            _soundBox.Items.Add("Asterisk");
            _soundBox.Items.Add("Beep");
            SelectSound(_settings.NotificationSound);

            Button btnTestSound = new Button();
            btnTestSound.Text = UiStrings.T(_settings.Language, "settings.test");
            btnTestSound.Left = 300;
            btnTestSound.Top = 351;
            btnTestSound.Width = 60;
            btnTestSound.Click += (s, e) =>
            {
                try { NotificationSoundPlayer.Play(_soundBox.SelectedItem != null ? _soundBox.SelectedItem.ToString() : "None"); } catch { }
            };

            Label lblOut = new Label();
            lblOut.Text = "GIF save folder:";
            lblOut.Left = 12;
            lblOut.Top = 390;
            lblOut.Width = 130;

            _outputBox = new TextBox();
            _outputBox.Left = 150;
            _outputBox.Top = 387;
            _outputBox.Width = 260;
            _outputBox.Text = _settings.ResolveOutputFolder();

            Button btnBrowse = new Button();
            btnBrowse.Text = UiStrings.T(_settings.Language, "settings.browse");
            btnBrowse.Left = 420;
            btnBrowse.Top = 386;
            btnBrowse.Width = 75;
            btnBrowse.Click += (s, e) => BrowseOutputFolder();

            Label lblOutHint = new Label();
            lblOutHint.Text = "All recordings are saved here (shared across versions if you set the same folder).";
            lblOutHint.Left = 150;
            lblOutHint.Top = 413;
            lblOutHint.Width = 355;
            lblOutHint.Height = 20;
            lblOutHint.ForeColor = Color.DimGray;

            _status = new Label();
            _showAdvancedBox = new CheckBox();
            _showAdvancedBox.Text = UiStrings.T(_settings.Language, "settings.showAdvanced");
            _showAdvancedBox.Left = 150;
            _showAdvancedBox.Top = 500;
            _showAdvancedBox.Width = 180;
            _showAdvancedBox.Checked = false;
            _showAdvancedBox.CheckedChanged += (s, e) => ToggleAdvancedPanel(_showAdvancedBox.Checked);

            _status.Left = 12;
            _status.Top = 535;
            _status.Width = 500;
            _status.Height = 20;
            _status.ForeColor = Color.DarkRed;
            _status.Text = "";

            _btnSave = new Button();
            _btnSave.Text = UiStrings.T(_settings.Language, "settings.save");
            _btnSave.Left = 340;
            _btnSave.Top = 560;
            _btnSave.Width = 85;
            _btnSave.Height = 30;
            _btnSave.Click += (s, e) => SaveSettings();

            _btnCancel = new Button();
            _btnCancel.Text = UiStrings.T(_settings.Language, "settings.cancel");
            _btnCancel.Left = 435;
            _btnCancel.Top = 560;
            _btnCancel.Width = 85;
            _btnCancel.Height = 30;
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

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
            Controls.Add(lblScale);
            Controls.Add(_scaleBox);
            Controls.Add(lblColor);
            Controls.Add(_colorBox);
            Controls.Add(lblEncoder);
            Controls.Add(_encoderBox);
            Controls.Add(lblEncHint);
            Controls.Add(lblPalette);
            Controls.Add(_paletteModeBox);
            Controls.Add(_ditherBox);
            Controls.Add(_captureCursorBox);
            Controls.Add(lblLang);
            Controls.Add(_languageBox);
            Controls.Add(lblPalHint);
            Controls.Add(lblSound);
            Controls.Add(_soundBox);
            Controls.Add(btnTestSound);
            Controls.Add(lblOut);
            Controls.Add(_outputBox);
            Controls.Add(btnBrowse);
            Controls.Add(lblOutHint);
            Controls.Add(_showAdvancedBox);
            Controls.Add(_status);
            Controls.Add(_btnSave);
            Controls.Add(_btnCancel);

            // Tiny easter-egg heart (triggered by typing "ryuk")
            _heartLabel = new Label();
            _heartLabel.Text = "\u2665";
            _heartLabel.AutoSize = true;
            _heartLabel.ForeColor = Color.FromArgb(220, 255, 90, 140);
            _heartLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            _heartLabel.Left = 8;
            _heartLabel.Top = 6;
            _heartLabel.Visible = false;
            Controls.Add(_heartLabel);
            _heartLabel.BringToFront();

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            BuildAdvancedPanel();
            UpdateEncoderOptionState();
            KeyPreview = true;
            KeyPress += SettingsForm_KeyPress;
            this.MouseDown += (s, e) => { this.ActiveControl = null; };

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

        private void SelectScale(int percent)
        {
            if (percent == 75) _scaleBox.SelectedIndex = 1;
            else if (percent == 50) _scaleBox.SelectedIndex = 2;
            else if (percent == 25) _scaleBox.SelectedIndex = 3;
            else _scaleBox.SelectedIndex = 0;
        }

        private int ReadScalePercent()
        {
            if (_scaleBox == null || _scaleBox.SelectedItem == null) return 100;
            string s = _scaleBox.SelectedItem.ToString();
            if (s.StartsWith("75")) return 75;
            if (s.StartsWith("50")) return 50;
            if (s.StartsWith("25")) return 25;
            return 100;
        }

        private void SelectGifColors(int colors)
        {
            switch (colors)
            {
                case 128: _colorBox.SelectedIndex = 1; break;
                case 64: _colorBox.SelectedIndex = 2; break;
                case 32: _colorBox.SelectedIndex = 3; break;
                case 16: _colorBox.SelectedIndex = 4; break;
                default: _colorBox.SelectedIndex = 0; break;
            }
        }

        private int ReadGifColors()
        {
            if (_colorBox == null) return 256;
            switch (_colorBox.SelectedIndex)
            {
                case 1: return 128;
                case 2: return 64;
                case 3: return 32;
                case 4: return 16;
                default: return 256;
            }
        }

        private void SelectEncoder(string encoder)
        {
            if (string.Equals(encoder, "GDI", StringComparison.OrdinalIgnoreCase))
                _encoderBox.SelectedIndex = 1;
            else
                _encoderBox.SelectedIndex = 0;
        }

        private string ReadEncoder()
        {
            if (_encoderBox != null && _encoderBox.SelectedIndex == 1) return "GDI";
            return "Custom";
        }

        private void SelectPaletteMode(string mode)
        {
            if (string.Equals(mode, "PerFrame", StringComparison.OrdinalIgnoreCase))
                _paletteModeBox.SelectedIndex = 1;
            else
                _paletteModeBox.SelectedIndex = 0;
        }

        private string ReadPaletteMode()
        {
            if (_paletteModeBox != null && _paletteModeBox.SelectedIndex == 1) return "PerFrame";
            return "Global";
        }

        private void UpdateEncoderOptionState()
        {
            bool custom = ReadEncoder() == "Custom";
            if (_colorBox != null) _colorBox.Enabled = custom;
            if (_paletteModeBox != null) _paletteModeBox.Enabled = custom;
            if (_ditherBox != null) _ditherBox.Enabled = custom;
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

        private void BuildAdvancedPanel()
        {
            _advancedPanel = new Panel();
            _advancedPanel.Left = 10;
            _advancedPanel.Top = 530;
            _advancedPanel.Width = 500;
            _advancedPanel.Height = 90;
            _advancedPanel.Visible = false;
            _advancedPanel.BorderStyle = BorderStyle.FixedSingle;

            Label lbl = new Label();
            lbl.Text = UiStrings.T(_settings.Language, "settings.advanced");
            lbl.Left = 6;
            lbl.Top = 4;
            lbl.Width = 100;
            lbl.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            Label lblIcon = new Label();
            lblIcon.Text = UiStrings.T(_settings.Language, "settings.trayIcon");
            lblIcon.Left = 6;
            lblIcon.Top = 32;
            lblIcon.Width = 100;

            _trayIconBox = new TextBox();
            _trayIconBox.Left = 110;
            _trayIconBox.Top = 29;
            _trayIconBox.Width = 230;
            _trayIconBox.Text = _settings.TrayIconPath ?? "";

            Button btnBrowseIcon = new Button();
            btnBrowseIcon.Text = UiStrings.T(_settings.Language, "settings.browse");
            btnBrowseIcon.Left = 350;
            btnBrowseIcon.Top = 28;
            btnBrowseIcon.Width = 75;
            btnBrowseIcon.Click += (s, e) => BrowseTrayIcon();

            Button btnClearIcon = new Button();
            btnClearIcon.Text = UiStrings.T(_settings.Language, "settings.default");
            btnClearIcon.Left = 430;
            btnClearIcon.Top = 28;
            btnClearIcon.Width = 65;
            btnClearIcon.Click += (s, e) => { _trayIconBox.Text = ""; };

            Label hint = new Label();
            hint.Text = UiStrings.T(_settings.Language, "settings.trayIconHint");
            hint.Left = 110;
            hint.Top = 56;
            hint.Width = 360;
            hint.Height = 20;
            hint.ForeColor = Color.DimGray;

            _advancedPanel.Controls.Add(lbl);
            _advancedPanel.Controls.Add(lblIcon);
            _advancedPanel.Controls.Add(_trayIconBox);
            _advancedPanel.Controls.Add(btnBrowseIcon);
            _advancedPanel.Controls.Add(btnClearIcon);
            _advancedPanel.Controls.Add(hint);
            _advancedPanel.MouseDown += (s, e) => { this.ActiveControl = null; };
            lbl.MouseDown += (s, e) => { this.ActiveControl = null; };
            lblIcon.MouseDown += (s, e) => { this.ActiveControl = null; };
            hint.MouseDown += (s, e) => { this.ActiveControl = null; };
            Controls.Add(_advancedPanel);
        }

        private void SettingsForm_KeyPress(object sender, KeyPressEventArgs e)
        {
            try
            {
                // Don't trigger secret while typing in text boxes
                if (this.ActiveControl is TextBox || this.ActiveControl is NumericUpDown) return;

                char c = char.ToLowerInvariant(e.KeyChar);
                if (c < 'a' || c > 'z') return;
                _keyBuffer += c;
                if (_keyBuffer.Length > 10) _keyBuffer = _keyBuffer.Substring(_keyBuffer.Length - 10);
                if (_keyBuffer.EndsWith("ryuk"))
                {
                    ShowHeartEasterEgg();
                }
            }
            catch { }
        }

        private void ShowHeartEasterEgg()
        {
            try
            {
                if (_heartLabel == null) return;

                if (_heartTimer != null)
                {
                    _heartTimer.Stop();
                    _heartTimer.Dispose();
                    _heartTimer = null;
                }

                _heartTick = 0;
                _heartLabel.Visible = true;
                _heartLabel.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                _heartLabel.ForeColor = Color.FromArgb(255, 255, 105, 150);
                _heartLabel.Left = 10;
                _heartLabel.Top = 8;
                _heartLabel.BringToFront();

                _heartTimer = new Timer();
                _heartTimer.Interval = 50;
                _heartTimer.Tick += (s, e) =>
                {
                    try
                    {
                        _heartTick++;
                        // 3 seconds total (60 ticks * 50ms)
                        int t = _heartTick;

                        // Pop in (grow) then float up slightly and fade out
                        if (t <= 8)
                        {
                            int size = 9 + (t * 2); // 11..25
                            _heartLabel.Font = new Font("Segoe UI", size, FontStyle.Bold);
                            _heartLabel.Top = 8 - t / 2;
                        }
                        else if (t <= 35)
                        {
                            // gentle float/pulse
                            int size = 24 + (int)(Math.Sin((t - 8) * 0.25) * 2);
                            _heartLabel.Font = new Font("Segoe UI", size, FontStyle.Bold);
                            _heartLabel.Top = 4 - ((t - 8) / 6);
                            _heartLabel.ForeColor = Color.FromArgb(255, 255, 105, 150);
                        }
                        else if (t <= 60)
                        {
                            // fade out
                            int alpha = Math.Max(0, 255 - ((t - 35) * 10));
                            _heartLabel.ForeColor = Color.FromArgb(alpha, 255, 105, 150);
                            _heartLabel.Top = 0 - ((t - 35) / 4);
                        }
                        else
                        {
                            _heartTimer.Stop();
                            _heartLabel.Visible = false;
                        }
                    }
                    catch
                    {
                        try { _heartTimer.Stop(); } catch { }
                        try { _heartLabel.Visible = false; } catch { }
                    }
                };
                _heartTimer.Start();
            }
            catch { }
        }

        private void ToggleAdvancedPanel(bool show)
        {
            if (_advancedPanel == null) return;
            _advancedPanel.Visible = show;

            if (show)
            {
                _advancedPanel.Top = 530;
                _status.Top = 640;
                if (_btnSave != null) _btnSave.Top = 665;
                if (_btnCancel != null) _btnCancel.Top = 665;
                this.ClientSize = new Size(540, 715);
            }
            else
            {
                _status.Top = 535;
                if (_btnSave != null) _btnSave.Top = 560;
                if (_btnCancel != null) _btnCancel.Top = 560;
                this.ClientSize = new Size(540, 610);
            }
        }

        private void BrowseTrayIcon()
        {
            try
            {
                using (OpenFileDialog dlg = new OpenFileDialog())
                {
                    dlg.Title = "Choose tray icon";
                    dlg.Filter = "Icon files (*.ico)|*.ico|All files (*.*)|*.*";
                    if (File.Exists(_trayIconBox.Text)) dlg.InitialDirectory = Path.GetDirectoryName(_trayIconBox.Text);
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        if (ValidateTrayIconPath(dlg.FileName, true))
                        {
                            _trayIconBox.Text = dlg.FileName;
                            _status.Text = "";
                        }
                    }
                }
            }
            catch { }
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

        private bool ValidateTrayIconPath(string path, bool showMessage)
        {
            if (string.IsNullOrEmpty(path)) return true;

            if (!File.Exists(path))
            {
                if (showMessage) MessageBox.Show(this, string.Format(UiStrings.T(_settings.Language, "msg.iconNotFound"), path), "GifRec", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            try
            {
                FileInfo fi = new FileInfo(path);
                if (fi.Length > 5 * 1024 * 1024)
                {
                    if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconTooLarge"), "GifRec", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            catch { }

            string ext = Path.GetExtension(path);
            if (!string.Equals(ext, ".ico", StringComparison.OrdinalIgnoreCase))
            {
                if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconChooseIco"), "GifRec", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            try
            {
                using (Icon ico = new Icon(path))
                {
                    // Try to access size to ensure it's a usable icon.
                    Size sz = ico.Size;
                    if (sz.Width <= 0 || sz.Height <= 0)
                    {
                        if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconInvalid"), "GifRec", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
            }
            catch
            {
                if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconLoadFailed"), "GifRec", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (_heartTimer != null) { _heartTimer.Stop(); _heartTimer.Dispose(); _heartTimer = null; } } catch { }
            base.OnFormClosed(e);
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
            string trayIconPath = _trayIconBox != null ? _trayIconBox.Text.Trim() : (_settings.TrayIconPath ?? "");
            int scale = ReadScalePercent();
            int gifColors = ReadGifColors();
            string encoder = ReadEncoder();
            string paletteMode = ReadPaletteMode();
            bool dithering = _ditherBox != null && _ditherBox.Checked;
            bool captureCursor = _captureCursorBox != null && _captureCursorBox.Checked;

            if (!ValidateTrayIconPath(trayIconPath, true))
            {
                _status.Text = UiStrings.T(_settings.Language, "settings.invalidIcon");
                return;
            }

            _settings.HotkeyModifiers = _hkModifiers;
            _settings.HotkeyKey = _hkKey;
            _settings.Fps = fps;
            _settings.MaxDurationSeconds = maxDur;
            _settings.NotificationSound = sound;
            _settings.OutputFolder = outFolder;
            _settings.TrayIconPath = trayIconPath;
            _settings.CaptureScalePercent = scale;
            _settings.GifColors = gifColors;
            _settings.Encoder = encoder;
            _settings.PaletteMode = paletteMode;
            _settings.Dithering = dithering;
            _settings.CaptureCursor = captureCursor;
            _settings.Language = (_languageBox != null && _languageBox.SelectedIndex == 1) ? "ru" : "en";
            _settings.Normalize();
            _settings.Save();

            try { Directory.CreateDirectory(_settings.ResolveOutputFolder()); } catch { }

            Saved = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

