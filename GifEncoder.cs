using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace AnimatedScreenSnippets
{
    // Simple GIF89a encoder with per-frame quantization (median cut) and LZW.
    // Written for this project (no third-party code).
    internal static class GifEncoder
    {
        public static void Save(List<Bitmap> frames, int[] delaysHundredths, string path, int maxColors)
        {
            if (frames == null || frames.Count == 0) throw new ArgumentException("No frames.");
            if (maxColors < 2) maxColors = 2;
            if (maxColors > 256) maxColors = 256;

            // Build a global palette from sampled frames to avoid per-frame flicker.
            int[][] globalPalette = BuildGlobalPalette(frames, maxColors);
            byte[] globalLookup = BuildLookup(globalPalette);

            int colorCount = globalPalette.Length;
            int colorBits = BitsNeeded(colorCount - 1);
            if (colorBits < 2) colorBits = 2;
            int tableSize = 1 << colorBits;
            byte[] gct = new byte[tableSize * 3];
            for (int i = 0; i < colorCount; i++)
            {
                gct[i * 3 + 0] = (byte)globalPalette[i][0];
                gct[i * 3 + 1] = (byte)globalPalette[i][1];
                gct[i * 3 + 2] = (byte)globalPalette[i][2];
            }

            // Pre-encode frames in parallel (CPU-heavy), then write sequentially.
            byte[][] encodedFrames = new byte[frames.Count][];
            Parallel.For(0, frames.Count, i =>
            {
                int delay = (delaysHundredths != null && i < delaysHundredths.Length) ? delaysHundredths[i] : 10;
                if (delay < 2) delay = 2;
                encodedFrames[i] = EncodeFrame(frames[i], delay, colorBits, globalLookup);
            });

            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                WriteAscii(fs, "GIF89a");

                Bitmap first = frames[0];
                WriteUInt16(fs, (ushort)first.Width);
                WriteUInt16(fs, (ushort)first.Height);
                // GCT flag=1, color resolution=colorBits-1, sort=0, GCT size=colorBits-1
                byte packed = (byte)(0x80 | ((colorBits - 1) << 4) | (colorBits - 1));
                fs.WriteByte(packed);
                fs.WriteByte(0x00); // bg index
                fs.WriteByte(0x00); // pixel aspect ratio
                fs.Write(gct, 0, gct.Length);

                // NETSCAPE2.0 looping extension (loop forever)
                WriteLoopExtension(fs, 0);

                for (int i = 0; i < encodedFrames.Length; i++)
                {
                    byte[] data = encodedFrames[i];
                    fs.Write(data, 0, data.Length);
                }

                fs.WriteByte(0x3B); // trailer
            }
        }

        private static byte[] EncodeFrame(Bitmap bmp, int delayHundredths, int colorBits, byte[] globalLookup)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            byte[] indices = MapToPaletteIndices(bmp, globalLookup);

            int minCodeSize = colorBits;
            if (minCodeSize < 2) minCodeSize = 2;
            byte[] lzw = LzwEncode(indices, minCodeSize);

            using (MemoryStream ms = new MemoryStream(indices.Length / 2 + 64))
            {
                // GCE
                ms.WriteByte(0x21);
                ms.WriteByte(0xF9);
                ms.WriteByte(0x04); // block size
                ms.WriteByte(0x00); // disposal=0, no transparency
                WriteUInt16(ms, (ushort)delayHundredths);
                ms.WriteByte(0x00); // transparent index
                ms.WriteByte(0x00); // block terminator

                // Image descriptor
                ms.WriteByte(0x2C);
                WriteUInt16(ms, 0); // left
                WriteUInt16(ms, 0); // top
                WriteUInt16(ms, (ushort)w);
                WriteUInt16(ms, (ushort)h);
                // no local color table, not interlaced
                ms.WriteByte(0x00);

                // LZW image data
                ms.WriteByte((byte)minCodeSize);
                WriteSubBlocks(ms, lzw);
                ms.WriteByte(0x00); // block terminator

                return ms.ToArray();
            }
        }

        private static int[][] BuildGlobalPalette(List<Bitmap> frames, int maxColors)
        {
            // Sample pixels from a few frames to build one stable palette.
            List<int> samples = new List<int>(200000);
            int[] picks;
            if (frames.Count <= 3) picks = new int[] { 0, frames.Count - 1 };
            else picks = new int[] { 0, frames.Count / 2, frames.Count - 1 };

            for (int p = 0; p < picks.Length; p++)
            {
                int idx = picks[p];
                if (idx < 0 || idx >= frames.Count) continue;
                byte[] rgba = GetRgba(frames[idx]);
                int step = Math.Max(1, (rgba.Length / 4) / 50000); // cap samples per frame
                for (int i = 0; i < rgba.Length / 4; i += step)
                {
                    int o = i * 4;
                    samples.Add((rgba[o] << 16) | (rgba[o + 1] << 8) | rgba[o + 2]);
                }
            }

            if (samples.Count == 0) samples.Add(0);
            int[] px = samples.ToArray();
            return MedianCut(px, maxColors);
        }

        public static void PrepareGlobalPalette(Bitmap sample, int maxColors, out byte[] gct, out byte[] lookup, out int colorBits, out int[][] paletteColors)
        {
            List<Bitmap> one = new List<Bitmap>();
            one.Add(sample);
            paletteColors = BuildGlobalPalette(one, maxColors);
            lookup = BuildLookup(paletteColors);

            int colorCount = paletteColors.Length;
            colorBits = BitsNeeded(colorCount - 1);
            if (colorBits < 2) colorBits = 2;
            int tableSize = 1 << colorBits;
            gct = new byte[tableSize * 3];
            for (int i = 0; i < colorCount; i++)
            {
                gct[i * 3 + 0] = (byte)paletteColors[i][0];
                gct[i * 3 + 1] = (byte)paletteColors[i][1];
                gct[i * 3 + 2] = (byte)paletteColors[i][2];
            }
        }

        public static byte[] EncodeFrameData(Bitmap bmp, int delayHundredths, int colorBits, byte[] lookup)
        {
            return EncodeFrame(bmp, delayHundredths, colorBits, lookup);
        }

        public static byte[] EncodeFrameDataCustom(Bitmap bmp, int delayHundredths, int colorBits, byte[] lookup, int[][] paletteColors, bool dithering)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            byte[] indices = dithering
                ? MapToPaletteIndicesDithered(bmp, paletteColors)
                : MapToPaletteIndices(bmp, lookup);

            int minCodeSize = colorBits;
            if (minCodeSize < 2) minCodeSize = 2;
            byte[] lzw = LzwEncode(indices, minCodeSize);

            using (MemoryStream ms = new MemoryStream(indices.Length / 2 + 64))
            {
                // GCE
                ms.WriteByte(0x21);
                ms.WriteByte(0xF9);
                ms.WriteByte(0x04);
                ms.WriteByte(0x00);
                WriteUInt16(ms, (ushort)delayHundredths);
                ms.WriteByte(0x00);
                ms.WriteByte(0x00);

                // Image descriptor (no local color table; uses GCT)
                ms.WriteByte(0x2C);
                WriteUInt16(ms, 0);
                WriteUInt16(ms, 0);
                WriteUInt16(ms, (ushort)w);
                WriteUInt16(ms, (ushort)h);
                ms.WriteByte(0x00);

                // LZW image data
                ms.WriteByte((byte)minCodeSize);
                WriteSubBlocks(ms, lzw);
                ms.WriteByte(0x00);

                return ms.ToArray();
            }
        }

        public static byte[] EncodeFramePerFramePalette(Bitmap bmp, int delayHundredths, int maxColors, bool dithering)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            byte[] rgba = GetRgba(bmp);

            byte[] palette;
            byte[] indices;
            Quantize(rgba, w, h, maxColors, out palette, out indices);
            if (dithering)
            {
                // Build paletteColors array for dithering remap
                int count = palette.Length / 3;
                int[][] pc = new int[count][];
                for (int i = 0; i < count; i++) pc[i] = new int[] { palette[i * 3], palette[i * 3 + 1], palette[i * 3 + 2] };
                indices = MapRgbaToPaletteIndicesDithered(rgba, w, h, pc);
            }

            int colorCount = palette.Length / 3;
            int colorBits = BitsNeeded(colorCount - 1);
            if (colorBits < 2) colorBits = 2;
            int tableSize = 1 << colorBits;
            if (colorCount < tableSize)
            {
                byte[] padded = new byte[tableSize * 3];
                Buffer.BlockCopy(palette, 0, padded, 0, palette.Length);
                palette = padded;
            }

            int minCodeSize = colorBits;
            byte[] lzw = LzwEncode(indices, minCodeSize);

            using (MemoryStream ms = new MemoryStream(indices.Length / 2 + palette.Length + 64))
            {
                // GCE
                ms.WriteByte(0x21);
                ms.WriteByte(0xF9);
                ms.WriteByte(0x04);
                ms.WriteByte(0x00);
                WriteUInt16(ms, (ushort)delayHundredths);
                ms.WriteByte(0x00);
                ms.WriteByte(0x00);

                // Image descriptor with local color table
                ms.WriteByte(0x2C);
                WriteUInt16(ms, 0);
                WriteUInt16(ms, 0);
                WriteUInt16(ms, (ushort)w);
                WriteUInt16(ms, (ushort)h);
                byte packed = (byte)(0x80 | (colorBits - 1));
                ms.WriteByte(packed);

                // Local color table
                ms.Write(palette, 0, palette.Length);

                // LZW
                ms.WriteByte((byte)minCodeSize);
                WriteSubBlocks(ms, lzw);
                ms.WriteByte(0x00);

                return ms.ToArray();
            }
        }

        private static int[][] MedianCut(int[] px, int maxColors)
        {
            List<int[]> boxes = new List<int[]>();
            boxes.Add((int[])px.Clone());

            while (boxes.Count < maxColors)
            {
                int splitIndex = -1;
                int bestRange = -1;
                int bestChannel = 0;
                for (int i = 0; i < boxes.Count; i++)
                {
                    int[] box = boxes[i];
                    if (box.Length < 2) continue;
                    int rMin, rMax, gMin, gMax, bMin, bMax;
                    GetRange(box, out rMin, out rMax, out gMin, out gMax, out bMin, out bMax);
                    int rRange = rMax - rMin;
                    int gRange = gMax - gMin;
                    int bRange = bMax - bMin;
                    int range = rRange; int channel = 0;
                    if (gRange > range) { range = gRange; channel = 1; }
                    if (bRange > range) { range = bRange; channel = 2; }
                    if (range > bestRange)
                    {
                        bestRange = range;
                        splitIndex = i;
                        bestChannel = channel;
                    }
                }
                if (splitIndex < 0 || bestRange <= 0) break;

                int[] boxToSplit = boxes[splitIndex];
                SortByChannel(boxToSplit, bestChannel);
                int mid = boxToSplit.Length / 2;
                if (mid <= 0 || mid >= boxToSplit.Length) break;
                int[] left = new int[mid];
                int[] right = new int[boxToSplit.Length - mid];
                Array.Copy(boxToSplit, 0, left, 0, mid);
                Array.Copy(boxToSplit, mid, right, 0, right.Length);
                boxes[splitIndex] = left;
                boxes.Insert(splitIndex + 1, right);
            }

            int[][] palette = new int[boxes.Count][];
            for (int i = 0; i < boxes.Count; i++)
            {
                int[] box = boxes[i];
                long sr = 0, sg = 0, sb = 0;
                for (int j = 0; j < box.Length; j++)
                {
                    int c = box[j];
                    sr += (c >> 16) & 0xFF;
                    sg += (c >> 8) & 0xFF;
                    sb += c & 0xFF;
                }
                palette[i] = new int[] { (int)(sr / box.Length), (int)(sg / box.Length), (int)(sb / box.Length) };
            }
            return palette;
        }

        private static byte[] BuildLookup(int[][] paletteColors)
        {
            byte[] lookup = new byte[32 * 32 * 32];
            for (int r = 0; r < 32; r++)
            {
                int rr = r * 8 + 4;
                for (int g = 0; g < 32; g++)
                {
                    int gg = g * 8 + 4;
                    int rgo = (r << 10) | (g << 5);
                    for (int b = 0; b < 32; b++)
                    {
                        int bb = b * 8 + 4;
                        lookup[rgo | b] = (byte)NearestIndex(rr, gg, bb, paletteColors);
                    }
                }
            }
            return lookup;
        }

        private static byte[] MapToPaletteIndices(Bitmap bmp, byte[] lookup)
        {
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int w = bmp.Width;
                int h = bmp.Height;
                byte[] indices = new byte[w * h];
                int stride = data.Stride;
                // Row-wise copy to avoid giant managed buffer when possible
                byte[] row = new byte[Math.Abs(stride)];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * stride), row, 0, row.Length);
                    int rowOff = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        int src = x * 4;
                        int r = row[src + 2] >> 3;
                        int g = row[src + 1] >> 3;
                        int b = row[src + 0] >> 3;
                        indices[rowOff + x] = lookup[(r << 10) | (g << 5) | b];
                    }
                }
                return indices;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private static byte[] MapToPaletteIndicesDithered(Bitmap bmp, int[][] paletteColors)
        {
            // Ordered Bayer 4x4 dithering
            int[] bayer = new int[] {
                0,  8,  2, 10,
                12, 4, 14, 6,
                3, 11, 1,  9,
                15, 7, 13, 5
            };

            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int w = bmp.Width;
                int h = bmp.Height;
                byte[] indices = new byte[w * h];
                int stride = data.Stride;
                byte[] row = new byte[Math.Abs(stride)];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * stride), row, 0, row.Length);
                    int rowOff = y * w;
                    int yMod = (y & 3) * 4;
                    for (int x = 0; x < w; x++)
                    {
                        int src = x * 4;
                        int t = bayer[yMod + (x & 3)] - 8; // -8..7
                        int r = ClampColor(row[src + 2] + t);
                        int g = ClampColor(row[src + 1] + t);
                        int b = ClampColor(row[src + 0] + t);
                        indices[rowOff + x] = (byte)NearestIndex(r, g, b, paletteColors);
                    }
                }
                return indices;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private static byte[] MapRgbaToPaletteIndicesDithered(byte[] rgba, int width, int height, int[][] paletteColors)
        {
            int[] bayer = new int[] {
                0,  8,  2, 10,
                12, 4, 14, 6,
                3, 11, 1,  9,
                15, 7, 13, 5
            };
            byte[] indices = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                int yMod = (y & 3) * 4;
                for (int x = 0; x < width; x++)
                {
                    int o = (y * width + x) * 4;
                    int t = bayer[yMod + (x & 3)] - 8;
                    int r = ClampColor(rgba[o] + t);
                    int g = ClampColor(rgba[o + 1] + t);
                    int b = ClampColor(rgba[o + 2] + t);
                    indices[y * width + x] = (byte)NearestIndex(r, g, b, paletteColors);
                }
            }
            return indices;
        }

        private static int ClampColor(int v)
        {
            if (v < 0) return 0;
            if (v > 255) return 255;
            return v;
        }

        private static void Quantize(byte[] rgba, int width, int height, int maxColors, out byte[] palette, out byte[] indices)
        {
            int pixelCount = width * height;
            // Build list of unique-ish samples by sampling if huge? No, use all pixels.
            int[] px = new int[pixelCount];
            for (int i = 0; i < pixelCount; i++)
            {
                int o = i * 4;
                byte r = rgba[o];
                byte g = rgba[o + 1];
                byte b = rgba[o + 2];
                px[i] = (r << 16) | (g << 8) | b;
            }

            // Median cut
            List<int[]> boxes = new List<int[]>();
            boxes.Add((int[])px.Clone());

            while (boxes.Count < maxColors)
            {
                int splitIndex = -1;
                int bestRange = -1;
                int bestChannel = 0;
                for (int i = 0; i < boxes.Count; i++)
                {
                    int[] box = boxes[i];
                    if (box.Length < 2) continue;
                    int rMin, rMax, gMin, gMax, bMin, bMax;
                    GetRange(box, out rMin, out rMax, out gMin, out gMax, out bMin, out bMax);
                    int rRange = rMax - rMin;
                    int gRange = gMax - gMin;
                    int bRange = bMax - bMin;
                    int range = rRange; int channel = 0;
                    if (gRange > range) { range = gRange; channel = 1; }
                    if (bRange > range) { range = bRange; channel = 2; }
                    if (range > bestRange)
                    {
                        bestRange = range;
                        splitIndex = i;
                        bestChannel = channel;
                    }
                }
                if (splitIndex < 0 || bestRange <= 0) break;

                int[] boxToSplit = boxes[splitIndex];
                SortByChannel(boxToSplit, bestChannel);
                int mid = boxToSplit.Length / 2;
                if (mid <= 0 || mid >= boxToSplit.Length) break;
                int[] left = new int[mid];
                int[] right = new int[boxToSplit.Length - mid];
                Array.Copy(boxToSplit, 0, left, 0, mid);
                Array.Copy(boxToSplit, mid, right, 0, right.Length);
                boxes[splitIndex] = left;
                boxes.Insert(splitIndex + 1, right);
            }

            // Build palette
            palette = new byte[boxes.Count * 3];
            int[][] boxColors = new int[boxes.Count][];
            for (int i = 0; i < boxes.Count; i++)
            {
                int[] box = boxes[i];
                long sr = 0, sg = 0, sb = 0;
                for (int j = 0; j < box.Length; j++)
                {
                    int c = box[j];
                    sr += (c >> 16) & 0xFF;
                    sg += (c >> 8) & 0xFF;
                    sb += c & 0xFF;
                }
                byte rr = (byte)(sr / box.Length);
                byte gg = (byte)(sg / box.Length);
                byte bb = (byte)(sb / box.Length);
                palette[i * 3 + 0] = rr;
                palette[i * 3 + 1] = gg;
                palette[i * 3 + 2] = bb;
                boxColors[i] = new int[] { rr, gg, bb };
            }

            // Map pixels to nearest palette color
            // Build lookup for speed (5-5-5)
            byte[] lookup = new byte[32 * 32 * 32];
            for (int i = 0; i < lookup.Length; i++) lookup[i] = 0xFF;
            for (int r = 0; r < 32; r++)
            {
                for (int g = 0; g < 32; g++)
                {
                    for (int b = 0; b < 32; b++)
                    {
                        int rr = r * 8 + 4;
                        int gg = g * 8 + 4;
                        int bb = b * 8 + 4;
                        lookup[(r << 10) | (g << 5) | b] = (byte)NearestIndex(rr, gg, bb, boxColors);
                    }
                }
            }

            indices = new byte[pixelCount];
            for (int i = 0; i < pixelCount; i++)
            {
                int c = px[i];
                int r = ((c >> 16) & 0xFF) >> 3;
                int g = ((c >> 8) & 0xFF) >> 3;
                int b = (c & 0xFF) >> 3;
                indices[i] = lookup[(r << 10) | (g << 5) | b];
            }
        }
        private static int NearestIndex(int r, int g, int b, int[][] palette)
        {
            int best = 0;
            int bestDist = int.MaxValue;
            for (int i = 0; i < palette.Length; i++)
            {
                int dr = r - palette[i][0];
                int dg = g - palette[i][1];
                int db = b - palette[i][2];
                int d = dr * dr + dg * dg + db * db;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                    if (d == 0) break;
                }
            }
            return best;
        }

        private static void GetRange(int[] box, out int rMin, out int rMax, out int gMin, out int gMax, out int bMin, out int bMax)
        {
            rMin = gMin = bMin = 255;
            rMax = gMax = bMax = 0;
            for (int i = 0; i < box.Length; i++)
            {
                int c = box[i];
                int r = (c >> 16) & 0xFF;
                int g = (c >> 8) & 0xFF;
                int b = c & 0xFF;
                if (r < rMin) rMin = r; if (r > rMax) rMax = r;
                if (g < gMin) gMin = g; if (g > gMax) gMax = g;
                if (b < bMin) bMin = b; if (b > bMax) bMax = b;
            }
        }

        private static void SortByChannel(int[] box, int channel)
        {
            // Simple quicksort by channel
            QuickSort(box, 0, box.Length - 1, channel);
        }

        private static void QuickSort(int[] arr, int left, int right, int channel)
        {
            while (left < right)
            {
                int i = left; int j = right;
                int pivot = ChannelValue(arr[left + ((right - left) >> 1)], channel);
                while (i <= j)
                {
                    while (ChannelValue(arr[i], channel) < pivot) i++;
                    while (ChannelValue(arr[j], channel) > pivot) j--;
                    if (i <= j)
                    {
                        int tmp = arr[i]; arr[i] = arr[j]; arr[j] = tmp;
                        i++; j--;
                    }
                }
                if (j - left < right - i)
                {
                    if (left < j) QuickSort(arr, left, j, channel);
                    left = i;
                }
                else
                {
                    if (i < right) QuickSort(arr, i, right, channel);
                    right = j;
                }
            }
        }

        private static int ChannelValue(int c, int channel)
        {
            if (channel == 0) return (c >> 16) & 0xFF;
            if (channel == 1) return (c >> 8) & 0xFF;
            return c & 0xFF;
        }

        private static byte[] GetRgba(Bitmap bmp)
        {
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = Math.Abs(data.Stride);
                byte[] raw = new byte[stride * bmp.Height];
                Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                byte[] rgba = new byte[bmp.Width * bmp.Height * 4];
                for (int y = 0; y < bmp.Height; y++)
                {
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        int src = y * data.Stride + x * 4;
                        int dst = (y * bmp.Width + x) * 4;
                        // BGRA -> RGBA
                        rgba[dst + 0] = raw[src + 2]; // R
                        rgba[dst + 1] = raw[src + 1]; // G
                        rgba[dst + 2] = raw[src + 0]; // B
                        rgba[dst + 3] = raw[src + 3]; // A
                    }
                }
                return rgba;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private static byte[] LzwEncode(byte[] indices, int minCodeSize)
        {
            int clearCode = 1 << minCodeSize;
            int endCode = clearCode + 1;
            int nextCode = endCode + 1;
            int codeSize = minCodeSize + 1;
            int maxCodeSize = 12;
            int dictLimit = 1 << codeSize;

            // Hash table for keys (prefix<<8 | suffix) -> code
            int hashSize = 8192; // power of two, > 4096
            int[] hashKeys = new int[hashSize];
            int[] hashVals = new int[hashSize];
            for (int i = 0; i < hashSize; i++) hashKeys[i] = -1;

            byte[] output = new byte[Math.Max(256, indices.Length / 2)];
            int outCount = 0;
            int bitBuffer = 0;
            int bitCount = 0;

            if (indices.Length == 0)
            {
                EmitCode(output, ref outCount, ref bitBuffer, ref bitCount, clearCode, codeSize);
                EmitCode(output, ref outCount, ref bitBuffer, ref bitCount, endCode, codeSize);
                if (bitCount > 0) WriteByte(ref output, ref outCount, (byte)(bitBuffer & 0xFF));
                byte[] emptyRes = new byte[outCount];
                Buffer.BlockCopy(output, 0, emptyRes, 0, outCount);
                return emptyRes;
            }

            EmitCodeRef(ref output, ref outCount, ref bitBuffer, ref bitCount, clearCode, codeSize);

            int prefix = indices[0];
            for (int i = 1; i < indices.Length; i++)
            {
                int suffix = indices[i];
                int key = (prefix << 8) | suffix;
                int slot = HashSlot(key, hashSize);
                bool found = false;
                while (true)
                {
                    int k = hashKeys[slot];
                    if (k == -1) break;
                    if (k == key) { prefix = hashVals[slot]; found = true; break; }
                    slot = (slot + 1) & (hashSize - 1);
                }

                if (!found)
                {
                    EmitCodeRef(ref output, ref outCount, ref bitBuffer, ref bitCount, prefix, codeSize);

                    if (nextCode < 4096)
                    {
                        hashKeys[slot] = key;
                        hashVals[slot] = nextCode++;
                        if (nextCode > dictLimit && codeSize < maxCodeSize)
                        {
                            codeSize++;
                            dictLimit = (codeSize == 12) ? 4096 : (1 << codeSize);
                        }
                    }
                    else
                    {
                        EmitCodeRef(ref output, ref outCount, ref bitBuffer, ref bitCount, clearCode, codeSize);
                        for (int c = 0; c < hashSize; c++) hashKeys[c] = -1;
                        codeSize = minCodeSize + 1;
                        dictLimit = 1 << codeSize;
                        nextCode = endCode + 1;
                    }

                    prefix = suffix;
                }
            }

            EmitCodeRef(ref output, ref outCount, ref bitBuffer, ref bitCount, prefix, codeSize);
            EmitCodeRef(ref output, ref outCount, ref bitBuffer, ref bitCount, endCode, codeSize);
            if (bitCount > 0) WriteByte(ref output, ref outCount, (byte)(bitBuffer & 0xFF));

            byte[] res = new byte[outCount];
            Buffer.BlockCopy(output, 0, res, 0, outCount);
            return res;
        }

        private static int HashSlot(int key, int hashSize)
        {
            // simple mix
            uint k = (uint)key;
            k ^= k >> 16;
            k *= 0x45d9f3bu;
            k ^= k >> 16;
            return (int)(k & (uint)(hashSize - 1));
        }

        private static void EmitCodeRef(ref byte[] output, ref int outCount, ref int bitBuffer, ref int bitCount, int code, int codeSize)
        {
            bitBuffer |= (code << bitCount);
            bitCount += codeSize;
            while (bitCount >= 8)
            {
                WriteByte(ref output, ref outCount, (byte)(bitBuffer & 0xFF));
                bitBuffer >>= 8;
                bitCount -= 8;
            }
        }

        private static void EmitCode(byte[] output, ref int outCount, ref int bitBuffer, ref int bitCount, int code, int codeSize)
        {
            bitBuffer |= (code << bitCount);
            bitCount += codeSize;
            while (bitCount >= 8)
            {
                if (outCount >= output.Length) return; // shouldn't happen for our usage
                output[outCount++] = (byte)(bitBuffer & 0xFF);
                bitBuffer >>= 8;
                bitCount -= 8;
            }
        }

        private static void WriteByte(ref byte[] buffer, ref int count, byte value)
        {
            if (count >= buffer.Length)
            {
                byte[] newBuf = new byte[buffer.Length * 2];
                Buffer.BlockCopy(buffer, 0, newBuf, 0, buffer.Length);
                buffer = newBuf;
            }
            buffer[count++] = value;
        }

        private static void WriteSubBlocks(Stream s, byte[] data)
        {
            int i = 0;
            while (i < data.Length)
            {
                int len = Math.Min(255, data.Length - i);
                s.WriteByte((byte)len);
                s.Write(data, i, len);
                i += len;
            }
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

        private static void WriteAscii(Stream s, string text)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(text);
            s.Write(bytes, 0, bytes.Length);
        }

        private static void WriteUInt16(Stream s, ushort value)
        {
            s.WriteByte((byte)(value & 0xFF));
            s.WriteByte((byte)((value >> 8) & 0xFF));
        }

        private static int BitsNeeded(int value)
        {
            int bits = 1;
            while ((1 << bits) <= value) bits++;
            return bits;
        }
    }
}
