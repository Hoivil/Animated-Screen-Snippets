using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace GifRec
{
    internal sealed class Recorder : IDisposable
    {
        public event EventHandler RecordingStopped;
        public event Action LimitReached;

        private Rectangle _bounds;
        private readonly object _boundsLock = new object();
        private readonly List<byte[]> _encodedFrames;
        private readonly List<Bitmap> _bitmapFrames;
        private readonly List<long> _frameTimesMs;
        private readonly System.Threading.Timer _timer;
        private readonly Stopwatch _sw;
        private readonly int _frameDelayMs;
        private readonly int _maxFrames;
        private readonly int _scalePercent;
        private readonly int _gifColors;
        private readonly bool _useGdi;
        private readonly string _paletteMode; // Global | PerFrame
        private readonly bool _dithering;
        private readonly bool _captureCursor;
        private readonly bool _showClickEffects;
        private readonly Color _clickColorLeft;
        private readonly Color _clickColorRight;
        private readonly Color _clickColorMiddle;
        private readonly bool _showKeystrokes;
        private readonly string _keystrokePosition;
        private string _keysDisplay = "";
        private long _keysPressMs;
        private long _keysReleaseMs = -1;
        private bool _keysVisible;
        private int _capturing; // 0/1 guard to prevent overlap
        private int _limitFired;
        private bool _recording;
        private bool _disposed;

        private bool _prevLeftDown;
        private bool _prevRightDown;
        private bool _prevMiddleDown;
        private readonly List<ClickFx> _clickEffects = new List<ClickFx>();
        private readonly object _clickLock = new object();

        private sealed class ClickFx
        {
            public int Button; // 0=left,1=right,2=middle
            public int X;
            public int Y;
            public long StartMs;
        }

        // Global palette built from first frame (keeps memory low by encoding frames immediately)
        private readonly object _paletteLock = new object();
        private byte[] _gct;
        private byte[] _lookup;
        private int[][] _paletteColors;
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

        public Recorder(Rectangle bounds) : this(bounds, 30, 10, 100, 256, "Custom", "Global", false)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds) : this(bounds, fps, maxDurationSeconds, 100, 256, "Custom", "Global", false)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent) : this(bounds, fps, maxDurationSeconds, scalePercent, 256, "Custom", "Global", false)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, int gifColors)
            : this(bounds, fps, maxDurationSeconds, scalePercent, gifColors, "Custom", "Global", false)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, int gifColors, string encoder, string paletteMode, bool dithering)
            : this(bounds, fps, maxDurationSeconds, scalePercent, gifColors, encoder, paletteMode, dithering, true)
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, int gifColors, string encoder, string paletteMode, bool dithering, bool captureCursor)
            : this(bounds, fps, maxDurationSeconds, scalePercent, gifColors, encoder, paletteMode, dithering, captureCursor, false, Color.FromArgb(0, 255, 70), Color.FromArgb(40, 140, 255), Color.FromArgb(255, 220, 80))
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, int gifColors, string encoder, string paletteMode, bool dithering, bool captureCursor, bool showClickEffects)
            : this(bounds, fps, maxDurationSeconds, scalePercent, gifColors, encoder, paletteMode, dithering, captureCursor, showClickEffects, Color.FromArgb(0, 255, 70), Color.FromArgb(40, 140, 255), Color.FromArgb(255, 220, 80), false, "TopLeft")
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, int gifColors, string encoder, string paletteMode, bool dithering, bool captureCursor, bool showClickEffects, Color clickColorLeft, Color clickColorRight, Color clickColorMiddle)
            : this(bounds, fps, maxDurationSeconds, scalePercent, gifColors, encoder, paletteMode, dithering, captureCursor, showClickEffects, clickColorLeft, clickColorRight, clickColorMiddle, false, "TopLeft")
        {
        }

        public Recorder(Rectangle bounds, int fps, int maxDurationSeconds, int scalePercent, int gifColors, string encoder, string paletteMode, bool dithering, bool captureCursor, bool showClickEffects, Color clickColorLeft, Color clickColorRight, Color clickColorMiddle, bool showKeystrokes, string keystrokePosition)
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

            _useGdi = string.Equals(encoder, "GDI", StringComparison.OrdinalIgnoreCase);
            _paletteMode = string.Equals(paletteMode, "PerFrame", StringComparison.OrdinalIgnoreCase) ? "PerFrame" : "Global";
            _dithering = dithering;
            _captureCursor = captureCursor;
            _showClickEffects = showClickEffects && captureCursor;
            _clickColorLeft = clickColorLeft;
            _clickColorRight = clickColorRight;
            _clickColorMiddle = clickColorMiddle;
            _showKeystrokes = showKeystrokes;
            _keystrokePosition = string.IsNullOrEmpty(keystrokePosition) ? "TopLeft" : keystrokePosition;

            _encodedFrames = new List<byte[]>();
            _bitmapFrames = new List<Bitmap>();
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
            // Small initial delay so overlay windows/capture-exclusion settle before first frame.
            _timer.Change(100, _frameDelayMs);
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
                if (_useGdi)
                {
                    lock (_bitmapFrames) { if (_bitmapFrames.Count >= _maxFrames) hitLimit = true; }
                }
                else
                {
                    lock (_encodedFrames) { if (_encodedFrames.Count >= _maxFrames) hitLimit = true; }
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
                    if (_captureCursor)
                    {
                        try { DrawCursor(g, b); } catch { }
                    }
                    if (_showClickEffects)
                    {
                        try { UpdateAndDrawClickEffects(g, b, ms); } catch { }
                    }
                    if (_showKeystrokes)
                    {
                        try { UpdateAndDrawKeystrokes(g, bmp.Size, b, ms); } catch { }
                    }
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

                if (_useGdi)
                {
                    lock (_bitmapFrames)
                    {
                        if (_bitmapFrames.Count < _maxFrames)
                        {
                            _bitmapFrames.Add(finalBmp);
                            _frameTimesMs.Add(ms);
                            _frameWidth = finalBmp.Width;
                            _frameHeight = finalBmp.Height;
                        }
                        else
                        {
                            finalBmp.Dispose();
                        }
                    }
                }
                else
                {
                    int delay = Math.Max(2, _frameDelayMs / 10);
                    byte[] frameData;
                    if (_paletteMode == "PerFrame")
                    {
                        frameData = GifEncoder.EncodeFramePerFramePalette(finalBmp, delay, _gifColors, _dithering);
                    }
                    else
                    {
                        EnsurePalette(finalBmp);
                        frameData = GifEncoder.EncodeFrameDataCustom(finalBmp, delay, _colorBits, _lookup, _paletteColors, _dithering);
                    }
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
                int[][] paletteColors;
                GifEncoder.PrepareGlobalPalette(sample, _gifColors, out gct, out lookup, out colorBits, out paletteColors);
                _gct = gct;
                _lookup = lookup;
                _colorBits = colorBits;
                _paletteColors = paletteColors;
            }
        }

        public void SaveGif(string path)
        {
            if (_useGdi)
            {
                SaveGifGdi(path);
                return;
            }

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

            if (framesCopy.Count == 0)
                throw new InvalidOperationException("No frames were captured.");

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            int[] delays = BuildFrameDelaysHundredths(timesCopy, framesCopy.Count, _frameDelayMs);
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

                    if (gct != null && _paletteMode == "Global")
                    {
                        int colorBits = BitsNeeded(gct.Length / 3 - 1);
                        if (colorBits < 2) colorBits = 2;
                        byte packed = (byte)(0x80 | ((colorBits - 1) << 4) | (colorBits - 1));
                        fs.WriteByte(packed);
                        fs.WriteByte(0x00); // bg index
                        fs.WriteByte(0x00); // pixel aspect ratio
                        fs.Write(gct, 0, gct.Length);
                    }
                    else
                    {
                        // No GCT; frames carry local color tables (per-frame palette mode)
                        fs.WriteByte(0x70);
                        fs.WriteByte(0x00);
                        fs.WriteByte(0x00);
                    }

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

        private void SaveGifGdi(string path)
        {
            List<Bitmap> framesCopy;
            List<long> timesCopy;
            lock (_bitmapFrames)
            {
                framesCopy = new List<Bitmap>(_bitmapFrames);
                timesCopy = new List<long>(_frameTimesMs);
            }

            if (framesCopy.Count == 0)
                throw new InvalidOperationException("No frames were captured.");

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            int[] delays = BuildFrameDelaysHundredths(timesCopy, framesCopy.Count, _frameDelayMs);

            ImageCodecInfo gifEncoder = GetEncoder(ImageFormat.Gif);
            if (gifEncoder == null)
                throw new InvalidOperationException("GIF encoder not found.");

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

        private static PropertyItem CreateDelayPropertyItem(int[] delaysHundredths)
        {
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
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length < 13) return;
                if (bytes[0] != 'G' || bytes[1] != 'I' || bytes[2] != 'F') return;

                int pos = 6; // after "GIF89a"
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

                byte[] ext = new byte[19];
                ext[0] = 0x21; // Extension Introducer
                ext[1] = 0xFF; // Application Extension Label
                ext[2] = 0x0B; // Block Size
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
            catch { }
        }

        private void UpdateAndDrawClickEffects(Graphics g, Rectangle captureBounds, long nowMs)
        {
            var oldSmooth = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            bool left = (GetAsyncKeyState(0x01) & 0x8000) != 0;
            bool right = (GetAsyncKeyState(0x02) & 0x8000) != 0;
            bool middle = (GetAsyncKeyState(0x04) & 0x8000) != 0;

            POINT pt;
            if (!GetCursorPos(out pt))
            {
                pt = new POINT { X = captureBounds.Left, Y = captureBounds.Top };
            }

            int lx = pt.X - captureBounds.Left;
            int ly = pt.Y - captureBounds.Top;

            lock (_clickLock)
            {
                if (left && !_prevLeftDown) _clickEffects.Add(new ClickFx { Button = 0, X = lx, Y = ly, StartMs = nowMs });
                if (right && !_prevRightDown) _clickEffects.Add(new ClickFx { Button = 1, X = lx, Y = ly, StartMs = nowMs });
                if (middle && !_prevMiddleDown) _clickEffects.Add(new ClickFx { Button = 2, X = lx, Y = ly, StartMs = nowMs });
                _prevLeftDown = left; _prevRightDown = right; _prevMiddleDown = middle;

                for (int i = _clickEffects.Count - 1; i >= 0; i--)
                {
                    if (nowMs - _clickEffects[i].StartMs > 900) _clickEffects.RemoveAt(i);
                }

                for (int i = 0; i < _clickEffects.Count; i++)
                {
                    DrawClickFx(g, _clickEffects[i], nowMs);
                }
            }
            g.SmoothingMode = oldSmooth;
        }

        private Color GetClickColor(int button)
        {
            if (button == 0) return _clickColorLeft;
            if (button == 1) return _clickColorRight;
            return _clickColorMiddle;
        }

        private void DrawClickFx(Graphics g, ClickFx fx, long nowMs)
        {
            Color baseColor = GetClickColor(fx.Button);
            float ageMs = nowMs - fx.StartMs;
            if (ageMs < 0) ageMs = 0;
            float t = ageMs / 650f;
            if (t > 1f) t = 1f;
            float ease = 1f - (float)Math.Pow(1f - t, 3);

            float alpha = 220f * (1f - t);
            if (alpha < 0) alpha = 0;
            float radius = 8f + 28f * ease;
            float stroke = 2.5f - 1.2f * t;
            if (stroke < 1f) stroke = 1f;
            int a = (int)alpha;
            if (a > 255) a = 255;
            using (Pen p = new Pen(Color.FromArgb(a, baseColor), stroke))
            {
                g.DrawEllipse(p, fx.X - radius, fx.Y - radius, radius * 2f, radius * 2f);
            }

            int fillA = (int)(50f * (1f - t));
            if (fillA > 0)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(fillA, baseColor)))
                {
                    float r2 = radius * 0.55f;
                    g.FillEllipse(b, fx.X - r2, fx.Y - r2, r2 * 2f, r2 * 2f);
                }
            }

            float t2 = (ageMs - 70f) / 650f;
            if (t2 > 0f)
            {
                if (t2 > 1f) t2 = 1f;
                float ease2 = 1f - (float)Math.Pow(1f - t2, 3);
                float radius2 = 6f + 22f * ease2;
                int a2 = (int)(140f * (1f - t2));
                if (a2 > 0)
                {
                    using (Pen p2 = new Pen(Color.FromArgb(a2, baseColor), 1.5f))
                    {
                        g.DrawEllipse(p2, fx.X - radius2, fx.Y - radius2, radius2 * 2f, radius2 * 2f);
                    }
                }
            }

            int dotA = (int)(200f * (1f - t));
            if (dotA > 0)
            {
                using (SolidBrush db = new SolidBrush(Color.FromArgb(dotA, Color.White)))
                {
                    g.FillEllipse(db, fx.X - 2f, fx.Y - 2f, 4f, 4f);
                }
            }
        }

        private void UpdateAndDrawKeystrokes(Graphics g, Size frameSize, Rectangle captureBounds, long nowMs)
        {
            string combo = GetPressedKeysText();
            if (!string.IsNullOrEmpty(combo))
            {
                if (!_keysVisible || combo != _keysDisplay)
                {
                    _keysDisplay = combo;
                    _keysPressMs = nowMs;
                    _keysReleaseMs = -1;
                    _keysVisible = true;
                }
            }
            else
            {
                if (_keysVisible && _keysReleaseMs < 0)
                {
                    _keysReleaseMs = nowMs; // start release fade
                }
            }

            if (!_keysVisible || string.IsNullOrEmpty(_keysDisplay)) return;

            float alphaMul = 1f;
            float scalePop = 1f;
            if (_keysReleaseMs >= 0)
            {
                float t = (nowMs - _keysReleaseMs) / 180f;
                if (t >= 1f) { _keysVisible = false; _keysReleaseMs = -1; _keysDisplay = ""; return; }
                alphaMul = 1f - t;
                scalePop = 1f + 0.03f * (1f - t);
            }
            else
            {
                float t = (nowMs - _keysPressMs) / 140f;
                if (t < 0f) t = 0f;
                if (t < 1f) scalePop = 1.08f - 0.08f * t;
            }

            // scale for small frames
            float baseScale = 1f;
            int minDim = Math.Min(frameSize.Width, frameSize.Height);
            if (minDim < 220) baseScale = Math.Max(0.65f, minDim / 220f);

            float fontSize = 11f * baseScale;
            using (Font font = new Font("Segoe UI", fontSize, FontStyle.Bold))
            {
                SizeF textSize = g.MeasureString(_keysDisplay, font);
                float padX = 10f * baseScale;
                float padY = 6f * baseScale;
                float boxW = textSize.Width + padX * 2f;
                float boxH = textSize.Height + padY * 2f;

                float margin = 10f * baseScale;
                float x = margin;
                float y = margin;
                string pos = (_keystrokePosition ?? "TopLeft").ToLowerInvariant();
                if (pos.Contains("nearcursor"))
                {
                    POINT cp;
                    if (GetCursorPos(out cp))
                    {
                        float cxp = cp.X - captureBounds.Left;
                        float cyp = cp.Y - captureBounds.Top;
                        x = cxp + 16f * baseScale;
                        y = cyp + 20f * baseScale;
                        if (x + boxW > frameSize.Width - margin) x = cxp - boxW - 12f * baseScale;
                        if (y + boxH > frameSize.Height - margin) y = cyp - boxH - 12f * baseScale;
                    }
                }
                else
                {
                    if (pos.Contains("right")) x = frameSize.Width - boxW - margin;
                    if (pos.Contains("bottom")) y = frameSize.Height - boxH - margin;
                }
                if (x < margin) x = margin;
                if (y < margin) y = margin;

                // subtle press pop
                if (scalePop != 1f)
                {
                    float cx = x + boxW / 2f;
                    float cy = y + boxH / 2f;
                    boxW *= scalePop;
                    boxH *= scalePop;
                    x = cx - boxW / 2f;
                    y = cy - boxH / 2f;
                }

                int bgA = (int)(170 * alphaMul);
                int borderA = (int)(220 * alphaMul);
                int textA = (int)(240 * alphaMul);
                RectangleF rect = new RectangleF(x, y, boxW, boxH);
                int radius = (int)(8 * baseScale);
                using (System.Drawing.Drawing2D.GraphicsPath path = RoundedRectPath(rect, radius))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(bgA, 20, 20, 20)))
                using (Pen border = new Pen(Color.FromArgb(borderA, 255, 255, 255), 1f))
                using (SolidBrush fg = new SolidBrush(Color.FromArgb(textA, 255, 255, 255)))
                {
                    g.FillPath(bg, path);
                    g.DrawPath(border, path);
                    g.DrawString(_keysDisplay, font, fg, rect, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                }
            }
        }

        private static System.Drawing.Drawing2D.GraphicsPath RoundedRectPath(RectangleF r, int radius)
        {
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            RectangleF arc = new RectangleF(r.X, r.Y, d, d);
            path.AddArc(arc, 180, 90);
            arc.X = r.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = r.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = r.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static string GetPressedKeysText()
        {
            bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0; // VK_CONTROL
            bool shift = (GetAsyncKeyState(0x10) & 0x8000) != 0; // VK_SHIFT
            bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0; // VK_MENU
            bool win = (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0;

            System.Collections.Generic.List<string> parts = new System.Collections.Generic.List<string>();
            if (ctrl) parts.Add("Ctrl");
            if (shift) parts.Add("Shift");
            if (alt) parts.Add("Alt");
            if (win) parts.Add("Win");

            System.Collections.Generic.List<string> keys = new System.Collections.Generic.List<string>();
            int maxKeys = 4;

            for (int k = 0x41; k <= 0x5A && keys.Count < maxKeys; k++) // A-Z
            {
                if ((GetAsyncKeyState(k) & 0x8000) != 0) keys.Add(((char)k).ToString());
            }
            for (int k = 0x30; k <= 0x39 && keys.Count < maxKeys; k++) // 0-9
            {
                if ((GetAsyncKeyState(k) & 0x8000) != 0) keys.Add(((char)k).ToString());
            }
            for (int k = 0x70; k <= 0x87 && keys.Count < maxKeys; k++) // F1-F24
            {
                if ((GetAsyncKeyState(k) & 0x8000) != 0) keys.Add("F" + (k - 0x70 + 1).ToString());
            }

            System.Collections.Generic.KeyValuePair<int, string>[] specials = new System.Collections.Generic.KeyValuePair<int, string>[]
            {
                new System.Collections.Generic.KeyValuePair<int,string>(0x0D, "Enter"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x1B, "Esc"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x09, "Tab"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x20, "Space"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x08, "Backspace"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x2E, "Del"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x2D, "Ins"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x24, "Home"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x23, "End"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x21, "PgUp"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x22, "PgDn"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x25, "Left"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x26, "Up"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x27, "Right"),
                new System.Collections.Generic.KeyValuePair<int,string>(0x28, "Down"),
                new System.Collections.Generic.KeyValuePair<int,string>(0xBD, "-"),
                new System.Collections.Generic.KeyValuePair<int,string>(0xBB, "="),
                new System.Collections.Generic.KeyValuePair<int,string>(0xDB, "["),
                new System.Collections.Generic.KeyValuePair<int,string>(0xDD, "]"),
                new System.Collections.Generic.KeyValuePair<int,string>(0xDC, "\\"),
                new System.Collections.Generic.KeyValuePair<int,string>(0xBA, ";"),
                new System.Collections.Generic.KeyValuePair<int,string>(0xDE, "'"),
                new System.Collections.Generic.KeyValuePair<int,string>(0xBC, ","),
                new System.Collections.Generic.KeyValuePair<int,string>(0xBE, "."),
                new System.Collections.Generic.KeyValuePair<int,string>(0xBF, "/"),
                new System.Collections.Generic.KeyValuePair<int,string>(0xC0, "`"),
            };
            for (int i = 0; i < specials.Length && keys.Count < maxKeys; i++)
            {
                if ((GetAsyncKeyState(specials[i].Key) & 0x8000) != 0) keys.Add(specials[i].Value);
            }

            if (keys.Count == 0)
            {
                // only modifiers pressed -> don't show
                return "";
            }

            for (int i = 0; i < keys.Count; i++) parts.Add(keys[i]);
            return string.Join(" + ", parts.ToArray());
        }

        private static void DrawCursor(Graphics g, Rectangle captureBounds)
        {
            CURSORINFO ci = new CURSORINFO();
            ci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
            if (!GetCursorInfo(out ci)) return;
            const int CURSOR_SHOWING = 0x00000001;
            if (ci.flags != CURSOR_SHOWING) return;

            IntPtr hicon = CopyIcon(ci.hCursor);
            if (hicon == IntPtr.Zero) return;
            try
            {
                ICONINFO iconInfo;
                if (!GetIconInfo(hicon, out iconInfo)) return;
                try
                {
                    int x = ci.ptScreenPos.X - captureBounds.Left - iconInfo.xHotspot;
                    int y = ci.ptScreenPos.Y - captureBounds.Top - iconInfo.yHotspot;
                    IntPtr hdc = g.GetHdc();
                    try
                    {
                        DrawIconEx(hdc, x, y, hicon, 0, 0, 0, IntPtr.Zero, DI_NORMAL);
                    }
                    finally
                    {
                        g.ReleaseHdc(hdc);
                    }
                }
                finally
                {
                    if (iconInfo.hbmMask != IntPtr.Zero) DeleteObject(iconInfo.hbmMask);
                    if (iconInfo.hbmColor != IntPtr.Zero) DeleteObject(iconInfo.hbmColor);
                }
            }
            finally
            {
                DestroyIcon(hicon);
            }
        }

        private const int DI_NORMAL = 0x0003;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct CURSORINFO
        {
            public int cbSize;
            public int flags;
            public IntPtr hCursor;
            public POINT ptScreenPos;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ICONINFO
        {
            public bool fIcon;
            public int xHotspot;
            public int yHotspot;
            public IntPtr hbmMask;
            public IntPtr hbmColor;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern bool GetCursorInfo(out CURSORINFO pci);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr CopyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        private static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);

        [DllImport("user32.dll")]
        private static extern bool DrawIconEx(IntPtr hdc, int xLeft, int yTop, IntPtr hIcon,
            int cxWidth, int cyHeight, int istepIfAniCur, IntPtr hbrFlickerFreeDraw, int diNormal);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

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
            lock (_bitmapFrames)
            {
                foreach (Bitmap b in _bitmapFrames)
                {
                    try { b.Dispose(); } catch { }
                }
                _bitmapFrames.Clear();
            }
            _gct = null;
            _lookup = null;
        }
    }
}
