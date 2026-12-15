using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace GifMaker
{
    internal sealed class Recorder : IDisposable
    {
        public event EventHandler RecordingStopped;
        public event Action LimitReached;

        private Rectangle _bounds;
        private readonly object _boundsLock = new object();
        private readonly List<byte[]> _encodedFrames;
        private readonly List<long> _frameTimesMs;
        private readonly System.Threading.Timer _timer;
        private readonly Stopwatch _sw;
        private readonly int _frameDelayMs;
        private readonly int _maxFrames;
        private readonly int _scalePercent;
        private readonly int _gifColors;
        private int _capturing; // 0/1 guard to prevent overlap
        private int _limitFired;
        private bool _recording;
        private bool _disposed;

        // Global palette built from first frame (keeps memory low by encoding frames immediately)
        private readonly object _paletteLock = new object();
        private byte[] _gct;
        private byte[] _lookup;
        private int _colorBits;
        private int _frameWidth;
        private int _frameHeight;

        public bool IsRecording { get { return _recording; } }
        public Rectangle Bounds { get { lock (_boundsLock) { return _bounds; } } }

        public void UpdateBounds(Rectangle bounds)
        {
            int w = Math.Max(2, bounds.Width);
            int h = Math.Max(2, bounds.Height);
            if ((w % 2) != 0) w++;
            if ((h % 2) != 0) h++;
            lock (_boundsLock)
            {
                _bounds = new Rectangle(bounds.X, bounds.Y, w, h);
            }
        }

        public Recorder(Rectangle bounds) : this(bounds, 30, 10, 100, 256)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds) : this(bounds, fps, maxDurationSeconds, 100, 256)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent) : this(bounds, fps, maxDurationSeconds, scalePercent, 256)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, int gifColors)
        {
            int w = Math.Max(2, bounds.Width);
            int h = Math.Max(2, bounds.Height);
            if ((w % 2) != 0) w++;
            if ((h % 2) != 0) h++;
            _bounds = new Rectangle(bounds.X, bounds.Y, w, h);

            if (fps < 1) fps = 1;
            if (fps > 60) fps = 60;
            if (maxDurationSeconds < 1) maxDurationSeconds = 1;
            if (maxDurationSeconds > 600) maxDurationSeconds = 600;
            if (scalePercent != 100 && scalePercent != 75 && scalePercent != 50 && scalePercent != 25) scalePercent = 100;

            _scalePercent = scalePercent;
            _gifColors = gifColors;
            if (_gifColors != 256 && _gifColors != 128 && _gifColors != 64 && _gifColors != 32 && _gifColors != 16)
                _gifColors = 256;

            _encodedFrames = new List<byte[]>();
            _frameTimesMs = new List<long>();
            _sw = new Stopwatch();
            _frameDelayMs = Math.Max(15, 1000 / fps);
            _maxFrames = Math.Max(10, fps * maxDurationSeconds);
            _timer = new System.Threading.Timer((state) => CaptureFrame(), null, Timeout.Infinite, Timeout.Infinite);
        }

        public void Start()
        {
            if (_recording) return;
            _recording = true;
            _sw.Reset();
            _sw.Start();
            _timer.Change(0, _frameDelayMs);
        }

        public void Stop()
        {
            if (!_recording) return;
            _recording = false;
            try { _timer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
            try { _sw.Stop(); } catch { }
            var handler = RecordingStopped;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void CaptureFrame()
        {
            if (!_recording || _disposed) return;
            if (Interlocked.CompareExchange(ref _capturing, 1, 0) != 0) return; // skip if previous capture still running

            try
            {
                if (!_recording || _disposed) return;

                bool hitLimit = false;
                lock (_encodedFrames)
                {
                    if (_encodedFrames.Count >= _maxFrames) hitLimit = true;
                }
                if (hitLimit)
                {
                    try { _timer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
                    if (Interlocked.CompareExchange(ref _limitFired, 1, 0) == 0)
                    {
                        var lr = LimitReached;
                        if (lr != null) { try { lr(); } catch { } }
                    }
                    return;
                }

                long ms = _sw.ElapsedMilliseconds;
                Rectangle b;
                lock (_boundsLock) { b = _bounds; }

                Bitmap bmp = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(b.Left, b.Top, 0, 0, bmp.Size, CopyPixelOperation.SourceCopy);
                }

                Bitmap finalBmp = bmp;
                if (_scalePercent != 100)
                {
                    int sw = Math.Max(1, (bmp.Width * _scalePercent) / 100);
                    int sh = Math.Max(1, (bmp.Height * _scalePercent) / 100);
                    Bitmap scaled = new Bitmap(sw, sh, PixelFormat.Format32bppArgb);
                    using (Graphics g2 = Graphics.FromImage(scaled))
                    {
                        g2.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                        g2.DrawImage(bmp, 0, 0, sw, sh);
                    }
                    bmp.Dispose();
                    finalBmp = scaled;
                }

                // Build global palette once from the first frame, then encode frames immediately (low memory).
                EnsurePalette(finalBmp);
                int delay = Math.Max(2, _frameDelayMs / 10);
                byte[] frameData = GifEncoder.EncodeFrameData(finalBmp, delay, _colorBits, _lookup);
                int fw = finalBmp.Width;
                int fh = finalBmp.Height;
                finalBmp.Dispose();

                lock (_encodedFrames)
                {
                    if (_encodedFrames.Count < _maxFrames)
                    {
                        _encodedFrames.Add(frameData);
                        _frameTimesMs.Add(ms);
                        _frameWidth = fw;
                        _frameHeight = fh;
                    }
                }
            }
            catch
            {
                // Ignore frame capture errors
            }
            finally
            {
                Interlocked.Exchange(ref _capturing, 0);
            }
        }

        private void EnsurePalette(Bitmap sample)
        {
            if (_lookup != null) return;
            lock (_paletteLock)
            {
                if (_lookup != null) return;
                byte[] gct;
                byte[] lookup;
                int colorBits;
                GifEncoder.PrepareGlobalPalette(sample, _gifColors, out gct, out lookup, out colorBits);
                _gct = gct;
                _lookup = lookup;
                _colorBits = colorBits;
            }
        }

        public void SaveGif(string path)
        {
            List<byte[]> framesCopy;
            List<long> timesCopy;
            int w;
            int h;
            byte[] gct;
            lock (_encodedFrames)
            {
                framesCopy = new List<byte[]>(_encodedFrames);
                timesCopy = new List<long>(_frameTimesMs);
                w = _frameWidth;
                h = _frameHeight;
            }
            gct = _gct;

            if (framesCopy.Count == 0 || gct == null)
                throw new InvalidOperationException("No frames were captured.");

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            int[] delays = BuildFrameDelaysHundredths(timesCopy, framesCopy.Count, _frameDelayMs);
            // Patch delays into pre-encoded frame bytes (delay is at fixed offset in GCE block)
            for (int i = 0; i < framesCopy.Count; i++)
            {
                int delay = (i < delays.Length) ? delays[i] : Math.Max(2, _frameDelayMs / 10);
                if (delay < 2) delay = 2;
                PatchFrameDelay(framesCopy[i], delay);
            }

            string tmp = path + ".tmp";
            try
            {
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    WriteAscii(fs, "GIF89a");
                    WriteUInt16(fs, (ushort)w);
                    WriteUInt16(fs, (ushort)h);
                    // GCT flag=1, color resolution=colorBits-1, sort=0, GCT size=colorBits-1
                    int colorBits = BitsNeeded(gct.Length / 3 - 1);
                    if (colorBits < 2) colorBits = 2;
                    byte packed = (byte)(0x80 | ((colorBits - 1) << 4) | (colorBits - 1));
                    fs.WriteByte(packed);
                    fs.WriteByte(0x00); // bg index
                    fs.WriteByte(0x00); // pixel aspect ratio
                    fs.Write(gct, 0, gct.Length);

                    WriteLoopExtension(fs, 0);

                    for (int i = 0; i < framesCopy.Count; i++)
                    {
                        byte[] data = framesCopy[i];
                        fs.Write(data, 0, data.Length);
                    }

                    fs.WriteByte(0x3B); // trailer
                }

                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, null); }
                    catch
                    {
                        File.Delete(path);
                        File.Move(tmp, path);
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        private static void PatchFrameDelay(byte[] frameData, int delayHundredths)
        {
            // Frame starts with GCE: 21 F9 04 [packed] [delay lo] [delay hi] [trans] 00
            if (frameData == null || frameData.Length < 8) return;
            if (frameData[0] == 0x21 && frameData[1] == 0xF9)
            {
                frameData[4] = (byte)(delayHundredths & 0xFF);
                frameData[5] = (byte)((delayHundredths >> 8) & 0xFF);
            }
        }

        private static int[] BuildFrameDelaysHundredths(List<long> timesMs, int frameCount, int fallbackMs)
        {
            int[] delays = new int[frameCount];
            int fallback = Math.Max(2, fallbackMs / 10);
            for (int i = 0; i < frameCount; i++) delays[i] = fallback;

            if (timesMs == null || timesMs.Count < 2 || timesMs.Count != frameCount)
                return delays;

            for (int i = 0; i < frameCount - 1; i++)
            {
                long delta = timesMs[i + 1] - timesMs[i];
                if (delta < 1) delta = fallbackMs;
                int hundredths = (int)Math.Round(delta / 10.0);
                if (hundredths < 2) hundredths = 2;
                if (hundredths > 300) hundredths = 300;
                delays[i] = hundredths;
            }

            delays[frameCount - 1] = delays[frameCount - 2];
            return delays;
        }

        private static void WriteAscii(Stream s, string text)
        {
            byte[] bytes = System.Text.Encoding.ASCII.GetBytes(text);
            s.Write(bytes, 0, bytes.Length);
        }

        private static void WriteUInt16(Stream s, ushort value)
        {
            s.WriteByte((byte)(value & 0xFF));
            s.WriteByte((byte)((value >> 8) & 0xFF));
        }

        private static void WriteLoopExtension(Stream s, ushort loops)
        {
            s.WriteByte(0x21);
            s.WriteByte(0xFF);
            s.WriteByte(0x0B);
            WriteAscii(s, "NETSCAPE2.0");
            s.WriteByte(0x03);
            s.WriteByte(0x01);
            WriteUInt16(s, loops);
            s.WriteByte(0x00);
        }

        private static int BitsNeeded(int value)
        {
            int bits = 1;
            while ((1 << bits) <= value) bits++;
            return bits;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _timer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
            try { _timer.Dispose(); } catch { }
            lock (_encodedFrames)
            {
                _encodedFrames.Clear();
                _frameTimesMs.Clear();
            }
            _gct = null;
            _lookup = null;
        }
    }
}
