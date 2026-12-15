using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GifRec
{
    internal sealed class AppSettings
    {
        public uint HotkeyModifiers { get; set; } // MOD_CONTROL | MOD_SHIFT etc.
        public uint HotkeyKey { get; set; }       // Keys value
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
        public string Language { get; set; } // en | ru

        public AppSettings()
        {
            // Defaults
            HotkeyModifiers = 0x0002 | 0x0004; // Ctrl + Shift
            HotkeyKey = (uint)Keys.R;
            Fps = 30;
            MaxDurationSeconds = 10;
            NotificationSound = "SoftPop";
            OutputFolder = "";
            TrayIconPath = "";
            CaptureScalePercent = 100;
            GifColors = 256;
            Encoder = "Custom";
            PaletteMode = "Global";
            Dithering = false;
            CaptureCursor = true;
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
            return Path.Combine(AppDir(), "settings.cfg");
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = SettingsPath();
                if (!File.Exists(path)) return s;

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
                    else if (string.Equals(key, "Language", StringComparison.OrdinalIgnoreCase))
                        s.Language = val;
                }
            }
            catch { }

            s.Normalize();
            return s;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# GifRec settings");
                sb.AppendLine("HotkeyModifiers=" + HotkeyModifiers);
                sb.AppendLine("HotkeyKey=" + HotkeyKey);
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
                    return Path.Combine(pictures, "GIF Recs");
            }
            catch { }

            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(docs))
                    return Path.Combine(docs, "GIF Recs");
            }
            catch { }

            return Path.Combine(AppDir(), "gifs");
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
