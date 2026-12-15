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
        private TextBox _frameHotkeyBox;
        private uint _frameHkModifiers;
        private uint _frameHkKey;
        private ComboBox _presetBox;
        private bool _applyingPreset;
        private ComboBox _fpsBox;
        private NumericUpDown _durationBox;
        private ComboBox _soundBox;
        private ComboBox _scaleBox;
        private ComboBox _colorBox;
        private ComboBox _encoderBox;
        private ComboBox _paletteModeBox;
        private CheckBox _ditherBox;
        private CheckBox _captureCursorBox;
        private CheckBox _clickEffectsBox;
        private CheckBox _keepFrameBox;
        private CheckBox _showKeysBox;
        private ComboBox _keyPosBox;
        private string _clickColorLeft;
        private string _clickColorRight;
        private string _clickColorMiddle;
        private ComboBox _languageBox;
        private TextBox _outputBox;
        private Panel _advancedPanel;
        private CheckBox _showAdvancedBox;
        private CheckBox _autoStartAfterSelectionBox;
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
            _frameHkModifiers = settings.FrameHotkeyModifiers;
            _frameHkKey = settings.FrameHotkeyKey;

            Text = UiStrings.T(_settings.Language, "settings.title");
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = true;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = false;
            AutoScroll = true;
            ClientSize = new Size(740, 640);
            MinimumSize = new Size(740, 500);

            int left = 12;
            int inputLeft = 170;
            int y = 14;

            // --- Preset ---
            Label lblPreset = new Label();
            lblPreset.Text = (_settings.Language == "ru") ? "Пресет качества:" : "Quality preset:";
            lblPreset.Left = left; lblPreset.Top = y + 3; lblPreset.Width = 150;

            _presetBox = new ComboBox();
            _presetBox.Left = inputLeft; _presetBox.Top = y; _presetBox.Width = 160;
            _presetBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _presetBox.Items.Add("Custom");
            _presetBox.Items.Add("Very Low");
            _presetBox.Items.Add("Low");
            _presetBox.Items.Add("Default");
            _presetBox.Items.Add("High");
            _presetBox.SelectedIndex = 0;
            _presetBox.SelectedIndexChanged += (s, e) => {
                if (_presetBox.SelectedIndex > 0) ApplyQualityPreset(_presetBox.SelectedItem.ToString());
            };
            Controls.Add(lblPreset);
            Controls.Add(_presetBox);
            y += 34;

            // --- Hotkeys ---
            Label lblHotkeys = new Label();
            lblHotkeys.Text = (_settings.Language == "ru") ? "Горячие клавиши" : "Hotkeys";
            lblHotkeys.Left = left; lblHotkeys.Top = y; lblHotkeys.Width = 200;
            lblHotkeys.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            Label lblHotkey = new Label();
            lblHotkey.Text = UiStrings.T(_settings.Language, "settings.hotkey");
            lblHotkey.Left = left; lblHotkey.Top = y + 3; lblHotkey.Width = 150;

            _hotkeyBox = new TextBox();
            _hotkeyBox.Left = inputLeft; _hotkeyBox.Top = y; _hotkeyBox.Width = 230;
            _hotkeyBox.ReadOnly = true;
            _hotkeyBox.Text = AppSettings.HotkeyText(_hkModifiers, _hkKey);
            _hotkeyBox.KeyDown += HotkeyBox_KeyDown;

            Label lblHotkeyHint = new Label();
            lblHotkeyHint.Text = (_settings.Language == "ru") ? "Глобальная (работает везде)." : "Global hotkey (works anywhere).";
            lblHotkeyHint.Left = inputLeft + 236; lblHotkeyHint.Top = y + 3; lblHotkeyHint.Width = 280;
            lblHotkeyHint.ForeColor = Color.DimGray;
            y += 30;

            Label lblFrameHotkey = new Label();
            lblFrameHotkey.Text = (_settings.Language == "ru") ? "Клавиша кадра:" : "Frame hotkey:";
            lblFrameHotkey.Left = left; lblFrameHotkey.Top = y + 3; lblFrameHotkey.Width = 150;

            _frameHotkeyBox = new TextBox();
            _frameHotkeyBox.Left = inputLeft; _frameHotkeyBox.Top = y; _frameHotkeyBox.Width = 230;
            _frameHotkeyBox.ReadOnly = true;
            _frameHotkeyBox.Text = AppSettings.HotkeyText(_frameHkModifiers, _frameHkKey);
            _frameHotkeyBox.KeyDown += FrameHotkeyBox_KeyDown;

            Label lblFrameHotkeyHint = new Label();
            lblFrameHotkeyHint.Text = (_settings.Language == "ru") ? "Старт/стоп, когда кадр в фокусе (по умолч.: Space)." : "Record/Stop while frame is focused (default: Space).";
            lblFrameHotkeyHint.Left = inputLeft + 236; lblFrameHotkeyHint.Top = y + 3; lblFrameHotkeyHint.Width = 320;
            lblFrameHotkeyHint.ForeColor = Color.DimGray;
            y += 38;

            // --- Recording ---
            Label lblRec = new Label();
            lblRec.Text = (_settings.Language == "ru") ? "Запись" : "Recording";
            lblRec.Left = left; lblRec.Top = y; lblRec.Width = 200;
            lblRec.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            _keepFrameBox = new CheckBox();
            _keepFrameBox.Text = (_settings.Language == "ru") ? "Оставлять рамку после записи" : "Keep frame after recording";
            _keepFrameBox.Left = inputLeft; _keepFrameBox.Top = y; _keepFrameBox.Width = 280;
            _keepFrameBox.Checked = _settings.KeepFrameAfterRecording;
            Controls.Add(_keepFrameBox);
            y += 30;

            Label lblFps = new Label();
            lblFps.Text = UiStrings.T(_settings.Language, "settings.fps");
            lblFps.Left = left; lblFps.Top = y + 3; lblFps.Width = 150;

            _fpsBox = new ComboBox();
            _fpsBox.Left = inputLeft; _fpsBox.Top = y; _fpsBox.Width = 80;
            _fpsBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _fpsBox.Items.Add("10"); _fpsBox.Items.Add("15"); _fpsBox.Items.Add("24"); _fpsBox.Items.Add("30"); _fpsBox.Items.Add("60");
            SelectFps(settings.Fps);

            Label lblFpsHint = new Label();
            lblFpsHint.Text = UiStrings.T(_settings.Language, "settings.fpsHint");
            lblFpsHint.Left = inputLeft + 90; lblFpsHint.Top = y + 3; lblFpsHint.Width = 430; lblFpsHint.Height = 18;
            lblFpsHint.ForeColor = Color.DimGray;
            y += 30;

            Label lblDur = new Label();
            lblDur.Text = UiStrings.T(_settings.Language, "settings.maxTime");
            lblDur.Left = left; lblDur.Top = y + 3; lblDur.Width = 150;

            _durationBox = new NumericUpDown();
            _durationBox.Left = inputLeft; _durationBox.Top = y; _durationBox.Width = 80;
            _durationBox.Minimum = 1; _durationBox.Maximum = 600;
            _durationBox.Value = Math.Max(1, Math.Min(600, settings.MaxDurationSeconds));

            Label lblDurSec = new Label();
            lblDurSec.Text = UiStrings.T(_settings.Language, "settings.seconds");
            lblDurSec.Left = inputLeft + 86; lblDurSec.Top = y + 3; lblDurSec.Width = 55;
            y += 26;

            Label lblDurHint = new Label();
            lblDurHint.Text = UiStrings.T(_settings.Language, "settings.maxTimeHint");
            lblDurHint.Left = inputLeft; lblDurHint.Top = y; lblDurHint.Width = 520; lblDurHint.Height = 18;
            lblDurHint.ForeColor = Color.DimGray;
            y += 22;

            Label lblScale = new Label();
            lblScale.Text = UiStrings.T(_settings.Language, "settings.scale");
            lblScale.Left = left; lblScale.Top = y + 3; lblScale.Width = 150;

            _scaleBox = new ComboBox();
            _scaleBox.Left = inputLeft; _scaleBox.Top = y; _scaleBox.Width = 100;
            _scaleBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _scaleBox.Items.Add("100% (default)"); _scaleBox.Items.Add("75%"); _scaleBox.Items.Add("50%"); _scaleBox.Items.Add("25%");
            SelectScale(_settings.CaptureScalePercent);

            Label lblColor = new Label();
            lblColor.Text = "Colors:";
            lblColor.Left = inputLeft + 115; lblColor.Top = y + 3; lblColor.Width = 45;

            _colorBox = new ComboBox();
            _colorBox.Left = inputLeft + 160; _colorBox.Top = y; _colorBox.Width = 90;
            _colorBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _colorBox.Items.Add("256 (max)"); _colorBox.Items.Add("128"); _colorBox.Items.Add("64"); _colorBox.Items.Add("32"); _colorBox.Items.Add("16");
            SelectGifColors(_settings.GifColors);
            y += 30;

            // --- Mouse & effects ---
            Label lblMouse = new Label();
            lblMouse.Text = (_settings.Language == "ru") ? "Мышь и эффекты" : "Mouse & effects";
            lblMouse.Left = left; lblMouse.Top = y; lblMouse.Width = 200;
            lblMouse.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            _captureCursorBox = new CheckBox();
            _captureCursorBox.Text = UiStrings.T(_settings.Language, "settings.captureCursor");
            _captureCursorBox.Left = inputLeft; _captureCursorBox.Top = y; _captureCursorBox.Width = 180;
            _captureCursorBox.Checked = _settings.CaptureCursor;
            y += 26;

            _clickEffectsBox = new CheckBox();
            _clickEffectsBox.Text = UiStrings.T(_settings.Language, "settings.clickEffects");
            _clickEffectsBox.Left = inputLeft; _clickEffectsBox.Top = y; _clickEffectsBox.Width = 200;
            _clickEffectsBox.Checked = _settings.ShowClickEffects;
            _captureCursorBox.CheckedChanged += (s, e) => { if (_clickEffectsBox != null) _clickEffectsBox.Enabled = _captureCursorBox.Checked; };
            _clickEffectsBox.Enabled = _captureCursorBox.Checked;
            _clickColorLeft = _settings.ClickColorLeft;
            _clickColorRight = _settings.ClickColorRight;
            _clickColorMiddle = _settings.ClickColorMiddle;

            Button btnClickFxColors = new Button();
            btnClickFxColors.Text = "⚙";
            btnClickFxColors.Left = inputLeft + 205; btnClickFxColors.Top = y - 2; btnClickFxColors.Width = 28; btnClickFxColors.Height = 24;
            btnClickFxColors.FlatStyle = FlatStyle.System;
            btnClickFxColors.Click += (s, e) => OpenClickColorDialog();
            Controls.Add(btnClickFxColors);
            y += 30;

            _showKeysBox = new CheckBox();
            _showKeysBox.Text = (_settings.Language == "ru") ? "Показывать нажатия клавиш" : "Show keystrokes";
            _showKeysBox.Left = inputLeft; _showKeysBox.Top = y; _showKeysBox.Width = 200;
            _showKeysBox.Checked = _settings.ShowKeystrokes;

            Label lblKeyPos = new Label();
            lblKeyPos.Text = (_settings.Language == "ru") ? "Позиция:" : "Position:";
            lblKeyPos.Left = inputLeft + 210; lblKeyPos.Top = y + 3; lblKeyPos.Width = 60;

            _keyPosBox = new ComboBox();
            _keyPosBox.Left = inputLeft + 275; _keyPosBox.Top = y - 1; _keyPosBox.Width = 120;
            _keyPosBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _keyPosBox.Items.Add("Top-left");
            _keyPosBox.Items.Add("Top-right");
            _keyPosBox.Items.Add("Bottom-left");
            _keyPosBox.Items.Add("Bottom-right");
            _keyPosBox.Items.Add("Near cursor");
            string kp = (_settings.KeystrokePosition ?? "TopLeft").Trim();
            if (string.Equals(kp, "TopRight", StringComparison.OrdinalIgnoreCase)) _keyPosBox.SelectedIndex = 1;
            else if (string.Equals(kp, "BottomLeft", StringComparison.OrdinalIgnoreCase)) _keyPosBox.SelectedIndex = 2;
            else if (string.Equals(kp, "BottomRight", StringComparison.OrdinalIgnoreCase)) _keyPosBox.SelectedIndex = 3;
            else if (string.Equals(kp, "NearCursor", StringComparison.OrdinalIgnoreCase) || string.Equals(kp, "Near cursor", StringComparison.OrdinalIgnoreCase)) _keyPosBox.SelectedIndex = 4;
            else _keyPosBox.SelectedIndex = 0;

            Controls.Add(lblKeyPos);
            Controls.Add(_keyPosBox);
            y += 34;

            // --- Output ---
            Label lblOutSection = new Label();
            lblOutSection.Text = (_settings.Language == "ru") ? "Сохранение и звук" : "Output & sound";
            lblOutSection.Left = left; lblOutSection.Top = y; lblOutSection.Width = 200;
            lblOutSection.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            Label lblSound = new Label();
            lblSound.Text = UiStrings.T(_settings.Language, "settings.sound");
            lblSound.Left = left; lblSound.Top = y + 3; lblSound.Width = 150;

            _soundBox = new ComboBox();
            _soundBox.Left = inputLeft; _soundBox.Top = y; _soundBox.Width = 140;
            _soundBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _soundBox.Items.Add("None"); _soundBox.Items.Add("SoftPop"); _soundBox.Items.Add("SoftChime"); _soundBox.Items.Add("Asterisk"); _soundBox.Items.Add("Beep");
            SelectSound(_settings.NotificationSound);

            Button btnTestSound = new Button();
            btnTestSound.Text = UiStrings.T(_settings.Language, "settings.test");
            btnTestSound.Left = inputLeft + 150; btnTestSound.Top = y - 1; btnTestSound.Width = 60; btnTestSound.Height = 24;
            btnTestSound.Click += (s, e) =>
            {
                try { NotificationSoundPlayer.Play(_soundBox.SelectedItem != null ? _soundBox.SelectedItem.ToString() : "None"); } catch { }
            };
            y += 32;

            Label lblOut = new Label();
            lblOut.Text = (_settings.Language == "ru") ? "Папка GIF:" : "GIF save folder:";
            lblOut.Left = left; lblOut.Top = y + 3; lblOut.Width = 150;

            _outputBox = new TextBox();
            _outputBox.Left = inputLeft; _outputBox.Top = y; _outputBox.Width = 320;
            _outputBox.Text = _settings.ResolveOutputFolder();

            Button btnBrowse = new Button();
            btnBrowse.Text = UiStrings.T(_settings.Language, "settings.browse");
            btnBrowse.Left = inputLeft + 328; btnBrowse.Top = y - 1; btnBrowse.Width = 75; btnBrowse.Height = 24;
            btnBrowse.Click += (s, e) => BrowseOutputFolder();
            y += 28;

            Label lblOutHint = new Label();
            lblOutHint.Text = (_settings.Language == "ru") ? "Все записи сохраняются сюда." : "All recordings are saved here.";
            lblOutHint.Left = inputLeft; lblOutHint.Top = y; lblOutHint.Width = 500; lblOutHint.Height = 18;
            lblOutHint.ForeColor = Color.DimGray;
            y += 30;

            // --- Quality ---
            Label lblQuality = new Label();
            lblQuality.Text = (_settings.Language == "ru") ? "Качество GIF" : "GIF quality";
            lblQuality.Left = left; lblQuality.Top = y; lblQuality.Width = 200;
            lblQuality.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            Label lblEncoder = new Label();
            lblEncoder.Text = "GIF encoder:";
            lblEncoder.Left = left; lblEncoder.Top = y + 3; lblEncoder.Width = 150;

            _encoderBox = new ComboBox();
            _encoderBox.Left = inputLeft; _encoderBox.Top = y; _encoderBox.Width = 160;
            _encoderBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _encoderBox.Items.Add("Custom (default)"); _encoderBox.Items.Add("GDI+ (built-in)");
            SelectEncoder(_settings.Encoder);

            Label lblEncHint = new Label();
            lblEncHint.Text = "GDI+ = simpler, no palette control.";
            lblEncHint.Left = inputLeft + 170; lblEncHint.Top = y + 3; lblEncHint.Width = 340; lblEncHint.Height = 18;
            lblEncHint.ForeColor = Color.DimGray;
            y += 30;

            Label lblPalette = new Label();
            lblPalette.Text = "Palette mode:";
            lblPalette.Left = left; lblPalette.Top = y + 3; lblPalette.Width = 150;

            _paletteModeBox = new ComboBox();
            _paletteModeBox.Left = inputLeft; _paletteModeBox.Top = y; _paletteModeBox.Width = 160;
            _paletteModeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _paletteModeBox.Items.Add("Global (stable)"); _paletteModeBox.Items.Add("Per-frame (more accurate)");
            SelectPaletteMode(_settings.PaletteMode);

            _ditherBox = new CheckBox();
            _ditherBox.Text = (_settings.Language == "ru" ? "Дизеринг" : "Dithering");
            _ditherBox.Left = inputLeft + 170; _ditherBox.Top = y + 1; _ditherBox.Width = 100;
            _ditherBox.Checked = _settings.Dithering;
            y += 30;

            Label lblLang = new Label();
            lblLang.Text = UiStrings.T(_settings.Language, "settings.language");
            lblLang.Left = left; lblLang.Top = y + 3; lblLang.Width = 150;

            _languageBox = new ComboBox();
            _languageBox.Left = inputLeft; _languageBox.Top = y; _languageBox.Width = 120;
            _languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _languageBox.Items.Add("English"); _languageBox.Items.Add("Русский");
            _languageBox.SelectedIndex = string.Equals(_settings.Language, "ru", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

            Label lblPalHint = new Label();
            lblPalHint.Text = UiStrings.T(_settings.Language, "settings.paletteHint");
            lblPalHint.Left = inputLeft + 130; lblPalHint.Top = y + 3; lblPalHint.Width = 390; lblPalHint.Height = 18;
            lblPalHint.ForeColor = Color.DimGray;
            y += 34;

            _encoderBox.SelectedIndexChanged += (s, e) => { UpdateEncoderOptionState(); MarkPresetCustom(); };
            _fpsBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _scaleBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _colorBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _paletteModeBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _ditherBox.CheckedChanged += (s, e) => MarkPresetCustom();

            _showAdvancedBox = new CheckBox();
            _showAdvancedBox.Text = (_settings.Language == "ru") ? "Дополнительные настройки" : "Advanced settings";
            _showAdvancedBox.Left = inputLeft; _showAdvancedBox.Top = y; _showAdvancedBox.Width = 180;
            _showAdvancedBox.Checked = false;
            _showAdvancedBox.CheckedChanged += (s, e) => {
                _advancedPanel.Visible = _showAdvancedBox.Checked;
                int needed = (_showAdvancedBox.Checked ? _advancedPanel.Bottom : _showAdvancedBox.Bottom) + 70;
                this.AutoScrollMinSize = new Size(700, needed);
                if (_showAdvancedBox.Checked && this.ClientSize.Height < needed + 10)
                    this.ClientSize = new Size(this.ClientSize.Width, Math.Min(needed + 10, 760));
            };
            y += 28;

            _status = new Label();
            _status.Left = left; _status.Top = y; _status.Width = 520; _status.Height = 20;
            _status.ForeColor = Color.Firebrick;

            int formBottom = y + 70;
            int desiredHeight = Math.Max(560, formBottom + 90);
            int maxHeight = Screen.PrimaryScreen.WorkingArea.Height - 60;
            if (maxHeight < 500) maxHeight = 500;
            ClientSize = new Size(740, Math.Min(desiredHeight, maxHeight));

            int btnTop = Math.Max(520, ClientSize.Height - 50);
            _btnSave = new Button();
            _btnSave.Text = UiStrings.T(_settings.Language, "settings.save");
            _btnSave.Left = 500;
            _btnSave.Top = btnTop;
            _btnSave.Width = 85;
            _btnSave.Height = 30;
            _btnSave.Click += (s, e) => SaveSettings();

            _btnCancel = new Button();
            _btnCancel.Text = UiStrings.T(_settings.Language, "settings.cancel");
            _btnCancel.Left = 595;
            _btnCancel.Top = btnTop;
            _btnCancel.Width = 85;
            _btnCancel.Height = 30;
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            _status.Top = btnTop - 24;
            this.AutoScrollMinSize = new Size(700, btnTop + 50);

            Controls.Add(lblHotkeys);
            Controls.Add(lblHotkey);
            Controls.Add(_hotkeyBox);
            Controls.Add(lblHotkeyHint);
            Controls.Add(lblFrameHotkey);
            Controls.Add(_frameHotkeyBox);
            Controls.Add(lblFrameHotkeyHint);
            Controls.Add(lblRec);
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
            Controls.Add(_clickEffectsBox);
            Controls.Add(_showKeysBox);
            Controls.Add(lblMouse);
            Controls.Add(lblOutSection);
            Controls.Add(lblQuality);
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

        private void OpenClickColorDialog()
        {
            using (Form f = new Form())
            {
                f.Text = "Click indicator colors";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.ClientSize = new Size(320, 170);
                f.MaximizeBox = false;
                f.MinimizeBox = false;

                Label l1 = new Label(); l1.Text = "Left click:"; l1.Left = 12; l1.Top = 18; l1.Width = 90;
                Label l2 = new Label(); l2.Text = "Right click:"; l2.Left = 12; l2.Top = 58; l2.Width = 90;
                Label l3 = new Label(); l3.Text = "Middle click:"; l3.Left = 12; l3.Top = 98; l3.Width = 90;

                Button b1 = new Button(); b1.Left = 110; b1.Top = 12; b1.Width = 120; b1.Height = 28;
                Button b2 = new Button(); b2.Left = 110; b2.Top = 52; b2.Width = 120; b2.Height = 28;
                Button b3 = new Button(); b3.Left = 110; b3.Top = 92; b3.Width = 120; b3.Height = 28;

                Func<string, Color> parse = (v) => AppSettings.ParseColor(v, 0);
                Action<Button, string> paintBtn = (btn, val) =>
                {
                    Color c = AppSettings.ParseColor(val, 0);
                    btn.BackColor = c;
                    btn.ForeColor = (c.R * 0.299 + c.G * 0.587 + c.B * 0.114) > 140 ? Color.Black : Color.White;
                    btn.Text = c.R + "," + c.G + "," + c.B;
                };

                paintBtn(b1, _clickColorLeft);
                paintBtn(b2, _clickColorRight);
                paintBtn(b3, _clickColorMiddle);

                Func<string, string> pick = (current) =>
                {
                    using (ColorDialog cd = new ColorDialog())
                    {
                        cd.Color = AppSettings.ParseColor(current, 0);
                        cd.FullOpen = true;
                        if (cd.ShowDialog(f) == DialogResult.OK)
                        {
                            Color c = cd.Color;
                            return c.R + "," + c.G + "," + c.B;
                        }
                    }
                    return current;
                };

                b1.Click += (s, e) => { _clickColorLeft = pick(_clickColorLeft); paintBtn(b1, _clickColorLeft); };
                b2.Click += (s, e) => { _clickColorRight = pick(_clickColorRight); paintBtn(b2, _clickColorRight); };
                b3.Click += (s, e) => { _clickColorMiddle = pick(_clickColorMiddle); paintBtn(b3, _clickColorMiddle); };

                Button ok = new Button(); ok.Text = "OK"; ok.Left = 235; ok.Top = 182; ok.Width = 70; ok.DialogResult = DialogResult.OK;
                f.Controls.AddRange(new Control[] { l1, l2, l3, b1, b2, b3, ok });
                f.AcceptButton = ok;
                f.ShowDialog(this);
            }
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

        private void ShowQualityPresetsMenu(Control anchor)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Very Low", null, (s, e) => ApplyQualityPreset("verylow"));
            menu.Items.Add("Low", null, (s, e) => ApplyQualityPreset("low"));
            menu.Items.Add("Default", null, (s, e) => ApplyQualityPreset("default"));
            menu.Items.Add("High", null, (s, e) => ApplyQualityPreset("high"));
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        private void ApplyQualityPreset(string preset)
        {
            // Presets adjust FPS / scale / colors / encoder / palette / dithering.
            _applyingPreset = true;
            try
            {
            string p = (preset ?? "").ToLowerInvariant();
            if (p == "verylow")
            {
                SelectFps(10);
                SelectScale(50);
                SelectGifColors(64);
                SelectEncoder("Custom");
                SelectPaletteMode("Global");
                _ditherBox.Checked = false;
            }
            else if (p == "low")
            {
                SelectFps(15);
                SelectScale(75);
                SelectGifColors(128);
                SelectEncoder("Custom");
                SelectPaletteMode("Global");
                _ditherBox.Checked = false;
            }
            else if (p == "high")
            {
                SelectFps(60);
                SelectScale(100);
                SelectGifColors(256);
                SelectEncoder("Custom");
                SelectPaletteMode("PerFrame");
                _ditherBox.Checked = false;
            }
            else // default
            {
                SelectFps(30);
                SelectScale(100);
                SelectGifColors(256);
                SelectEncoder("Custom");
                SelectPaletteMode("Global");
                _ditherBox.Checked = false;
            }

            UpdateEncoderOptionState();
            _status.ForeColor = Color.DimGray;
            _status.Text = "Preset applied: " + preset + " (click Save to keep)";
            }
            finally
            {
                _applyingPreset = false;
            }
        }

        private void MarkPresetCustom()
        {
            if (_applyingPreset) return;
            if (_presetBox != null && _presetBox.SelectedIndex != 0)
                _presetBox.SelectedIndex = 0;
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

        private void FrameHotkeyBox_KeyDown(object sender, KeyEventArgs e)
        {
            e.SuppressKeyPress = true;

            Keys key = e.KeyCode;
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin)
                return;

            uint mods = 0;
            if (e.Control) mods |= 0x0002;
            if (e.Shift) mods |= 0x0004;
            if (e.Alt) mods |= 0x0001;

            _frameHkModifiers = mods;
            _frameHkKey = (uint)key;
            _frameHotkeyBox.Text = AppSettings.HotkeyText(_frameHkModifiers, _frameHkKey);
            _status.Text = "";
        }

        private void BuildAdvancedPanel()
        {
            _advancedPanel = new Panel();
            _advancedPanel.Left = 10;
            _advancedPanel.Top = _showAdvancedBox.Bottom + 6;
            _advancedPanel.Width = 660;
            _advancedPanel.Height = 64;
            _advancedPanel.Visible = false;
            _advancedPanel.BorderStyle = BorderStyle.FixedSingle;

            Label lbl = new Label();
            lbl.Text = UiStrings.T(_settings.Language, "settings.advanced");
            lbl.Left = 6;
            lbl.Top = 4;
            lbl.Width = 100;
            lbl.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            _autoStartAfterSelectionBox = new CheckBox();
            _autoStartAfterSelectionBox.Text = (_settings.Language == "ru")
                ? "Сразу начинать запись после выделения рамки"
                : "Start recording immediately after drawing frame";
            _autoStartAfterSelectionBox.Left = 6;
            _autoStartAfterSelectionBox.Top = 30;
            _autoStartAfterSelectionBox.Width = 420;
            _autoStartAfterSelectionBox.Checked = _settings.AutoStartRecordingAfterSelection;

            _advancedPanel.Controls.Add(lbl);
            _advancedPanel.Controls.Add(_autoStartAfterSelectionBox);
            _advancedPanel.MouseDown += (s, e) => { this.ActiveControl = null; };
            lbl.MouseDown += (s, e) => { this.ActiveControl = null; };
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
                _advancedPanel.Top = 580;
                _status.Top = 690;
                if (_btnSave != null) _btnSave.Top = 715;
                if (_btnCancel != null) _btnCancel.Top = 715;
                this.ClientSize = new Size(540, 715);
            }
            else
            {
                _status.Top = 585;
                if (_btnSave != null) _btnSave.Top = 610;
                if (_btnCancel != null) _btnCancel.Top = 610;
                this.ClientSize = new Size(540, 610);
            }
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
            string trayIconPath = _settings.TrayIconPath ?? "";
            int scale = ReadScalePercent();
            int gifColors = ReadGifColors();
            string encoder = ReadEncoder();
            string paletteMode = ReadPaletteMode();
            bool dithering = _ditherBox != null && _ditherBox.Checked;
            bool captureCursor = _captureCursorBox != null && _captureCursorBox.Checked;
            bool showClickEffects = _clickEffectsBox != null && _clickEffectsBox.Checked;

            if (!ValidateTrayIconPath(trayIconPath, true))
            {
                _status.Text = UiStrings.T(_settings.Language, "settings.invalidIcon");
                return;
            }

            _settings.HotkeyModifiers = _hkModifiers;
            _settings.HotkeyKey = _hkKey;
            _settings.FrameHotkeyModifiers = _frameHkModifiers;
            _settings.FrameHotkeyKey = _frameHkKey;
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
            _settings.ShowClickEffects = captureCursor && showClickEffects;
            _settings.KeepFrameAfterRecording = _keepFrameBox.Checked;
            _settings.AutoStartRecordingAfterSelection = (_autoStartAfterSelectionBox != null && _autoStartAfterSelectionBox.Checked);
            _settings.ShowKeystrokes = _showKeysBox.Checked;
            string kp = "TopLeft";
            if (_keyPosBox.SelectedIndex == 1) kp = "TopRight";
            else if (_keyPosBox.SelectedIndex == 2) kp = "BottomLeft";
            else if (_keyPosBox.SelectedIndex == 3) kp = "BottomRight";
            else if (_keyPosBox.SelectedIndex == 4) kp = "NearCursor";
            _settings.KeystrokePosition = kp;
            _settings.ClickColorLeft = _clickColorLeft;
            _settings.ClickColorRight = _clickColorRight;
            _settings.ClickColorMiddle = _clickColorMiddle;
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

