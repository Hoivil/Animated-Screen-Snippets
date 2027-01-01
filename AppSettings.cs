using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace AnimatedScreenSnippets
{
    internal sealed class AppSettings
    {
        public uint HotkeyModifiers { get; set; } // MOD_CONTROL | MOD_SHIFT etc.
        public uint HotkeyKey { get; set; }       // Keys value
        public bool FrameHotkeyEnabled { get; set; }
        public uint FrameHotkeyModifiers { get; set; }
        public uint FrameHotkeyKey { get; set; }

        // Modifier used to drag/move the recording frame (Alt/Ctrl/Shift)
        public string MoveFrameModifier { get; set; }
        public int Fps { get; set; }
        public int MaxDurationSeconds { get; set; }
        public string NotificationSound { get; set; }
        public string OutputFolder { get; set; }
        public string TrayIconPath { get; set; }
        public int CaptureScalePercent { get; set; }
        public int GifColors { get; set; }
        public string Encoder { get; set; }
        public string PaletteMode { get; set; }
        public bool Dithering { get; set; }
        public bool CaptureCursor { get; set; }
        public bool ShowClickEffects { get; set; }
        public bool KeepFrameAfterRecording { get; set; }
        public bool AutoStartRecordingAfterSelection { get; set; }
        public string OutputFormat { get; set; } // gif, webp, avif, webm, mp4, avi
        public string FfmpegPath { get; set; }
        public string VideoQuality { get; set; } // Low, Medium, High (for non-GIF)
        public double PlaybackSpeed { get; set; } // 0.25..4.0
        public bool CaptureAudioWebm { get; set; }
        public bool CaptureAudioAvi { get; set; }
        public bool CaptureAudioMp4 { get; set; }
        public bool ShowKeystrokes { get; set; }
        public string KeystrokePosition { get; set; } // TopLeft, TopRight, BottomLeft, BottomRight
        public string ClickColorLeft { get; set; }
        public string ClickColorRight { get; set; }
        public string ClickColorMiddle { get; set; }
        public string Language { get; set; } // en | ru

        public AppSettings()
        {
            // Defaults
            HotkeyModifiers = 0x0002 | 0x0004; // Ctrl + Shift
            HotkeyKey = (uint)Keys.R;
            FrameHotkeyEnabled = false;
            FrameHotkeyModifiers = 0;
            FrameHotkeyKey = (uint)Keys.Space;
            Fps = 30;
            MaxDurationSeconds = 30;
            NotificationSound = "SoftPop";
            OutputFolder = "";
            TrayIconPath = "";
            CaptureScalePercent = 100;
            GifColors = 256;
            Encoder = "Custom";
            PaletteMode = "Global";
            Dithering = false;
            CaptureCursor = true;
            ShowClickEffects = false;
            KeepFrameAfterRecording = true;
            AutoStartRecordingAfterSelection = false;
            OutputFormat = "webp";
            FfmpegPath = "";
            VideoQuality = "Medium";
            PlaybackSpeed = 1.0;
            CaptureAudioWebm = true;
            CaptureAudioAvi = true;
            CaptureAudioMp4 = true;
            CaptureAudioMp4 = true;
            ShowKeystrokes = false;
            KeystrokePosition = "TopLeft";
            ClickColorLeft = "0,255,70";
            ClickColorRight = "40,140,255";
            ClickColorMiddle = "255,220,80";
            Language = DefaultLanguage();
        }

        private static string DefaultLanguage()
        {
            try
            {
                CultureInfo ci = CultureInfo.CurrentUICulture;
                if (ci != null)
                {
                    string name = ci.Name ?? "";
                    string two = ci.TwoLetterISOLanguageName ?? "";
                    if (name.StartsWith("ru", StringComparison.OrdinalIgnoreCase) ||
                        two.Equals("ru", StringComparison.OrdinalIgnoreCase))
                    {
                        return "ru";
                    }
                }
            }
            catch { }
            return "en";
        }

        public static string SettingsPath()
        {
            return Path.Combine(AppDir(), "settings.ini");
        }

        private static string LegacySettingsPath()
        {
            return Path.Combine(AppDir(), "settings.cfg");
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = SettingsPath();
                if (!File.Exists(path))
                {
                    string legacy = LegacySettingsPath();
                    if (File.Exists(legacy)) path = legacy;
                    else
                    {
                        try { File.WriteAllText(SettingsPath(), ""); } catch { }
                        return s;
                    }
                }

                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (string.Equals(key, "HotkeyModifiers", StringComparison.OrdinalIgnoreCase))
                        s.HotkeyModifiers = ParseUInt(val, s.HotkeyModifiers);
                    else if (string.Equals(key, "HotkeyKey", StringComparison.OrdinalIgnoreCase))
                        s.HotkeyKey = ParseUInt(val, s.HotkeyKey);
                    else if (string.Equals(key, "FrameHotkeyEnabled", StringComparison.OrdinalIgnoreCase))
                        s.FrameHotkeyEnabled = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "FrameHotkeyModifiers", StringComparison.OrdinalIgnoreCase))
                        s.FrameHotkeyModifiers = ParseUInt(val, s.FrameHotkeyModifiers);
                    else if (string.Equals(key, "FrameHotkeyKey", StringComparison.OrdinalIgnoreCase))
                        s.FrameHotkeyKey = ParseUInt(val, s.FrameHotkeyKey);
                    else if (string.Equals(key, "Fps", StringComparison.OrdinalIgnoreCase))
                        s.Fps = ParseInt(val, s.Fps);
                    else if (string.Equals(key, "MaxDurationSeconds", StringComparison.OrdinalIgnoreCase))
                        s.MaxDurationSeconds = ParseInt(val, s.MaxDurationSeconds);
                    else if (string.Equals(key, "NotificationSound", StringComparison.OrdinalIgnoreCase))
                        s.NotificationSound = val;
                    else if (string.Equals(key, "OutputFolder", StringComparison.OrdinalIgnoreCase))
                        s.OutputFolder = val;
                    else if (string.Equals(key, "TrayIconPath", StringComparison.OrdinalIgnoreCase))
                        s.TrayIconPath = val;
                    else if (string.Equals(key, "CaptureScalePercent", StringComparison.OrdinalIgnoreCase))
                        s.CaptureScalePercent = ParseInt(val, s.CaptureScalePercent);
                    else if (string.Equals(key, "GifColors", StringComparison.OrdinalIgnoreCase))
                        s.GifColors = ParseInt(val, s.GifColors);
                    else if (string.Equals(key, "ColorMode", StringComparison.OrdinalIgnoreCase))
                    {
                        // backward compat
                        if (string.Equals(val, "Reduced", StringComparison.OrdinalIgnoreCase)) s.GifColors = 64;
                        else s.GifColors = 256;
                    }
                    else if (string.Equals(key, "Encoder", StringComparison.OrdinalIgnoreCase))
                        s.Encoder = val;
                    else if (string.Equals(key, "PaletteMode", StringComparison.OrdinalIgnoreCase))
                        s.PaletteMode = val;
                    else if (string.Equals(key, "Dithering", StringComparison.OrdinalIgnoreCase))
                        s.Dithering = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "CaptureCursor", StringComparison.OrdinalIgnoreCase))
                        s.CaptureCursor = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "ShowClickEffects", StringComparison.OrdinalIgnoreCase))
                        s.ShowClickEffects = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "KeepFrameAfterRecording", StringComparison.OrdinalIgnoreCase))
                        s.KeepFrameAfterRecording = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "AutoStartRecordingAfterSelection", StringComparison.OrdinalIgnoreCase))
                        s.AutoStartRecordingAfterSelection = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "OutputFormat", StringComparison.OrdinalIgnoreCase))
                        s.OutputFormat = NormalizeOutputFormat(val);
                    else if (string.Equals(key, "FfmpegPath", StringComparison.OrdinalIgnoreCase))
                        s.FfmpegPath = val ?? "";
                    else if (string.Equals(key, "VideoQuality", StringComparison.OrdinalIgnoreCase))
                        s.VideoQuality = NormalizeVideoQuality(val);
                    else if (string.Equals(key, "PlaybackSpeed", StringComparison.OrdinalIgnoreCase))
                        s.PlaybackSpeed = ParseDouble(val, s.PlaybackSpeed);
                    else if (string.Equals(key, "CaptureAudioWebm", StringComparison.OrdinalIgnoreCase))
                        s.CaptureAudioWebm = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "CaptureAudioAvi", StringComparison.OrdinalIgnoreCase))
                        s.CaptureAudioAvi = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "CaptureAudioMp4", StringComparison.OrdinalIgnoreCase))
                        s.CaptureAudioMp4 = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "CaptureAudioMp4", StringComparison.OrdinalIgnoreCase))
                        s.CaptureAudioMp4 = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "ShowKeystrokes", StringComparison.OrdinalIgnoreCase))
                        s.ShowKeystrokes = string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, "KeystrokePosition", StringComparison.OrdinalIgnoreCase))
                        s.KeystrokePosition = string.IsNullOrEmpty(val) ? "TopLeft" : val;
                    else if (string.Equals(key, "ClickColorLeft", StringComparison.OrdinalIgnoreCase))
                        s.ClickColorLeft = string.IsNullOrEmpty(val) ? s.ClickColorLeft : val;
                    else if (string.Equals(key, "ClickColorRight", StringComparison.OrdinalIgnoreCase))
                        s.ClickColorRight = string.IsNullOrEmpty(val) ? s.ClickColorRight : val;
                    else if (string.Equals(key, "ClickColorMiddle", StringComparison.OrdinalIgnoreCase))
                        s.ClickColorMiddle = string.IsNullOrEmpty(val) ? s.ClickColorMiddle : val;
                    else if (string.Equals(key, "Language", StringComparison.OrdinalIgnoreCase))
                        s.Language = val;
                }
            }
            catch { }

            s.Normalize();
            return s;
        }

        public System.Drawing.Color GetClickColor(int button)
        {
            string v = ClickColorLeft;
            if (button == 1) v = ClickColorRight;
            else if (button == 2) v = ClickColorMiddle;
            return ParseColor(v, button);
        }

        public static string NormalizeOutputFormat(string value)
        {
            string v = (value ?? "gif").Trim().ToLowerInvariant();
            if (v == "gif" || v == "webp" || v == "avif" || v == "webm" || v == "mp4" || v == "avi") return v;
            return "gif";
        }

        public static string OutputFormatLabel(string value)
        {
            switch (NormalizeOutputFormat(value))
            {
                case "webp": return "Animated WebP (.webp)";
                case "avif": return "AVIF (.avif)";
                case "webm": return "WebM (.webm)";
                case "mp4": return "MP4 (.mp4)";
                case "avi": return "AVI (.avi)";
                default: return "GIF (.gif)";
            }
        }

        public static string OutputFormatExtension(string value)
        {
            switch (NormalizeOutputFormat(value))
            {
                case "webp": return ".webp";
                case "avif": return ".avif";
                case "webm": return ".webm";
                case "mp4": return ".mp4";
                case "avi": return ".avi";
                default: return ".gif";
            }
        }

        public static bool IsGifFormat(string value)
        {
            return NormalizeOutputFormat(value) == "gif";
        }

        public static string NormalizeVideoQuality(string value)
        {
            string v = (value ?? "Medium").Trim().ToLowerInvariant();
            if (v == "low") return "Low";
            if (v == "high") return "High";
            return "Medium";
        }

        public static string NormalizeMoveFrameModifier(string value)
        {
            string v = (value ?? "").Trim().ToLowerInvariant();
            if (v == "ctrl" || v == "control") return "Ctrl";
            if (v == "shift") return "Shift";
            return "Alt";
        }

        public static System.Drawing.Color ParseColor(string value, int button)
        {
            try
            {
                if (!string.IsNullOrEmpty(value))
                {
                    string[] parts = value.Split(',');
                    if (parts.Length == 3)
                    {
                        int r = Math.Max(0, Math.Min(255, int.Parse(parts[0].Trim())));
                        int g = Math.Max(0, Math.Min(255, int.Parse(parts[1].Trim())));
                        int b = Math.Max(0, Math.Min(255, int.Parse(parts[2].Trim())));
                        return System.Drawing.Color.FromArgb(r, g, b);
                    }
                }
            }
            catch { }
            if (button == 1) return System.Drawing.Color.FromArgb(40, 140, 255);
            if (button == 2) return System.Drawing.Color.FromArgb(255, 220, 80);
            return System.Drawing.Color.FromArgb(0, 255, 70);
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# AnimatedScreenSnippets settings");
                sb.AppendLine("HotkeyModifiers=" + HotkeyModifiers);
                sb.AppendLine("HotkeyKey=" + HotkeyKey);
                sb.AppendLine("FrameHotkeyEnabled=" + (FrameHotkeyEnabled ? "1" : "0"));
                sb.AppendLine("FrameHotkeyModifiers=" + FrameHotkeyModifiers);
                sb.AppendLine("FrameHotkeyKey=" + FrameHotkeyKey);
                sb.AppendLine("Fps=" + Fps);
                sb.AppendLine("MaxDurationSeconds=" + MaxDurationSeconds);
                sb.AppendLine("NotificationSound=" + (NotificationSound ?? "SoftPop"));
                sb.AppendLine("OutputFolder=" + (OutputFolder ?? ""));
                sb.AppendLine("TrayIconPath=" + (TrayIconPath ?? ""));
                sb.AppendLine("CaptureScalePercent=" + CaptureScalePercent);
                sb.AppendLine("GifColors=" + GifColors);
                sb.AppendLine("Encoder=" + (Encoder ?? "Custom"));
                sb.AppendLine("PaletteMode=" + (PaletteMode ?? "Global"));
                sb.AppendLine("Dithering=" + (Dithering ? "1" : "0"));
                sb.AppendLine("CaptureCursor=" + (CaptureCursor ? "1" : "0"));
                sb.AppendLine("ShowClickEffects=" + (ShowClickEffects ? "1" : "0"));
                sb.AppendLine("KeepFrameAfterRecording=" + (KeepFrameAfterRecording ? "1" : "0"));
            sb.AppendLine("AutoStartRecordingAfterSelection=" + (AutoStartRecordingAfterSelection ? "1" : "0"));
            sb.AppendLine("OutputFormat=" + NormalizeOutputFormat(OutputFormat));
            sb.AppendLine("FfmpegPath=" + (FfmpegPath ?? ""));
            sb.AppendLine("VideoQuality=" + NormalizeVideoQuality(VideoQuality));
            sb.AppendLine("CaptureAudioWebm=" + (CaptureAudioWebm ? "1" : "0"));
            sb.AppendLine("CaptureAudioAvi=" + (CaptureAudioAvi ? "1" : "0"));
                sb.AppendLine("CaptureAudioMp4=" + (CaptureAudioMp4 ? "1" : "0"));
                sb.AppendLine("CaptureAudioMp4=" + (CaptureAudioMp4 ? "1" : "0"));
                sb.AppendLine("ShowKeystrokes=" + (ShowKeystrokes ? "1" : "0"));
                sb.AppendLine("KeystrokePosition=" + (KeystrokePosition ?? "TopLeft"));
                sb.AppendLine("ClickColorLeft=" + (ClickColorLeft ?? "0,255,70"));
                sb.AppendLine("ClickColorRight=" + (ClickColorRight ?? "40,140,255"));
                sb.AppendLine("ClickColorMiddle=" + (ClickColorMiddle ?? "255,220,80"));
                sb.AppendLine("Language=" + (Language ?? "en"));
                File.WriteAllText(SettingsPath(), sb.ToString());
            }
            catch { }
        }

        public void Normalize()
        {
            if (Fps < 1) Fps = 1;
            if (Fps > 60) Fps = 60;
            if (MaxDurationSeconds < 1) MaxDurationSeconds = 1;
            if (MaxDurationSeconds > 600) MaxDurationSeconds = 600; // 10 min cap
            if (HotkeyKey == 0) HotkeyKey = (uint)Keys.R;
            if (FrameHotkeyKey == 0) FrameHotkeyKey = (uint)Keys.Space;
            // Ensure at least one modifier
            if (HotkeyModifiers == 0) HotkeyModifiers = 0x0002 | 0x0004;
            if (string.IsNullOrEmpty(NotificationSound)) NotificationSound = "SoftPop";
            if (OutputFolder == null) OutputFolder = "";
            if (TrayIconPath == null) TrayIconPath = "";
            if (CaptureScalePercent != 100 && CaptureScalePercent != 75 && CaptureScalePercent != 50 && CaptureScalePercent != 25)
                CaptureScalePercent = 100;
            if (GifColors != 256 && GifColors != 128 && GifColors != 64 && GifColors != 32 && GifColors != 16)
                GifColors = 256;
            if (string.IsNullOrEmpty(Encoder)) Encoder = "Custom";
            if (Encoder != "Custom" && Encoder != "GDI") Encoder = "Custom";
            if (string.IsNullOrEmpty(PaletteMode)) PaletteMode = "Global";
            if (PaletteMode != "Global" && PaletteMode != "PerFrame") PaletteMode = "Global";
            if (string.IsNullOrEmpty(Language)) Language = "en";
            if (Language != "en" && Language != "ru") Language = "en";
        }

        public string ResolveOutputFolder()
        {
            string path = (OutputFolder ?? "").Trim();
            if (string.IsNullOrEmpty(path))
                return GetDefaultOutputFolder();
            return path;
        }

        public static string GetDefaultOutputFolder()
        {
            try
            {
                string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (!string.IsNullOrEmpty(pictures))
                    return Path.Combine(pictures, "Screen Snippets");
            }
            catch { }

            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(docs))
                    return Path.Combine(docs, "Screen Snippets");
            }
            catch { }

            return Path.Combine(AppDir(), "Screen Snippets");
        }

        public string HotkeyText()
        {
            return HotkeyText(HotkeyModifiers, HotkeyKey);
        }

        public static string HotkeyText(uint modifiers, uint key)
        {
            string s = "";
            if ((modifiers & 0x0002) != 0) s += "Ctrl+";
            if ((modifiers & 0x0004) != 0) s += "Shift+";
            if ((modifiers & 0x0001) != 0) s += "Alt+";
            if ((modifiers & 0x0008) != 0) s += "Win+";
            Keys k = (Keys)key;
            s += k.ToString();
            return s;
        }

        private static double ParseDouble(string s, double def)
        {
            try { double v; if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return v; } catch { }
            try { double v; if (double.TryParse(s, out v)) return v; } catch { }
            return def;
        }

        private static uint ParseUInt(string s, uint def)
        {
            try { return Convert.ToUInt32(s); } catch { return def; }
        }

        private static int ParseInt(string s, int def)
        {
            try { return Convert.ToInt32(s); } catch { return def; }
        }

        private static string AppDir()
        {
            try
            {
                string loc = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(loc))
                {
                    string dir = Path.GetDirectoryName(loc);
                    if (!string.IsNullOrEmpty(dir)) return dir;
                }
            }
            catch { }
            return AppDomain.CurrentDomain.BaseDirectory;
        }
    }
}
