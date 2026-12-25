using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using NAudio.Wave;
using Un4seen.Bass;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;

// CLT container layout and silence reconstruction based on BFForever (PikminGuts92).
public static class BandFuseAudio
{
    private const string OpusDll = @"bin\opus.dll";
    private const int Channels = 2;
    private static readonly byte[] AesKey = {
        0x07,0xc2,0x30,0x93,0x4a,0x52,0xf1,0x72,
        0x1a,0xa2,0x77,0x52,0xa6,0x72,0x43,0x75,
        0xe8,0xff,0xe1,0x7e,0x93,0xef,0xcc,0xa5,
        0x14,0x37,0xde,0x7f,0x31,0x1c,0xd2,0x45
    };

    [DllImport(OpusDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr opus_decoder_create(int sampleRate, int channels, out int error);
    [DllImport(OpusDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern int opus_decode(IntPtr decoder, byte[] data, int length,
        [Out] short[] pcm, int frameSize, int decodeFec);
    [DllImport(OpusDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void opus_decoder_destroy(IntPtr decoder);

    public static bool TestDecoder()
    {
        int error;
        IntPtr decoder = opus_decoder_create(48000, Channels, out error);
        if (decoder == IntPtr.Zero) return false;
        opus_decoder_destroy(decoder);
        return error == 0;
    }

    private static uint ReadUInt(byte[] data, int offset, int count, bool bigEndian)
    {
        uint value = 0;
        for (int i = 0; i < count; i++)
            value = (value << 8) | data[offset + (bigEndian ? i : count - 1 - i)];
        return value;
    }

    private sealed class CltData
    {
        public byte[] Data;
        public int Rate, FrameSize, ReckoningSize, PacketStart, PacketEnd;
        public uint TotalSamples;
    }

    private static CltData ReadClt(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        if (file.Length < 40) throw new InvalidDataException("Truncated CLT header.");
        string magic = System.Text.Encoding.ASCII.GetString(file, 0, 4);
        if (magic != "BFAD" && magic != "DAFB")
            throw new InvalidDataException("Invalid CLT signature.");
        bool be = magic == "DAFB";
        bool encrypted = ReadUInt(file, 6, 2, be) != 0;
        int frameSize = (int)ReadUInt(file, 16, 2, be);
        int rate = (int)ReadUInt(file, 20, 2, be);
        int reckonSize = checked((int)ReadUInt(file, 28, 4, be));
        int packetSize = checked((int)ReadUInt(file, 36, 4, be));
        // BFForever normalizes stored offsets: header followed by a 4-byte aligned reckoning block.
        int packetStart = checked((reckonSize + 3) & ~3);
        int packetEnd = checked(packetStart + packetSize);
        int payloadSize = encrypted ? checked((packetEnd + 15) & ~15) : packetEnd;
        if (frameSize <= 0 || rate <= 0 || frameSize > rate * 120L / 1000 || payloadSize > file.Length - 40)
            throw new InvalidDataException("Invalid or truncated CLT payload.");
        byte[] data;
        if (encrypted)
        {
            using (var aes = Aes.Create())
            {
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                aes.Key = AesKey;
                using (var decryptor = aes.CreateDecryptor())
                    data = decryptor.TransformFinalBlock(file, 40, payloadSize);
            }
        }
        else
        {
            data = new byte[payloadSize];
            Buffer.BlockCopy(file, 40, data, 0, payloadSize);
        }
        return new CltData
        {
            Data = data,
            Rate = rate,
            FrameSize = frameSize,
            ReckoningSize = reckonSize,
            PacketStart = packetStart,
            PacketEnd = packetEnd,
            TotalSamples = ReadUInt(file, 8, 4, be)
        };
    }

    // Throws on invalid data or native decoder failure. Does not trim lead-in or lookahead.
    public static long DecodeToWav(string inputClt, string outputWav)
    {
        var clt = ReadClt(inputClt);
        int error;
        IntPtr decoder = opus_decoder_create(clt.Rate, Channels, out error);
        if (decoder == IntPtr.Zero) throw new InvalidOperationException("Opus create error: " + error);
        long samples = 0;
        try
        {
            var pcm = new short[clt.FrameSize * Channels];
            var silence = new short[pcm.Length];
            var packet = new byte[4095];
            int r = 0, p = clt.PacketStart;
            bool silent = true;
            using (var writer = new WaveFileWriter(outputWav, new WaveFormat(clt.Rate, 16, Channels)))
            {
                while (r < clt.ReckoningSize)
                {
                    int count = clt.Data[r++];
                    if ((count & 128) != 0)
                    {
                        if (r >= clt.ReckoningSize) throw new InvalidDataException("Truncated reckoning count.");
                        count = ((count & 127) << 8) | clt.Data[r++];
                    }
                    for (int i = 0; i < count; i++)
                    {
                        if (silent)
                        {
                            // Deliberately do not advance the Opus decoder during omitted frames.
                            writer.WriteSamples(silence, 0, silence.Length);
                        }
                        else
                        {
                            if (clt.PacketEnd - p < 2) throw new InvalidDataException("Missing Opus packet header.");
                            int size = ((clt.Data[p++] & 15) << 8) | clt.Data[p++];
                            if (size == 0 || size > clt.PacketEnd - p) throw new InvalidDataException("Invalid Opus packet size.");
                            Buffer.BlockCopy(clt.Data, p, packet, 0, size);
                            p += size;
                            int decoded = opus_decode(decoder, packet, size, pcm, clt.FrameSize, 0);
                            if (decoded != clt.FrameSize) throw new InvalidDataException("Unexpected Opus frame size/error: " + decoded);
                            writer.WriteSamples(pcm, 0, pcm.Length);
                        }
                        samples += clt.FrameSize;
                    }
                    silent = !silent;
                }
                if (p != clt.PacketEnd) throw new InvalidDataException("Unused CLT packet data.");
            }
        }
        finally { opus_decoder_destroy(decoder); }
        // Return samples per channel, not interleaved sample count.
        return samples;
    }

    private sealed class PreparedClt
    {
        public CltData Clt;
        public int[] Offsets;
        public int[] Sizes;
    }

    private static PreparedClt PrepareClt(string path)
    {
        var clt = ReadClt(path);

        var offsets = new List<int>();
        var sizes = new List<int>();

        int r = 0;
        int p = clt.PacketStart;

        bool silent = true;

        while (r < clt.ReckoningSize)
        {
            int count = clt.Data[r++];

            if ((count & 128) != 0)
            {
                if (r >= clt.ReckoningSize)
                    throw new InvalidDataException("Truncated reckoning.");

                count = ((count & 127) << 8) | clt.Data[r++];
            }

            for (int i = 0; i < count; i++)
            {
                if (silent)
                {
                    offsets.Add(-1);
                    sizes.Add(0);
                }
                else
                {
                    if (clt.PacketEnd - p < 2)
                        throw new InvalidDataException("Missing packet header.");

                    int size =
                        ((clt.Data[p++] & 15) << 8) | clt.Data[p++];

                    if (size == 0 || size > clt.PacketEnd - p)
                        throw new InvalidDataException("Invalid packet size.");

                    offsets.Add(p);
                    sizes.Add(size);

                    p += size;
                }
            }

            silent = !silent;
        }

        if (p != clt.PacketEnd)
            throw new InvalidDataException("Unused packet data.");

        return new PreparedClt
        {
            Clt = clt,
            Offsets = offsets.ToArray(),
            Sizes = sizes.ToArray()
        };
    }

    // A seekable virtual PCM WAV. No PCM file or full-song PCM allocation.
    private sealed class VirtualWave : IDisposable
    {
        private readonly CltData clt;
        private readonly int[] offsets, sizes;
        private readonly byte[] header, bytes, packet = new byte[4095];
        private readonly short[] pcm;
        private IntPtr decoder;
        private int decodedFrame = -1;
        private long position;
        private bool disposed;
        public readonly object Gate = new object();
        public long Length { get { return header.Length + (long)offsets.Length * bytes.Length; } }

        public VirtualWave(PreparedClt prepared)
        {
            clt = prepared.Clt;

            offsets = prepared.Offsets;
            sizes = prepared.Sizes;

            pcm = new short[clt.FrameSize * Channels];
            bytes = new byte[pcm.Length * 2];

            uint dataLength = checked(
                (uint)((long)offsets.Length * bytes.Length));

            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(new byte[] { 82, 73, 70, 70 });
                w.Write(checked(dataLength + 36));

                w.Write(new byte[]
                {
            87, 65, 86, 69, 102, 109, 116, 32
                });

                w.Write(16);
                w.Write((short)1);
                w.Write((short)Channels);
                w.Write(clt.Rate);
                w.Write(clt.Rate * Channels * 2);
                w.Write((short)(Channels * 2));
                w.Write((short)16);

                w.Write(new byte[] { 100, 97, 116, 97 });
                w.Write(dataLength);

                header = ms.ToArray();
            }

            ResetDecoder();
        }
        private void ResetDecoder()
        {
            if (decoder != IntPtr.Zero) opus_decoder_destroy(decoder);
            decoder = IntPtr.Zero;
            int error;
            decoder = opus_decoder_create(clt.Rate, Channels, out error);
            if (decoder == IntPtr.Zero) throw new InvalidOperationException("Opus create error: " + error);
            decodedFrame = -1;
        }
        private void EnsureFrame(int target)
        {
            if (target < decodedFrame) ResetDecoder();
            while (decodedFrame < target)
            {
                int f = decodedFrame + 1;
                if (offsets[f] < 0) Array.Clear(bytes, 0, bytes.Length);
                else
                {
                    Buffer.BlockCopy(clt.Data, offsets[f], packet, 0, sizes[f]);
                    int got = opus_decode(decoder, packet, sizes[f], pcm, clt.FrameSize, 0);
                    if (got != clt.FrameSize) throw new InvalidDataException("Opus decode error: " + got);
                    Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
                }
                decodedFrame = f;
            }
        }
        public bool Seek(long offset)
        {
            lock (Gate)
            {
                if (disposed || offset < 0 || offset > Length) return false;
                position = offset;
                return true;
            }
        }
        public int Read(IntPtr buffer, int length)
        {
            lock (Gate)
            {
                if (disposed || length <= 0) return 0;
                int written = 0;
                while (written < length && position < Length)
                {
                    byte[] src; int start;
                    if (position < header.Length) { src = header; start = (int)position; }
                    else
                    {
                        long audio = position - header.Length;
                        EnsureFrame((int)(audio / bytes.Length));
                        src = bytes; start = (int)(audio % bytes.Length);
                    }
                    int n = Math.Min(length - written, src.Length - start);
                    Marshal.Copy(src, start, IntPtr.Add(buffer, written), n);
                    written += n; position += n;
                }
                return written;
            }
        }
        public void Dispose()
        {
            lock (Gate)
            {
                if (disposed) return;
                disposed = true;
                if (decoder != IntPtr.Zero) opus_decoder_destroy(decoder);
                decoder = IntPtr.Zero;
            }
        }
    }

    // Static callbacks and registry keep each virtual file alive until BASS closes it.
    private static readonly ConcurrentDictionary<IntPtr, VirtualWave> Files = new ConcurrentDictionary<IntPtr, VirtualWave>();
    private static int nextFile;
    private static readonly BASS_FILEPROCS FileProcs = new BASS_FILEPROCS(CloseFile, LengthFile, ReadFile, SeekFile);
    private static void CloseFile(IntPtr user)
    {
        VirtualWave file;
        if (Files.TryRemove(user, out file)) file.Dispose();
    }
    private static long LengthFile(IntPtr user)
    {
        VirtualWave file;
        return Files.TryGetValue(user, out file) ? file.Length : 0;
    }
    private static int ReadFile(IntPtr buffer, int length, IntPtr user)
    {
        try { VirtualWave file; return Files.TryGetValue(user, out file) ? file.Read(buffer, length) : 0; }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); return -1; }
    }
    private static bool SeekFile(long offset, IntPtr user)
    {
        VirtualWave file;
        return Files.TryGetValue(user, out file) && file.Seek(offset);
    }
    public static Func<int> PrepareStreamFactory(string path)
    {
        var prepared = PrepareClt(path);

        return () => CreateStream(
            prepared,
            BASSFlag.BASS_STREAM_DECODE |
            BASSFlag.BASS_SAMPLE_FLOAT);
    }

    public static int CreateStream(
        string path,
        BASSFlag flags = BASSFlag.BASS_STREAM_DECODE |
                         BASSFlag.BASS_SAMPLE_FLOAT)
    {
        return CreateStream(PrepareClt(path), flags);
    }

    private static int CreateStream(
        PreparedClt prepared,
        BASSFlag flags)
    {
        var file = new VirtualWave(prepared);

        var id = new IntPtr(
            Interlocked.Increment(ref nextFile));

        if (!Files.TryAdd(id, file))
        {
            file.Dispose();

            throw new InvalidOperationException(
                "Duplicate virtual file ID.");
        }

        try
        {
            int stream = Bass.BASS_StreamCreateFileUser(
                BASSStreamSystem.STREAMFILE_NOBUFFER,
                flags,
                FileProcs,
                id);

            if (stream == 0)
                CloseFile(id);

            return stream;
        }
        catch
        {
            CloseFile(id);
            throw;
        }
    }
}
