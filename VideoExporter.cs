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
            ExportWithFfmpeg(ffmpegPath, framePaths, frameTimesMs, outputPath, format, quality, fps, null);
        }

        public static void ExportWithFfmpeg(string ffmpegPath, List<string> framePaths, List<long> frameTimesMs, string outputPath, string format, string quality, int fps, string audioPath)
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
                WriteConcatFile(concatPath, framePaths, frameTimesMs, fps);
                string args = BuildArgs(concatPath, outputPath, fmt, q, fps, audioPath);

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

        private static string BuildArgs(string concatPath, string outputPath, string fmt, string quality, int fps, string audioPath)
        {
            string input = "-y -hide_banner -loglevel error -f concat -safe 0 -i " + Q(concatPath);
            bool hasAudio = !string.IsNullOrEmpty(audioPath) && File.Exists(audioPath);
            string audioIn = hasAudio ? " -i " + Q(audioPath) : "";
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
                string audio = hasAudio ? " -map 0:v:0 -map 1:a:0 -c:a libopus -b:a 128k -shortest" : " -an";
                return input + audioIn + " " + vf + " -c:v libvpx-vp9 -crf " + crf + " -b:v " + b + " -pix_fmt yuv420p" + audio + " " + Q(outputPath);
            }
            if (fmt == "avi")
            {
                int qv = q == "low" ? 8 : (q == "high" ? 2 : 4);
                // mjpeg is widely compatible
                string audio = hasAudio ? " -map 0:v:0 -map 1:a:0 -c:a mp3 -b:a 160k -shortest" : " -an";
                return input + audioIn + " " + vf + " -c:v mjpeg -q:v " + qv + " -pix_fmt yuvj420p" + audio + " " + Q(outputPath);
            }

            // fallback
            int crfDef = q == "low" ? 35 : (q == "high" ? 23 : 28);
            return input + " " + vf + " -an -c:v libx264 -crf " + crfDef + " -pix_fmt yuv420p " + Q(outputPath);
        }

        private static string Q(string s)
        {
            if (s == null) return "\"\"";
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }
    }
}
