using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

// Rocksmith 2014 PSARC reader (PC, zlib, encrypted or plain TOC).
// Format reference: https://github.com/0x0L/rs-utils/blob/master/bin/psarc.py
// Windows zlib ABI: uLong is 32 bits, including on x64.
public sealed class RocksmithPsarc : IDisposable
{
    [DllImport(@"bin\zlib1.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern int uncompress([Out] byte[] dest, ref uint destLen,
        [In] byte[] source, uint sourceLen);

    public sealed class Entry
    {
        public string Path { get; internal set; }
        public long Length { get; internal set; }
        internal long Offset;
        internal uint FirstBlock;
    }

    private readonly Stream input;
    private readonly BinaryReader reader;
    private readonly List<Entry> entries = new List<Entry>();
    private readonly Dictionary<string, Entry> byPath =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
    private ushort[] blocks;
    private int blockSize;
    private long dataStart;
    private bool disposed;
    public IList<Entry> Files { get; private set; }

    public RocksmithPsarc(string path)
    : this(File.OpenRead(path))
    {
    }

    public RocksmithPsarc(byte[] data)
        : this(new MemoryStream(data, false))
    {
    }

    private RocksmithPsarc(Stream stream)
    {
        input = stream;
        reader = new BinaryReader(input);

        try
        {
            ReadIndex();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private static byte[] Exact(BinaryReader r, int count)
    {
        byte[] b = r.ReadBytes(count);
        if (b.Length != count) throw new EndOfStreamException();
        return b;
    }
    private static uint U32(byte[] b, int p)
    {
        return ((uint)b[p] << 24) | ((uint)b[p + 1] << 16) |
               ((uint)b[p + 2] << 8) | b[p + 3];
    }
    private static long U40(byte[] b, int p)
    {
        return ((long)b[p] << 32) | U32(b, p + 1);
    }
    private static byte[] Hex(string s)
    {
        byte[] result = new byte[s.Length / 2];
        for (int i = 0; i < result.Length; i++)
            result[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
        return result;
    }

    // CFB128 implemented using the AES encryption primitive, avoiding
    // framework/provider-specific CFB feedback-size restrictions.
    private static void DecryptToc(byte[] data)
    {
        byte[] feedback = Hex("E915AA018FEF71FC508132E4BB4CEB42");
        byte[] mask = new byte[16];
        using (var aes = Aes.Create())
        {
            aes.Key = Hex("C53DB23870A1A2F71CAE64061FDD0E1157309DC85204D4C5BFDF25090DF2572C");
            aes.Mode = CipherMode.ECB;
            aes.Padding = PaddingMode.None;
            using (var enc = aes.CreateEncryptor())
            {
                for (int p = 0; p < data.Length; p += 16)
                {
                    enc.TransformBlock(feedback, 0, 16, mask, 0);
                    int n = Math.Min(16, data.Length - p);
                    for (int j = 0; j < n; j++)
                    {
                        byte cipher = data[p + j];
                        data[p + j] = (byte)(cipher ^ mask[j]);
                        feedback[j] = cipher;
                    }
                }
            }
        }
    }

    private void ReadIndex()
    {
        byte[] h = Exact(reader, 32);
        if (Encoding.ASCII.GetString(h, 0, 4) != "PSAR" ||
            U32(h, 4) != 65540 || Encoding.ASCII.GetString(h, 8, 4) != "zlib")
            throw new InvalidDataException("Unsupported PSARC header.");
        uint tocEnd = U32(h, 12), entrySize = U32(h, 16), count = U32(h, 20);
        uint flags = U32(h, 28);
        blockSize = checked((int)U32(h, 24));
        if (entrySize != 30 || count == 0 || blockSize != 65536 ||
            (flags & ~4u) != 0 || tocEnd < 32 || tocEnd > input.Length ||
            tocEnd - 32L < count * 30L || tocEnd - 32L > int.MaxValue)
            throw new InvalidDataException("Unsupported or invalid PSARC index.");
        dataStart = tocEnd;
        byte[] toc = Exact(reader, (int)(tocEnd - 32));
        if ((flags & 4) != 0) DecryptToc(toc);
        int table = checked((int)(count * 30L));
        if ((toc.Length - table) % 2 != 0)
            throw new InvalidDataException("Invalid PSARC block table.");
        blocks = new ushort[(toc.Length - table) / 2];
        for (int i = 0; i < blocks.Length; i++)
            blocks[i] = (ushort)((toc[table + 2 * i] << 8) | toc[table + 2 * i + 1]);
        for (int p = 0; p < table; p += 30)
        {
            var e = new Entry
            {
                FirstBlock = U32(toc, p + 16),
                Length = U40(toc, p + 20),
                Offset = U40(toc, p + 25)
            };
            long needed = (e.Length + blockSize - 1) / blockSize;
            if (e.Offset < dataStart || e.Offset > input.Length ||
                (long)e.FirstBlock + needed > blocks.Length)
                throw new InvalidDataException("Invalid PSARC entry.");
            entries.Add(e);
        }
        string listing = Encoding.UTF8.GetString(ReadEntry(entries[0])).TrimStart('\uFEFF');
        string[] names = listing.TrimEnd('\r', '\n', '\0').Split('\n');
        if (names.Length != entries.Count - 1)
            throw new InvalidDataException("PSARC file listing does not match the index.");
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i].TrimEnd('\r').Replace('\\', '/');
            if (string.IsNullOrEmpty(name) || byPath.ContainsKey(name))
                throw new InvalidDataException("Invalid or duplicate PSARC filename.");
            Entry e = entries[i + 1]; e.Path = name; byPath.Add(name, e);
        }
        Files = entries.GetRange(1, entries.Count - 1).AsReadOnly();
    }

    private Entry Find(string path)
    {
        if (disposed) throw new ObjectDisposedException("RocksmithPsarc");
        Entry e;
        if (!byPath.TryGetValue(path.Replace('\\', '/'), out e))
            throw new FileNotFoundException("File not present in PSARC.", path);
        return e;
    }

    private void CopyEntry(Entry e, Stream destination)
    {
        input.Position = e.Offset;
        long remaining = e.Length;
        int index = checked((int)e.FirstBlock);
        byte[] decoded = new byte[blockSize];
        while (remaining > 0)
        {
            int expected = (int)Math.Min(blockSize, remaining);
            int stored = blocks[index++];
            if (stored == 0) stored = blockSize;
            byte[] raw = Exact(reader, stored);
            if (stored == expected)
                destination.Write(raw, 0, expected);
            else
            {
                uint actual = (uint)expected;
                int rc = uncompress(decoded, ref actual, raw, (uint)raw.Length);
                if (rc != 0 || actual != expected)
                    throw new InvalidDataException("PSARC zlib block failed: " + rc);
                destination.Write(decoded, 0, expected);
            }
            remaining -= expected;
        }
    }
    private byte[] ReadEntry(Entry e)
    {
        if (e.Length > int.MaxValue) throw new IOException("Entry too large for memory extraction.");
        using (var ms = new MemoryStream((int)e.Length))
        { CopyEntry(e, ms); return ms.ToArray(); }
    }
    public byte[] ReadFile(string internalPath) { return ReadEntry(Find(internalPath)); }
    public void ExtractFile(string internalPath, string outputPath)
    {
        Entry e = Find(internalPath);

        string full = System.IO.Path.GetFullPath(outputPath);

        if (input is FileStream fs &&
            string.Equals(full, fs.Name, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("Cannot overwrite the archive.");
        }

        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));

        using (var output = File.Create(full))
        {
            CopyEntry(e, output);
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        reader.Dispose();
    }
}
