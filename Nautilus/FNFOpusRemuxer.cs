using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public static class FortniteOpusRemuxer
{
    public sealed class Result
    {
        public int Channels { get; internal set; }
        public int PreSkip { get; internal set; }
        public int PacketCount { get; internal set; }
        public long PcmSamples { get; internal set; }
        public double DurationSeconds { get { return PcmSamples / 48000.0; } }
    }

    private sealed class Box
    {
        public string Type;
        public long Data, End;
    }
    private sealed class ChunkRun
    {
        public int First, Count;
    }
    private sealed class Sample
    {
        public long Offset;
        public int Size, Samples;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
    private static byte[] Read(Stream s, int count)
    {
        var b = new byte[count];
        int pos = 0;
        while (pos < count)
        {
            int n = s.Read(b, pos, count - pos);
            if (n == 0) throw new EndOfStreamException();
            pos += n;
        }
        return b;
    }
    private static uint U32(Stream s)
    {
        var b = Read(s, 4);
        return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
    }
    private static ulong U64(Stream s) { return ((ulong)U32(s) << 32) | U32(s); }
    private static int Count(Stream s, Box b, int stride)
    {
        int count = checked((int)U32(s));
        Require(count <= 10000000 && (long)count * stride <= b.End - s.Position,
            "Invalid MP4 table size.");
        return count;
    }
    private static List<Box> Boxes(Stream s, long start, long end)
    {
        var list = new List<Box>();
        while (start < end)
        {
            Require(end - start >= 8, "Truncated MP4 box.");
            s.Position = start;
            long length = U32(s);
            string type = Encoding.ASCII.GetString(Read(s, 4));
            if (length == 1) length = checked((long)U64(s));
            else if (length == 0) length = end - start;
            long data = s.Position;
            Require(length >= data - start && length <= end - start, "Invalid MP4 box size.");
            list.Add(new Box { Type = type, Data = data, End = start + length });
            start += length;
        }
        return list;
    }
    private static Box Find(List<Box> boxes, string name, bool required = true)
    {
        Box result = boxes.Find(b => b.Type == name);
        Require(!required || result != null, "Missing MP4 box: " + name);
        return result;
    }
    private static List<Box> Children(Stream s, Box b) { return Boxes(s, b.Data, b.End); }
    private static void At(Stream s, Box b, long offset, int bytes)
    {
        Require(offset >= 0 && offset <= b.End - b.Data && bytes <= b.End - b.Data - offset,
            "Truncated " + b.Type + " box.");
        s.Position = b.Data + offset;
    }
    private static int Version(Stream s, Box b)
    {
        At(s, b, 0, 1);
        int version = s.ReadByte();
        Require(version == 0 || version == 1, "Unsupported " + b.Type + " version.");
        return version;
    }
    private static uint TimeScale(Stream s, Box b)
    {
        int version = Version(s, b);
        At(s, b, version == 0 ? 12 : 20, 4);
        uint scale = U32(s);
        Require(scale != 0, "Invalid MP4 timescale.");
        return scale;
    }
    private static long ToSamples(long time, uint scale)
    {
        return checked((long)Math.Round(time * 48000.0 / scale, MidpointRounding.AwayFromZero));
    }
    private static int PacketSamples(byte toc, int secondByte)
    {
        int config = toc >> 3;
        int frameSamples;
        if (config >= 16) frameSamples = 120 << (config & 3);
        else if (config >= 12) frameSamples = 480 << (config & 1);
        else frameSamples = (config & 3) == 3 ? 2880 : 480 << (config & 3);
        int code = toc & 3;
        int frames = code == 0 ? 1 : code == 3 ? (secondByte & 63) : 2;
        Require(code != 3 || secondByte >= 0, "Truncated Opus packet.");
        int total = frames * frameSamples;
        Require(total > 0 && total <= 5760, "Invalid Opus packet duration.");
        return total;
    }

    // The output path must not exist. Never modifies the input M4A.
    public static Result Convert(string inputPath, string outputPath)
    {
        using (var input = File.OpenRead(inputPath))
        using (var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write))
        {
            try { return Convert(input, output); }
            catch
            {
                output.Dispose();
                try { File.Delete(outputPath); } catch { }
                throw;
            }
        }
    }

    // Caller owns both streams. Output must be empty; input must be seekable.
    public static Result Convert(Stream input, Stream output)
    {
        if (input == null || output == null || !input.CanRead || !input.CanSeek || !output.CanWrite || ReferenceEquals(input, output))
            throw new ArgumentException("Need distinct seekable input and writable output streams.");
        if (output.CanSeek && (output.Position != 0 || output.Length != 0))
            throw new ArgumentException("Output must be empty.");
        var root = Boxes(input, 0, input.Length);
        Require(Find(root, "moof", false) == null, "Fragmented MP4 is not supported.");
        var mdats = root.FindAll(b => b.Type == "mdat");
        Require(mdats.Count != 0, "No MP4 media data.");
        var movie = Children(input, Find(root, "moov"));
        Box track = null, table = null, mediaHeader = null, description = null;
        int descIndex = 0;
        foreach (var t in movie.FindAll(b => b.Type == "trak"))
        {
            var media = Children(input, Find(Children(input, t), "mdia"));
            var handler = Find(media, "hdlr");
            At(input, handler, 8, 4);
            if (Encoding.ASCII.GetString(Read(input, 4)) != "soun") continue;
            var stbl = Find(Children(input, Find(media, "minf")), "stbl");
            var entries = Children(input, stbl);
            var stsd = Find(entries, "stsd");
            At(input, stsd, 4, 4);
            uint entryCount = U32(input);
            var descriptions = Boxes(input, stsd.Data + 8, stsd.End);
            Require(entryCount == descriptions.Count, "Invalid stsd count.");
            for (int i = 0; i < descriptions.Count; i++)
            {
                if (descriptions[i].Type != "Opus") continue;
                Require(track == null, "Multiple Opus tracks/descriptions are not supported.");
                track = t; table = stbl; mediaHeader = Find(media, "mdhd");
                description = descriptions[i]; descIndex = i + 1;
            }
        }
        Require(track != null, "No Opus audio track.");
        At(input, description, 8, 2);
        Require(input.ReadByte() == 0 && input.ReadByte() == 0, "Unsupported audio sample entry version.");
        var dops = Find(Boxes(input, description.Data + 28, description.End), "dOps");
        At(input, dops, 0, 11);
        byte[] config = Read(input, checked((int)(dops.End - dops.Data)));
        int channels = config[1], preSkip = (config[2] << 8) | config[3];
        int family = config[10];
        Require(config[0] == 0 && channels > 0 && (family == 0 || family == 1 || family == 255), "Unsupported Opus configuration.");
        Require(config.Length == (family == 0 ? 11 : 13 + channels), "Invalid dOps size.");
        if (family == 0) Require(channels <= 2, "Invalid mono/stereo mapping.");
        else
        {
            int streams = config[11], coupled = config[12];
            Require(streams > 0 && coupled <= streams && streams + coupled <= 255, "Invalid Opus stream mapping.");
            for (int i = 0; i < channels; i++)
                Require(config[13 + i] == 255 || config[13 + i] < streams + coupled, "Invalid Opus channel map.");
        }
        byte[] head = new byte[8 + config.Length];
        Encoding.ASCII.GetBytes("OpusHead").CopyTo(head, 0);
        Array.Copy(config, 0, head, 8, config.Length);
        head[8] = 1; // Ogg Opus header version, not dOps version.
        Array.Reverse(head, 10, 2); // pre-skip
        Array.Reverse(head, 12, 4); // original input rate
        Array.Reverse(head, 16, 2); // signed gain

        var tables = Children(input, table);
        Require(Find(tables, "ctts", false) == null, "Composition offsets are not supported.");
        var stsz = Find(tables, "stsz");
        At(input, stsz, 4, 8);
        int fixedSize = checked((int)U32(input));
        int sampleCount = Count(input, stsz, fixedSize == 0 ? 4 : 0);
        Require(sampleCount > 0, "No audio samples.");
        var samples = new Sample[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            int size = fixedSize == 0 ? checked((int)U32(input)) : fixedSize;
            Require(size > 0 && size <= 65024, "Unsupported Opus packet size.");
            samples[i] = new Sample { Size = size };
        }
        var offsetsBox = Find(tables, "co64", false) ?? Find(tables, "stco");
        bool wide = offsetsBox.Type == "co64";
        At(input, offsetsBox, 4, 4);
        int chunkCount = Count(input, offsetsBox, wide ? 8 : 4);
        Require(chunkCount > 0, "No MP4 chunks.");
        var offsets = new long[chunkCount];
        for (int i = 0; i < chunkCount; i++) offsets[i] = wide ? checked((long)U64(input)) : U32(input);
        var stsc = Find(tables, "stsc");
        At(input, stsc, 4, 4);
        int runCount = Count(input, stsc, 12);
        Require(runCount > 0, "No sample-to-chunk mappings.");
        var runs = new ChunkRun[runCount];
        for (int i = 0; i < runCount; i++)
        {
            int first = checked((int)U32(input)), count = checked((int)U32(input));
            uint index = U32(input);
            Require(first > 0 && first <= chunkCount && count > 0 && index == descIndex &&
                (i == 0 ? first == 1 : first > runs[i - 1].First), "Invalid or unsupported stsc mapping.");
            runs[i] = new ChunkRun { First = first, Count = count };
        }
        int si = 0, ri = 0;
        for (int chunk = 1; chunk <= chunkCount; chunk++)
        {
            if (ri + 1 < runs.Length && chunk == runs[ri + 1].First) ri++;
            long offset = offsets[chunk - 1];
            for (int j = 0; j < runs[ri].Count; j++)
            {
                Require(si < samples.Length, "Too many samples in stsc.");
                var sample = samples[si++];
                Require(offset >= 0 && mdats.Exists(b => offset >= b.Data && offset <= b.End - sample.Size),
                    "Sample lies outside media data.");
                sample.Offset = offset;
                offset += sample.Size;
            }
        }
        Require(si == samples.Length, "Missing samples in stsc.");
        uint mediaScale = TimeScale(input, mediaHeader);
        var stts = Find(tables, "stts");
        At(input, stts, 4, 4);
        int timingRuns = Count(input, stts, 8);
        long timingTotal = 0, timingCount = 0;
        for (int i = 0; i < timingRuns; i++)
        {
            uint count = U32(input), delta = U32(input);
            timingCount = checked(timingCount + count);
            timingTotal = checked(timingTotal + (long)count * delta);
        }
        Require(timingCount == samples.Length, "Invalid stts sample count.");
        long decodedTotal = 0;
        foreach (var sample in samples)
        {
            input.Position = sample.Offset;
            byte toc = (byte)input.ReadByte();
            sample.Samples = PacketSamples(toc, sample.Size >= 2 ? input.ReadByte() : -1);
            decodedTotal = checked(decodedTotal + sample.Samples);
        }

        // The MP4 edit defines presentation length. The supplied FNF sample has
        // media_time=0, but dOps still requires 312 samples of pre-skip.
        // Standard Opus MP4 may instead have media_time equal to pre-skip.
        long finalGranule = ToSamples(timingTotal, mediaScale);
        var edts = Find(Children(input, track), "edts", false);
        var elst = edts == null ? null : Find(Children(input, edts), "elst", false);
        if (elst != null)
        {
            int v = Version(input, elst);
            At(input, elst, 4, 4);
            Require(Count(input, elst, v == 0 ? 12 : 20) == 1, "Complex edit lists are not supported.");
            long length = v == 0 ? U32(input) : checked((long)U64(input));
            long mediaTime = v == 0 ? unchecked((int)U32(input)) : unchecked((long)U64(input));
            uint rate = U32(input);
            Require(mediaTime >= 0 && rate == 0x00010000 &&
                (mediaTime == 0 || ToSamples(mediaTime, mediaScale) == preSkip), "Unsupported Opus edit offset or rate.");
            uint movieScale = TimeScale(input, Find(movie, "mvhd"));
            finalGranule = checked(preSkip + ToSamples(length, movieScale));
        }
        // No guessing when metadata implies trimming more than the last packet.
        Require(finalGranule >= preSkip && finalGranule <= decodedTotal &&
            finalGranule >= decodedTotal - samples[samples.Length - 1].Samples,
            "MP4 duration is inconsistent with Opus packets; unsupported trimming.");

        var writer = new OggWriter(output);
        writer.Page(new[] { head }, 0, 2);
        byte[] vendor = Encoding.UTF8.GetBytes("FortniteOpusRemuxer");
        byte[] tags;
        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            bw.Write(Encoding.ASCII.GetBytes("OpusTags"));
            bw.Write(vendor.Length); bw.Write(vendor); bw.Write(0);
            tags = ms.ToArray();
        }
        writer.Page(new[] { tags }, 0, 0);
        var packets = new List<byte[]>();
        int laces = 0;
        long granule = 0, pageStart = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            var sample = samples[i];
            int segments = sample.Size / 255 + 1;
            if (packets.Count > 0 && (laces + segments > 255 || granule - pageStart >= 48000))
            {
                writer.Page(packets, granule, 0);
                packets.Clear(); laces = 0; pageStart = granule;
            }
            input.Position = sample.Offset;
            packets.Add(Read(input, sample.Size));
            laces += segments;
            granule += sample.Samples;
        }
        writer.Page(packets, finalGranule, 4);
        output.Flush();
        return new Result { Channels = channels, PreSkip = preSkip, PacketCount = sampleCount, PcmSamples = finalGranule - preSkip };
    }

    private sealed class OggWriter
    {
        private readonly Stream output;
        private readonly uint serial = BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0);
        private uint sequence;
        private static readonly uint[] CrcTable = MakeCrcTable();
        public OggWriter(Stream output) { this.output = output; }
        private static uint[] MakeCrcTable()
        {
            var table = new uint[256];
            for (int i = 0; i < table.Length; i++)
            {
                uint r = (uint)i << 24;
                for (int j = 0; j < 8; j++) r = (r << 1) ^ ((r & 0x80000000U) != 0 ? 0x04C11DB7U : 0U);
                table[i] = r;
            }
            return table;
        }
        public void Page(IList<byte[]> packets, long granule, byte flags)
        {
            int segments = 0;
            foreach (var p in packets) segments += p.Length / 255 + 1;
            Require(segments > 0 && segments <= 255, "Invalid Ogg segment count.");
            byte[] page;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("OggS"));
                bw.Write((byte)0); bw.Write(flags); bw.Write(granule);
                bw.Write(serial); bw.Write(sequence++); bw.Write(0U); bw.Write((byte)segments);
                foreach (var p in packets)
                {
                    int left = p.Length;
                    while (left >= 255) { bw.Write((byte)255); left -= 255; }
                    bw.Write((byte)left);
                }
                foreach (var p in packets) bw.Write(p);
                page = ms.ToArray();
            }
            uint crc = 0;
            foreach (byte b in page) crc = (crc << 8) ^ CrcTable[((crc >> 24) ^ b) & 255];
            for (int i = 0; i < 4; i++) page[22 + i] = (byte)(crc >> (8 * i));
            output.Write(page, 0, page.Length);
        }
    }
}
