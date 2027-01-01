using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace AnimatedScreenSnippets
{
    internal static class VideoExporter
    {
        public static void ExportWithFfmpeg(string ffmpegPath, List<string> framePaths, List<long> frameTimesMs, string outputPath, string format, string quality, int fps)
        {
            ExportWithFfmpeg(ffmpegPath, framePaths, frameTimesMs, outputPath, format, quality, fps, null, 1.0);
        }

        public static void ExportWithFfmpeg(string ffmpegPath, List<string> framePaths, List<long> frameTimesMs, string outputPath, string format, string quality, int fps, string audioPath)
        {
            ExportWithFfmpeg(ffmpegPath, framePaths, frameTimesMs, outputPath, format, quality, fps, audioPath, 1.0);
        }

        public static void ExportWithFfmpeg(string ffmpegPath, List<string> framePaths, List<long> frameTimesMs, string outputPath, string format, string quality, int fps, string audioPath, double playbackSpeed)
        {
            if (framePaths == null || framePaths.Count == 0) throw new InvalidOperationException("No frames captured.");
            if (string.IsNullOrEmpty(ffmpegPath) || !File.Exists(ffmpegPath)) throw new FileNotFoundException("FFmpeg not found.", ffmpegPath);

            string fmt = (format ?? "webm").Trim().ToLowerInvariant();
            string q = (quality ?? "Medium").Trim().ToLowerInvariant();

            string tempDir = Path.Combine(Path.GetTempPath(), "AnimatedScreenSnippetsExport");
            Directory.CreateDirectory(tempDir);
            string concatPath = Path.Combine(tempDir, "concat_" + Guid.NewGuid().ToString("N") + ".txt");
            string stderrPath = Path.Combine(tempDir, "ffmpeg_" + Guid.NewGuid().ToString("N") + ".log");

            try
            {
                double speed = playbackSpeed;
                if (speed < 0.25) speed = 0.25; if (speed > 4.0) speed = 4.0;
                WriteConcatFile(concatPath, framePaths, frameTimesMs, fps, speed);
                string args = BuildArgs(concatPath, outputPath, fmt, q, fps, audioPath, speed);

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = ffmpegPath;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardOutput = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;

                using (Process proc = new Process())
                {
                    proc.StartInfo = psi;
                    StringBuilder err = new StringBuilder();
                    proc.ErrorDataReceived += (s, e) => { if (e.Data != null) { lock (err) { if (err.Length < 64000) err.AppendLine(e.Data); } } };
                    proc.OutputDataReceived += (s, e) => { };
                    if (!proc.Start()) throw new InvalidOperationException("Could not start FFmpeg.");

                    proc.BeginErrorReadLine();
                    proc.BeginOutputReadLine();

                    if (!proc.WaitForExit(10 * 60 * 1000))
                    {
                        try { proc.Kill(); } catch { }
                        throw new TimeoutException("FFmpeg timed out.");
                    }

                    if (proc.ExitCode != 0)
                    {
                        string msg = (err.ToString() ?? "").Trim();
                        string lower = msg.ToLowerInvariant();
                        string hint = "";
                        if (lower.Contains("unknown encoder") || lower.Contains("encoder") && lower.Contains("not found"))
                        {
                            hint = " Your FFmpeg build may not include the required encoder for this format.";
                            if (fmt == "webp") hint += " (needs libwebp)";
                            else if (fmt == "avif") hint += " (needs libaom-av1 or AV1 encoder)";
                            else if (fmt == "webm") hint += " (needs libvpx-vp9)";
                        }
                        else if (lower.Contains("could not find codec parameters") || lower.Contains("no such file or directory"))
                        {
                            hint = " Check FFmpeg path and format support.";
                        }

                        if (msg.Length > 1200) msg = msg.Substring(msg.Length - 1200);
                        throw new InvalidOperationException("FFmpeg export failed (" + fmt.ToUpperInvariant() + ")." + hint + "\n\n" + msg);
                    }
                }

                if (!File.Exists(outputPath)) throw new InvalidOperationException("FFmpeg finished but output file was not created.");
            }
            finally
            {
                try { if (File.Exists(concatPath)) File.Delete(concatPath); } catch { }
                try { if (File.Exists(stderrPath)) File.Delete(stderrPath); } catch { }
            }
        }

        private static void WriteConcatFile(string concatPath, List<string> framePaths, List<long> frameTimesMs, int fps)
        {
            WriteConcatFile(concatPath, framePaths, frameTimesMs, fps, 1.0);
        }

        private static void WriteConcatFile(string concatPath, List<string> framePaths, List<long> frameTimesMs, int fps, double playbackSpeed)
        {
            // Use concat demuxer with durations.
            // fps is fallback if timings missing.
            List<double> durations = new List<double>();
            for (int i = 0; i < framePaths.Count; i++)
            {
                double d;
                if (frameTimesMs != null && frameTimesMs.Count == framePaths.Count)
                {
                    long cur = frameTimesMs[i];
                    long next = (i + 1 < frameTimesMs.Count) ? frameTimesMs[i + 1] : (cur + Math.Max(1, 1000 / Math.Max(1, fps)));
                    d = Math.Max(0.01, (next - cur) / 1000.0);
                }
                else
                {
                    d = 1.0 / Math.Max(1, fps);
                }
                if (playbackSpeed > 0.01) d = d / playbackSpeed;
                if (d < 0.01) d = 0.01;
                durations.Add(d);
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ffconcat version 1.0");
            for (int i = 0; i < framePaths.Count; i++)
            {
                string p = framePaths[i].Replace("\\", "/").Replace("'", "'\\''");
                sb.AppendLine("file '" + p + "'");
                sb.AppendLine("duration " + durations[i].ToString("0.000", CultureInfo.InvariantCulture));
            }
            // Repeat last file (concat demuxer quirk)
            if (framePaths.Count > 0)
            {
                string last = framePaths[framePaths.Count - 1].Replace("\\", "/").Replace("'", "'\\''");
                sb.AppendLine("file '" + last + "'");
            }

            File.WriteAllText(concatPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string BuildArgs(string concatPath, string outputPath, string fmt, string quality, int fps, string audioPath, double playbackSpeed)
        {
            string input = "-y -hide_banner -loglevel error -f concat -safe 0 -i " + Q(concatPath);
            bool hasAudio = !string.IsNullOrEmpty(audioPath) && File.Exists(audioPath);
            string audioIn = hasAudio ? " -i " + Q(audioPath) : "";
            string audioSpeedFilter = BuildAtempoFilter(playbackSpeed);
            string vf = "-vf \"pad=ceil(iw/2)*2:ceil(ih/2)*2\""; // ensure even dims for yuv420p
            string q = (quality ?? "medium").Trim().ToLowerInvariant();

            if (fmt == "webp")
            {
                // animated webp
                int qv = q == "low" ? 55 : (q == "high" ? 90 : 75);
                return input + " " + vf + " -an -c:v libwebp -lossless 0 -q:v " + qv + " -loop 0 -preset picture -fps_mode vfr " + Q(outputPath);
            }
            if (fmt == "avif")
            {
                // AVIF (may require ffmpeg build with libaom/libsvtav1). Use still-ish settings but sequence is supported by ffmpeg; fallback may fail.
                int crf = q == "low" ? 38 : (q == "high" ? 22 : 30);
                return input + " " + vf + " -an -c:v libaom-av1 -crf " + crf + " -b:v 0 -still-picture 0 " + Q(outputPath);
            }
            if (fmt == "webm")
            {
                int crf = q == "low" ? 38 : (q == "high" ? 24 : 32);
                string b = q == "low" ? "500k" : (q == "high" ? "2M" : "1M");
                string audio = hasAudio ? " -map 0:v:0 -map 1:a:0 -c:a libopus -b:a 128k" + audioSpeedFilter + " -shortest" : " -an";
                return input + audioIn + " " + vf + " -c:v libvpx-vp9 -crf " + crf + " -b:v " + b + " -pix_fmt yuv420p" + audio + " " + Q(outputPath);
            }
            if (fmt == "mp4")
            {
                // H.264 + AAC (widely compatible). +faststart for streaming.
                int crf = q == "low" ? 30 : (q == "high" ? 20 : 24);
                string preset = q == "high" ? "medium" : "veryfast";
                string audio = hasAudio ? " -map 0:v:0 -map 1:a:0 -c:a aac -b:a 160k" + audioSpeedFilter + " -shortest" : " -an";
                return input + audioIn + " " + vf + " -c:v libx264 -preset " + preset + " -crf " + crf + " -pix_fmt yuv420p -movflags +faststart" + audio + " " + Q(outputPath);
            }
            if (fmt == "avi")
            {
                int qv = q == "low" ? 8 : (q == "high" ? 2 : 4);
                // mjpeg is widely compatible
                string audio = hasAudio ? " -map 0:v:0 -map 1:a:0 -c:a mp3 -b:a 160k" + audioSpeedFilter + " -shortest" : " -an";
                return input + audioIn + " " + vf + " -c:v mjpeg -q:v " + qv + " -pix_fmt yuvj420p" + audio + " " + Q(outputPath);
            }

            // fallback
            int crfDef = q == "low" ? 35 : (q == "high" ? 23 : 28);
            return input + " " + vf + " -an -c:v libx264 -crf " + crfDef + " -pix_fmt yuv420p " + Q(outputPath);
        }

        private static string BuildAtempoFilter(double speed)
        {
            if (speed <= 0.01) speed = 1.0;
            if (Math.Abs(speed - 1.0) < 0.001) return "";
            // atempo supports 0.5..2.0 per filter; chain if needed
            List<string> parts = new List<string>();
            double remaining = speed;
            while (remaining > 2.0 + 0.001) { parts.Add("atempo=2.0"); remaining /= 2.0; }
            while (remaining < 0.5 - 0.001) { parts.Add("atempo=0.5"); remaining /= 0.5; }
            parts.Add("atempo=" + remaining.ToString("0.###", CultureInfo.InvariantCulture));
            return " -af \"" + string.Join(",", parts.ToArray()) + "\"";
        }

        private static string Q(string s)
        {
            if (s == null) return "\"\"";
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }
    }
}
