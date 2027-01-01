using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace AnimatedScreenSnippets
{
    internal sealed class WasapiLoopbackRecorder : IDisposable
    {
        private Thread _thread;
        private volatile bool _stop;
        private string _path;
        private Exception _error;

        public string OutputPath { get { return _path; } }
        public Exception Error { get { return _error; } }

        public void Start(string wavPath)
        {
            if (_thread != null) throw new InvalidOperationException("Already started.");
            _path = wavPath;
            _stop = false;
            _error = null;
            _thread = new Thread(RecordThread);
            _thread.IsBackground = true;
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        public void Stop()
        {
            _stop = true;
            Thread t = _thread;
            if (t != null)
            {
                try { if (!t.Join(5000)) t.Join(1000); } catch { }
            }
            _thread = null;
        }

        public void Dispose()
        {
            try { Stop(); } catch { }
        }

        private void RecordThread()
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            IAudioClient audioClient = null;
            IAudioCaptureClient captureClient = null;
            IntPtr waveFormatPtr = IntPtr.Zero;

            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorCom());
                device = enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole);
                object acObj;
                device.Activate(typeof(IAudioClient).GUID, CLSCTX.CLSCTX_ALL, IntPtr.Zero, out acObj);
                audioClient = (IAudioClient)acObj;

                audioClient.GetMixFormat(out waveFormatPtr);
                WaveFormat mix = WaveFormat.FromPtr(waveFormatPtr);
                WaveFormat captureFormat = WaveFormat.Pcm16(mix.SampleRate, mix.Channels);

                IntPtr captureFormatPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WaveFormat)));
                try
                {
                    Marshal.StructureToPtr(captureFormat, captureFormatPtr, false);

                    long hnsBuffer = 1000000; // 100ms
                    int hr = audioClient.Initialize(AUDCLNT_SHAREMODE.AUDCLNT_SHAREMODE_SHARED,
                        AUDCLNT_STREAMFLAGS.AUDCLNT_STREAMFLAGS_LOOPBACK,
                        hnsBuffer, 0, captureFormatPtr, Guid.Empty);
                    if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                    Guid iid = typeof(IAudioCaptureClient).GUID;
                    object ccObj;
                    audioClient.GetService(ref iid, out ccObj);
                    captureClient = (IAudioCaptureClient)ccObj;

                    int frameBytes = captureFormat.BlockAlign;
                    string dir = Path.GetDirectoryName(_path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                    using (FileStream fs = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.Read))
                    using (BinaryWriter bw = new BinaryWriter(fs))
                    {
                        WriteWavHeader(bw, captureFormat, 0);
                        audioClient.Start();
                        try
                        {
                            while (!_stop)
                            {
                                Thread.Sleep(20);
                                DrainPackets(captureClient, bw, frameBytes);
                            }
                            DrainPackets(captureClient, bw, frameBytes);
                        }
                        finally
                        {
                            try { audioClient.Stop(); } catch { }
                        }

                        long dataLen = fs.Length - 44;
                        if (dataLen < 0) dataLen = 0;
                        fs.Position = 0;
                        WriteWavHeader(bw, captureFormat, (uint)Math.Min((ulong)uint.MaxValue, (ulong)dataLen));
                        bw.Flush();
                    }
                }
                finally
                {
                    try { Marshal.FreeHGlobal(captureFormatPtr); } catch { }
                }
            }
            catch (Exception ex)
            {
                _error = ex;
                try { if (!string.IsNullOrEmpty(_path) && File.Exists(_path)) File.Delete(_path); } catch { }
            }
            finally
            {
                if (waveFormatPtr != IntPtr.Zero) { try { Marshal.FreeCoTaskMem(waveFormatPtr); } catch { } }
                if (captureClient != null) { try { Marshal.ReleaseComObject(captureClient); } catch { } }
                if (audioClient != null) { try { Marshal.ReleaseComObject(audioClient); } catch { } }
                if (device != null) { try { Marshal.ReleaseComObject(device); } catch { } }
                if (enumerator != null) { try { Marshal.ReleaseComObject(enumerator); } catch { } }
            }
        }

        private static void DrainPackets(IAudioCaptureClient captureClient, BinaryWriter bw, int frameBytes)
        {
            while (true)
            {
                uint packetFrames;
                int hr = captureClient.GetNextPacketSize(out packetFrames);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                if (packetFrames == 0) break;

                IntPtr dataPtr;
                uint numFrames;
                uint flags;
                ulong devicePos;
                ulong qpcPos;
                hr = captureClient.GetBuffer(out dataPtr, out numFrames, out flags, out devicePos, out qpcPos);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                try
                {
                    int bytes = (int)numFrames * frameBytes;
                    if (bytes > 0)
                    {
                        if ((flags & (uint)AUDCLNT_BUFFERFLAGS.AUDCLNT_BUFFERFLAGS_SILENT) != 0)
                        {
                            byte[] zeros = new byte[bytes];
                            bw.Write(zeros, 0, bytes);
                        }
                        else
                        {
                            byte[] buf = new byte[bytes];
                            Marshal.Copy(dataPtr, buf, 0, bytes);
                            bw.Write(buf, 0, bytes);
                        }
                    }
                }
                finally
                {
                    captureClient.ReleaseBuffer(numFrames);
                }
            }
        }

        private static void WriteWavHeader(BinaryWriter bw, WaveFormat fmt, uint dataSize)
        {
            uint byteRate = (uint)(fmt.SampleRate * fmt.BlockAlign);
            uint chunkSize = 36 + dataSize;
            bw.Write(new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
            bw.Write(chunkSize);
            bw.Write(new byte[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
            bw.Write(new byte[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            bw.Write(16);
            bw.Write((short)fmt.AudioFormat);
            bw.Write((short)fmt.Channels);
            bw.Write((int)fmt.SampleRate);
            bw.Write((int)byteRate);
            bw.Write((short)fmt.BlockAlign);
            bw.Write((short)fmt.BitsPerSample);
            bw.Write(new byte[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
            bw.Write(dataSize);
        }

        [StructLayout(LayoutKind.Sequential)]
        private class WaveFormat
        {
            public ushort AudioFormat;
            public ushort Channels;
            public uint SampleRate;
            public uint ByteRate;
            public ushort BlockAlign;
            public ushort BitsPerSample;
            public ushort CbSize;

            public static WaveFormat FromPtr(IntPtr ptr)
            {
                return (WaveFormat)Marshal.PtrToStructure(ptr, typeof(WaveFormat));
            }

            public static WaveFormat Pcm16(uint sampleRate, ushort channels)
            {
                WaveFormat wf = new WaveFormat();
                wf.AudioFormat = 1;
                wf.Channels = channels;
                wf.SampleRate = sampleRate;
                wf.BitsPerSample = 16;
                wf.BlockAlign = (ushort)(channels * (wf.BitsPerSample / 8));
                wf.ByteRate = sampleRate * wf.BlockAlign;
                wf.CbSize = 0;
                return wf;
            }
        }

        private enum EDataFlow { eRender = 0, eCapture = 1, eAll = 2 }
        private enum ERole { eConsole = 0, eMultimedia = 1, eCommunications = 2 }
        [Flags] private enum CLSCTX : uint { CLSCTX_ALL = 23 }
        private enum AUDCLNT_SHAREMODE { AUDCLNT_SHAREMODE_SHARED = 0, AUDCLNT_SHAREMODE_EXCLUSIVE = 1 }
        [Flags] private enum AUDCLNT_STREAMFLAGS : uint { AUDCLNT_STREAMFLAGS_LOOPBACK = 0x00020000 }
        [Flags] private enum AUDCLNT_BUFFERFLAGS : uint { AUDCLNT_BUFFERFLAGS_SILENT = 0x2 }

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int NotImpl1();
            IMMDevice GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate([MarshalAs(UnmanagedType.LPStruct)] Guid iid, CLSCTX dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioClient
        {
            [PreserveSig]
            int Initialize(AUDCLNT_SHAREMODE shareMode, AUDCLNT_STREAMFLAGS streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, [MarshalAs(UnmanagedType.LPStruct)] Guid audioSessionGuid);
            int GetBufferSize(out uint pNumBufferFrames);
            int GetStreamLatency(out long phnsLatency);
            int GetCurrentPadding(out uint pNumPaddingFrames);
            [PreserveSig]
            int IsFormatSupported(AUDCLNT_SHAREMODE shareMode, IntPtr pFormat, IntPtr ppClosestMatch);
            [PreserveSig]
            int GetMixFormat(out IntPtr ppDeviceFormat);
            int GetDevicePeriod(out long phnsDefaultDevicePeriod, out long phnsMinimumDevicePeriod);
            int Start();
            int Stop();
            int Reset();
            int SetEventHandle(IntPtr eventHandle);
            [PreserveSig]
            int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
        }

        [Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioCaptureClient
        {
            [PreserveSig]
            int GetBuffer(out IntPtr ppData, out uint pNumFramesToRead, out uint pdwFlags, out ulong pu64DevicePosition, out ulong pu64QPCPosition);
            [PreserveSig]
            int ReleaseBuffer(uint numFramesRead);
            [PreserveSig]
            int GetNextPacketSize(out uint pNumFramesInNextPacket);
        }
    }
}
