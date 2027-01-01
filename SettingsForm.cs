using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AnimatedScreenSnippets
{
    internal sealed class SettingsForm : Form
    {
        private class UiSection { public string Title; public Panel Body; public Button Header; public bool Expanded; }
        private System.Collections.Generic.List<UiSection> _sections = new System.Collections.Generic.List<UiSection>();
        private Panel _sectionsHost;

        private UiSection MakeSection(string title, bool expanded, int bodyHeight)
        {
            UiSection sec = new UiSection();
            sec.Title = title;
            sec.Expanded = expanded;
            Button h = new Button();
            h.Height = 34;
            h.TextAlign = ContentAlignment.MiddleLeft;
            h.FlatStyle = FlatStyle.Flat;
            h.FlatAppearance.BorderSize = 0;
            h.BackColor = SystemColors.Control;
            h.ForeColor = SystemColors.ControlText;
            h.Font = new Font(Font, FontStyle.Bold);
            h.Tag = "sectionHeader";
            h.Text = (expanded ? "▾  " : "▸  ") + title;
            h.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            h.Click += (s,e) => { sec.Expanded = !sec.Expanded; h.Text = (sec.Expanded ? "▾  " : "▸  ") + sec.Title; sec.Body.Visible = sec.Expanded; LayoutSections(); FitToContent(); };
            Panel body = new Panel();
            body.Height = bodyHeight;
            body.Visible = expanded;
            body.BackColor = SystemColors.Control;
            body.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            sec.Header = h; sec.Body = body;
            _sections.Add(sec);
            _sectionsHost.Controls.Add(h);
            _sectionsHost.Controls.Add(body);
            return sec;
        }


        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private void ApplyDarkTitleBar(bool dark)
        {
            try
            {
                if (!dark) return;
                int v = 1;
                if (DwmSetWindowAttribute(this.Handle, 20, ref v, sizeof(int)) != 0)
                    DwmSetWindowAttribute(this.Handle, 19, ref v, sizeof(int));
            }
            catch { }
        }

        private static bool IsWindowsDarkMode()
        {
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1);
                if (v is int) return ((int)v) == 0;
            }
            catch { }
            return false;
        }

        private void ApplyThemeColors(bool dark)
        {
            Color back = dark ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
            Color panel = dark ? Color.FromArgb(43, 43, 43) : SystemColors.Control;
            Color text = dark ? Color.FromArgb(240, 240, 240) : SystemColors.ControlText;
            Color muted = dark ? Color.FromArgb(170, 170, 170) : Color.DimGray;
            Color input = dark ? Color.FromArgb(51, 51, 51) : SystemColors.Window;
            Color inputText = dark ? Color.FromArgb(240, 240, 240) : SystemColors.WindowText;
            Color btn = dark ? Color.FromArgb(58, 58, 58) : SystemColors.Control;
            this.BackColor = back;
            this.ForeColor = text;
            ApplyThemeToControl(this, back, panel, text, muted, input, inputText, btn, dark);
            ApplyDarkTitleBar(dark);
        }

        private void ApplyThemeToControl(Control root, Color back, Color panel, Color text, Color muted, Color input, Color inputText, Color btn, bool dark)
        {
            if (root == null) return;
            foreach (Control c in root.Controls)
            {
                if (c is TextBox)
                {
                    c.BackColor = input; c.ForeColor = inputText;
                    try { ((TextBox)c).BorderStyle = dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D; } catch { }
                }
                else if (c is ComboBox)
                {
                    var cb = (ComboBox)c;
                    cb.BackColor = input; cb.ForeColor = inputText;
                    try { cb.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard; } catch { }
                }
                else if (c is NumericUpDown)
                {
                    c.BackColor = input; c.ForeColor = inputText;
                }
                else if (c is Button)
                {
                    bool isHeader = (c.Tag as string) == "sectionHeader";
                    var bb = (Button)c;
                    if (isHeader)
                    {
                        bb.BackColor = dark ? Color.FromArgb(45,45,45) : Color.FromArgb(236,236,236);
                        bb.ForeColor = text;
                        bb.FlatStyle = FlatStyle.Flat;
                        bb.FlatAppearance.BorderSize = 0;
                        bb.FlatAppearance.MouseOverBackColor = dark ? Color.FromArgb(60,60,60) : Color.FromArgb(225,225,225);
                        bb.FlatAppearance.MouseDownBackColor = dark ? Color.FromArgb(70,70,70) : Color.FromArgb(215,215,215);
                    }
                    else
                    {
                        bb.BackColor = btn; bb.ForeColor = text;
                        bb.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
                        if (dark) { try { bb.FlatAppearance.BorderColor = Color.FromArgb(90,90,90); } catch { } }
                    }
                }
                else if (c is Label)
                {
                    if (c == _status) { c.BackColor = Color.Transparent; }
                    else
                    {
                        c.ForeColor = (c.ForeColor == Color.DimGray || c.ForeColor == SystemColors.GrayText || c.ForeColor == muted) ? muted : text;
                        c.BackColor = Color.Transparent;
                    }
                }
                else if (c is CheckBox)
                {
                    c.ForeColor = text; c.BackColor = Color.Transparent;
                }
                else if (c is Panel)
                {
                    c.BackColor = panel; c.ForeColor = text;
                }
                else
                {
                    c.BackColor = back; c.ForeColor = text;
                }
                if (c.HasChildren) ApplyThemeToControl(c, back, panel, text, muted, input, inputText, btn, dark);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { ApplyDarkTitleBar(IsWindowsDarkMode()); } catch { }
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try { FitToContent(); } catch { }
        }

        private void LayoutSections()
        {
            if (_sectionsHost == null) return;
            int y = 0;
            int w = Math.Max(200, _sectionsHost.ClientSize.Width - 8);
            for (int i=0;i<_sections.Count;i++)
            {
                UiSection sec=_sections[i];
                sec.Header.Left=0; sec.Header.Top=y; sec.Header.Width=w; y += sec.Header.Height + 4;
                sec.Body.Left=0; sec.Body.Top=y; sec.Body.Width=w;
                if (sec.Expanded) { sec.Body.Visible=true; y += sec.Body.Height + 8; } else { sec.Body.Visible=false; }
            }
            int needed = y + 8;
            _sectionsHost.AutoScrollMinSize = new Size(0, needed);
            // Host/buttons are anchored; don't manually fight layout here.
        }

        private void FitToContent()
        {
            try
            {
                if (_sectionsHost == null) return;
                int content = 0;
                for (int i=0;i<_sections.Count;i++)
                {
                    content += _sections[i].Header.Height + 4;
                    if (_sections[i].Expanded) content += _sections[i].Body.Height + 8;
                }
                int wanted = _sectionsHost.Top + content + 100; // room for status/buttons
                int minH = 380;
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                int maxH = wa.Height - 20;
                if (maxH < minH) maxH = minH;
                int targetH = Math.Max(minH, Math.Min(wanted, maxH));
                this.ClientSize = new Size(this.ClientSize.Width, targetH);

                // Keep the whole window visible (expanding sections can push it off-screen).
                int x = this.Left;
                int y = this.Top;
                if (this.Height > wa.Height) y = wa.Top;
                if (this.Right > wa.Right) x = wa.Right - this.Width;
                if (this.Bottom > wa.Bottom) y = wa.Bottom - this.Height;
                if (x < wa.Left) x = wa.Left;
                if (y < wa.Top) y = wa.Top;
                if (x != this.Left || y != this.Top) this.Location = new Point(x, y);
            }
            catch { }
        }

        private readonly AppSettings _settings;
        private uint _hkModifiers;
        private uint _hkKey;

        private TextBox _hotkeyBox;
        private CheckBox _frameHotkeyEnabledBox;
        private TextBox _frameHotkeyBox;
        private uint _frameHkModifiers;
        private uint _frameHkKey;
        private ComboBox _presetBox;
        private bool _applyingPreset;
        private bool _handlingFormatChange;
        private string _lastFormat = "gif";
        private ComboBox _fpsBox;
        private ComboBox _speedBox;
        private NumericUpDown _durationBox;
        private ComboBox _soundBox;
        private ComboBox _scaleBox;
        private ComboBox _colorBox;
        private ComboBox _encoderBox;
        private ComboBox _paletteModeBox;
        private ComboBox _formatBox;
        private ComboBox _videoQualityBox;
        private Label _formatHintLabel;
        private TextBox _ffmpegPathBox;
        private Label _ffmpegStatusLabel;
        private Label _lblVideoQuality;
        private CheckBox _captureAudioBox;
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
                private ComboBox _moveModifierBox;
private TextBox _outputBox;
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
            AutoScroll = false;
            BackColor = SystemColors.Control;
            ClientSize = new Size(760, 440);
            MinimumSize = new Size(640, 360);

            int left = 12;
            int inputLeft = 170;
            int y = 14;

            _sectionsHost = new Panel();
            _sectionsHost.Left = 10;
            _sectionsHost.Top = 44;
            _sectionsHost.Width = this.ClientSize.Width - 20;
            _sectionsHost.Height = this.ClientSize.Height - 132;
            _sectionsHost.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            _sectionsHost.AutoScroll = true;
            _sectionsHost.BackColor = SystemColors.Control;
            this.Controls.Add(_sectionsHost);


            // --- Format (main) ---
            Label lblFormat = new Label();
            lblFormat.Text = (_settings.Language == "ru") ? "╨д╨╛╤А╨╝╨░╤В:" : "Format:";
            lblFormat.Left = left; lblFormat.Top = y + 3; lblFormat.Width = 150;

            _formatBox = new ComboBox();
            _formatBox.Left = inputLeft; _formatBox.Top = y; _formatBox.Width = 200;
            _formatBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _formatBox.Items.Add("GIF (.gif)");
            _formatBox.Items.Add("Animated WebP (.webp)");
            _formatBox.Items.Add("AVIF (.avif)");
            _formatBox.Items.Add("WebM (.webm)");
            _formatBox.Items.Add("MP4 (.mp4)");
            _formatBox.Items.Add("AVI (.avi)");
            SelectOutputFormat(_settings.OutputFormat);
            _lastFormat = AppSettings.NormalizeOutputFormat(_settings.OutputFormat);

            _formatHintLabel = new Label();
            _formatHintLabel.Left = inputLeft + 210; _formatHintLabel.Top = y + 3; _formatHintLabel.Width = 420; _formatHintLabel.Height = 18;
            _formatHintLabel.ForeColor = Color.DimGray;
            _formatHintLabel.Text = GetFormatHintText(_settings.OutputFormat);
            Controls.Add(lblFormat);
            Controls.Add(_formatBox);
            Controls.Add(_formatHintLabel);
            y += 34;

            Label lblFfmpeg = new Label();
            lblFfmpeg.Text = "FFmpeg:";
            lblFfmpeg.Left = left; lblFfmpeg.Top = y + 3; lblFfmpeg.Width = 150;

            _ffmpegPathBox = new TextBox();
            _ffmpegPathBox.Left = inputLeft; _ffmpegPathBox.Top = y; _ffmpegPathBox.Width = 280;
            _ffmpegPathBox.Text = _settings.FfmpegPath ?? "";

            Button btnBrowseFfmpeg = new Button();
            btnBrowseFfmpeg.Text = (_settings.Language == "ru") ? "╨Ю╨▒╨╖╨╛╤А..." : "Browse...";
            btnBrowseFfmpeg.Left = inputLeft + 288; btnBrowseFfmpeg.Top = y - 1; btnBrowseFfmpeg.Width = 75; btnBrowseFfmpeg.Height = 24;
            btnBrowseFfmpeg.Click += (s, e) => BrowseFfmpeg();

            Button btnGetFfmpeg = new Button();
            btnGetFfmpeg.Text = (_settings.Language == "ru") ? "╨б╨║╨░╤З╨░╤В╤М FFmpeg" : "Download FFmpeg";
            btnGetFfmpeg.Left = inputLeft + 368; btnGetFfmpeg.Top = y - 1; btnGetFfmpeg.Width = 120; btnGetFfmpeg.Height = 24;
            btnGetFfmpeg.Click += (s, e) => DownloadFfmpegAuto();

            Controls.Add(lblFfmpeg);
            Controls.Add(_ffmpegPathBox);
            Controls.Add(btnBrowseFfmpeg);
            Controls.Add(btnGetFfmpeg);
            y += 26;

            _ffmpegStatusLabel = new Label();
            _ffmpegStatusLabel.Left = inputLeft;
            _ffmpegStatusLabel.Top = y;
            _ffmpegStatusLabel.Width = 500;
            _ffmpegStatusLabel.Height = 18;
            _ffmpegStatusLabel.ForeColor = Color.DimGray;
            _ffmpegStatusLabel.Text = GetFfmpegStatusText(_settings.FfmpegPath);
            Controls.Add(_ffmpegStatusLabel);
            y += 30;

            // --- Preset ---
            Label lblPreset = new Label();
            lblPreset.Text = (_settings.Language == "ru") ? "╨Я╤А╨╡╤Б╨╡╤В ╨║╨░╤З╨╡╤Б╤В╨▓╨░:" : "Quality preset:";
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
            lblHotkeys.Text = (_settings.Language == "ru") ? "╨У╨╛╤А╤П╤З╨╕╨╡ ╨║╨╗╨░╨▓╨╕╤И╨╕" : "Hotkeys";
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
            lblHotkeyHint.Text = (_settings.Language == "ru") ? "╨У╨╗╨╛╨▒╨░╨╗╤М╨╜╨░╤П (╤А╨░╨▒╨╛╤В╨░╨╡╤В ╨▓╨╡╨╖╨┤╨╡)." : "Global hotkey (works anywhere).";
            lblHotkeyHint.Left = inputLeft + 236; lblHotkeyHint.Top = y + 3; lblHotkeyHint.Width = 280;
            lblHotkeyHint.ForeColor = Color.DimGray;
            y += 30;

            _frameHotkeyEnabledBox = new CheckBox();
            _frameHotkeyEnabledBox.Text = (_settings.Language == "ru") ? "Включить вторичную горячую клавишу" : "Enable secondary hotkey";
            _frameHotkeyEnabledBox.Left = left; _frameHotkeyEnabledBox.Top = y; _frameHotkeyEnabledBox.Width = 420;
            _frameHotkeyEnabledBox.Checked = _settings.FrameHotkeyEnabled;
            y += 28;

            Label lblFrameHotkey = new Label();
            lblFrameHotkey.Text = (_settings.Language == "ru") ? "Вторичная горячая клавиша:" : "Secondary hotkey:";
            lblFrameHotkey.Left = left; lblFrameHotkey.Top = y + 3; lblFrameHotkey.Width = 150;

            _frameHotkeyBox = new TextBox();
            _frameHotkeyBox.Left = inputLeft; _frameHotkeyBox.Top = y; _frameHotkeyBox.Width = 230;
            _frameHotkeyBox.ReadOnly = true;
            _frameHotkeyBox.Text = AppSettings.HotkeyText(_frameHkModifiers, _frameHkKey);
            _frameHotkeyBox.KeyDown += FrameHotkeyBox_KeyDown;
            _frameHotkeyBox.Enabled = _frameHotkeyEnabledBox.Checked;

            Label lblFrameHotkeyHint = new Label();
            lblFrameHotkeyHint.Text = (_settings.Language == "ru") ? "Работает когда рамка в фокусе (по умолч.: Space)." : "Works when frame is focused (default: Space).";
            lblFrameHotkeyHint.Left = inputLeft + 236; lblFrameHotkeyHint.Top = y + 3; lblFrameHotkeyHint.Width = 320;
            lblFrameHotkeyHint.ForeColor = Color.DimGray;
            y += 30;

            _frameHotkeyEnabledBox.CheckedChanged += (s2, e2) => { _frameHotkeyBox.Enabled = _frameHotkeyEnabledBox.Checked; };

            Label lblMoveMod = new Label();
            lblMoveMod.Text = (_settings.Language == "ru") ? "Клавиша перемещения:" : "Move frame hold key:";
            lblMoveMod.Left = left; lblMoveMod.Top = y + 3; lblMoveMod.Width = 150;

            _moveModifierBox = new ComboBox();
            _moveModifierBox.Left = inputLeft; _moveModifierBox.Top = y; _moveModifierBox.Width = 120;
            _moveModifierBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _moveModifierBox.Items.Add("Alt");
            _moveModifierBox.Items.Add("Ctrl");
            _moveModifierBox.Items.Add("Shift");
            string mm = AppSettings.NormalizeMoveFrameModifier(_settings.MoveFrameModifier);
            _moveModifierBox.SelectedIndex = (mm == "Ctrl") ? 1 : (mm == "Shift" ? 2 : 0);

            Label lblMoveModHint = new Label();
            lblMoveModHint.Text = (_settings.Language == "ru") ? "╨г╨┤╨╡╤А╨╢╨╕╨▓╨░╨╣ ╤Н╤В╤Г ╨║╨╗╨░╨▓╨╕╤И╤Г + ╨Ы╨Ъ╨Ь, ╤З╤В╨╛╨▒╤Л ╨┤╨▓╨╕╨│╨░╤В╤М ╤А╨░╨╝╨║╤Г." : "Hold this key + left mouse drag to move frame.";
            lblMoveModHint.Left = inputLeft + 130; lblMoveModHint.Top = y + 3; lblMoveModHint.Width = 360;
            lblMoveModHint.ForeColor = Color.DimGray;

            Controls.Add(lblMoveMod);
            Controls.Add(_moveModifierBox);
            Controls.Add(lblMoveModHint);
            y += 36;

            // --- Recording ---
            Label lblRec = new Label();
            lblRec.Text = (_settings.Language == "ru") ? "╨Ч╨░╨┐╨╕╤Б╤М" : "Recording";
            lblRec.Left = left; lblRec.Top = y; lblRec.Width = 200;
            lblRec.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            _keepFrameBox = new CheckBox();
            _keepFrameBox.Text = (_settings.Language == "ru") ? "╨Ю╤Б╤В╨░╨▓╨╗╤П╤В╤М ╤А╨░╨╝╨║╤Г ╨┐╨╛╤Б╨╗╨╡ ╨╖╨░╨┐╨╕╤Б╨╕" : "Keep frame after recording";
            _keepFrameBox.Left = inputLeft; _keepFrameBox.Top = y; _keepFrameBox.Width = 280;
            _keepFrameBox.Checked = _settings.KeepFrameAfterRecording;
            Controls.Add(_keepFrameBox);
            y += 28;

            _autoStartAfterSelectionBox = new CheckBox();
            _autoStartAfterSelectionBox.Text = (_settings.Language == "ru")
                ? "╨б╤А╨░╨╖╤Г ╨╜╨░╤З╨╕╨╜╨░╤В╤М ╨╖╨░╨┐╨╕╤Б╤М ╨┐╨╛╤Б╨╗╨╡ ╨▓╤Л╨┤╨╡╨╗╨╡╨╜╨╕╤П ╤А╨░╨╝╨║╨╕"
                : "Start recording immediately after drawing frame";
            _autoStartAfterSelectionBox.Left = inputLeft; _autoStartAfterSelectionBox.Top = y; _autoStartAfterSelectionBox.Width = 420;
            _autoStartAfterSelectionBox.Checked = _settings.AutoStartRecordingAfterSelection;
            Controls.Add(_autoStartAfterSelectionBox);
            y += 30;

            Label lblFps = new Label();
            lblFps.Text = UiStrings.T(_settings.Language, "settings.fps");
            lblFps.Left = left; lblFps.Top = y + 3; lblFps.Width = 150;

            _fpsBox = new ComboBox();
            _fpsBox.Left = inputLeft; _fpsBox.Top = y; _fpsBox.Width = 80;
            _fpsBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _fpsBox.Items.Add("10"); _fpsBox.Items.Add("15"); _fpsBox.Items.Add("24"); _fpsBox.Items.Add("30"); _fpsBox.Items.Add("60");

            Label lblSpeed = new Label();
            lblSpeed.Text = (_settings.Language == "ru") ? "╨б╨║╨╛╤А╨╛╤Б╤В╤М ╨▓╨╛╤Б╨┐╤А╨╛╨╕╨╖╨▓.:" : "Playback speed:";
            lblSpeed.Left = left; lblSpeed.Top = y + 30 + 3; lblSpeed.Width = 150;

            _speedBox = new ComboBox();
            _speedBox.Left = inputLeft; _speedBox.Top = y + 30; _speedBox.Width = 80;
            _speedBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _speedBox.Items.Add("0.5x"); _speedBox.Items.Add("1x"); _speedBox.Items.Add("1.5x"); _speedBox.Items.Add("2x"); _speedBox.Items.Add("3x"); _speedBox.Items.Add("4x");
            string sp = _settings.PlaybackSpeed.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _speedBox.SelectedItem = (sp == "0.5" ? "0.5x" : sp == "1.5" ? "1.5x" : sp == "2" ? "2x" : sp == "3" ? "3x" : sp == "4" ? "4x" : "1x");
            if (_speedBox.SelectedIndex < 0) _speedBox.SelectedItem = "1x";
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
            y += 28;

            Label lblScale = new Label();
            lblScale.Name = "lblScale";
            lblScale.Text = UiStrings.T(_settings.Language, "settings.scale");
            lblScale.Left = left; lblScale.Top = y + 3; lblScale.Width = 150;

            _scaleBox = new ComboBox();
            _scaleBox.Left = inputLeft; _scaleBox.Top = y; _scaleBox.Width = 100;
            _scaleBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _scaleBox.Items.Add("100% (default)"); _scaleBox.Items.Add("75%"); _scaleBox.Items.Add("50%"); _scaleBox.Items.Add("25%");
            SelectScale(_settings.CaptureScalePercent);

            Label lblColor = new Label();
            lblColor.Name = "lblColor";
            lblColor.Text = (_settings.Language == "ru") ? "╨ж╨▓╨╡╤В╨░:" : "Colors:";
            lblColor.Left = inputLeft + 115; lblColor.Top = y + 3; lblColor.Width = 45;

            _colorBox = new ComboBox();
            _colorBox.Left = inputLeft + 160; _colorBox.Top = y; _colorBox.Width = 90;
            _colorBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _colorBox.Items.Add("256 (max)"); _colorBox.Items.Add("128"); _colorBox.Items.Add("64"); _colorBox.Items.Add("32"); _colorBox.Items.Add("16");
            SelectGifColors(_settings.GifColors);
            y += 38;

            // --- Mouse & effects ---
            Label lblMouse = new Label();
            lblMouse.Text = (_settings.Language == "ru") ? "╨Ь╤Л╤И╤М ╨╕ ╤Н╤Д╤Д╨╡╨║╤В╤Л" : "Mouse & effects";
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
            btnClickFxColors.Text = "тЪЩ";
            btnClickFxColors.Left = inputLeft + 205; btnClickFxColors.Top = y - 2; btnClickFxColors.Width = 28; btnClickFxColors.Height = 24;
            btnClickFxColors.FlatStyle = FlatStyle.System;
            btnClickFxColors.Click += (s, e) => OpenClickColorDialog();
            Controls.Add(btnClickFxColors);
            y += 30;

            _showKeysBox = new CheckBox();
            _showKeysBox.Text = (_settings.Language == "ru") ? "╨Я╨╛╨║╨░╨╖╤Л╨▓╨░╤В╤М ╨╜╨░╨╢╨░╤В╨╕╤П ╨║╨╗╨░╨▓╨╕╤И" : "Show keystrokes";
            _showKeysBox.Left = inputLeft; _showKeysBox.Top = y; _showKeysBox.Width = 200;
            _showKeysBox.Checked = _settings.ShowKeystrokes;

            Label lblKeyPos = new Label();
            lblKeyPos.Text = (_settings.Language == "ru") ? "╨Я╨╛╨╖╨╕╤Ж╨╕╤П:" : "Position:";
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
            y += 40;

            // --- Output ---
            Label lblOutSection = new Label();
            lblOutSection.Text = (_settings.Language == "ru") ? "╨б╨╛╤Е╤А╨░╨╜╨╡╨╜╨╕╨╡" : "Output";
            lblOutSection.Left = left; lblOutSection.Top = y; lblOutSection.Width = 200;
            lblOutSection.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            Label lblOut = new Label();
            lblOut.Text = (_settings.Language == "ru") ? "╨Я╨░╨┐╨║╨░ ╤Б╨╛╤Е╤А╨░╨╜╨╡╨╜╨╕╤П:" : "Save folder:";
            lblOut.Left = left; lblOut.Top = y + 3; lblOut.Width = 150;

            _outputBox = new TextBox();
            _outputBox.Left = inputLeft; _outputBox.Top = y; _outputBox.Width = 320;
            _outputBox.Text = _settings.ResolveOutputFolder();

            Button btnBrowse = new Button();
            btnBrowse.Text = UiStrings.T(_settings.Language, "settings.browse");
            btnBrowse.Left = inputLeft + 328; btnBrowse.Top = y - 1; btnBrowse.Width = 75; btnBrowse.Height = 24;
            btnBrowse.Click += (s, e) => BrowseOutputFolder();

            Button btnOpenOut = new Button();
            btnOpenOut.Text = (_settings.Language == "ru") ? "╨Ю╤В╨║╤А╤Л╤В╤М ╨┐╨░╨┐╨║╤Г" : "Open folder";
            btnOpenOut.Left = inputLeft + 406; btnOpenOut.Top = y - 1; btnOpenOut.Width = 90; btnOpenOut.Height = 24;
            btnOpenOut.Click += (s, e) =>
            {
                try
                {
                    string pth = (_outputBox != null ? _outputBox.Text : "").Trim();
                    if (string.IsNullOrEmpty(pth)) pth = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                    Directory.CreateDirectory(pth);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = pth, UseShellExecute = true });
                }
                catch { }
            };
            Controls.Add(btnOpenOut);
            y += 28;

            Label lblOutHint = new Label();
            lblOutHint.Text = (_settings.Language == "ru") ? "╨Т╤Б╨╡ ╨╖╨░╨┐╨╕╤Б╨╕ ╤Б╨╛╤Е╤А╨░╨╜╤П╤О╤В╤Б╤П ╤Б╤О╨┤╨░." : "All recordings are saved here.";
            lblOutHint.Left = inputLeft; lblOutHint.Top = y; lblOutHint.Width = 500; lblOutHint.Height = 18;
            lblOutHint.ForeColor = Color.DimGray;
            y += 30;

            Label lblSoundSection = new Label();
            lblSoundSection.Text = (_settings.Language == "ru") ? "╨г╨▓╨╡╨┤╨╛╨╝╨╗╨╡╨╜╨╕╤П" : "Notifications";
            lblSoundSection.Left = left; lblSoundSection.Top = y; lblSoundSection.Width = 200;
            lblSoundSection.Font = new Font(Font, FontStyle.Bold);
            Controls.Add(lblSoundSection);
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
            y += 34;


            // --- Quality ---
            Label lblQuality = new Label();
            lblQuality.Name = "lblQuality";
            lblQuality.Text = (_settings.Language == "ru") ? "╨Ъ╨░╤З╨╡╤Б╤В╨▓╨╛ GIF" : "GIF quality";
            lblQuality.Left = left; lblQuality.Top = y; lblQuality.Width = 200;
            lblQuality.Font = new Font(Font, FontStyle.Bold);
            y += 24;

            _lblVideoQuality = new Label();
            _lblVideoQuality.Text = (_settings.Language == "ru") ? "╨Ъ╨░╤З╨╡╤Б╤В╨▓╨╛ ╨▓╨╕╨┤╨╡╨╛:" : "Video quality:";
            _lblVideoQuality.Left = left; _lblVideoQuality.Top = y + 3; _lblVideoQuality.Width = 150;

            _videoQualityBox = new ComboBox();
            _videoQualityBox.Left = inputLeft; _videoQualityBox.Top = y; _videoQualityBox.Width = 160;
            _videoQualityBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _videoQualityBox.Items.Add("Low");
            _videoQualityBox.Items.Add("Medium");
            _videoQualityBox.Items.Add("High");
            SelectVideoQuality(_settings.VideoQuality);
            Controls.Add(_lblVideoQuality);
            Controls.Add(_videoQualityBox);

            _captureAudioBox = new CheckBox();
            _captureAudioBox.Text = (_settings.Language == "ru") ? "╨Ч╨░╨┐╨╕╤Б╤Л╨▓╨░╤В╤М ╨╖╨▓╤Г╨║ (╤Б╨╕╤Б╤В╨╡╨╝╨╜╤Л╨╣)" : "Capture audio (system)";
            _captureAudioBox.Left = left; _captureAudioBox.Top = y + 1; _captureAudioBox.Width = 320;
            _captureAudioBox.Checked = true;
            Controls.Add(_captureAudioBox);
            y += 30;

            Label lblEncoder = new Label();
            lblEncoder.Name = "lblEncoder";
            lblEncoder.Text = "GIF encoder:";
            lblEncoder.Left = left; lblEncoder.Top = y + 3; lblEncoder.Width = 150;

            _encoderBox = new ComboBox();
            _encoderBox.Left = inputLeft; _encoderBox.Top = y; _encoderBox.Width = 160;
            _encoderBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _encoderBox.Items.Add("Custom (default)"); _encoderBox.Items.Add("GDI+ (built-in)");
            SelectEncoder(_settings.Encoder);

            Label lblEncHint = new Label();
            lblEncHint.Name = "lblEncHint";
            lblEncHint.Text = "GDI+ = simpler, no palette control.";
            lblEncHint.Left = inputLeft + 170; lblEncHint.Top = y + 3; lblEncHint.Width = 340; lblEncHint.Height = 18;
            lblEncHint.ForeColor = Color.DimGray;
            y += 30;

            Label lblPalette = new Label();
            lblPalette.Name = "lblPalette";
            lblPalette.Text = "Palette mode:";
            lblPalette.Left = left; lblPalette.Top = y + 3; lblPalette.Width = 150;

            _paletteModeBox = new ComboBox();
            _paletteModeBox.Left = inputLeft; _paletteModeBox.Top = y; _paletteModeBox.Width = 160;
            _paletteModeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _paletteModeBox.Items.Add("Global (stable)"); _paletteModeBox.Items.Add("Per-frame (more accurate)");
            SelectPaletteMode(_settings.PaletteMode);

            _ditherBox = new CheckBox();
            _ditherBox.Text = (_settings.Language == "ru" ? "╨Ф╨╕╨╖╨╡╤А╨╕╨╜╨│" : "Dithering");
            _ditherBox.Left = inputLeft + 170; _ditherBox.Top = y + 1; _ditherBox.Width = 100;
            _ditherBox.Checked = _settings.Dithering;
            y += 30;

            Label lblLang = new Label();
            lblLang.Text = UiStrings.T(_settings.Language, "settings.language");
            lblLang.Left = left; lblLang.Top = y + 3; lblLang.Width = 150;

            _languageBox = new ComboBox();
            _languageBox.Left = inputLeft; _languageBox.Top = y; _languageBox.Width = 180;
            _languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 0; i < UiStrings.SupportedLanguages.Length; i++) _languageBox.Items.Add(UiStrings.SupportedLanguages[i].Name);
            int langIdx = 0;
            for (int i = 0; i < UiStrings.SupportedLanguages.Length; i++) { if (string.Equals(UiStrings.SupportedLanguages[i].Code, _settings.Language, StringComparison.OrdinalIgnoreCase)) { langIdx = i; break; } }
            _languageBox.SelectedIndex = langIdx;
            _languageBox.SelectedIndexChanged += (s, e) => { int idx = _languageBox.SelectedIndex; if (idx >= 0 && idx < UiStrings.SupportedLanguages.Length) _settings.Language = UiStrings.SupportedLanguages[idx].Code; ApplyLanguageToUi(); };

            Label lblPalHint = new Label();
            lblPalHint.Text = UiStrings.T(_settings.Language, "settings.paletteHint");
            lblPalHint.Left = inputLeft + 130; lblPalHint.Top = y + 3; lblPalHint.Width = 390; lblPalHint.Height = 18;
            lblPalHint.ForeColor = Color.DimGray;
            y += 34;

            _encoderBox.SelectedIndexChanged += (s, e) => { UpdateEncoderOptionState(); MarkPresetCustom(); };
            _formatBox.SelectedIndexChanged += (s, e) => { HandleFormatSelectionChanged(); };
            UpdateFormatUiState();
            _fpsBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _scaleBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _colorBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _paletteModeBox.SelectedIndexChanged += (s, e) => MarkPresetCustom();
            _ditherBox.CheckedChanged += (s, e) => MarkPresetCustom();


            _status = new Label();
            _status.Left = left; _status.Top = y; _status.Width = 520; _status.Height = 20;
            _status.ForeColor = Color.Firebrick;

            int btnTop = this.ClientSize.Height - 52;
            _btnSave = new Button();
            _btnSave.Text = UiStrings.T(_settings.Language, "settings.save");
            _btnSave.Left = this.ClientSize.Width - 210;
            _btnSave.Top = btnTop;
            _btnSave.Width = 96;
            _btnSave.Height = 34;
            _btnSave.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnSave.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnSave.FlatStyle = FlatStyle.Flat;
            _btnSave.BackColor = Color.FromArgb(52, 86, 139);
            _btnSave.ForeColor = Color.White;
            _btnSave.FlatAppearance.BorderSize = 0;
            _btnSave.Cursor = Cursors.Hand;
            _btnSave.Click += (s, e) => SaveSettings();

            _btnCancel = new Button();
            _btnCancel.Text = UiStrings.T(_settings.Language, "settings.cancel");
            _btnCancel.Left = this.ClientSize.Width - 106;
            _btnCancel.Top = btnTop;
            _btnCancel.Width = 96;
            _btnCancel.Height = 34;
            _btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnCancel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _btnCancel.FlatStyle = FlatStyle.Flat;
            _btnCancel.BackColor = Color.FromArgb(245,245,246);
            _btnCancel.ForeColor = Color.FromArgb(50, 50, 50);
            _btnCancel.FlatAppearance.BorderColor = Color.FromArgb(210, 210, 210);
            _btnCancel.Cursor = Cursors.Hand;
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            _status.Top = btnTop - 24;
            _status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _status.Width = this.ClientSize.Width - 240;

            Controls.Add(lblHotkeys);
            Controls.Add(lblHotkey);
            Controls.Add(_hotkeyBox);
            Controls.Add(lblHotkeyHint);
            Controls.Add(_frameHotkeyEnabledBox);
            Controls.Add(lblFrameHotkey);
            Controls.Add(_frameHotkeyBox);
            Controls.Add(lblFrameHotkeyHint);
            Controls.Add(lblRec);
            Controls.Add(lblFps);
            Controls.Add(lblSpeed);
            Controls.Add(_speedBox);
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

            UpdateEncoderOptionState();
            UpdateFormatUiState();
            KeyPreview = true;
            SetupCollapsibleSections();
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
        private void SetupCollapsibleSections()
        {
            try
            {
                if (_sectionsHost == null) return;

                UiSection secFormat = MakeSection((_settings.Language=="ru"?"╨д╨╛╤А╨╝╨░╤В ╨╕ FFmpeg":"Format & FFmpeg"), true, 120);
                UiSection secHotkeys = MakeSection((_settings.Language=="ru"?"╨У╨╛╤А╤П╤З╨╕╨╡ ╨║╨╗╨░╨▓╨╕╤И╨╕":"Hotkeys"), false, 150);
                UiSection secQuality = MakeSection((_settings.Language=="ru"?"╨Ъ╨░╤З╨╡╤Б╤В╨▓╨╛":"Quality"), false, 230);
                UiSection secRecording = MakeSection((_settings.Language=="ru"?"╨Ч╨░╨┐╨╕╤Б╤М":"Recording"), false, 160);
                UiSection secMouse = MakeSection((_settings.Language=="ru"?"╨Ь╤Л╤И╤М ╨╕ ╨║╨╗╨░╨▓╨╕╤И╨╕":"Mouse & keys"), false, 160);
                UiSection secOutput = MakeSection((_settings.Language=="ru"?"╨б╨╛╤Е╤А╨░╨╜╨╡╨╜╨╕╨╡ ╨╕ ╤Г╨▓╨╡╨┤╨╛╨╝╨╗╨╡╨╜╨╕╤П":"Output & notifications"), false, 180);

                System.Collections.Generic.Dictionary<Control, Point> orig = new System.Collections.Generic.Dictionary<Control, Point>();
                foreach (Control c in GetAllControls(this)) { try { orig[c] = new Point(c.Left, c.Top); } catch {} }

                System.Func<Control, Control> FindLabelFor = (ctrl) => {
                    if (ctrl == null || !orig.ContainsKey(ctrl)) return null;
                    Point p0 = orig[ctrl];
                    Control best = null; int bestDist = 999999;
                    foreach (Control c in GetAllControls(this))
                    {
                        if (!(c is Label)) continue;
                        if (c == ctrl) continue;
                        if (!orig.ContainsKey(c)) continue;
                        Point p = orig[c];
                        int dy = Math.Abs(p.Y - p0.Y);
                        int dx = p0.X - p.X;
                        if (dy <= 8 && dx >= -40 && dx < 600)
                        {
                            int dist = dy * 50 + Math.Abs(dx);
                            if (dist < bestDist) { bestDist = dist; best = c; }
                        }
                    }
                    return best;
                };

                System.Action<UiSection, Control, int> Place = (sec, c, top) => {
                    if (sec==null || c==null) return;
                    try { if (c.Parent != null) c.Parent.Controls.Remove(c); } catch {}
                    c.Left = Math.Max(2, c.Left - 10);
                    c.Top = top;
                    sec.Body.Controls.Add(c);
                    int need = c.Top + c.Height + 8;
                    if (need > sec.Body.Height) sec.Body.Height = need;
                };

                System.Action<UiSection, Control, int> PlaceRow = (sec, field, top) => {
                    if (sec==null || field==null) return;
                    Control lbl = FindLabelFor(field);
                    if (lbl != null) Place(sec, lbl, top+3);
                    Place(sec, field, top);
                    // also move a hint label on the same row to the right of field (if any)
                    if (orig.ContainsKey(field))
                    {
                        Point p0 = orig[field];
                        foreach (Control c in GetAllControls(this))
                        {
                            if (!(c is Label)) continue;
                            if (c == lbl) continue;
                            if (!orig.ContainsKey(c)) continue;
                            Point p = orig[c];
                            int dy = Math.Abs(p.Y - p0.Y);
                            if (dy <= 8 && p.X > p0.X + 20)
                            {
                                Place(sec, c, top+3);
                            }
                        }
                    }
                };

                // Format
                int t = 8;
                PlaceRow(secFormat, _formatBox, t); t+=30;
                PlaceRow(secFormat, _ffmpegPathBox, t);
                // ffmpeg buttons (pick browse closest to ffmpeg box)
                Control ffBrowse = null, outBrowse = null;
                foreach (Control c in GetAllControls(this)) {
                    if (c is Button) {
                        string bt = c.Text ?? "";
                        if (bt.StartsWith("Browse", StringComparison.OrdinalIgnoreCase) || bt.StartsWith("╨Ю╨▒╨╖╨╛╤А", StringComparison.OrdinalIgnoreCase)) {
                            if (orig.ContainsKey(c) && _outputBox!=null && orig.ContainsKey(_outputBox) && Math.Abs(orig[c].Y - orig[_outputBox].Y) < 20) outBrowse = c;
                            else if (orig.ContainsKey(c) && _ffmpegPathBox!=null && orig.ContainsKey(_ffmpegPathBox) && Math.Abs(orig[c].Y - orig[_ffmpegPathBox].Y) < 20) ffBrowse = c;
                            else if (ffBrowse==null) ffBrowse=c; else outBrowse=c;
                        }
                    }
                }
                Place(secFormat, ffBrowse, t-1);
                Place(secFormat, FindButtonByTextStarts("Download FFmpeg","╨б╨║╨░╤З╨░╤В╤М FFmpeg"), t-1);
                t+=26;
                Place(secFormat, _ffmpegStatusLabel, t); t+=22;
                PlaceRow(secFormat, _presetBox, t); t+=34;
                secFormat.Body.Height = t+8;

                // Hotkeys
                t=8;
                PlaceRow(secHotkeys, _hotkeyBox, t); t+=30;
                Place(secHotkeys, _frameHotkeyEnabledBox, t); t+=28;
                PlaceRow(secHotkeys, _frameHotkeyBox, t); t+=30;
                PlaceRow(secHotkeys, _moveModifierBox, t); t+=36;
                secHotkeys.Body.Height = t+8;

                // Recording
                t=8;
                Place(secRecording, _keepFrameBox, t); t+=28;
                Place(secRecording, _autoStartAfterSelectionBox, t); t+=30;
                PlaceRow(secRecording, _durationBox, t);
                // sec label next to duration
                Place(secRecording, FindLabelByText("sec","╤Б╨╡╨║"), t+3);
                t+=26;
                Control autoStop = FindLabelByText("Auto-stops recording at this limit.","╨Р╨▓╤В╨╛-╨╛╤Б╤В╨░╨╜╨╛╨▓╨║╨░ ╨╖╨░╨┐╨╕╤Б╨╕ ╨┐╤А╨╕ ╨┤╨╛╤Б╤В╨╕╨╢╨╡╨╜╨╕╨╕ ╨╗╨╕╨╝╨╕╤В╨░.");
                Place(secRecording, autoStop, t); t+=24;
                secRecording.Body.Height = t+8;

                // Mouse & keys
                t=8;
                Control clickColorsBtn = FindButtonByTextStarts("Colors","╨ж╨▓╨╡╤В╨░","?","тЪЩ");
                if (clickColorsBtn == null) {
                    // fallback: small button near click effects row
                    foreach (Control c in GetAllControls(this)) { if (c is Button && c.Width <= 34 && c.Height <= 30) { clickColorsBtn = c; break; } }
                }
                Place(secMouse, _captureCursorBox, t); Place(secMouse, _clickEffectsBox, t); Place(secMouse, clickColorsBtn, t-2); t+=30;
                Place(secMouse, _showKeysBox, t); PlaceRow(secMouse, _keyPosBox, t); t+=34;
                secMouse.Body.Height = t+8;

                // Output
                t=8;
                PlaceRow(secOutput, _outputBox, t); Place(secOutput, outBrowse, t-1); Place(secOutput, FindButtonByTextStarts("Open folder","╨Ю╤В╨║╤А╤Л╤В╤М ╨┐╨░╨┐╨║╤Г"), t-1); t+=28;
                Place(secOutput, FindLabelByText("All recordings are saved here.","╨Т╤Б╨╡ ╨╖╨░╨┐╨╕╤Б╨╕ ╤Б╨╛╤Е╤А╨░╨╜╤П╤О╤В╤Б╤П ╤Б╤О╨┤╨░."), t); t+=30;
                PlaceRow(secOutput, _soundBox, t); Place(secOutput, FindButtonByTextStarts("Test","╨в╨╡╤Б╤В"), t-1); t+=34;
                secOutput.Body.Height = t+8;

                // Quality
                t=8;
                Place(secQuality, FindControlByName("lblQuality"), t); t+=24;
                PlaceRow(secQuality, _videoQualityBox, t); t+=30;
                PlaceRow(secQuality, _fpsBox, t); t+=30;
                PlaceRow(secQuality, _scaleBox, t); Place(secQuality, FindControlByName("lblColor"), t+3); Place(secQuality, _colorBox, t); t+=30;
                PlaceRow(secQuality, _encoderBox, t); Place(secQuality, FindControlByName("lblEncHint"), t+3); t+=30;
                PlaceRow(secQuality, _paletteModeBox, t); Place(secQuality, _ditherBox, t+1); t+=30;
                Place(secQuality, _captureAudioBox, t); t+=34;
                secQuality.Body.Height = t+8;

                // Place language always visible at top (outside sections)
                try {
                    Control lblLang = null;
                    if (_languageBox != null && orig.ContainsKey(_languageBox)) {
                        Point p0 = orig[_languageBox];
                        foreach (Control c in GetAllControls(this)) { if (c is Label && orig.ContainsKey(c)) { Point p=orig[c]; if (Math.Abs(p.Y-p0.Y)<=8 && p0.X-p.X>=-40 && p0.X-p.X<600) { lblLang=c; break; } } }
                    }
                    if (lblLang != null) { if (lblLang.Parent!=null) lblLang.Parent.Controls.Remove(lblLang); lblLang.Left = 12; lblLang.Top = 14; this.Controls.Add(lblLang); lblLang.Visible = true; lblLang.BringToFront(); }
                    if (_languageBox != null) { if (_languageBox.Parent!=null) _languageBox.Parent.Controls.Remove(_languageBox); _languageBox.Left = 180; _languageBox.Top = 10; this.Controls.Add(_languageBox); _languageBox.Visible = true; _languageBox.BringToFront(); }
                } catch {}

                // Hide leftover old section-title labels (replaced by collapsible headers)
                foreach (Control c in this.Controls)
                {
                    if (c == _sectionsHost || c == _status || c == _btnSave || c == _btnCancel || c == _languageBox) continue;
                    // keep language label visible
                    if (c is Label && c.Text != null && (c.Text.IndexOf("Language", StringComparison.OrdinalIgnoreCase) >= 0 || c.Text.IndexOf("╨п╨╖╤Л╨║", StringComparison.OrdinalIgnoreCase) >= 0)) { c.Visible = true; continue; }
                    // old duplicate section labels etc. - hide to avoid clutter
                    try { c.Visible = false; } catch {}
                }

                // Style buttons for a cleaner look
                foreach (Control c in GetAllControls(this))
                {
                    Button b = c as Button;
                    if (b == null) continue;
                    if (b == _btnSave || b == _btnCancel) continue;
                    if (b == null) continue;
                    // section headers already styled
                    bool isSectionHeader = false;
                    for (int i=0;i<_sections.Count;i++) if (_sections[i].Header == b) { isSectionHeader = true; break; }
                    if (isSectionHeader) continue;
                    b.FlatStyle = FlatStyle.Flat;
                    b.BackColor = Color.FromArgb(248,248,249);
                    b.ForeColor = Color.FromArgb(45,45,45);
                    b.FlatAppearance.BorderColor = Color.FromArgb(210,210,210);
                    b.Cursor = Cursors.Hand;
                }

                LayoutSections();
                ApplyThemeColors(IsWindowsDarkMode());
            }
            catch { }
        }



        
        private Control FindControlByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Control[] a = this.Controls.Find(name, true);
            if (a != null && a.Length > 0) return a[0];
            return null;
        }
        private Control FindLabelByText(params string[] texts)
        {
            foreach (Control c in GetAllControls(this)) { if (c is Label) { for(int i=0;i<texts.Length;i++) if (string.Equals(c.Text, texts[i], StringComparison.OrdinalIgnoreCase)) return c; } }
            return null;
        }
        private Control FindButtonByText(params string[] texts)
        {
            foreach (Control c in GetAllControls(this)) { if (c is Button) { for(int i=0;i<texts.Length;i++) if (string.Equals(c.Text, texts[i], StringComparison.OrdinalIgnoreCase)) return c; } }
            return null;
        }
        private System.Collections.Generic.List<Control> GetAllControls(Control root)
        {
            System.Collections.Generic.List<Control> list = new System.Collections.Generic.List<Control>();
            if (root==null) return list;
            foreach (Control c in root.Controls) { list.Add(c); list.AddRange(GetAllControls(c)); }
            return list;
        }
private Control FindButtonByTextStarts(params string[] texts)
        {
            foreach (Control c in GetAllControls(this)) { if (c is Button) { for(int i=0;i<texts.Length;i++) { string t = c.Text ?? ""; if (t.StartsWith(texts[i], StringComparison.OrdinalIgnoreCase) || string.Equals(t, texts[i], StringComparison.OrdinalIgnoreCase)) return c; } } }
            return null;
        }
        private Control FindTextBoxAtApprox(int index)
        {
            System.Collections.Generic.List<TextBox> list = new System.Collections.Generic.List<TextBox>();
            foreach (Control c in GetAllControls(this)) { if (c is TextBox && ((TextBox)c).ReadOnly) list.Add((TextBox)c); }
            if (index >=0 && index < list.Count) return list[index];
            return null;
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

        private void SelectOutputFormat(string fmt)
        {
            string f = AppSettings.NormalizeOutputFormat(fmt);
            switch (f)
            {
                case "webp": _formatBox.SelectedIndex = 1; break;
                case "avif": _formatBox.SelectedIndex = 2; break;
                case "webm": _formatBox.SelectedIndex = 3; break;
                case "mp4": _formatBox.SelectedIndex = 4; break;
                case "avi": _formatBox.SelectedIndex = 5; break;
                default: _formatBox.SelectedIndex = 0; break;
            }
        }

        private string ReadOutputFormat()
        {
            if (_formatBox == null || _formatBox.SelectedItem == null) return "gif";
            string s = _formatBox.SelectedItem.ToString();
            if (s.IndexOf("WebP", StringComparison.OrdinalIgnoreCase) >= 0) return "webp";
            if (s.IndexOf("AVIF", StringComparison.OrdinalIgnoreCase) >= 0) return "avif";
            if (s.IndexOf("WebM", StringComparison.OrdinalIgnoreCase) >= 0) return "webm";
            if (s.IndexOf("MP4", StringComparison.OrdinalIgnoreCase) >= 0) return "mp4";
            if (s.IndexOf("AVI", StringComparison.OrdinalIgnoreCase) >= 0) return "avi";
            return "gif";
        }

        private string GetFormatHintText(string fmt)
        {
            string f = AppSettings.NormalizeOutputFormat(fmt);
            bool ru = string.Equals(_settings.Language, "ru", StringComparison.OrdinalIgnoreCase);
            switch (f)
            {
                case "gif":
                    return ru ? "╨Т╤Б╤В╤А╨╛╨╡╨╜╨╜╤Л╨╣ GIF-╤Н╨╜╨║╨╛╨┤╨╡╤А (╨▒╨╡╨╖ FFmpeg)." : "Built-in GIF encoder (no FFmpeg needed).";
                case "webp":
                    return ru ? "╨Э╤Г╨╢╨╡╨╜ FFmpeg. ╨е╨╛╤А╨╛╤И ╨┤╨╗╤П ╤И╨╡╤А╨╕╨╜╨│╨░ (loop)." : "Needs FFmpeg. Good for sharing (loop).";
                case "avif":
                    return ru ? "╨Э╤Г╨╢╨╡╨╜ FFmpeg (╤Б ╨┐╨╛╨┤╨┤╨╡╤А╨╢╨║╨╛╨╣ AVIF). ╨Ь╨╛╨╢╨╡╤В ╨▒╤Л╤В╤М ╤В╤П╨╢╤С╨╗╤Л╨╝." : "Needs FFmpeg (with AVIF support). Can be slower/heavier.";
                case "webm":
                    return ru ? "╨Э╤Г╨╢╨╡╨╜ FFmpeg. ╨Т╨╕╨┤╨╡╨╛ ╤Д╨╛╤А╨╝╨░╤В (VP9)." : "Needs FFmpeg. Video format (VP9).";
                case "avi":
                    return ru ? "╨Э╤Г╨╢╨╡╨╜ FFmpeg. ╨б╨╛╨▓╨╝╨╡╤Б╤В╨╕╨╝╤Л╨╣ ╨▓╨╕╨┤╨╡╨╛ ╤Д╨░╨╣╨╗." : "Needs FFmpeg. Compatible video file.";
                default:
                    return "";
            }
        }

        private void SelectVideoQuality(string quality)
        {
            string q = AppSettings.NormalizeVideoQuality(quality);
            if (q == "Low") _videoQualityBox.SelectedIndex = 0;
            else if (q == "High") _videoQualityBox.SelectedIndex = 2;
            else _videoQualityBox.SelectedIndex = 1;
        }

        private string ReadVideoQuality()
        {
            if (_videoQualityBox == null || _videoQualityBox.SelectedItem == null) return "Medium";
            return AppSettings.NormalizeVideoQuality(_videoQualityBox.SelectedItem.ToString());
        }

        private void HandleFormatSelectionChanged()
        {
            if (_handlingFormatChange) return;
            _handlingFormatChange = true;
            try
            {
                string fmt = ReadOutputFormat();
                // store audio setting for previous format
                if (_captureAudioBox != null)
                {
                    if (_lastFormat == "webm") _settings.CaptureAudioWebm = _captureAudioBox.Checked;
                    if (_lastFormat == "mp4") _settings.CaptureAudioMp4 = _captureAudioBox.Checked;
                    if (_lastFormat == "avi") _settings.CaptureAudioAvi = _captureAudioBox.Checked;
                }
                if (!AppSettings.IsGifFormat(fmt))
                {
                    string ffmpeg = ResolveFfmpegPath(_ffmpegPathBox != null ? _ffmpegPathBox.Text : _settings.FfmpegPath);
                    if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(ffmpeg))
                    {
                        var ask = MessageBox.Show(this,
                            "FFmpeg is required for " + fmt.ToUpperInvariant() + " format.\n\nDo you want to download and install FFmpeg now?",
                            "AnimatedScreenSnippets - FFmpeg required",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);

                        if (ask == DialogResult.Yes)
                        {
                            DownloadFfmpegAuto(false);
                            ffmpeg = ResolveFfmpegPath(_ffmpegPathBox != null ? _ffmpegPathBox.Text : _settings.FfmpegPath);
                        }

                        if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(ffmpeg))
                        {
                            // Do not allow non-GIF selection without ffmpeg
                            SelectOutputFormat("gif");
                        }
                    }
                }

                UpdateFormatUiState();
                _lastFormat = ReadOutputFormat();
            }
            finally
            {
                _handlingFormatChange = false;
            }
        }

        private void UpdateFormatUiState()
        {
            string fmt = ReadOutputFormat();
            bool isGif = AppSettings.IsGifFormat(fmt);
            bool isWebmOrAvi = (fmt == "webm" || fmt == "avi" || fmt == "mp4");
            if (_formatHintLabel != null) _formatHintLabel.Text = GetFormatHintText(fmt);

            if (_lblVideoQuality != null) _lblVideoQuality.Visible = !isGif;
            if (_videoQualityBox != null) _videoQualityBox.Visible = !isGif;
            if (_captureAudioBox != null)
            {
                _captureAudioBox.Visible = isWebmOrAvi;
                if (isWebmOrAvi)
                {
                    // default on per format
                    if (fmt == "webm") _captureAudioBox.Checked = _settings.CaptureAudioWebm;
                    if (fmt == "mp4") _captureAudioBox.Checked = _settings.CaptureAudioMp4;
                    if (fmt == "avi") _captureAudioBox.Checked = _settings.CaptureAudioAvi;
                }
            }

            // GIF-only controls
            if (_encoderBox != null) _encoderBox.Enabled = isGif;
            if (_paletteModeBox != null) _paletteModeBox.Enabled = isGif;
            if (_ditherBox != null) _ditherBox.Enabled = isGif;
            if (_presetBox != null) _presetBox.Enabled = isGif;
            if (_colorBox != null) _colorBox.Enabled = isGif;

            // Labels / section
            SetControlEnabledByName("lblQuality", true);
            SetControlEnabledByName("lblEncoder", isGif);
            SetControlEnabledByName("lblPalette", isGif);
            SetControlEnabledByName("lblEncHint", isGif);
            SetControlEnabledByName("lblPalHint", isGif);
            SetControlEnabledByName("lblColor", isGif);
            SetControlEnabledByName("lblScale", true);

            // Keep section title clear for selected format
            try {
                Control[] q = this.Controls.Find("lblQuality", true);
                if (q.Length > 0 && q[0] is Label)
                {
                    string fmtName = AppSettings.OutputFormatLabel(fmt);
                    ((Label)q[0]).Text = isGif
                        ? ((_settings.Language == "ru") ? "╨Ъ╨░╤З╨╡╤Б╤В╨▓╨╛ GIF" : "GIF quality")
                        : ((_settings.Language == "ru") ? ("╨Ъ╨░╤З╨╡╤Б╤В╨▓╨╛ (" + fmtName + ")") : ("Quality (" + fmtName + ")"));
                }
            } catch { }

            if (isGif) UpdateEncoderOptionState();
        }

        private void SetControlEnabledByName(string name, bool enabled)
        {
            try
            {
                Control[] found = this.Controls.Find(name, true);
                for (int i = 0; i < found.Length; i++) found[i].Enabled = enabled;
            }
            catch { }
        }

        private void OpenFfmpegDownload()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://ffmpeg.org/download.html",
                    UseShellExecute = true
                });
            }
            catch { }
        }

        private void DownloadFfmpegAuto()
        {
            DownloadFfmpegAuto(true);
        }

        private void DownloadFfmpegAuto(bool confirm)
        {
            string targetDir = AppDomain.CurrentDomain.BaseDirectory;
            string targetExe = Path.Combine(targetDir, "ffmpeg.exe");
            if (File.Exists(targetExe))
            {
                var r = MessageBox.Show(this,
                    "ffmpeg.exe already exists next to AnimatedScreenSnippets.\n\nUse it?",
                    "AnimatedScreenSnippets", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes)
                {
                    _ffmpegPathBox.Text = targetExe;
                    if (_ffmpegStatusLabel != null) _ffmpegStatusLabel.Text = GetFfmpegStatusText(targetExe);
                    return;
                }
            }

            if (confirm)
            {
                var ask = MessageBox.Show(this,
                    "Download FFmpeg now and place ffmpeg.exe next to AnimatedScreenSnippets?\n\n" +
                    "Source: gyan.dev (FFmpeg Windows essentials build).\n" +
                    "This may take a few minutes.",
                    "AnimatedScreenSnippets - Download FFmpeg",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (ask != DialogResult.Yes) return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "AnimatedScreenSnippets - Downloading FFmpeg";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(460, 120);
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ControlBox = false;

                Label lbl = new Label();
                lbl.Left = 12; lbl.Top = 14; lbl.Width = 430; lbl.Height = 40;
                lbl.Text = "Starting download...";
                dlg.Controls.Add(lbl);

                ProgressBar bar = new ProgressBar();
                bar.Left = 12; bar.Top = 58; bar.Width = 430; bar.Height = 18;
                bar.Minimum = 0; bar.Maximum = 100;
                dlg.Controls.Add(bar);

                System.Net.WebClient wc = new System.Net.WebClient();
                Exception error = null; string downloadedZip = null;
                wc.DownloadProgressChanged += (s, e) =>
                {
                    try
                    {
                        bar.Value = Math.Max(0, Math.Min(100, e.ProgressPercentage));
                        lbl.Text = "Downloading FFmpeg... " + e.ProgressPercentage + "% (" + (e.BytesReceived / 1024 / 1024) + " MB / " + (e.TotalBytesToReceive / 1024 / 1024) + " MB)";
                    }
                    catch { }
                };
                wc.DownloadFileCompleted += (s, e) =>
                {
                    error = e.Error;
                    if (e.Cancelled) error = new OperationCanceledException("Cancelled.");
                    try { dlg.Close(); } catch { }
                };

                string tempZip = Path.Combine(Path.GetTempPath(), "AnimatedScreenSnippets_ffmpeg_" + Guid.NewGuid().ToString("N") + ".zip");
                downloadedZip = tempZip;
                try
                {
                    try { System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072; } catch { }
                    wc.DownloadFileAsync(new Uri("https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip"), tempZip);
                    dlg.ShowDialog(this);
                }
                finally
                {
                    try { wc.Dispose(); } catch { }
                }

                if (error != null)
                {
                    try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                    MessageBox.Show(this,
                        "Could not download FFmpeg automatically.\n\n" + error.Message + "\n\nYou can use 'Get FFmpeg...' page and place ffmpeg.exe next to AnimatedScreenSnippets.exe.",
                        "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    OpenFfmpegDownload();
                    return;
                }

                // Extract ffmpeg.exe using PowerShell Expand-Archive
                string extractDir = Path.Combine(Path.GetTempPath(), "AnimatedScreenSnippets_ffmpeg_extract_" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(extractDir);
                    RunProcessAndWait("powershell", "-NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -LiteralPath '" + tempZip.Replace("'", "''") + "' -DestinationPath '" + extractDir.Replace("'", "''") + "' -Force\"", 300000);

                    string found = null;
                    foreach (string f in Directory.GetFiles(extractDir, "ffmpeg.exe", SearchOption.AllDirectories))
                    {
                        found = f; break;
                    }
                    if (string.IsNullOrEmpty(found) || !File.Exists(found))
                        throw new FileNotFoundException("ffmpeg.exe was not found inside the downloaded archive.");

                    File.Copy(found, targetExe, true);
                    _ffmpegPathBox.Text = targetExe;
                    if (_ffmpegStatusLabel != null) _ffmpegStatusLabel.Text = GetFfmpegStatusText(targetExe);
                    MessageBox.Show(this, "FFmpeg downloaded and placed next to AnimatedScreenSnippets:\n" + targetExe, "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this,
                        "FFmpeg downloaded but could not be installed automatically.\n\n" + ex.Message + "\n\nYou can extract ffmpeg.exe manually and place it next to AnimatedScreenSnippets.exe.",
                        "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    OpenFfmpegDownload();
                }
                finally
                {
                    try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                    try { if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true); } catch { }
                }
            }
        }

        private static void RunProcessAndWait(string fileName, string arguments, int timeoutMs)
        {
            System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
            psi.FileName = fileName;
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
            {
                if (p == null) throw new InvalidOperationException("Could not start: " + fileName);
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    throw new TimeoutException("Timed out: " + fileName);
                }
                if (p.ExitCode != 0)
                {
                    string err = "";
                    try { err = p.StandardError.ReadToEnd(); } catch { }
                    throw new InvalidOperationException(fileName + " failed. " + err);
                }
            }
        }



        private void ApplyLanguageToUi()
        {
            string lang = _settings.Language;
            bool ru = string.Equals(lang, "ru", StringComparison.OrdinalIgnoreCase);
            Text = UiStrings.T(lang, "settings.title");
            if (_btnSave != null) _btnSave.Text = UiStrings.T(lang, "settings.save");
            if (_btnCancel != null) _btnCancel.Text = UiStrings.T(lang, "settings.cancel");
            if (_frameHotkeyEnabledBox != null) _frameHotkeyEnabledBox.Text = ru ? "Включить вторичную горячую клавишу" : "Enable secondary hotkey";

            // Section titles
            string[] secEn = new string[] { "Format & FFmpeg", "Hotkeys", "Quality (GIF / video)", "Recording", "Mouse & keystrokes", "Output & notifications" };
            string[] secRu = new string[] { "Формат и FFmpeg", "Горячие клавиши", "Качество (GIF / видео)", "Запись", "Мышь и клавиши", "Сохранение и уведомления" };
            string[] secEs = new string[] { "Formato y FFmpeg", "Atajos", "Calidad (GIF / video)", "Grabación", "Ratón y teclas", "Salida y notificaciones" };
            string[] secPt = new string[] { "Formato e FFmpeg", "Atalhos", "Qualidade (GIF / vídeo)", "Gravação", "Mouse e teclas", "Saída e notificações" };
            string[] secZh = new string[] { "格式与 FFmpeg", "快捷键", "质量（GIF / 视频）", "录制", "鼠标和按键", "输出与通知" };
            string[] secDe = new string[] { "Format & FFmpeg", "Hotkeys", "Qualität (GIF / Video)", "Aufnahme", "Maus & Tasten", "Ausgabe & Benachrichtigungen" };
            string[] secFr = new string[] { "Format et FFmpeg", "Raccourcis", "Qualité (GIF / vidéo)", "Enregistrement", "Souris et touches", "Sortie et notifications" };
            string[] secJa = new string[] { "形式とFFmpeg", "ホットキー", "品質（GIF / 動画）", "録画", "マウスとキー", "出力と通知" };
            string[] secKo = new string[] { "형식 및 FFmpeg", "단축키", "품질 (GIF / 비디오)", "녹화", "마우스 및 키", "출력 및 알림" };
            string[] secTr = new string[] { "Biçim ve FFmpeg", "Kısayollar", "Kalite (GIF / video)", "Kayıt", "Fare ve tuşlar", "Çıkış ve bildirimler" };
            string[] sec = secEn;
            if (ru) sec = secRu;
            else if (string.Equals(lang, "es", StringComparison.OrdinalIgnoreCase)) sec = secEs;
            else if (string.Equals(lang, "pt-BR", StringComparison.OrdinalIgnoreCase)) sec = secPt;
            else if (string.Equals(lang, "zh-CN", StringComparison.OrdinalIgnoreCase)) sec = secZh;
            else if (string.Equals(lang, "de", StringComparison.OrdinalIgnoreCase)) sec = secDe;
            else if (string.Equals(lang, "fr", StringComparison.OrdinalIgnoreCase)) sec = secFr;
            else if (string.Equals(lang, "ja", StringComparison.OrdinalIgnoreCase)) sec = secJa;
            else if (string.Equals(lang, "ko", StringComparison.OrdinalIgnoreCase)) sec = secKo;
            else if (string.Equals(lang, "tr", StringComparison.OrdinalIgnoreCase)) sec = secTr;
            for (int i = 0; i < _sections.Count && i < sec.Length; i++)
            {
                _sections[i].Title = sec[i];
                if (_sections[i].Header != null)
                    _sections[i].Header.Text = (_sections[i].Expanded ? "▾  " : "▸  ") + _sections[i].Title;
            }

            // Bilingual text replacements for known labels/buttons/checkboxes
            System.Collections.Generic.Dictionary<string,string> map = new System.Collections.Generic.Dictionary<string,string>();
                        System.Action<string,string> P = (en,ru2) => { if (ru) map[en]=ru2; else map[ru2]=en; };
            P("Language:","Язык:");
            P("Format:","Формат:");
            P("Output format (for all recordings)","Формат вывода (для всех записей)");
            P("FFmpeg (optional):","FFmpeg (необязательно):");
            P("Browse...","Обзор...");
            P("Download FFmpeg","Скачать FFmpeg");
            P("Path to ffmpeg.exe. Needed only for WebP/AVIF/WebM/MP4/AVI (GIF works without it).","Путь к ffmpeg.exe. Нужен только для WebP/AVIF/WebM/AVI (GIF работает без него).");
            P("Quality preset:","Пресет качества:");
            P("Applies FPS/scale/colors/encoder (or video quality).","Применяет FPS/масштаб/цвета/кодировщик (или качество видео).");
            P("Keep frame after recording","Оставлять рамку после записи");
            P("Start recording immediately after selection","Сразу начинать запись после выделения");
            P("Recording FPS:","FPS записи:");
            P("GIF quality/speed balance. 12-20 is usually enough.","Баланс качества/размера GIF. Обычно хватает 12-20.");
            P("Max recording time:","Макс. время записи:");
            P("seconds","секунд");
            P("Auto-stops when limit is reached.","Авто-стоп при достижении лимита.");
            P("Scale:","Масштаб:");
            P("GIF colors:","Цвета GIF:");
            P("Encoder:","Кодировщик:");
            P("GIF palette:","Палитра GIF:");
            P("Video quality (WebP/AVIF/WebM/MP4/AVI):","Качество видео (WebP/AVIF/WebM/AVI):");
            P("Higher = better quality and larger file.","Выше = лучше качество и больше файл.");
            P("FFmpeg path","Путь к FFmpeg");
            P("Capture audio (WebM/MP4/AVI)","Записывать звук (WebM/AVI)");
            P("Uses default Windows playback device (WASAPI loopback). WebM/MP4/AVI only.","Использует устройство воспроизведения Windows по умолчанию (WASAPI loopback). Только WebM/AVI.");
            P("Show frame while recording","Показывать рамку во время записи");
            P("Capture mouse cursor","Записывать курсор мыши");
            P("Record mouse cursor","Записывать курсор мыши");
            P("Show mouse click effects","Показывать эффекты кликов мыши");
            P("Show mouse click effects","Показывать эффекты кликов мыши");
            P("Highlight keystrokes","Подсвечивать нажатия клавиш");
            P("Output folder:","Папка сохранения:");
            P("Open folder","Открыть папку");
            P("All recordings are saved here.","Все записи сохраняются сюда.");
            P("Notification sound:","Звук уведомления:");
            P("Test","Тест");
            P("Play sound when recording starts","Звук при начале записи");
            P("Play sound when recording ends","Звук при конце записи");
            P("Hotkeys","Горячие клавиши");
            P("Record hotkey:","Горячая клавиша записи:");
            P("Global hotkey (works anywhere).","Глобальная горячая клавиша (работает везде).");
            P("Enable secondary hotkey","Включить вторичную горячую клавишу");
            P("Secondary hotkey:","Вторичная горячая клавиша:");
            P("Works when frame is focused (default: Space).","Работает, когда рамка в фокусе (по умолч.: Пробел).");
            P("Works when selection/recording frame is focused.","Работает, когда рамка выделения/записи в фокусе.");
            P("Move frame hold:","Клавиша для перемещения рамки:");
            P("Hold this key and drag inside frame to move it.","Удерживайте эту клавишу и тяните внутри рамки для перемещения.");
            P("Recording","Запись");
            P("Mouse & keys","Мышь и клавиши");
            P("Output & notifications","Сохранение и уведомления");
            P("GIF quality","Качество GIF");
            P("Quality","Качество");
            P("Use stable GDI+ encoder","Использовать стабильный кодировщик GDI+");
            P("Dither (smoother gradients)","Дизеринг (более плавные градиенты)");
            P("Frame hotkey:","Горячая клавиша рамки:");
            P("Key overlay:","Оверлей клавиш:");
            P("Key indicator size:","Размер индикатора клавиш:");
            P("Click color:","Цвет клика:");
            P("Choose...","Выбрать...");
            P("Auto-stop at max time","Авто-стоп по лимиту времени");
            P("Recording FPS:","FPS записи:");
            P("30 fps is a good default. 60 fps = smoother but larger files.","30 fps — хороший вариант по умолчанию. 60 fps — плавнее, но файлы больше.");
            P("Max recording time:","Макс. время записи:");
            P("Auto-stops capturing at this limit (you can still save).","Автоматически останавливает запись по лимиту (сохранить всё равно можно).");
            P("Scale:","Масштаб:");
            P("Smaller scale = smaller file (recorded in lower resolution).","Меньше масштаб = меньше файл (запись в меньшем разрешении).");
            P("GIF colors:","Цвета GIF:");
            P("Fewer colors = smaller file (can look worse).","Меньше цветов = меньше файл (может выглядеть хуже).");
            P("Encoder:","Кодировщик:");
            P("Palette:","Палитра:");
            P("Custom encoder only. Per-frame may flicker.","Только для Custom. Per-frame может мерцать.");
            P("GDI+ is simpler but usually larger/less efficient.","GDI+ проще, но обычно файлы больше/менее эффективны.");
            P("Notification sound:","Звук уведомления:");
            P("Output folder:","Папка сохранения:");
            P("Choose where recordings are saved.","Выберите, куда сохранять записи.");
            P("Choose where GIFs are saved.","Выберите, куда сохранять GIF.");
            P("Click the box and press a key combo (e.g. Ctrl+Shift+R).","Кликните по полю и нажмите комбинацию (например Ctrl+Shift+R).");
            P("Record hotkey:","Горячая клавиша записи:");
            P("Browse...","Обзор...");
            P("Test","Тест");
            P("Save","Сохранить");
            P("Cancel","Отмена");
            P("Global: Start/Stop (or open selection when no frame)","Глобальная: Старт/Стоп (или выделение, если нет рамки)");
            P("Max recording length","Макс. длительность записи");
            P("Playback speed:","╨б╨║╨╛╤А╨╛╤Б╤В╤М ╨▓╨╛╤Б╨┐╤А╨╛╨╕╨╖╨▓╨╡╨┤╨╡╨╜╨╕╤П:");;
            P("Hide in tray after selection","Скрывать в трей после выделения");
            P("Play sound when recording starts/ends","Звук при начале/конце записи");


            foreach (Control c in GetAllControls(this))
            {
                if (c == _languageBox) continue;
                string t = c.Text;
                if (string.IsNullOrEmpty(t)) continue;
                string repl;
                if (map.TryGetValue(t, out repl)) c.Text = repl;
                // also handle labels that include trailing spaces/variants
            }

            // Some specific controls use UiStrings keys
            // refresh ffmpeg status text
            try { if (_ffmpegStatusLabel != null) _ffmpegStatusLabel.Text = GetFfmpegStatusText(_ffmpegPathBox != null ? _ffmpegPathBox.Text : ""); } catch {}
        }
        private void BrowseFfmpeg()
        {
            try
            {
                using (OpenFileDialog dlg = new OpenFileDialog())
                {
                    dlg.Title = "Choose ffmpeg.exe";
                    dlg.Filter = "ffmpeg.exe|ffmpeg.exe|Executables (*.exe)|*.exe|All files (*.*)|*.*";
                    if (File.Exists(_ffmpegPathBox.Text)) dlg.InitialDirectory = Path.GetDirectoryName(_ffmpegPathBox.Text);
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _ffmpegPathBox.Text = dlg.FileName;
                        if (_ffmpegStatusLabel != null) _ffmpegStatusLabel.Text = GetFfmpegStatusText(_ffmpegPathBox.Text);
                    }
                }
            }
            catch { }
        }

        private static string GetFfmpegStatusText(string path)
        {
            string resolved = ResolveFfmpegPath(path);
            if (!string.IsNullOrEmpty(resolved) && File.Exists(resolved))
                return "FFmpeg found: " + resolved;
            if (!string.IsNullOrEmpty((path ?? "").Trim()))
                return "FFmpeg not found at specified path. Use Browse... or Get FFmpeg...";
            return "FFmpeg needed for WebP/AVIF/WebM/MP4/AVI. Use Get FFmpeg... or set path.";
        }

        public static string ResolveFfmpegPath(string configuredPath)
        {
            string p = (configuredPath ?? "").Trim();
            if (!string.IsNullOrEmpty(p))
            {
                try { if (File.Exists(p)) return Path.GetFullPath(p); } catch { }
            }

            // Local app folder
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string local = Path.Combine(baseDir, "ffmpeg.exe");
                if (File.Exists(local)) return local;
                string tools = Path.Combine(baseDir, "tools", "ffmpeg.exe");
                if (File.Exists(tools)) return tools;
            }
            catch { }

            // PATH
            try
            {
                string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string dir in pathEnv.Split(Path.PathSeparator))
                {
                    if (string.IsNullOrWhiteSpace(dir)) continue;
                    string candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
                    if (File.Exists(candidate)) return candidate;
                }
            }
            catch { }

            return null;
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
                if (showMessage) MessageBox.Show(this, string.Format(UiStrings.T(_settings.Language, "msg.iconNotFound"), path), "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            try
            {
                FileInfo fi = new FileInfo(path);
                if (fi.Length > 5 * 1024 * 1024)
                {
                    if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconTooLarge"), "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            catch { }

            string ext = Path.GetExtension(path);
            if (!string.Equals(ext, ".ico", StringComparison.OrdinalIgnoreCase))
            {
                if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconChooseIco"), "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                        if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconInvalid"), "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
            }
            catch
            {
                if (showMessage) MessageBox.Show(this, UiStrings.T(_settings.Language, "msg.iconLoadFailed"), "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            _settings.FrameHotkeyEnabled = _frameHotkeyEnabledBox != null && _frameHotkeyEnabledBox.Checked;
            _settings.FrameHotkeyModifiers = _frameHkModifiers;
            _settings.FrameHotkeyKey = _frameHkKey;
            _settings.MoveFrameModifier = _moveModifierBox != null && _moveModifierBox.SelectedItem != null ? _moveModifierBox.SelectedItem.ToString() : AppSettings.NormalizeMoveFrameModifier(_settings.MoveFrameModifier);
            _settings.Fps = fps;
            try { string sv = _speedBox != null && _speedBox.SelectedItem != null ? _speedBox.SelectedItem.ToString().Replace("x","") : "1"; double spd; if (double.TryParse(sv, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out spd)) _settings.PlaybackSpeed = spd; else _settings.PlaybackSpeed = 1.0; } catch { _settings.PlaybackSpeed = 1.0; }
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
            _settings.OutputFormat = ReadOutputFormat();
            _settings.VideoQuality = ReadVideoQuality();
            _settings.FfmpegPath = _ffmpegPathBox != null ? (_ffmpegPathBox.Text ?? "").Trim() : (_settings.FfmpegPath ?? "");
            if (_settings.OutputFormat == "webm" && _captureAudioBox != null) _settings.CaptureAudioWebm = _captureAudioBox.Checked;
            if (_settings.OutputFormat == "mp4" && _captureAudioBox != null) _settings.CaptureAudioMp4 = _captureAudioBox.Checked;
            if (_settings.OutputFormat == "avi" && _captureAudioBox != null) _settings.CaptureAudioAvi = _captureAudioBox.Checked;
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
            _settings.Language = (_languageBox != null && _languageBox.SelectedIndex >= 0 && _languageBox.SelectedIndex < UiStrings.SupportedLanguages.Length) ? UiStrings.SupportedLanguages[_languageBox.SelectedIndex].Code : "en";
            _settings.Normalize();
            _settings.Save();

            try { Directory.CreateDirectory(_settings.ResolveOutputFolder()); } catch { }

            Saved = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

