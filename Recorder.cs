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
        private readonly List<Bitmap> _frames;
        private readonly List<long> _frameTimesMs;
        private readonly System.Threading.Timer _timer;
        private readonly Stopwatch _sw;
        private readonly int _frameDelayMs;
        private readonly int _maxFrames;
        private readonly int _scalePercent;
        private readonly bool _reduceColors;
        private int _capturing; // 0/1 guard to prevent overlap
        private int _limitFired;
        private bool _recording;
        private bool _disposed;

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

        public Recorder(Rectangle bounds) : this(bounds, 30, 10, 100)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds) : this(bounds, fps, maxDurationSeconds, 100, false)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent) : this(bounds, fps, maxDurationSeconds, scalePercent, false)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, bool reduceColors)
        {
            // Normalize bounds to at least 2x2
            int w = Math.Max(2, bounds.Width);
            int h = Math.Max(2, bounds.Height);
            if ((w % 2) != 0) w++;
            if ((h % 2) != 0) h++;
            _bounds = new Rectangle(bounds.X, bounds.Y, w, h);

            if (fps < 1) fps = 1;
            if (fps > 60) fps = 60;
            if (maxDurationSeconds < 1) maxDurationSeconds = 1;
            if (maxDurationSeconds > 600) maxDurationSeconds = 600;
            if (scalePercent != 100 && scalePercent != 75 && scalePercent != 50) scalePercent = 100;

            _scalePercent = scalePercent;
            _reduceColors = reduceColors;
            _frames = new List<Bitmap>();
            _frameTimesMs = new List<long>();
            _sw = new Stopwatch();
            _frameDelayMs = Math.Max(15, 1000 / fps); // target ms per frame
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
                lock (_frames)
                {
                    if (_frames.Count >= _maxFrames)
                    {
                        hitLimit = true;
                    }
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

                if (_reduceColors)
                {
                    try { Posterize(finalBmp); } catch { }
                }

                lock (_frames)
                {
                    if (_frames.Count < _maxFrames)
                    {
                        _frames.Add(finalBmp);
                        _frameTimesMs.Add(ms);
                    }
                    else
                    {
                        finalBmp.Dispose();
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

        public void SaveGif(string path)
        {
            List<Bitmap> framesCopy;
            List<long> timesCopy;
            lock (_frames)
            {
                framesCopy = new List<Bitmap>(_frames);
                timesCopy = new List<long>(_frameTimesMs);
            }

            if (framesCopy.Count == 0)
                throw new InvalidOperationException("No frames were captured.");

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            ImageCodecInfo gifEncoder = GetEncoder(ImageFormat.Gif);
            if (gifEncoder == null)
                throw new InvalidOperationException("GIF encoder not found.");

            int[] delays = BuildFrameDelaysHundredths(timesCopy, framesCopy.Count, _frameDelayMs);

            if (framesCopy.Count == 1)
            {
                framesCopy[0].Save(path, ImageFormat.Gif);
                PatchGifLoop(path, 0);
                return;
            }

            EncoderParameters epMulti = new EncoderParameters(1);
            epMulti.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.MultiFrame);

            EncoderParameters epFrame = new EncoderParameters(1);
            epFrame.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.FrameDimensionTime);

            EncoderParameters epFlush = new EncoderParameters(1);
            epFlush.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.Flush);

            PropertyItem delayItem = CreateDelayPropertyItem(delays);
            framesCopy[0].SetPropertyItem(delayItem);

            try
            {
                PropertyItem loopItem = CreateLoopPropertyItem(0);
                framesCopy[0].SetPropertyItem(loopItem);
            }
            catch { }

            framesCopy[0].Save(path, gifEncoder, epMulti);

            for (int i = 1; i < framesCopy.Count; i++)
            {
                framesCopy[0].SaveAdd(framesCopy[i], epFrame);
            }

            framesCopy[0].SaveAdd(epFlush);
            PatchGifLoop(path, 0);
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
                if (hundredths < 2) hundredths = 2;       // ~20ms min (GIF viewers vary below this)
                if (hundredths > 300) hundredths = 300;   // cap long pauses
                delays[i] = hundredths;
            }

            // Last frame: use previous delay
            delays[frameCount - 1] = delays[frameCount - 2];
            return delays;
        }

        private static PropertyItem CreateDelayPropertyItem(int[] delaysHundredths)
        {
            // PropertyItem has no public ctor in .NET Framework; internal ctor is accessible via reflection.
            PropertyItem prop = (PropertyItem)Activator.CreateInstance(typeof(PropertyItem), true);
            prop.Id = 0x5100;   // PropertyTagFrameDelay
            prop.Type = 4;      // LONG
            prop.Len = 4 * delaysHundredths.Length;
            byte[] bytes = new byte[4 * delaysHundredths.Length];
            for (int i = 0; i < delaysHundredths.Length; i++)
            {
                int v = delaysHundredths[i];
                if (v < 1) v = 1;
                byte[] b = BitConverter.GetBytes(v);
                Buffer.BlockCopy(b, 0, bytes, i * 4, 4);
            }
            prop.Value = bytes;
            return prop;
        }

        private static PropertyItem CreateLoopPropertyItem(short loopCount)
        {
            PropertyItem prop = (PropertyItem)Activator.CreateInstance(typeof(PropertyItem), true);
            prop.Id = 0x5101; // PropertyTagLoopCount
            prop.Type = 3;    // SHORT
            prop.Len = 2;
            prop.Value = BitConverter.GetBytes(loopCount);
            return prop;
        }

        private static void PatchGifLoop(string path, ushort loopCount)
        {
            // Insert NETSCAPE2.0 Application Extension block after the Global Color Table (or after header)
            // to make the GIF loop. loopCount 0 = infinite.
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length < 13) return;
                // Check GIF header
                if (bytes[0] != 'G' || bytes[1] != 'I' || bytes[2] != 'F') return;

                int pos = 6; // after "GIF89a"
                // Logical Screen Descriptor: 7 bytes
                if (pos + 7 > bytes.Length) return;
                byte packed = bytes[pos + 4];
                int gctFlag = (packed & 0x80) >> 7;
                int gctSize = 2 << (packed & 0x07); // number of colors
                pos += 7;
                if (gctFlag == 1)
                {
                    pos += 3 * gctSize;
                }
                if (pos > bytes.Length) return;

                // Build NETSCAPE2.0 extension block
                byte[] ext = new byte[19];
                ext[0] = 0x21; // Extension Introducer
                ext[1] = 0xFF; // Application Extension Label
                ext[2] = 0x0B; // Block Size
                // "NETSCAPE2.0"
                byte[] name = System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0");
                Array.Copy(name, 0, ext, 3, 11);
                ext[14] = 0x03; // Sub-block size
                ext[15] = 0x01; // Sub-block ID
                ext[16] = (byte)(loopCount & 0xFF);
                ext[17] = (byte)((loopCount >> 8) & 0xFF);
                ext[18] = 0x00; // Block terminator

                byte[] result = new byte[bytes.Length + ext.Length];
                Array.Copy(bytes, 0, result, 0, pos);
                Array.Copy(ext, 0, result, pos, ext.Length);
                Array.Copy(bytes, pos, result, pos + ext.Length, bytes.Length - pos);
                File.WriteAllBytes(path, result);
            }
            catch
            {
                // If patching fails, GIF still works, just may not loop.
            }
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageDecoders();
            for (int i = 0; i < codecs.Length; i++)
            {
                if (codecs[i].FormatID == format.Guid)
                    return codecs[i];
            }
            return null;
        }

        private static void Posterize(Bitmap bmp)
        {
            // Reduce color precision to shrink GIF size (simple posterization).
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int bytes = Math.Abs(data.Stride) * bmp.Height;
                byte[] buffer = new byte[bytes];
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buffer, 0, bytes);

                // Keep top 3 bits per channel (8 levels) -> visibly fewer colors, usually better GIF compression.
                for (int i = 0; i < bytes; i += 4)
                {
                    buffer[i] = (byte)(buffer[i] & 0xE0);       // B
                    buffer[i + 1] = (byte)(buffer[i + 1] & 0xE0); // G
                    buffer[i + 2] = (byte)(buffer[i + 2] & 0xE0); // R
                    // alpha left as-is
                }

                System.Runtime.InteropServices.Marshal.Copy(buffer, 0, data.Scan0, bytes);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _timer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
            try { _timer.Dispose(); } catch { }
            lock (_frames)
            {
                foreach (Bitmap b in _frames)
                {
                    try { b.Dispose(); } catch { }
                }
                _frames.Clear();
                _frameTimesMs.Clear();
            }
        }
    }
}
