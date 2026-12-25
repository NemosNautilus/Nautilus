using NAudio.Midi;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

// Rocksmith 2014 PC SNG layout references: 0x0L/rs-utils and sandiz/psarcjs.
// https://github.com/0x0L/rs-utils/blob/master/bin/psarc.py
// https://github.com/sandiz/psarcjs/blob/master/src/sngparser.ts
public static class RocksmithConverter2014
{
    private const int PPQN = 480;
    [DllImport(@"bin\zlib1.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern int uncompress([Out] byte[] dest, ref uint destLen, [In] byte[] source, uint sourceLen);

    public static byte[] DecodeSng(byte[] data)
    {
        if (data == null || data.Length < 84 || BitConverter.ToUInt32(data, 0) != 0x4a || BitConverter.ToUInt32(data, 4) != 3)
            throw new InvalidDataException("Unsupported PC SNG header.");
        byte[] counter = new byte[16], mask = new byte[16];
        Buffer.BlockCopy(data, 8, counter, 0, 16);
        byte[] payload = new byte[data.Length - 24 - 56];
        const string keyHex = "CB648DF3D12A16BF71701414E69619EC171CCA5D2A142E3E59DE7ADDA18A3A30";
        byte[] key = new byte[32];
        for (int i = 0; i < key.Length; i++) key[i] = Convert.ToByte(keyHex.Substring(i * 2, 2), 16);
        using (var aes = Aes.Create())
        {
            aes.Key = key; aes.Mode = CipherMode.ECB; aes.Padding = PaddingMode.None;
            using (var enc = aes.CreateEncryptor())
                for (int p = 0; p < payload.Length; p += 16)
                {
                    enc.TransformBlock(counter, 0, 16, mask, 0);
                    for (int j = 0; j < Math.Min(16, payload.Length - p); j++) payload[p + j] = (byte)(data[24 + p + j] ^ mask[j]);
                    for (int j = 15; j >= 0; j--) { counter[j] = unchecked((byte)(counter[j] + 1)); if (counter[j] != 0) break; }
                }
        }
        uint length = BitConverter.ToUInt32(payload, 0);
        if (length == 0 || length > 128 * 1024 * 1024) throw new InvalidDataException("Invalid SNG payload length.");
        byte[] packed = new byte[payload.Length - 4];
        Buffer.BlockCopy(payload, 4, packed, 0, packed.Length);
        byte[] result = new byte[(int)length]; uint actual = length;
        if (uncompress(result, ref actual, packed, (uint)packed.Length) != 0 || actual != length)
            throw new InvalidDataException("SNG decompression failed.");
        return result;
    }

    private sealed class Beat { public double Time; public int Index; }
    private sealed class Vocal { public double Time, End; public int Pitch; public string Lyric; public bool PhraseEnd; }
    private static bool Valid(double n) { return !double.IsNaN(n) && !double.IsInfinity(n); }
    private static int Count(BinaryReader r, int size)
    {
        uint n = r.ReadUInt32();
        if ((long)n * size > r.BaseStream.Length - r.BaseStream.Position) throw new InvalidDataException("Invalid SNG record count.");
        return checked((int)n);
    }
    private static void Skip(BinaryReader r, int size) { int n = Count(r, size); r.BaseStream.Position += (long)n * size; }
    private static List<Beat> ReadBeats(BinaryReader r)
    {
        int n = Count(r, 16); var beats = new List<Beat>(n);
        for (int i = 0; i < n; i++)
        {
            double time = r.ReadSingle(); r.ReadUInt16(); int index = r.ReadUInt16(); r.ReadUInt32(); r.ReadUInt32();
            if (Valid(time) && time >= 0 && (beats.Count == 0 || time > beats[beats.Count - 1].Time)) beats.Add(new Beat { Time = time, Index = index });
        }
        return beats;
    }
    private static List<Vocal> ReadVocals(byte[] data)
    {
        using (var r = new BinaryReader(new MemoryStream(data, false)))
        {
            ReadBeats(r); Skip(r, 44); Skip(r, 72); Skip(r, 2376);
            int n = Count(r, 60); var result = new List<Vocal>(n);
            for (int i = 0; i < n; i++)
            {
                double time = r.ReadSingle(); int pitch = r.ReadInt32(); double duration = r.ReadSingle();
                byte[] bytes = r.ReadBytes(48); int zero = Array.IndexOf(bytes, (byte)0); if (zero < 0) zero = bytes.Length;
                string text = Encoding.UTF8.GetString(bytes, 0, zero).Trim();
                if (!Valid(time) || !Valid(duration) || time < 0 || duration < 0) throw new InvalidDataException("Invalid vocal timestamp.");
                bool end = text.EndsWith("+", StringComparison.Ordinal);
                if (end) text = text.Substring(0, text.Length - 1).TrimEnd();
                if (text.Length == 0) continue;
                // Rock Band supports pitches 36..84. Unknown/unpitched notes become talkies.
                if (pitch < 1 || pitch > 127 || pitch == 254) { pitch = 60; text += "#"; }
                else { while (pitch < 36) pitch += 12; while (pitch > 84) pitch -= 12; }
                result.Add(new Vocal { Time = time, End = time + Math.Max(.001, duration), Pitch = pitch, Lyric = text, PhraseEnd = end });
            }
            return result.OrderBy(v => v.Time).ToList();
        }
    }
    private sealed class Point { public double Time; public long Tick; public int Micro; }
    private static int Tempo(double seconds) { return (int)Math.Max(1, Math.Min(0xffffff, Math.Round(seconds * 1000000))); }
    public static bool ConvertToMidi(RocksmithPsarc archive, string output)
    {
        try
        {
            var entry = archive.Files.FirstOrDefault(f => f.Path.EndsWith("_vocals.sng", StringComparison.OrdinalIgnoreCase) && f.Path.IndexOf("/generic/", StringComparison.OrdinalIgnoreCase) >= 0);
            if (entry == null) return false;
            var vocals = ReadVocals(DecodeSng(archive.ReadFile(entry.Path)));
            if (vocals.Count == 0) return false;
            var beats = new List<Beat>();
            foreach (string suffix in new[] { "_lead.sng", "_rhythm.sng", "_bass.sng" })
            {
                foreach (var item in archive.Files.Where(f => f.Path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && f.Path.IndexOf("/generic/", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    try { using (var r = new BinaryReader(new MemoryStream(DecodeSng(archive.ReadFile(item.Path)), false))) beats = ReadBeats(r); }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Rocksmith beat grid: " + ex.Message); }
                    if (beats.Count >= 2) break;
                }
                if (beats.Count >= 2) break;
            }
            var midi = new MidiEventCollection(1, PPQN);
            var conductor = new List<MidiEvent>();
            var vocal = Track("PART VOCALS"); var beat = Track("BEAT"); var events = Track("EVENTS");
            var map = new List<Point>();
            int initial = beats.Count >= 2 ? Tempo(beats[1].Time - beats[0].Time) : 500000;
            map.Add(new Point { Time = 0, Tick = 0, Micro = initial });
            if (beats.Count >= 2)
            {
                long tick = (long)Math.Round(beats[0].Time * 1000000 * PPQN / initial);
                for (int i = 0; i < beats.Count; i++, tick += PPQN)
                {
                    int micro = i + 1 < beats.Count ? Tempo(beats[i + 1].Time - beats[i].Time) : map[map.Count - 1].Micro;
                    var point = new Point { Time = beats[i].Time, Tick = tick, Micro = micro };
                    if (tick == 0) map[0] = point; else map.Add(point);
                    AddNote(beat, beats[i].Index == 0 ? 12 : 13, tick, tick + PPQN / 4);
                }
            }
            else
            {
                for (long i = 0; i <= (long)Math.Ceiling(vocals.Max(v => v.End) * 2); i++) AddNote(beat, i % 4 == 0 ? 12 : 13, i * PPQN, i * PPQN + PPQN / 4);
            }
            int previous = -1;
            foreach (var p in map) if (p.Micro != previous) { conductor.Add(new TempoEvent(p.Micro, p.Tick)); previous = p.Micro; }
            // Infer the initial meter from the first complete measure when possible.
            int numerator = 4;
            var down = beats.Select((b, i) => new { b, i }).Where(x => x.b.Index == 0).Take(2).ToArray();
            if (down.Length == 2 && down[1].i - down[0].i >= 1 && down[1].i - down[0].i <= 32) numerator = down[1].i - down[0].i;
            conductor.Add(new TimeSignatureEvent(0, numerator, 2, 24, 8));
            Func<double, long> at = seconds => { var p = map.Last(x => x.Time <= seconds); return p.Tick + (long)Math.Round((seconds - p.Time) * 1000000 * PPQN / p.Micro); };
            bool explicitPhrases = vocals.Any(v => v.PhraseEnd);
            int first = 0;
            int phraseCharacters = 0;
            for (int i = 0; i < vocals.Count; i++)
            {
                var v = vocals[i]; long start = at(v.Time), end = at(v.End);
                AddNote(vocal, v.Pitch, start, end);
                vocal.Add(new TextEvent(v.Lyric, MetaEventType.Lyric, start));
                bool last = i == vocals.Count - 1;
                phraseCharacters += v.Lyric.Length + 1;

                double phraseDuration =
                    v.End - vocals[first].Time;

                var lyric = v.Lyric.TrimEnd('#', '^', '$', '%');

                bool wordBoundary =
                    !lyric.EndsWith("-", StringComparison.Ordinal) &&
                    !lyric.EndsWith("=", StringComparison.Ordinal);

                bool phraseTooLong =
                    phraseCharacters >= 55 ||
                    phraseDuration >= 8.0;

                bool splitPhrase =
                    wordBoundary && phraseTooLong;
                if (last ||
                v.PhraseEnd ||
                splitPhrase ||
                (!explicitPhrases &&
                 vocals[i + 1].Time - v.End > .65))
                {
                    double phraseEnd = vocals.Skip(first).Take(i - first + 1).Max(x => x.End);
                    AddNote(vocal, 105, at(vocals[first].Time), at(phraseEnd)); first = i + 1; phraseCharacters = 0;
                }
            }
            events.Add(new TextEvent("[music_start]", MetaEventType.TextEvent, 0));
            long final = Math.Max(at(vocals.Max(v => v.End)), beat.Max(x => x.AbsoluteTime));
            events.Add(new TextEvent("[end]", MetaEventType.TextEvent, final));
            Finish(midi, conductor); Finish(midi, vocal); Finish(midi, beat); Finish(midi, events);
            MidiFile.Export(output, midi);
            System.Diagnostics.Debug.WriteLine("Rocksmith MIDI: " + vocals.Count + " vocals, " + beats.Count + " source beats.");
            return true;
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Rocksmith MIDI: " + ex); return false; }
    }
    private static List<MidiEvent> Track(string name) { return new List<MidiEvent> { new TextEvent(name, MetaEventType.SequenceTrackName, 0) }; }
    private static void AddNote(List<MidiEvent> track, int pitch, long start, long end)
    {
        var note = new NoteOnEvent(start, 1, pitch, 100, checked((int)Math.Max(1, end - start))); track.Add(note); track.Add(note.OffEvent);
    }
    private static void Finish(MidiEventCollection midi, List<MidiEvent> track)
    {
        var sorted = track.OrderBy(e => e.AbsoluteTime).ThenBy(e => e is NoteEvent && !(e is NoteOnEvent) ? 0 : 1).ToList();
        sorted.Add(new MetaEvent(MetaEventType.EndTrack, 0, sorted.Last().AbsoluteTime)); midi.AddTrack(sorted);
    }
}
