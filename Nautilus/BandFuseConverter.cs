// BandFuse binary layouts based on BFForever by PikminGuts92.
// Karaoke and pro instrument converter for NAudio 2.1 / .NET Framework 4.8.1.
using NAudio.Midi;
using Nautilus;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public static class BandFuseConverter
{
    private const int PPQN = 960;
    private const ulong English = 0x4B1B8838F44C207CUL;
    private const ulong Vox = 0x825DFF6FA091D7EAUL;
    private const ulong PushPhrase = 0x321A3F54B83E40D4UL;
    private const ulong Tempo = 0x7D6881FB6B3C15FAUL;
    private const ulong Signature = 0x57F2D0B2CAEC4386UL;
    private const ulong Measure = 0xBE9958E11529B431UL;
    private const ulong Event = 0x403FDEED443013F9UL;

    private const ulong SongObject = 0x5A63338CEF8E9771UL;

    public sealed class BandFuseSong
    {
        public string RifPath { get; internal set; }
        public string DirectoryPath { get; internal set; }
        public ulong SongKey { get; internal set; }
        public string Title { get; internal set; }
        public string Artist { get; internal set; }
        public string Album { get; internal set; }
        public string Description { get; internal set; }
        public int Year { get; internal set; }
        public int LengthMs { get; internal set; }
        public float GuitarIntensity { get; internal set; }
        public float BassIntensity { get; internal set; }
        public float VoxIntensity { get; internal set; }
        public string[] Genres { get; internal set; }
        public string[] Labels { get; internal set; }
        public string[] MetadataTags { get; internal set; }
        public double AudioStartMs { get; internal set; }
        public double? AudioEndMs { get; internal set; }
        public string AlbumArtPath { get; internal set; }
        public string VideoPath { get; internal set; }
        public string PreviewPath { get; internal set; }
        public string BackingAudioPath { get; internal set; }
        public string BassAudioPath { get; internal set; }
        public string DrumsAudioPath { get; internal set; }
        public string LeadGuitarAudioPath { get; internal set; }
        public string RhythmGuitarAudioPath { get; internal set; }
        public string VoxAudioPath { get; internal set; }
        public bool HasVocals { get; internal set; }
        public Dictionary<string, string> AssetKeys { get; internal set; }
    }

    // Accept the extraction directory, Root, or the songs directory.
    // Return every physical song, including alternate versions; never silently deduplicate.
    public static List<BandFuseSong> FindSongs(string extractedFolder)
    {
        if (!Directory.Exists(extractedFolder))
            throw new DirectoryNotFoundException(extractedFolder);
        string root = Path.GetFullPath(extractedFolder);
        string folder = new[] { Path.Combine(root, "Root", "songs"),
            Path.Combine(root, "songs"), root }
            .FirstOrDefault(x => Directory.Exists(x) &&
                string.Equals(new DirectoryInfo(x).Name, "songs", StringComparison.OrdinalIgnoreCase));
        if (folder == null) return new List<BandFuseSong>();
        var result = new List<BandFuseSong>();
        foreach (string artist in Directory.EnumerateDirectories(folder).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            foreach (string song in Directory.EnumerateDirectories(artist).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                string rif = Path.Combine(song, "fused.rif");
                if (File.Exists(rif)) result.Add(ReadSongMetadata(rif));
            }
        return result;
    }

    public static BandFuseSong ReadSongMetadata(string rifFile)
    {
        string full = Path.GetFullPath(rifFile);
        return ReadSongMetadata(new Riff(full), full);
    }

    private static BandFuseSong ReadSongMetadata(Riff r, string rifFile)
    {
        var c = r.Chunks.SingleOrDefault(x => !x.Strings && x.Type == SongObject);
        if (c == null || c.End - c.Data < 184)
            throw new InvalidDataException("Missing or truncated BandFuse Song object: " + rifFile);
        int p = c.Data;
        string dir = Path.GetDirectoryName(rifFile);
        Func<int, string> str = offset => r.Lookup(r.U64(p + offset));
        Func<string, string> asset = relative =>
        {
            string path = Path.Combine(dir, relative);
            return File.Exists(path) ? path : null;
        };
        var song = new BandFuseSong
        {
            RifPath = rifFile,
            DirectoryPath = dir,
            SongKey = c.Path,
            Title = str(0),
            Artist = str(8),
            Description = str(16),
            Album = str(24),
            Year = checked((int)r.U32(p + 56)),
            GuitarIntensity = r.F32(p + 60),
            BassIntensity = r.F32(p + 64),
            VoxIntensity = r.F32(p + 68),
            LengthMs = checked((int)Math.Round(r.F32(p + 96))),
            Genres = ReadTags(r, c, 80),
            Labels = ReadTags(r, c, 88),
            MetadataTags = ReadTags(r, c, 72),
            HasVocals = r.Find(Vox, ".vox.vox") != null,
            AssetKeys = new Dictionary<string, string>
            {
                { "AlbumArt", str(32) }, { "Preview", str(104) }, { "Video", str(112) },
                { "Backing", str(136) }, { "Bass", str(144) }, { "Drums", str(152) },
                { "LeadGuitar", str(160) }, { "RhythmGuitar", str(168) }, { "Vocals", str(176) }
            },
            // Logical HKeys are not disk filenames. Resolve conventional Xbox assets
            // relative to this exact song directory, and return null if absent.
            AlbumArtPath = asset("album.xpr"),
            VideoPath = asset(Path.Combine("musicvideo", "video.bk2")),
            PreviewPath = asset(Path.Combine("preview", "audio.clt")),
            BackingAudioPath = asset(Path.Combine("gamestems", "back", "audio.clt")),
            BassAudioPath = asset(Path.Combine("gamestems", "bass", "audio.clt")),
            DrumsAudioPath = asset(Path.Combine("gamestems", "drums", "audio.clt")),
            LeadGuitarAudioPath = asset(Path.Combine("gamestems", "gtr1", "audio.clt")),
            RhythmGuitarAudioPath = asset(Path.Combine("gamestems", "gtr2", "audio.clt")),
            VoxAudioPath = asset(Path.Combine("gamestems", "vox", "audio.clt"))
        };
        song.AudioStartMs = ReadAudioStart(r);
        foreach (int a in r.Records(r.Find(Event, ".master.event"), 24))
            if (r.Lookup(r.U64(a + 8)) == "AudioEnd") { song.AudioEndMs = r.F32(a); break; }
        return song;
    }

    private static string[] ReadTags(Riff r, Chunk c, int offset)
    {
        int p = c.Data + offset;
        int count = checked((int)r.U32(p));
        if (count == 0) return new string[0];
        int start = checked(p + 4 + (int)r.U32(p + 4));
        if (start < c.Data || start > c.End || count > (c.End - start) / 8)
            throw new InvalidDataException("Invalid BandFuse metadata tag list.");
        return Enumerable.Range(0, count).Select(i => r.Lookup(r.U64(start + i * 8)))
            .Where(x => !string.IsNullOrEmpty(x)).ToArray();
    }

    private static double ReadAudioStart(Riff r)
    {
        foreach (int p in r.Records(r.Find(Event, ".master.event"), 24))
            if (r.Lookup(r.U64(p + 8)) == "AudioStart") return r.F32(p);
        return 0;
    }

    // Positive chartOffsetMs shifts the chart earlier relative to audio.
    // Null uses the song AudioStart. Explicit zero preserves the original timeline.
    public static bool ConvertBandFuseMidi(string inputRif, string outputMidi,
        double? chartOffsetMs = null)
    {
        try
        {
            var r = new Riff(inputRif);
            ConvertCore(r, outputMidi, chartOffsetMs ?? 0);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("BandFuse conversion: " + ex);
            return false;
        }
    }

    private sealed class Chunk
    {
        public ulong Path, Type;
        public int Data, End;
        public bool Strings;
    }

    private sealed class Riff
    {
        private readonly byte[] bytes;
        private readonly bool big;
        public readonly List<Chunk> Chunks = new List<Chunk>();
        public readonly Dictionary<ulong, string> Text = new Dictionary<ulong, string>();

        public Riff(string path)
        {
            bytes = File.ReadAllBytes(path);
            string magic = Tag(0);
            if (magic != "FFIR" && magic != "RIFF") throw new InvalidDataException("Not a BandFuse RIFF file.");
            big = magic == "FFIR";
            if (Tag(8) != (big ? "XDNI" : "INDX")) throw new InvalidDataException("Missing index.");
            int indexEnd = checked(16 + (int)U32(12));
            int count = checked((int)U32(16));
            if (indexEnd > bytes.Length || indexEnd < 24 || count > (indexEnd - 24) / 16)
                throw new InvalidDataException("Invalid index size.");
            for (int i = 0; i < count; i++)
            {
                int p = checked((int)U32(24 + 16 * i + 8));
                string tag = Tag(p);
                bool strings = tag == (big ? "lbTS" : "STbl");
                if (!strings && tag != (big ? "JBOZ" : "ZOBJ")) continue;
                int end = checked(p + 8 + (int)U32(p + 4));
                if (end > bytes.Length || end < p + 40) throw new InvalidDataException("Invalid chunk size.");
                Chunks.Add(new Chunk { Path = U64(p + 8), Type = U64(p + 24), Data = p + 40, End = end, Strings = strings });
            }
            foreach (var c in Chunks.Where(c => c.Strings && c.Type == English))
            {
                if (c.End - c.Data < 16) throw new InvalidDataException("Invalid string table.");
                int countStrings = checked((int)U32(c.Data));
                int entries = c.Data + 16;
                if (countStrings > (c.End - entries) / 16) throw new InvalidDataException("Invalid string count.");
                int blob = entries + countStrings * 16;
                for (int i = 0; i < countStrings; i++)
                {
                    int p = entries + i * 16;
                    int start = checked(blob + (int)U32(p + 8));
                    if (start < blob || start >= c.End) throw new InvalidDataException("Invalid string offset.");
                    int end = start;
                    while (end < c.End && bytes[end] != 0) end++;
                    if (end == c.End) throw new InvalidDataException("Unterminated string.");
                    Text[U64(p)] = Encoding.UTF8.GetString(bytes, start, end - start);
                }
            }
        }

        private string Tag(int p) { return Encoding.ASCII.GetString(bytes, p, 4); }
        public byte ByteAt(int p) { return bytes[p]; }
        public uint U32(int p)
        {
            if (big) return ((uint)bytes[p] << 24) | ((uint)bytes[p + 1] << 16) | ((uint)bytes[p + 2] << 8) | bytes[p + 3];
            return bytes[p] | ((uint)bytes[p + 1] << 8) | ((uint)bytes[p + 2] << 16) | ((uint)bytes[p + 3] << 24);
        }
        public ulong U64(int p) { return big ? ((ulong)U32(p) << 32) | U32(p + 4) : ((ulong)U32(p + 4) << 32) | U32(p); }
        public float F32(int p) { return BitConverter.ToSingle(BitConverter.GetBytes(U32(p)), 0); }
        public string Lookup(ulong key)
        {
            if (key == 0) return "";
            string value;
            return Text.TryGetValue(key, out value) ? value : null;
        }
        public Chunk Find(ulong type, string suffix)
        {
            var candidates = Chunks.Where(c => !c.Strings && c.Type == type).ToList();
            var match = candidates.Where(c => (Lookup(c.Path) ?? "").EndsWith(suffix, StringComparison.OrdinalIgnoreCase)).ToList();
            if (match.Count == 1) return match[0];
            if (match.Count == 0 && candidates.Count == 1) return candidates[0];
            if (match.Count > 1 || candidates.Count > 1) throw new InvalidDataException("Ambiguous BandFuse object: " + suffix);
            return null;
        }
        public IEnumerable<int> Records(Chunk c, int size)
        {
            if (c == null) yield break;
            if (c.End - c.Data < 16 || U32(c.Data + 4) != size) throw new InvalidDataException("Unexpected record size.");
            int count = checked((int)U32(c.Data + 8));
            int start = c.Data + 16;
            if (count > (c.End - start) / size) throw new InvalidDataException("Truncated records.");
            for (int i = 0; i < count; i++) yield return start + i * size;
        }
    }

    private sealed class TempoPoint
    {
        public double Ms, Tick;
        public int Micro;
    }
    private sealed class VocalNote
    {
        public double Start, End;
        public int Pitch, Type;
        public string Lyric;
    }

    private static void ConvertCore(Riff r, string output, double offset)
    {
        if (double.IsNaN(offset) || double.IsInfinity(offset)) throw new ArgumentException("Invalid offset.");
        var vox = r.Find(Vox, ".vox.vox");
        var tempo = r.Find(Tempo, ".master.tempo");
        if (vox == null || tempo == null) throw new InvalidDataException("Missing vocal or tempo object.");
        var midi = new MidiEventCollection(1, PPQN);
        var conductor = new List<MidiEvent>();
        var vocal = new List<MidiEvent> { new TextEvent("PART VOCALS", MetaEventType.SequenceTrackName, 0) };
        var beat = new List<MidiEvent> { new TextEvent("BEAT", MetaEventType.SequenceTrackName, 0) };
        var events = new List<MidiEvent> { new TextEvent("EVENTS", MetaEventType.SequenceTrackName, 0) };

        var changes = new SortedDictionary<double, int> { { 0, 500000 } };
        foreach (int p in r.Records(tempo, 12))
        {
            double ms = r.F32(p) - offset, bpm = r.F32(p + 8);
            if (!(bpm > 0) || double.IsInfinity(bpm) || double.IsNaN(ms) || double.IsInfinity(ms)) throw new InvalidDataException("Invalid tempo.");
            int micro = checked((int)Math.Round(60000000.0 / bpm));
            if (micro < 1 || micro > 0xFFFFFF) throw new InvalidDataException("Tempo out of MIDI range.");
            changes[Math.Max(0, ms)] = micro;
        }
        var map = new List<TempoPoint>();
        foreach (var change in changes)
        {
            var prev = map.LastOrDefault();
            double tick = prev == null ? 0 : prev.Tick + (change.Key - prev.Ms) * 1000.0 * PPQN / prev.Micro;
            var point = new TempoPoint { Ms = change.Key, Tick = tick, Micro = change.Value };
            map.Add(point);
            conductor.Add(new NAudio.Midi.TempoEvent(point.Micro, (long)Math.Round(point.Tick)));
        }
        Func<double, long> tickAt = ms =>
        {
            ms = Math.Max(0, ms - offset);
            var point = map.Last(x => x.Ms <= ms);
            return (long)Math.Round(point.Tick + (ms - point.Ms) * 1000.0 * PPQN / point.Micro);
        };

        int prevNumerator = 0, prevDenominator = 0;
        foreach (int p in r.Records(r.Find(Signature, ".master.timesignature"), 16).OrderBy(p => r.F32(p)))
        {
            int numerator = checked((int)r.U32(p + 8)), denominator = checked((int)r.U32(p + 12));
            if (numerator < 1 || numerator > 255 || denominator < 1 || (denominator & (denominator - 1)) != 0) continue;
            if (numerator == prevNumerator && denominator == prevDenominator) continue;
            int power = 0;
            for (int d = denominator; d > 1; d >>= 1) power++;
            conductor.Add(new TimeSignatureEvent(tickAt(r.F32(p)), numerator, power, 24, 8));
            prevNumerator = numerator; prevDenominator = denominator;
        }
        if (!conductor.OfType<TimeSignatureEvent>().Any(x => x.AbsoluteTime == 0))
            conductor.Add(new TimeSignatureEvent(0, 4, 2, 24, 8));

        var notes = new List<VocalNote>();
        foreach (int p in r.Records(vox, 32))
        {
            double start = r.F32(p), end = r.F32(p + 4);
            int pitch = (int)((r.U32(p + 8) >> 8) & 0xFF), type = checked((int)r.U32(p + 24));
            string lyric = r.Lookup(r.U64(p + 16));
            if (lyric == null) throw new InvalidDataException("Missing vocal lyric string.");
            if (end < start || double.IsNaN(start) || double.IsNaN(end) || double.IsInfinity(start) || double.IsInfinity(end)) throw new InvalidDataException("Invalid vocal timing.");
            if (end <= offset) continue;
            if (type == 2) { pitch = pitch >= 36 && pitch <= 84 ? pitch : 60; if (!lyric.EndsWith("#")) lyric += "#"; }
            else if (pitch < 36 || pitch > 84) throw new InvalidDataException("Vocal pitch outside supported Rock Band range: " + pitch);
            // Type 3 indicates an extended note; explicit '+' events already carry the continuation.
            notes.Add(new VocalNote { Start = start, End = end, Pitch = pitch, Type = type, Lyric = lyric });
        }
        notes = notes.OrderBy(n => n.Start).ToList();

        if (notes.Count == 0)
            throw new InvalidDataException("No playable vocals.");

        // Construct vocal phrases and capitalize the first lyric
        var boundaries = r.Records(
                r.Find(PushPhrase, ".vox.voxpushphrase"), 8)
            .Select(p => (double)r.F32(p))
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        int first = 0;

        foreach (double boundary in boundaries.Concat(
            new[] { double.PositiveInfinity }))
        {
            int next = first;

            while (next < notes.Count && notes[next].Start <= boundary)
                next++;

            if (next == first)
                continue;

            var phraseNotes = notes.Skip(first)
                .Take(next - first)
                .ToList();

            // Capitalize the first actual lyric of the phrase
            foreach (var note in phraseNotes)
            {
                if (string.IsNullOrWhiteSpace(note.Lyric))
                    continue;

                int index = 0;

                while (index < note.Lyric.Length &&
                       !char.IsLetter(note.Lyric[index]))
                    index++;

                if (index == note.Lyric.Length)
                    continue;

                note.Lyric = note.Lyric.Substring(0, index) +
                    char.ToUpperInvariant(note.Lyric[index]) +
                    note.Lyric.Substring(index + 1);

                break;
            }

            double end = phraseNotes.Max(n => n.End);

            AddNote(vocal, 105,
                tickAt(notes[first].Start), tickAt(end));

            first = next;
        }

        // Export vocal pitches and capitalized lyrics
        foreach (var n in notes)
        {
            long start = tickAt(n.Start);
            long end = tickAt(n.End);

            AddNote(vocal, n.Pitch, start, end);

            if (!string.IsNullOrEmpty(n.Lyric))
            {
                vocal.Add(new TextEvent(
                    n.Lyric, MetaEventType.Lyric, start));
            }
        }
        foreach (int p in r.Records(r.Find(Measure, ".master.measure"), 12))
        {
            if (r.F32(p) < offset) continue;
            long start = tickAt(r.F32(p));
            AddNote(beat, r.F32(p + 8) == 2f ? 12 : 13, start, start + PPQN / 4);
        }
        foreach (int p in r.Records(r.Find(Event, ".master.event"), 24))
        {
            string name = r.Lookup(r.U64(p + 8));
            string text = name == "AudioStart" ? "[music_start]" : name == "AudioEnd" ? "[music_end]" : name == "SongEnd" ? "[end]" : null;
            if (text != null) events.Add(new TextEvent(text, MetaEventType.TextEvent, tickAt(r.F32(p))));
        }
        Finish(midi, conductor); Finish(midi, vocal); Finish(midi, beat); Finish(midi, events);
        MidiFile.Export(output, midi);
    }

    private static void AddNote(List<MidiEvent> track, int pitch, long start, long end)
    {
        int length = checked((int)Math.Max(1, end - start));
        var note = new NoteOnEvent(start, 1, pitch, 100, length);
        track.Add(note);
        track.Add(note.OffEvent);
    }
    private static void Finish(MidiEventCollection midi, List<MidiEvent> track)
    {
        var sorted = track.OrderBy(e => e.AbsoluteTime).ThenBy(e => e is NoteEvent && !(e is NoteOnEvent) ? 0 : 1).ToList();
        sorted.Add(new MetaEvent(MetaEventType.EndTrack, 0, sorted.LastOrDefault()?.AbsoluteTime ?? 0));
        midi.AddTrack(sorted);
    }
    // Pro instruments: native RIF timings, no MIDI round-trip.
    private const ulong TabObject = 0xE2DF6C4022496C94UL;
    private const ulong ChordObject = 0x9C477D7978174917UL;
    private const ulong InstrumentObject = 0x7018B29E7F66237FUL;
    private const ulong SectionObject = 0x135364CFDBB5C03DUL;

    private static bool IsBandFuseSoloSection(
    string sectionName,
    string prefix,
    bool isRhythm)
    {
        if (string.IsNullOrWhiteSpace(sectionName))
            return false;

        string name = sectionName
            .Trim()
            .ToLowerInvariant()
            .Replace('_', ' ')
            .Replace('-', ' ');

        // Remove consecutive spaces.
        while (name.Contains("  "))
            name = name.Replace("  ", " ");

        bool Matches(string value)
        {
            return name == value ||
                name.StartsWith(value + " ",
                    StringComparison.Ordinal);
        }

        if (prefix == "bss")
        {
            return Matches("bass solo");
        }

        if (isRhythm)
        {
            return Matches("rhythm solo") ||
                   Matches("rhythm guitar solo") ||
                   Matches("rhythm gtr solo");
        }

        return Matches("gtr solo") ||
               Matches("guitar solo") ||
               Matches("lead solo") ||
               Matches("lead guitar solo") ||
               Matches("lead gtr solo");
    }

    private static void ReadBandFuseSolos(
    Riff r,
    ProInstrumentTrack instrument,
    string prefix,
    bool isRhythm)
    {
        instrument.Solos.Clear();

        var section = r.Find(
            SectionObject, ".master.section");

        if (section == null ||
            instrument.ChartedNotes.Count == 0)
            return;

        var sections = r.Records(section, 16)
            .Select(p => new
            {
                Start = (double)r.F32(p) / 1000.0,
                Name = r.Lookup(r.U64(p + 8))
            })
            .Where(s =>
                !double.IsNaN(s.Start) &&
                !double.IsInfinity(s.Start) &&
                s.Start >= 0)
            .OrderBy(s => s.Start)
            .ToList();

        double instrumentEnd = instrument.ChartedNotes
            .Max(n => n.NoteEnd);

        for (int i = 0; i < sections.Count; i++)
        {
            var current = sections[i];

            if (!IsBandFuseSoloSection(
                current.Name, prefix, isRhythm))
                continue;

            double start = current.Start;

            // BandFuse section records are boundary markers.
            // The next section determines the end.
            double end = i + 1 < sections.Count
                ? sections[i + 1].Start
                : instrumentEnd;

            end = Math.Min(end, instrumentEnd);

            if (end <= start)
                continue;

            // Ignore sections without playable notes.
            bool hasNotes = instrument.ChartedNotes.Any(n =>
                !n.IsGhost &&
                n.NoteStart >= start &&
                n.NoteStart < end);

            if (!hasNotes)
                continue;

            // Combine consecutive sections belonging
            // to the same solo.
            var previous = instrument.Solos.LastOrDefault();

            if (previous != null &&
                Math.Abs(previous.MarkerEnd - start) < 0.001)
            {
                previous.MarkerEnd = end;
            }
            else
            {
                instrument.Solos.Add(new SpecialMarker
                {
                    MarkerBegin = start,
                    MarkerEnd = end
                });
            }
        }
    }

    public static bool ReadProInstruments(
        string rifPath,
        out ProInstrumentTrack guitar,
        out ProInstrumentTrack bass,
        out ProInstrumentTrack rhythm)
    {
        guitar = new ProInstrumentTrack
        {
            Name = "Pro Guitar",
            StringCount = 6
        };

        bass = new ProInstrumentTrack
        {
            Name = "Pro Bass",
            StringCount = 4
        };

        rhythm = new ProInstrumentTrack
        {
            Name = "Pro Rhythm",
            StringCount = 6
        };

        try
        {
            var r = new Riff(rifPath);

            var g = ReadProArrangement(
                r, "gtr", "Pro Guitar", 6);

            var b = ReadProArrangement(
                r, "bss", "Pro Bass", 4);

            var rh = ReadProArrangement(
                r, "gtr", "Pro Rhythm", 6, true);

            guitar = g;
            bass = b;
            rhythm = rh;

            return g.ChartedNotes.Count > 0 ||
                   b.ChartedNotes.Count > 0 ||
                   rh.ChartedNotes.Count > 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                "BandFuse pro instruments: " + ex);

            return false;
        }
    }

    // Unlike Riff.Find, never substitute an unrelated sole object.
    private static Chunk FindProObject(Riff r, ulong type, string suffix)
    {
        return r.Chunks.SingleOrDefault(c => !c.Strings && c.Type == type &&
            (r.Lookup(c.Path) ?? "").EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
    }

    private static ProInstrumentTrack ReadProArrangement(
        Riff r,
        string prefix,
        string name,
        int strings,
        bool isRhythm = false)
    {
        var result = new ProInstrumentTrack
        {
            Name = name,
            StringCount = strings,
            FretCount = 24,
            Tuning = strings == 6 ? new[] { 40, 45, 50, 55, 59, 64 }
                                  : new[] { 28, 33, 38, 43 }
        };
        Chunk tab = null;
        string suffix = null;
        var difficulties = isRhythm
            ? new[] { "rhy" }
            : new[] { "adv", "int", "beg", "nov", "jam" };

        foreach (string difficulty in difficulties)
        {
            string candidate = "." + prefix + "_" + difficulty;
            var obj = FindProObject(r, TabObject, candidate + ".tab");
            if (obj == null || !r.Records(obj, 64).Any()) continue;
            tab = obj;
            suffix = candidate;
            break;
        }
        if (tab == null) return result;
        result.SourceTrack = r.Lookup(tab.Path);

        var inst = FindProObject(r, InstrumentObject, suffix + ".instrument");
        if (inst != null)
        {
            if (inst.End - inst.Data < 64)
                throw new InvalidDataException("Truncated BandFuse tuning.");
            var tuning = new int[strings];
            for (int i = 0; i < strings; i++)
            {
                int pitch = (int)((r.U32(inst.Data + 32 + i * 4) >> 8) & 255);
                if (pitch < 1 || pitch > 127)
                    throw new InvalidDataException("Invalid BandFuse tuning pitch.");
                tuning[strings - 1 - i] = pitch;
            }
            result.Tuning = tuning;
        }

        foreach (int p in r.Records(tab, 64))
        {
            double start = r.F32(p);
            double end = r.F32(p + 4);

            int str = unchecked((int)r.U32(p + 8));
            int fret = unchecked((int)r.U32(p + 12));

            int finger = unchecked((int)r.U32(p + 16));

            int type = unchecked((int)r.U32(p + 20));

            int bend = unchecked((int)r.U32(p + 24));
            float bendStrength = r.F32(p + 28);

            int vibrato = unchecked((int)r.U32(p + 32));

            bool extended = r.ByteAt(p + 56) != 0;
            bool palmMute = r.ByteAt(p + 57) != 0;
            bool tremolo = r.ByteAt(p + 58) != 0;

            int bassType = unchecked((int)r.U32(p + 60));

            if (double.IsNaN(start) ||
                double.IsInfinity(start) ||
                double.IsNaN(end) ||
                double.IsInfinity(end) ||
                start < 0 || end < start)
            {
                throw new InvalidDataException(
                    "Invalid BandFuse tab timing.");
            }

            if (str < 1 || str > strings ||
                (type != 1 && (fret < 0 || fret > 24)))
            {
                throw new InvalidDataException(
                    "Unsupported BandFuse string/fret.");
            }

            bool hasBend =
                (bend >= 1 && bend <= 4) ||
                (type >= 5 && type <= 8);

            var note = new ProInstrumentNote
            {
                StringIndex = strings - str,

                Fret = type == 1 && (fret < 0 || fret > 24)
                    ? -1 : fret,

                NoteStart = start / 1000.0,
                NoteEnd = end / 1000.0,

                // Native time key in microseconds.
                Ticks = checked((long)Math.Round(start * 1000.0)),

                // Basic articulation.
                IsMuted = type == 1,
                IsGhost = type == 13,
                IsPalmMuted = palmMute,

                // Fingering and tapping.
                FingerNumber = finger,
                IsTap = finger == 6 || type == 12,

                // Slides.
                IsSlide = type >= 2 && type <= 4,
                SlideDirection = type == 3 ? 1 :
                                 type == 4 ? -1 : 0,

                IsSlideIn = type == 3,
                IsSlideOut = type == 4,

                // Bends, including legacy note types.
                IsBend = hasBend,

                IsBendRelease =
                    bend == 2 || (bend == 0 && type == 6),

                IsPreBend =
                    bend == 3 || (bend == 0 && type == 7),

                IsHoldBend =
                    bend == 4 || (bend == 0 && type == 8),

                NativeBendStrength =
                    hasBend &&
                    !float.IsNaN(bendStrength) &&
                    !float.IsInfinity(bendStrength)
                        ? (float?)bendStrength
                        : null,

                // Harmonics.
                IsHarmonic = type == 10 || type == 12,
                IsPinchHarmonic = type == 11,
                IsTappedHarmonic = type == 12,

                // Additional techniques.
                IsVibrato = vibrato == 1 || vibrato == 2,
                IsWideVibrato = vibrato == 2,

                IsTrill = type == 9,
                IsTremolo = tremolo,

                IsExtendedNote = extended,

                // Bass-specific articulation.
                IsSlap = bassType == 1,
                IsPop = bassType == 2
            };

            result.ChartedNotes.Add(note);
        }
        result.ChartedNotes = result.ChartedNotes.OrderBy(n => n.NoteStart)
            .ThenBy(n => n.StringIndex).ToList();

        // Ordinary slides: infer direction only from a nearby same-string target.
        // Leave SlideToFret unset: the next attack is not necessarily the target.
        foreach (var lane in result.ChartedNotes.GroupBy(n => n.StringIndex))
        {
            var notes = lane.ToList();
            for (int i = 0; i + 1 < notes.Count; i++)
            {
                var n = notes[i]; var next = notes[i + 1];
                if (!n.IsSlide || n.SlideDirection != 0 || n.IsMuted || next.IsMuted || next.IsGhost)
                    continue;
                if (Math.Abs(next.NoteStart - n.NoteEnd) <= 0.10 && next.Fret != n.Fret)
                    n.SlideDirection = Math.Sign(next.Fret - n.Fret);
            }
        }

        var chord = FindProObject(r, ChordObject, suffix + ".chord");
        var chordNames = r.Records(chord, 24).Select(p => new
        {
            Start = (double)r.F32(p) / 1000.0,
            End = (double)r.F32(p + 4) / 1000.0,
            Name = r.Lookup(r.U64(p + 8))
        }).OrderBy(c => c.Start).ToList();
        foreach (var group in result.ChartedNotes.GroupBy(n => n.NoteStart))
        {
            var notes = group.ToList();
            var ev = new ProInstrumentEvent
            {
                NoteStart = group.Key,
                NoteEnd = notes.Max(n => n.NoteEnd),
                Ticks = notes[0].Ticks,
                Notes = notes
            };
            if (ev.IsChord)
            {
                var authored = chordNames.LastOrDefault(c => c.Start <= ev.NoteStart && c.End >= ev.NoteStart);
                if (authored != null && !string.IsNullOrWhiteSpace(authored.Name))
                    ev.AuthoredChordName = authored.Name;
                ev.ChordName = ProChordNames.GetChordName(ev, result.Tuning);
            }
            result.Events.Add(ev);
        }

        ReadBandFuseSolos(r, result, prefix, isRhythm);
        return result;
    }

}
