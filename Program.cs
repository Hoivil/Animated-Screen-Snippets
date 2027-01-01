using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AnimatedScreenSnippets
{
    internal static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            try { SetProcessDPIAware(); } catch { }

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\AnimatedScreenSnippets_SingleInstance_9f3c", out createdNew))
            {
                if (!createdNew)
                {
                    string lang = "en";
                    try { lang = AppSettings.Load().Language; } catch { }
                    MessageBox.Show(UiStrings.T(lang, "msg.alreadyRunning"), UiStrings.T(lang, "msg.alreadyRunningTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayAppContext());
            }
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 1;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHParseDisplayName(string pszName, IntPtr pbc, out IntPtr ppidl, uint sfgaoIn, out uint psfgaoOut);

        [DllImport("shell32.dll")]
        private static extern int SHOpenFolderAndSelectItems(IntPtr pidlFolder, uint cidl, IntPtr[] apidl, uint dwFlags);

        [DllImport("ole32.dll")]
        private static extern void CoTaskMemFree(IntPtr pv);

        private readonly NotifyIcon _tray;
        private readonly HotkeyWindow _hotkeyWindow;
        private readonly AppSettings _settings;
        private readonly SynchronizationContext _syncContext;
        private SelectionOverlay _overlay;
        private Recorder _recorder;
        private RecordingOverlay _recordingOverlay;
        private WasapiLoopbackRecorder _audioRecorder;
        private string _audioCapturePath;
        private KeyboardHook _recordingHook;
        private KeyboardHook _idleHook;
        private System.Windows.Forms.Timer _altPollTimer;
        private bool _altDragActive;
        private bool _altDragLeftWasDown;
        private Point _altDragStartCursor;
        private Rectangle _altDragStartRect;
        private ToolStripMenuItem _startItem;
        private ToolStripMenuItem _stopItem;
        private ToolStripMenuItem _settingsItem;
        private ToolStripMenuItem _openFolderItem;
        private ToolStripMenuItem _quitItem;
        private bool _hotkeyRegistered;
        private bool _settingsOpen;
        private SettingsForm _settingsForm;
        private Action _balloonClickAction;

        public TrayAppContext()
        {
            _settings = AppSettings.Load();
            _syncContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            Directory.CreateDirectory(_settings.ResolveOutputFolder());

            _hotkeyWindow = new HotkeyWindow(OnHotkeyPressed);

            RegisterRecordingHotkey(showError: true);

            var menu = new ContextMenuStrip();
            _startItem = new ToolStripMenuItem("", null, (s, e) => StartSelection());
            _stopItem = new ToolStripMenuItem("", null, (s, e) => StopRecordingAndSave());
            _stopItem.Enabled = false;
            _settingsItem = new ToolStripMenuItem("", null, (s, e) => OpenSettings());
            _openFolderItem = new ToolStripMenuItem("", null, (s, e) => OpenGifsFolder());
            _quitItem = new ToolStripMenuItem("", null, (s, e) => Quit());

            menu.Items.Add(_startItem);
            menu.Items.Add(_stopItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_settingsItem);
            menu.Items.Add(_openFolderItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_quitItem);

            _tray = new NotifyIcon();
            RefreshUiText();
            _tray.Icon = LoadTrayIcon(_settings.TrayIconPath);
            _tray.ContextMenuStrip = menu;
            _tray.Visible = true;
            _tray.DoubleClick += (s, e) => StartSelection();
            _tray.Icon = LoadTrayIcon(_settings.TrayIconPath);
            _tray.ContextMenuStrip = menu;
            _tray.Visible = true;
            _tray.DoubleClick += (s, e) => StartSelection();

            // Ensure shortcut uses the main app icon (tray icon is separate/simplified).
            try { UpdateDesktopShortcutIcon(GetMainAppIconPath()); } catch { }
            _tray.BalloonTipClicked += (s, e) =>
            {
                try
                {
                    Action a = _balloonClickAction;
                    _balloonClickAction = null;
                    if (a != null) a();
                }
                catch { }
            };
            _tray.BalloonTipClosed += (s, e) => { _balloonClickAction = null; };

            ShowBalloon(UiStrings.T(_settings.Language, "balloon.runningTitle"),
                string.Format(UiStrings.T(_settings.Language, "balloon.runningBody"), _settings.HotkeyText()),
                () => { try { StartSelection(); } catch { } });
        }

        private void RegisterRecordingHotkey(bool showError)
        {
            try
            {
                if (_hotkeyRegistered)
                {
                    UnregisterHotKey(_hotkeyWindow.Handle, HOTKEY_ID);
                    _hotkeyRegistered = false;
                }
            }
            catch { }

            if (!RegisterHotKey(_hotkeyWindow.Handle, HOTKEY_ID, _settings.HotkeyModifiers, _settings.HotkeyKey))
            {
                _hotkeyRegistered = false;
                if (showError)
                {
                    MessageBox.Show("Could not register hotkey " + _settings.HotkeyText() + ". It may be in use by another app.",
                        "AnimatedScreenSnippets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else
            {
                _hotkeyRegistered = true;
            }
        }

        private void OpenSettings()
        {
            if (_settingsOpen && _settingsForm != null && !_settingsForm.IsDisposed)
            {
                try { _settingsForm.Activate(); _settingsForm.BringToFront(); } catch { }
                return;
            }

            bool isRecording = (_recorder != null && _recorder.IsRecording);

            bool overlayWasVisible = false;
            try
            {
                // Don't hide overlay while recording (user may want to record settings window)
                if (!isRecording && _recordingOverlay != null && !_recordingOverlay.IsDisposed && _recordingOverlay.Visible)
                {
                    overlayWasVisible = true;
                    _recordingOverlay.HideOverlay();
                }
            }
            catch { }

            using (SettingsForm form = new SettingsForm(_settings))
            {
                _settingsForm = form;
                _settingsOpen = true;
                try { _startItem.Enabled = false; } catch { }
                try { form.ShowDialog(); }
                finally { _settingsOpen = false; _settingsForm = null; try { _startItem.Enabled = (_recorder == null || !_recorder.IsRecording); } catch { } }

                if (overlayWasVisible)
                {
                    try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) _recordingOverlay.ShowOverlay(); } catch { }
                }

                if (form.Saved)
                {
                    RegisterRecordingHotkey(showError: true);
                    _startItem.Text = "Start (" + _settings.HotkeyText() + ")";
                    RefreshUiText();
                    try
                    {
                        Icon old = _tray.Icon;
                        _tray.Icon = LoadTrayIcon(_settings.TrayIconPath);
                        if (old != null) old.Dispose();
                    }
                    catch { }
                    try { UpdateDesktopShortcutIcon(GetMainAppIconPath()); } catch { }
                    // try { if (_recordingOverlay != null) _recordingOverlay.SetShowClickEffects(_settings.ShowClickEffects && _settings.CaptureCursor); } catch { }
                }
            }
        }

        private void RefreshUiText()
        {
            string lang = _settings != null ? _settings.Language : "en";
            if (_startItem != null) _startItem.Text = UiStrings.T(lang, "tray.start") + " (" + _settings.HotkeyText() + ")";
            if (_stopItem != null) _stopItem.Text = UiStrings.T(lang, "tray.stop");
            if (_settingsItem != null) _settingsItem.Text = UiStrings.T(lang, "tray.settings");
            if (_openFolderItem != null) _openFolderItem.Text = UiStrings.T(lang, "tray.openFolder");
            if (_quitItem != null) _quitItem.Text = UiStrings.T(lang, "tray.quit");

            if (_tray != null)
            {
                string tip = (_recorder != null && _recorder.IsRecording)
                    ? string.Format(UiStrings.T(lang, "tray.tipRecording"), _settings.HotkeyText())
                    : string.Format(UiStrings.T(lang, "tray.tipIdle"), _settings.HotkeyText());
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                _tray.Text = tip;
            }
        }

        private void OnHotkeyPressed()
        {
            if (_recorder != null && _recorder.IsRecording)
            {
                StopRecordingAndSave();
                return;
            }

            if (_overlay != null)
            {
                // Selection already in progress; ignore.
                return;
            }

            if (_recordingOverlay != null && !_recordingOverlay.IsDisposed)
            {
                StartRecordingFromCurrentFrame();
                return;
            }

            StartSelection();
        }

        private void StartSelection()
        {
            if (_settingsOpen) return;
            if (_recorder != null && _recorder.IsRecording)
            {
                // Already recording.
                return;
            }
            if (_overlay != null)
            {
                return;
            }
            if (_recordingOverlay != null && !_recordingOverlay.IsDisposed)
            {
                StartRecordingFromCurrentFrame();
                return;
            }

            _overlay = new SelectionOverlay();
            _overlay.SelectionCancelled += (s, e) =>
            {
                var ov = _overlay;
                _overlay = null;
                if (ov != null) ov.Dispose();
            };
            _overlay.SelectionCompleted += (s, e) =>
            {
                Rectangle rect = _overlay.SelectedRegion;
                var ov = _overlay;
                _overlay = null;

                if (rect.Width < 2 || rect.Height < 2)
                {
                    if (ov != null) ov.Dispose();
                    return;
                }

                int fps = _settings.Fps;
                long pixels = (long)rect.Width * (long)rect.Height;
                string fmt = AppSettings.NormalizeOutputFormat(_settings.OutputFormat);
                bool isGif = fmt == "gif";
                int scale = _settings.CaptureScalePercent;
                long scaledPixels = Math.Max(1, (pixels * scale / 100L * scale / 100L));
                double tempPngMbPerSec = (scaledPixels * 0.6 * fps) / (1024.0 * 1024.0);
                double tempPngTotalMb = tempPngMbPerSec * Math.Max(1, _settings.MaxDurationSeconds);

                bool warn = false;
                if (isGif)
                {
                    warn = pixels >= 1000000; // ~1000x1000
                }
                else
                {
                    warn = pixels >= 1000000 || tempPngTotalMb >= 2048 || tempPngMbPerSec >= 150;
                }

                if (warn)
                {
                    // Warning dialog needs interaction; close selection overlay before showing dialog.
                    if (ov != null) { ov.Dispose(); ov = null; }

                    using (var dlg = new BigAreaWarningDialog(rect, fps, _settings.Language, fmt, _settings.MaxDurationSeconds, _settings.CaptureScalePercent))
                    {
                        dlg.ShowDialog();
                        if (dlg.Choice == WarningChoice.Cancel)
                        {
                            return;
                        }
                        if (dlg.Choice == WarningChoice.LowerFps)
                        {
                            fps = 5;
                        }
                        // ContinueAnyway keeps configured fps
                    }
                }

                if (_settings.AutoStartRecordingAfterSelection)
                {
                    BeginRecording(rect, fps, ov);
                }
                else
                {
                    // Keep drawn frame, but do not start recording by default.
                    if (ov != null) { try { ov.Dispose(); } catch { } ov = null; }
                    _lastFrameRect = rect;
                    EnsureRecordingOverlay(rect);
                    try { _recordingOverlay.MoveTo(rect); } catch { }
                    try { _recordingOverlay.SetModeIdleEdit(); } catch { }
                    try { _recordingOverlay.SetHotkeyText(_settings.HotkeyText()); } catch { }
                    try { _recordingOverlay.SetFrameHotkey(_settings.FrameHotkeyModifiers, _settings.FrameHotkeyKey, _settings.FrameHotkeyEnabled);
                    _recordingOverlay.SetMoveModifierText(_settings.MoveFrameModifier); } catch { }
                    try { _recordingOverlay.SetMoveModifierText(_settings.MoveFrameModifier); } catch { }
                    try { _recordingOverlay.ShowOverlay(); } catch { }
                    try { StartIdleHook(); } catch { }
                }
            };
            _overlay.ShowOverlay();
        }

        private void EnsureRecordingOverlay(Rectangle rect)
        {
            if (_recordingOverlay != null && !_recordingOverlay.IsDisposed)
            {
                try { _recordingOverlay.MoveTo(rect); } catch { }
                try { _recordingOverlay.SetHotkeyText(_settings.HotkeyText()); } catch { }
                return;
            }

            _recordingOverlay = new RecordingOverlay(rect, _settings.HotkeyText());
            _recordingOverlay.RecordingAreaMoved += (newRect) =>
            {
                try { _lastFrameRect = newRect; } catch { }
                try { if (_recorder != null) _recorder.UpdateBounds(newRect); } catch { }
            };
            _recordingOverlay.StopSaveRequested += () =>
            {
                try { if (_recorder != null && _recorder.IsRecording) StopRecordingAndSave(); else StartRecordingFromCurrentFrame(); } catch { }
            };
            _recordingOverlay.ToggleRequested += () =>
            {
                try { if (_recorder != null && _recorder.IsRecording) StopRecordingAndSave(); else StartRecordingFromCurrentFrame(); } catch { }
            };
            _recordingOverlay.DiscardRequested += () =>
            {
                try { if (_recorder != null && _recorder.IsRecording) StopRecordingAndDiscard(); } catch { }
            };
            _recordingOverlay.SettingsRequested += () =>
            {
                try
                {
                    if (_recorder != null && _recorder.IsRecording)
                    {
                        // Save current recording before opening settings
                        StopRecordingAndSave();
                    }
                    OpenSettings();
                }
                catch { }
            };
            _recordingOverlay.RedrawRequested += () =>
            {
                try
                {
                    if (_recorder != null && _recorder.IsRecording) StopRecordingAndDiscard(keepFrame: false);
                    else CloseRecordingOverlay();
                    StartSelection();
                }
                catch { }
            };
            _recordingOverlay.CloseRequested += () =>
            {
                try
                {
                    if (_recorder != null && _recorder.IsRecording) StopRecordingAndDiscard(keepFrame: false);
                    else CloseRecordingOverlay();
                }
                catch { }
            };
            try { _recordingOverlay.SetFrameHotkey(_settings.FrameHotkeyModifiers, _settings.FrameHotkeyKey, _settings.FrameHotkeyEnabled);
                    _recordingOverlay.SetMoveModifierText(_settings.MoveFrameModifier); } catch { }
                    try { _recordingOverlay.SetMoveModifierText(_settings.MoveFrameModifier); } catch { }
            _recordingOverlay.ShowOverlay();
        }

        private void StartRecordingFromCurrentFrame()
        {
            if (_settingsOpen) return;
            try
            {
                if (_recorder != null && _recorder.IsRecording) return;
                if (_overlay != null) return;
                if (_recordingOverlay == null || _recordingOverlay.IsDisposed) { StartSelection(); return; }
                // Use current recorder bounds if present? No recorder. Use overlay rect via border move events; easier store last rect.
                // _lastFrameRect tracks current frame.
                Rectangle rect = _lastFrameRect;
                if (rect.Width < 2 || rect.Height < 2) { StartSelection(); return; }
                BeginRecording(rect, _settings.Fps, null);
            }
            catch { }
        }

        private Rectangle _lastFrameRect = Rectangle.Empty;

        private void BeginRecording(Rectangle rect, int fps, SelectionOverlay previousSelectionOverlay)
        {
            try
            {
                if (rect.Width < 2 || rect.Height < 2) return;

                // Preflight: non-GIF formats require FFmpeg (check before recording so user doesn't lose the take)
                try
                {
                    string fmt = AppSettings.NormalizeOutputFormat(_settings.OutputFormat);
                    if (!AppSettings.IsGifFormat(fmt))
                    {
                        string ffmpeg = SettingsForm.ResolveFfmpegPath(_settings.FfmpegPath);
                        if (string.IsNullOrEmpty(ffmpeg) || !System.IO.File.Exists(ffmpeg))
                        {
                            MessageBox.Show(
                                "FFmpeg is required for " + AppSettings.OutputFormatLabel(fmt) + " export, but it was not found.\n\n" +
                                "Open Settings and use Download FFmpeg (or set FFmpeg path), then try again.\n\n" +
                                "Tip: GIF works without FFmpeg.",
                                "AnimatedScreenSnippets - FFmpeg not found",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                            return;
                        }
                    }
                }
                catch { }
                _lastFrameRect = rect;
                _recorder = new Recorder(rect, fps, _settings.MaxDurationSeconds, _settings.CaptureScalePercent, _settings.GifColors,
                    _settings.Encoder, _settings.PaletteMode, _settings.Dithering, _settings.CaptureCursor, _settings.ShowClickEffects,
                    _settings.GetClickColor(0), _settings.GetClickColor(1), _settings.GetClickColor(2),
                    _settings.ShowKeystrokes, _settings.KeystrokePosition, _settings.OutputFormat);
                _recorder.RecordingStopped += (s, e) =>
                {
                    // no-op; handled by stop call
                };
                _recorder.LimitReached += () =>
                {
                    try
                    {
                        if (_syncContext != null)
                        {
                            _syncContext.Post((state) =>
                            {
                                try
                                {
                                    if (_recorder != null && _recorder.IsRecording)
                                    {
                                        StopRecordingAndSave();
                                    }
                                }
                                catch { }
                            }, null);
                        }
                    }
                    catch { }
                };

                try
                {
                    EnsureRecordingOverlay(_recorder.Bounds);
                    _recordingOverlay.MoveTo(_recorder.Bounds);
                    _recordingOverlay.SetHotkeyText(_settings.HotkeyText());
                    _recordingOverlay.SetFrameHotkey(_settings.FrameHotkeyModifiers, _settings.FrameHotkeyKey, _settings.FrameHotkeyEnabled);
                    _recordingOverlay.SetMoveModifierText(_settings.MoveFrameModifier);
                }
                catch
                {
                    // Non-fatal: recording still works without the visual frame.
                }

                // Close selection overlay after recording overlay is shown to avoid a visible "bright flash" gap.
                try { if (previousSelectionOverlay != null) previousSelectionOverlay.Dispose(); } catch { }

                bool doBeep = (_settings != null && !string.IsNullOrEmpty(_settings.NotificationSound) &&
                    !string.Equals(_settings.NotificationSound, "None", StringComparison.OrdinalIgnoreCase));

                Action startNow = () =>
                {
                    try
                    {
                        if (_recorder == null) return;
                        try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) _recordingOverlay.SetModeRecording(); } catch { }
                        _recorder.Start();
                        StartAudioCaptureIfNeeded();
                        StopIdleHook();
                        StartRecordingHook();
                        _startItem.Enabled = false;
                        _stopItem.Enabled = true;
                        RefreshUiText();
                    }
                    catch (Exception ex2)
                    {
                        try { ShowBalloon("Recording failed", ex2.Message, null); } catch { }
                    }
                };

                if (doBeep)
                {
                    try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) _recordingOverlay.SetModePendingStart(); } catch { }
                    PlayNotify();
                    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                    t.Interval = 250;
                    t.Tick += (ss, ee) =>
                    {
                        try { t.Stop(); t.Dispose(); } catch { }
                        if (_recorder == null) return;
                        startNow();
                    };
                    t.Start();
                }
                else
                {
                    try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) _recordingOverlay.SetModeRecording(); } catch { }
                    startNow();
                }
            }
            catch (Exception ex)
            {
                try { if (previousSelectionOverlay != null) previousSelectionOverlay.Dispose(); } catch { }
                StopRecordingHook();
                try { if (_recordingOverlay != null) _recordingOverlay.SetModeIdleEdit(); } catch { }
                _recorder = null;
                _startItem.Enabled = true;
                _stopItem.Enabled = false;
                RefreshUiText();
                MessageBox.Show(string.Format(UiStrings.T(_settings.Language, "msg.startFailed"), ex.Message), "AnimatedScreenSnippets",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private bool IsMoveModifierDown()
        {
            string m = _settings != null ? AppSettings.NormalizeMoveFrameModifier(_settings.MoveFrameModifier) : "Alt";
            int vk = 0x12; // Alt
            if (m == "Ctrl") vk = 0x11;
            else if (m == "Shift") vk = 0x10;
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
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

        private void StartRecordingHook()
        {
            try
            {
                StopRecordingHook();
                _recordingHook = new KeyboardHook(
                    (key) =>
                    {
                        if (key == Keys.Escape || key == Keys.Enter || key == Keys.Return)
                        {
                            try
                            {
                                if (_syncContext != null)
                                {
                                    _syncContext.Post((state) =>
                                    {
                                        try
                                        {
                                            if (_recorder != null && _recorder.IsRecording)
                                            {
                                                if (key == Keys.Escape)
                                                    StopRecordingAndDiscard();
                                                else
                                                    StopRecordingAndSave();
                                            }
                                        }
                                        catch { }
                                    }, null);
                                }
                            }
                            catch { }
                        }
                    },
                    (altDown) =>
                    {
                        try
                        {
                            if (_syncContext != null)
                            {
                                _syncContext.Post((state) =>
                                {
                                    try
                                    {
                                        if (_recordingOverlay != null)
                                            _recordingOverlay.SetInsideDragEnabled(altDown);
                                    }
                                    catch { }
                                }, null);
                            }
                        }
                        catch { }
                    },
                    () =>
                    {
                        try
                        {
                            if (_recorder == null || !_recorder.IsRecording) return false;
                            if (!IsMoveModifierDown()) return false;
                            Point c = Cursor.Position;
                            return _recorder.Bounds.Contains(c);
                        }
                        catch { return false; }
                    });
                _recordingHook.Start();
            }
            catch { }

            try
            {
                _altPollTimer = new System.Windows.Forms.Timer();
                _altPollTimer.Interval = 30;
                _altPollTimer.Tick += (s, e) =>
                {
                    try
                    {
                        if (_recordingOverlay == null || _recorder == null || !_recorder.IsRecording)
                        {
                            _altDragActive = false;
                            _altDragLeftWasDown = false;
                            return;
                        }

                        bool altDown = IsMoveModifierDown();
                        _recordingOverlay.SetInsideDragEnabled(altDown);

                        bool leftDown = _recordingHook != null ? _recordingHook.MouseLeftButtonDown : ((GetAsyncKeyState(0x01) & 0x8000) != 0);
                        Point cursor = Cursor.Position;
                        Rectangle recRect = _recorder.Bounds;

                        if (altDown && leftDown)
                        {
                            if (!_altDragActive)
                            {
                                // start drag only if click began inside frame
                                if (!_altDragLeftWasDown && recRect.Contains(cursor))
                                {
                                    _altDragActive = true;
                                    _altDragStartCursor = cursor;
                                    _altDragStartRect = recRect;
                                }
                            }
                            else
                            {
                                int dx = cursor.X - _altDragStartCursor.X;
                                int dy = cursor.Y - _altDragStartCursor.Y;
                                Rectangle nr = new Rectangle(_altDragStartRect.X + dx, _altDragStartRect.Y + dy, _altDragStartRect.Width, _altDragStartRect.Height);
                                nr = ClampToVirtualScreen(nr);
                                _recorder.UpdateBounds(nr);
                                _recordingOverlay.MoveTo(nr);
                            }
                        }
                        else
                        {
                            _altDragActive = false;
                        }

                        _altDragLeftWasDown = leftDown;
                    }
                    catch { }
                };
                _altPollTimer.Start();
            }
            catch { }
        }

        private void StopRecordingHook()
        {
            try
            {
                if (_altPollTimer != null)
                {
                    _altPollTimer.Stop();
                    _altPollTimer.Dispose();
                    _altPollTimer = null;
                }
            }
            catch { _altPollTimer = null; }

            try
            {
                if (_recordingHook != null)
                {
                    _recordingHook.Dispose();
                    _recordingHook = null;
                }
            }
            catch { _recordingHook = null; }
        }

        private void StartIdleHook()
        {
            try
            {
                StopIdleHook();
                _idleHook = new KeyboardHook(
                    (key) =>
                    {
                        if (key == Keys.Escape)
                        {
                            try
                            {
                                if (_syncContext != null)
                                {
                                    _syncContext.Post((state) =>
                                    {
                                        try
                                        {
                                            if (_recorder == null || !_recorder.IsRecording)
                                            {
                                                if (_recordingOverlay != null && !_recordingOverlay.IsDisposed)
                                                {
                                                    CloseRecordingOverlay();
                                                    RefreshUiText();
                                                }
                                            }
                                        }
                                        catch { }
                                    }, null);
                                }
                            }
                            catch { }
                        }
                    },
                    (altDown) => { },
                    () => false);
                _idleHook.Start();
            }
            catch { }
        }

        private void StopIdleHook()
        {
            try
            {
                if (_idleHook != null)
                {
                    _idleHook.Dispose();
                    _idleHook = null;
                }
            }
            catch { _idleHook = null; }
        }

        private bool ShouldCaptureAudioForCurrentFormat()
        {
            string fmt = AppSettings.NormalizeOutputFormat(_settings.OutputFormat);
            if (fmt == "webm") return _settings.CaptureAudioWebm;
            if (fmt == "avi") return _settings.CaptureAudioAvi;
            if (fmt == "mp4") return _settings.CaptureAudioMp4;
            if (fmt == "mp4") return _settings.CaptureAudioMp4;
            return false;
        }

        private void StartAudioCaptureIfNeeded()
        {
            StopAudioCapture();
            _audioCapturePath = null;
            if (!ShouldCaptureAudioForCurrentFormat()) return;

            string fmt = AppSettings.NormalizeOutputFormat(_settings.OutputFormat);
            if (fmt != "webm" && fmt != "avi" && fmt != "mp4") return;

            try
            {
                string dir = Path.Combine(Path.GetTempPath(), "AnimatedScreenSnippetsAudio");
                Directory.CreateDirectory(dir);
                _audioCapturePath = Path.Combine(dir, "audio_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".wav");

                string path = _audioCapturePath;
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        WasapiLoopbackRecorder rec = new WasapiLoopbackRecorder();
                        rec.Start(path);
                        if (string.Equals(_audioCapturePath, path, StringComparison.OrdinalIgnoreCase))
                        {
                            _audioRecorder = rec;
                        }
                        else
                        {
                            try { rec.Stop(); rec.Dispose(); } catch { }
                        }
                    }
                    catch (Exception ex)
                    {
                        try { if (string.Equals(_audioCapturePath, path, StringComparison.OrdinalIgnoreCase)) _audioCapturePath = null; } catch { }
                        try { ShowBalloon("Audio capture unavailable", "System audio capture failed: " + ex.Message, null); } catch { }
                    }
                });
            }
            catch (Exception ex)
            {
                try { StopAudioCapture(); } catch { }
                _audioCapturePath = null;
                try { ShowBalloon("Audio capture unavailable", "System audio capture failed: " + ex.Message, null); } catch { }
            }
        }

        private void StopAudioCapture()
        {
            try
            {
                // Recorder may be starting on a background thread (delayed to avoid capturing the start beep).
                for (int i = 0; i < 10 && _audioRecorder == null && !string.IsNullOrEmpty(_audioCapturePath); i++)
                {
                    System.Threading.Thread.Sleep(30);
                }
                if (_audioRecorder != null)
                {
                    try { _audioRecorder.Stop(); } catch { }
                    try { _audioRecorder.Dispose(); } catch { }
                }
            }
            catch { }
            finally
            {
                _audioRecorder = null;
            }
        }

        private static string Quote(string s)
        {
            if (s == null) return "\"\"";
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }

        private void StopRecordingAndSave()
        {
            if (_recorder == null || !_recorder.IsRecording)
            {
                return;
            }

            StopRecordingHook();
            Recorder rec = _recorder;
            Rectangle finalRect = rec.Bounds;
            _lastFrameRect = finalRect;
            _recorder = null;
            // Keep frame visible; switch to idle/edit (white) mode.
            bool keepFrame = _settings.KeepFrameAfterRecording;
            if (keepFrame)
            {
                try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) { _recordingOverlay.MoveTo(finalRect); _recordingOverlay.SetModeIdleEdit(); _recordingOverlay.SetHotkeyText(_settings.HotkeyText()); _recordingOverlay.SetFrameHotkey(_settings.FrameHotkeyModifiers, _settings.FrameHotkeyKey, _settings.FrameHotkeyEnabled);
                    _recordingOverlay.SetMoveModifierText(_settings.MoveFrameModifier); } } catch { }
            }
            else
            {
                try { CloseRecordingOverlay(); } catch { }
            }
            _startItem.Enabled = true;
            _stopItem.Enabled = false;
            RefreshUiText();
            if (keepFrame)
            {
                try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) StartIdleHook(); } catch { }
            }

            string fmt = "gif";
            try
            {
                rec.Stop();
                StopAudioCapture();
                PlayNotify();

                string outDir = _settings.ResolveOutputFolder();
                Directory.CreateDirectory(outDir);
                fmt = AppSettings.NormalizeOutputFormat(_settings.OutputFormat);
                string ext = AppSettings.OutputFormatExtension(fmt);
                string fileName = "rec_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ext;
                string path = Path.Combine(outDir, fileName);

                if (fmt == "gif")
                {
                    rec.SaveGif(path);
                }
                else
                {
                    string ffmpeg = SettingsForm.ResolveFfmpegPath(_settings.FfmpegPath);
                    if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(ffmpeg))
                    {
                        StopAudioCapture();
                        try { if (!string.IsNullOrEmpty(_audioCapturePath) && File.Exists(_audioCapturePath)) File.Delete(_audioCapturePath); } catch { }
                        _audioCapturePath = null;
                        try { rec.CleanupDiskFrames(); } catch { }
                        try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
                        MessageBox.Show(
                            "Can't save as " + fmt.ToUpperInvariant() + " because FFmpeg was not found.\n\n" +
                            "Fix:\n" +
                            "тАв Open Settings тЖТ Advanced тЖТ set FFmpeg path (or click Get FFmpeg...)\n" +
                            "тАв Or switch Format back to GIF",
                            "AnimatedScreenSnippets - FFmpeg required",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }

                    var frames = rec.GetDiskFramePathsCopy();
                    var times = rec.GetFrameTimesMsCopy();
                    StopAudioCapture();
                    string audioPath = _audioCapturePath;
                    bool hasAudio = (fmt == "webm" || fmt == "avi" || fmt == "mp4") && !string.IsNullOrEmpty(audioPath) && File.Exists(audioPath) && new FileInfo(audioPath).Length > 1024;
                    try
                    {
                        VideoExporter.ExportWithFfmpeg(ffmpeg, frames, times, path, fmt, _settings.VideoQuality, _settings.Fps, hasAudio ? audioPath : null, _settings.PlaybackSpeed);
                    }
                    finally
                    {
                        try { rec.CleanupDiskFrames(); } catch { }
                        try { if (!string.IsNullOrEmpty(audioPath) && File.Exists(audioPath)) File.Delete(audioPath); } catch { }
                        _audioCapturePath = null;
                    }
                }

                string savedPath = path;
                string fmtUpper = (fmt ?? "gif").ToUpperInvariant();
                string savedTitle = string.Equals(_settings.Language, "ru", StringComparison.OrdinalIgnoreCase)
                    ? (fmtUpper + " ╤Б╨╛╤Е╤А╨░╨╜╤С╨╜")
                    : (fmtUpper + " saved");
                ShowBalloon(savedTitle, path, () =>
                {
                    try
                    {
                        OpenFolderAndSelectFile(savedPath);
                    }
                    catch { }
                });
            }
            catch (Exception ex)
            {
                string fmtUpperErr = (fmt ?? "gif").ToUpperInvariant();
                string errTitle = "AnimatedScreenSnippets";
                string errMsg = string.Equals(_settings.Language, "ru", StringComparison.OrdinalIgnoreCase)
                    ? ("╨Э╨╡ ╤Г╨┤╨░╨╗╨╛╤Б╤М ╤Б╨╛╤Е╤А╨░╨╜╨╕╤В╤М " + fmtUpperErr + ": " + ex.Message)
                    : ("Could not save " + fmtUpperErr + ": " + ex.Message);
                MessageBox.Show(errMsg, errTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                rec.Dispose();
            }
        }

        private void StopRecordingAndDiscard(bool keepFrame = true)
        {
            bool keepFrameEffective = keepFrame && _settings.KeepFrameAfterRecording;
            if (_recorder == null || !_recorder.IsRecording)
            {
                if (!keepFrameEffective) CloseRecordingOverlay();
                return;
            }

            StopRecordingHook();
            StopAudioCapture();
            try { if (!string.IsNullOrEmpty(_audioCapturePath) && File.Exists(_audioCapturePath)) File.Delete(_audioCapturePath); } catch { }
            _audioCapturePath = null;
            Recorder rec = _recorder;
            Rectangle finalRect = rec.Bounds;
            _lastFrameRect = finalRect;
            _recorder = null;
            try { rec.Stop(); } catch { }
            try { rec.Dispose(); } catch { }

            if (keepFrameEffective)
            {
                try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) { _recordingOverlay.MoveTo(finalRect); _recordingOverlay.SetModeIdleEdit(); _recordingOverlay.SetHotkeyText(_settings.HotkeyText()); _recordingOverlay.SetFrameHotkey(_settings.FrameHotkeyModifiers, _settings.FrameHotkeyKey, _settings.FrameHotkeyEnabled);
                    _recordingOverlay.SetMoveModifierText(_settings.MoveFrameModifier); } } catch { }
                try { if (_recordingOverlay != null && !_recordingOverlay.IsDisposed) StartIdleHook(); } catch { }
            }
            else
            {
                CloseRecordingOverlay();
            }

            _startItem.Enabled = true;
            _stopItem.Enabled = false;
            RefreshUiText();
        }

        private void CloseRecordingOverlay()
        {
            try { StopIdleHook(); } catch { }
            try
            {
                if (_recordingOverlay != null)
                {
                    var ov = _recordingOverlay;
                    _recordingOverlay = null;
                    if (!ov.IsDisposed)
                    {
                        ov.Close();
                        ov.Dispose();
                    }
                }
            }
            catch { _recordingOverlay = null; }
        }

        private static void UpdateDesktopShortcutIcon(string iconPath)
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string shortcutPath = Path.Combine(desktop, "AnimatedScreenSnippets.lnk");
                string exe = Assembly.GetExecutingAssembly().Location;
                string iconLocation = (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath)) ? iconPath : (exe + ",0");

                string ps = "$ws = New-Object -ComObject WScript.Shell; " +
                            "$s = $ws.CreateShortcut('" + shortcutPath.Replace("'", "''") + "'); " +
                            "$s.TargetPath = '" + exe.Replace("'", "''") + "'; " +
                            "$s.WorkingDirectory = '" + AppDir().Replace("'", "''") + "'; " +
                            "$s.Description = 'AnimatedScreenSnippets - record a screen area as GIF'; " +
                            "$s.IconLocation = '" + iconLocation.Replace("'", "''") + "'; " +
                            "$s.Save();";

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps.Replace("\"", "\\\"") + "\"";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }



        private static void OpenFolderAndSelectFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            if (File.Exists(filePath))
            {
                IntPtr pidl = IntPtr.Zero;
                try
                {
                    uint attrs;
                    int hr = SHParseDisplayName(filePath, IntPtr.Zero, out pidl, 0, out attrs);
                    if (hr == 0 && pidl != IntPtr.Zero)
                    {
                        hr = SHOpenFolderAndSelectItems(pidl, 0, null, 0);
                        if (hr == 0) return;
                    }
                }
                finally
                {
                    if (pidl != IntPtr.Zero) CoTaskMemFree(pidl);
                }

                // Fallback
                Process.Start("explorer.exe", "/select,\"" + filePath + "\"");
                return;
            }

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
        }

        private void OpenGifsFolder()
        {
            try
            {
                string dir = _settings.ResolveOutputFolder();
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch { }
        }

        private void Quit()
        {
            try
            {
                if (_recorder != null && _recorder.IsRecording)
                {
                    try { _recorder.Stop(); } catch { }
                    try { _recorder.Dispose(); } catch { }
                    _recorder = null;
                }
            }
            catch { }

            StopRecordingHook();
            StopIdleHook();
            CloseRecordingOverlay();

            try
            {
                if (_overlay != null)
                {
                    var ov = _overlay;
                    _overlay = null;
                    try { ov.Close(); } catch { }
                    try { ov.Dispose(); } catch { }
                }
            }
            catch { }

            try { UnregisterHotKey(_hotkeyWindow.Handle, HOTKEY_ID); } catch { }
            try { _hotkeyWindow.DestroyHandle(); } catch { }

            _tray.Visible = false;
            _tray.Dispose();
            Application.Exit();
        }

        private void ShowBalloon(string title, string text)
        {
            ShowBalloon(title, text, null);
        }

        private void ShowBalloon(string title, string text, Action onClick)
        {
            try
            {
                _balloonClickAction = onClick;
                _tray.BalloonTipTitle = title;
                _tray.BalloonTipText = text;
                _tray.ShowBalloonTip(3000);
            }
            catch { }
        }

        private void PlayNotify()
        {
            try { NotificationSoundPlayer.Play(_settings.NotificationSound); } catch { }
        }

        private static string AppDir()
        {
            try
            {
                string loc = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(loc))
                {
                    string dir = Path.GetDirectoryName(loc);
                    if (!string.IsNullOrEmpty(dir)) return dir;
                }
            }
            catch { }
            return AppDomain.CurrentDomain.BaseDirectory;
        }

        private static string GetMainAppIconPath()
        {
            try
            {
                string p = Path.Combine(AppDir(), "AnimatedScreenSnippets.ico");
                if (File.Exists(p)) return p;
            }
            catch { }
            return null;
        }

        private static string GetDefaultTrayIconPath()
        {
            try
            {
                string p = Path.Combine(AppDir(), "AnimatedScreenSnippetsTray.ico");
                if (File.Exists(p)) return p;
            }
            catch { }
            return GetMainAppIconPath();
        }

        private static Icon LoadTrayIcon(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    return new Icon(path);
                }

                string def = GetDefaultTrayIconPath();
                if (!string.IsNullOrEmpty(def) && File.Exists(def))
                {
                    return new Icon(def);
                }
            }
            catch { }
            return CreateIcon();
        }

        private static Icon CreateIcon()
        {
            // Simple generated icon (red circle with "G") so we don't need an .ico file.
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(220, 50, 50)))
                {
                    g.FillEllipse(bg, 2, 2, 28, 28);
                }
                using (Font f = new Font("Arial", 14, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush fg = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("G", f, fg, new RectangleF(0, 0, 32, 32), sf);
                }
            }
            IntPtr hIcon = bmp.GetHicon();
            Icon icon = (Icon)Icon.FromHandle(hIcon).Clone();
            DestroyIcon(hIcon);
            bmp.Dispose();
            return icon;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        private sealed class HotkeyWindow : NativeWindow
        {
            private readonly Action _onHotkey;

            public HotkeyWindow(Action onHotkey)
            {
                _onHotkey = onHotkey;
                CreateParams cp = new CreateParams();
                CreateHandle(cp);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_HOTKEY)
                {
                    try { if (_onHotkey != null) _onHotkey(); } catch { }
                }
                base.WndProc(ref m);
            }
        }
    }
}
