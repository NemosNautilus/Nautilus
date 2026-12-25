using NAudio.Midi;
using Nautilus;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;

// RS1 XML adapter for the existing cPlayer MIDI and ProInstrumentTrack models.
// Keep RS2014's binary SNG reader unchanged.
public static class RocksmithConverter2012
{
    public static byte[] DLCKey = new byte[32]
    {
            0xFA, 0x6F, 0x4F, 0x42, 0x3E, 0x66, 0x9F, 0x9E,
            0x6A, 0xD2, 0x3A, 0x2F, 0x8F, 0xE5, 0x81, 0x88,
            0x63, 0xD9, 0xB8, 0xFD, 0xED, 0xDF, 0xFE, 0xBD,
            0x12, 0xB2, 0x7F, 0x76, 0x80, 0xD1, 0x51, 0x41
    };

    public static byte[] PCFilesKey = new byte[32]
    {
            0xB8, 0x7A, 0x00, 0xBD, 0xB8, 0x9C, 0x21, 0x03,
            0xA3, 0x94, 0xC0, 0x44, 0x71, 0x51, 0xEE, 0xC4,
            0x3C, 0x3F, 0x72, 0x17, 0xCA, 0x7F, 0x44, 0xC1,
            0xE4, 0x36, 0xFC, 0xFC, 0x84, 0xE6, 0xE7, 0x15
    };

    private static readonly byte[] PsarcMagic = { (byte)'P', (byte)'S', (byte)'A', (byte)'R' };

    public static bool TryDecryptDATFile(
    string dat, string psarc)
    {
        using (var input = File.OpenRead(dat))
        using (var decryptedBuffer = new MemoryStream())
        {
            foreach (var key in new[] { DLCKey, PCFilesKey })
            {
                // Start each decryption attempt from scratch.
                input.Position = 0;

                decryptedBuffer.SetLength(0);
                decryptedBuffer.Position = 0;

                try
                {
                    DecryptFile(input, decryptedBuffer, key);

                    if (!LooksLikePsarc(decryptedBuffer))
                    {
                        continue;
                    }

                    decryptedBuffer.Position = 0;

                    using (var output = File.Create(psarc))
                    {
                        decryptedBuffer.CopyTo(output);
                    }

                    return true;
                }
                catch (CryptographicException ex)
                {
                    Debug.WriteLine(
                        "Rocksmith DAT decryption: " + ex.Message);
                }
            }
        }

        return false;
    }

    private static bool LooksLikePsarc(MemoryStream stream)
    {
        if (stream.Length < PsarcMagic.Length) return false;

        stream.Position = 0;
        var header = new byte[PsarcMagic.Length];
        int read = stream.Read(header, 0, header.Length);
        if (read != header.Length) return false;

        for (int i = 0; i < PsarcMagic.Length; i++)
        {
            if (header[i] != PsarcMagic[i]) return false;
        }

        return true;
    }

    public static void DecryptFile(Stream input, Stream output, byte[] key)
    {
        using (var rij = new RijndaelManaged())
        {
            InitRijndael(rij, key, CipherMode.ECB);
            Crypto(input, output, rij.CreateDecryptor(), input.Length);
        }
    }

    private static void InitRijndael(Rijndael rij, byte[] key, CipherMode cipher)
    {
        rij.Padding = PaddingMode.None;
        rij.Mode = cipher;
        rij.BlockSize = 128;
        rij.IV = new byte[16];
        rij.Key = key;          // byte[32]
    }

    private static void Crypto(Stream input, Stream output, ICryptoTransform transform, long len)
    {
        var buffer = new byte[512];
        int pad = buffer.Length - (int)(len % buffer.Length);
        var coder = new CryptoStream(output, transform, CryptoStreamMode.Write);
        while (input.Position < len)
        {
            int size = (int)Math.Min(len - input.Position, buffer.Length);
            input.Read(buffer, 0, size);
            coder.Write(buffer, 0, size);
        }

        if (pad > 0)
            coder.Write(new byte[pad], 0, pad);

        coder.Flush();
        output.Seek(0, SeekOrigin.Begin);
        output.Flush();
    }

    private const int PPQN = 480;
    private const string ManifestName = "rs1-manifest.json";
    private static readonly string[] Roles = { "lead", "bass", "rhythm" };

    private sealed class Arrangement
    {
        public string Path, Role, Name;
        public int Priority;
        public XElement Song;
    }

    private sealed class Beat
    {
        public double Time;
        public bool Downbeat;
    }

    private sealed class Point
    {
        public double Time;
        public long Tick;
        public int Micro;
    }

    private sealed class Vocal
    {
        public double Time, End;
        public int Pitch;
        public string Lyric;
        public bool PhraseEnd;
    }

    private sealed class PhraseRange
    {
        public double Start, End;
        public int Difficulty;
        public bool Solo;
    }

    private sealed class Chord
    {
        public string Name;
        public int[] Frets;
    }

    private static XElement LoadXml(Stream stream)
    {
        using (var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        }))
        {
            return XElement.Load(reader);
        }
    }

    private static XElement LoadXml(byte[] bytes)
    {
        using (var stream = new MemoryStream(bytes, false))
            return LoadXml(stream);
    }

    private static XElement LoadXml(string path)
    {
        using (var stream = File.OpenRead(path))
            return LoadXml(stream);
    }

    private static XElement Child(XElement e, string name)
    {
        return e == null ? null : e.Elements().FirstOrDefault(x => x.Name.LocalName == name);
    }

    private static IEnumerable<XElement> Children(XElement e, string name)
    {
        return e == null ? Enumerable.Empty<XElement>() :
            e.Elements().Where(x => x.Name.LocalName == name);
    }

    private static IEnumerable<XElement> Items(XElement e, string container, string item)
    {
        return Children(Child(e, container), item);
    }

    private static string Attr(XElement e, string name)
    {
        return e == null ? null : (string)e.Attribute(name);
    }

    private static string Value(XElement e, string name)
    {
        return (string)Child(e, name) ?? "";
    }

    private static int Int(XElement e, string name, int fallback = 0)
    {
        int n;
        return int.TryParse(Attr(e, name), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out n) ? n : fallback;
    }

    private static double Number(string s, double fallback)
    {
        double n;
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n)
            && !double.IsNaN(n) && !double.IsInfinity(n) ? n : fallback;
    }

    private static double Num(XElement e, string name, double fallback = 0)
    {
        return Number(Attr(e, name), fallback);
    }

    private static bool Flag(XElement e, string name)
    {
        string s = Attr(e, name);
        return s == "1" || string.Equals(s, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static string ChartFile(string folder, string role)
    {
        return Path.Combine(folder, "rs1-" + role + ".xml");
    }

    private static List<Arrangement> FindArrangements(RocksmithPsarc archive)
    {
        var result = new List<Arrangement>();
        foreach (var entry in archive.Files.Where(e =>
            e.Path.TrimStart('/').StartsWith("GR/Behaviors/Songs/", StringComparison.OrdinalIgnoreCase) &&
            e.Path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
        {
            var root = LoadXml(archive.ReadFile(entry.Path));
            if (root.Name.LocalName != "song")
                continue;

            string name = Value(root, "arrangement").Trim();
            string lower = name.ToLowerInvariant();
            string file = Path.GetFileNameWithoutExtension(entry.Path).ToLowerInvariant();
            // RS1 calls full guitar arrangements Combo, Single Note, or Chord.
            string role = null;
            int priority = 0;
            if (lower.StartsWith("bass") || file.EndsWith("_bass"))
                role = "bass";
            else if (lower.StartsWith("rhythm") || file.EndsWith("_rhythm"))
                role = "rhythm";
            else if (lower.StartsWith("lead") || file.EndsWith("_lead"))
            {
                role = "lead";
                priority = 3;
            }
            else if (lower.StartsWith("combo") || file.EndsWith("_combo"))
            {
                role = "lead";
                priority = 2;
            }
            else if (lower.Replace(" ", "").StartsWith("singlenote") ||
                     file.EndsWith("_singlenote") || file.EndsWith("_single"))
            {
                role = "lead";
                priority = 1;
            }
            else if (lower.StartsWith("chord") || file.EndsWith("_chord"))
                role = "rhythm";
            else if (lower.StartsWith("guitar") || file.EndsWith("_guitar"))
                role = "lead";

            if (role != null)
                result.Add(new Arrangement
                {
                    Path = entry.Path,
                    Role = role,
                    Name = name,
                    Priority = priority,
                    Song = root
                });
        }
        return result;
    }

    private static Arrangement Choose(List<Arrangement> list, string role)
    {
        return list.Where(x => x.Role == role)
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.Path, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
    }

    private static XElement MainSong(List<Arrangement> list)
    {
        var a = Choose(list, "lead") ?? Choose(list, "rhythm") ??
                Choose(list, "bass");
        return a == null ? null : a.Song;
    }

    // XML songLength is in seconds, while SongData.Length is in milliseconds.
    public static int GetSongLengthMs(RocksmithPsarc archive)
    {
        var song = MainSong(FindArrangements(archive));
        double seconds = Number(Value(song, "songLength"), 0);
        return seconds > 0 && seconds <= int.MaxValue / 1000.0 ?
            (int)Math.Round(seconds * 1000.0) : 0;
    }

    // Called during playback preparation. Use a folder owned by this song.
    // Extract only the selected instrumental XMLs and the manifest for tuning.
    public static void ExtractProInstruments(RocksmithPsarc archive, string folder)
    {
        var candidates = FindArrangements(archive);
        Directory.CreateDirectory(folder);
        foreach (string role in Roles)
        {
            string output = ChartFile(folder, role);
            if (File.Exists(output)) File.Delete(output);
            var a = Choose(candidates, role);
            if (a != null) archive.ExtractFile(a.Path, output);
        }

        string manifestPath = Path.Combine(folder, ManifestName);
        if (File.Exists(manifestPath)) File.Delete(manifestPath);
        var manifest = archive.Files.FirstOrDefault(e =>
            e.Path.EndsWith("songs.manifest.json", StringComparison.OrdinalIgnoreCase));
        if (manifest != null) archive.ExtractFile(manifest.Path, manifestPath);
    }

    private static List<Beat> ReadBeats(XElement song)
    {
        return Items(song, "ebeats", "ebeat")
            .Select(e => new Beat
            {
                Time = Num(e, "time", -1),
                Downbeat = Int(e, "measure", -1) >= 0
            })
            .Where(b => b.Time >= 0).OrderBy(b => b.Time)
            .GroupBy(b => b.Time)
            .Select(g => new Beat { Time = g.Key, Downbeat = g.Any(b => b.Downbeat) })
            .ToList();
    }

    private static List<Vocal> ReadVocals(RocksmithPsarc archive)
    {
        var entry = archive.Files.FirstOrDefault(e =>
            e.Path.EndsWith("_vocals.xml", StringComparison.OrdinalIgnoreCase));
        var result = new List<Vocal>();
        if (entry == null) return result;
        var root = LoadXml(archive.ReadFile(entry.Path));
        if (root.Name.LocalName != "vocals") return result;

        foreach (var e in Children(root, "vocal"))
        {
            double time = Num(e, "time", -1), duration = Num(e, "length", -1);
            if (time < 0 || duration < 0) continue;
            string text = (Attr(e, "lyric") ?? "").Trim();
            bool phraseEnd = text.EndsWith("+", StringComparison.Ordinal);
            if (phraseEnd) text = text.Substring(0, text.Length - 1).TrimEnd();
            if (text.Length == 0) continue;

            int pitch = Int(e, "note", -1);
            if (pitch < 1 || pitch > 127)
            {
                pitch = 60;
                text += "#";
            }
            else
            {
                while (pitch < 36) pitch += 12;
                while (pitch > 84) pitch -= 12;
            }
            result.Add(new Vocal
            {
                Time = time,
                End = time + Math.Max(.001, duration),
                Pitch = pitch,
                Lyric = text,
                PhraseEnd = phraseEnd
            });
        }
        return result.OrderBy(v => v.Time).ToList();
    }

    private static int Tempo(double seconds)
    {
        return (int)Math.Max(1, Math.Min(0xffffff, Math.Round(seconds * 1000000.0)));
    }

    private static List<MidiEvent> Track(string name)
    {
        return new List<MidiEvent> { new TextEvent(name, MetaEventType.SequenceTrackName, 0) };
    }

    private static void AddMidiNote(List<MidiEvent> track, int pitch, long start, long end)
    {
        var n = new NoteOnEvent(start, 1, pitch, 100,
            checked((int)Math.Max(1, end - start)));
        track.Add(n);
        track.Add(n.OffEvent);
    }

    private static void Finish(MidiEventCollection midi, List<MidiEvent> track)
    {
        var sorted = track.OrderBy(e => e.AbsoluteTime)
            .ThenBy(e => e is NoteEvent && !(e is NoteOnEvent) ? 0 : 1).ToList();
        long end = sorted.Count == 0 ? 0 : sorted.Last().AbsoluteTime;
        sorted.Add(new MetaEvent(MetaEventType.EndTrack, 0, end));
        midi.AddTrack(sorted);
    }

    public static bool ConvertToMidi(RocksmithPsarc archive, string output)
    {
        try
        {
            var song = MainSong(FindArrangements(archive));
            var beats = ReadBeats(song);
            var vocals = ReadVocals(archive);
            double duration = Math.Max(0, Number(Value(song, "songLength"), 0));
            if (vocals.Count > 0) duration = Math.Max(duration, vocals.Max(v => v.End));
            if (beats.Count > 0) duration = Math.Max(duration, beats.Last().Time);
            if (duration <= 0) return false;

            var midi = new MidiEventCollection(1, PPQN);
            var conductor = new List<MidiEvent>();
            var vocal = Track("PART VOCALS");
            var beat = Track("BEAT");
            var events = Track("EVENTS");
            var map = new List<Point>();

            int initial = beats.Count >= 2 ? Tempo(beats[1].Time - beats[0].Time) : 500000;
            map.Add(new Point { Time = 0, Tick = 0, Micro = initial });
            if (beats.Count >= 2)
            {
                long tick = (long)Math.Round(beats[0].Time * 1000000.0 * PPQN / initial);
                for (int i = 0; i < beats.Count; i++, tick += PPQN)
                {
                    int micro = i + 1 < beats.Count ?
                        Tempo(beats[i + 1].Time - beats[i].Time) : map.Last().Micro;
                    var point = new Point { Time = beats[i].Time, Tick = tick, Micro = micro };
                    if (tick == 0) map[0] = point;
                    else map.Add(point);
                    AddMidiNote(beat, beats[i].Downbeat ? 12 : 13, tick, tick + PPQN / 4);
                }
            }
            else
            {
                for (long i = 0; i <= (long)Math.Ceiling(duration * 2); i++)
                    AddMidiNote(beat, i % 4 == 0 ? 12 : 13, i * PPQN, i * PPQN + PPQN / 4);
            }

            int previous = -1;
            foreach (var p in map)
                if (p.Micro != previous)
                {
                    conductor.Add(new NAudio.Midi.TempoEvent(p.Micro, p.Tick));
                    previous = p.Micro;
                }

            // Ignore irregular count-in measures when estimating the initial meter.
            var down = beats.Select((b, i) => new { b, i })
                .Where(x => x.b.Downbeat).Select(x => x.i).ToArray();
            int numerator = down.Skip(1).Select((d, i) => d - down[i])
                .Where(n => n >= 1 && n <= 32).GroupBy(n => n)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                .Select(g => g.Key).DefaultIfEmpty(4).First();
            conductor.Add(new TimeSignatureEvent(0, numerator, 2, 24, 8));

            Func<double, long> at = seconds =>
            {
                var p = map.Last(x => x.Time <= Math.Max(0, seconds));
                return p.Tick + (long)Math.Round((Math.Max(0, seconds) - p.Time) *
                    1000000.0 * PPQN / p.Micro);
            };

            bool explicitPhrases = vocals.Any(v => v.PhraseEnd);

            int first = 0;
            int phraseCharacters = 0;

            for (int i = 0; i < vocals.Count; i++)
            {
                var v = vocals[i];

                AddMidiNote(vocal, v.Pitch, at(v.Time), at(v.End));

                vocal.Add(new TextEvent(
                    v.Lyric, MetaEventType.Lyric, at(v.Time)));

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

                bool splitPhrase = wordBoundary && phraseTooLong;

                if (i == vocals.Count - 1 ||
                    v.PhraseEnd ||
                    splitPhrase ||
                    (!explicitPhrases &&
                     vocals[i + 1].Time - v.End > .65))
                {
                    double end = vocals.Skip(first)
                        .Take(i - first + 1)
                        .Max(x => x.End);

                    AddMidiNote(
                        vocal, 105, at(vocals[first].Time), at(end));

                    first = i + 1;
                    phraseCharacters = 0;
                }
            }

            events.Add(new TextEvent("[music_start]", MetaEventType.TextEvent, 0));
            events.Add(new TextEvent("[end]", MetaEventType.TextEvent,
                Math.Max(at(duration), beat.Max(x => x.AbsoluteTime))));
            Finish(midi, conductor);
            if (vocals.Count != 0) Finish(midi, vocal);
            Finish(midi, beat);
            Finish(midi, events);
            MidiFile.Export(output, midi);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Rocksmith RS1 MIDI: " + ex);
            return false;
        }
    }

    private static ProInstrumentTrack Empty(string name, int strings)
    {
        return new ProInstrumentTrack
        {
            Name = name,
            StringCount = strings,
            FretCount = 24,
            Tuning = strings == 4 ? new[] { 28, 33, 38, 43 } :
                new[] { 40, 45, 50, 55, 59, 64 }
        };
    }

    private static JObject ReadManifest(string folder)
    {
        try
        {
            string path = Path.Combine(folder, ManifestName);
            return File.Exists(path) ? JObject.Parse(File.ReadAllText(path)) : null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Rocksmith RS1 tuning manifest: " + ex);
            return null;
        }
    }

    private static void ApplyTuning(XElement root, JObject manifest, ProInstrumentTrack track)
    {
        var tuning = Child(root, "tuning");
        if (tuning != null && Enumerable.Range(0, track.StringCount)
            .All(i => Attr(tuning, "string" + i) != null))
        {
            for (int i = 0; i < track.StringCount; i++)
                track.Tuning[i] += Int(tuning, "string" + i);
            return;
        }

        var entries = manifest == null ? null : manifest["Entries"] as JObject;
        if (entries == null) return;
        string arrangement = Value(root, "arrangement");
        var attributes = entries.Properties()
            .Select(p => p.Value["Attributes"] as JObject).Where(a => a != null)
            .FirstOrDefault(a => string.Equals((string)a["ArrangementName"], arrangement,
                StringComparison.OrdinalIgnoreCase));
        if (attributes == null) return;
        string name = ((string)attributes["Tuning"] ?? "").Trim();
        int[] offsets;
        switch (name.ToLowerInvariant().Replace("♭", "b").Replace("-", " "))
        {
            case "":
            case "e standard":
            case "standard":
                offsets = new[] { 0, 0, 0, 0, 0, 0 }; break;
            case "eb standard":
            case "d# standard":
                offsets = new[] { -1, -1, -1, -1, -1, -1 }; break;
            case "d standard":
                offsets = new[] { -2, -2, -2, -2, -2, -2 }; break;
            case "c# standard":
            case "db standard":
                offsets = new[] { -3, -3, -3, -3, -3, -3 }; break;
            case "c standard":
                offsets = new[] { -4, -4, -4, -4, -4, -4 }; break;
            case "b standard":
                offsets = new[] { -5, -5, -5, -5, -5, -5 }; break;
            case "drop d":
                offsets = new[] { -2, 0, 0, 0, 0, 0 }; break;
            case "drop c#":
            case "drop db":
                offsets = new[] { -3, -1, -1, -1, -1, -1 }; break;
            case "drop c":
                offsets = new[] { -4, -2, -2, -2, -2, -2 }; break;
            case "drop b":
                offsets = new[] { -5, -3, -3, -3, -3, -3 }; break;
            case "open g":
                offsets = new[] { -2, -2, 0, 0, 0, -2 }; break;
            case "open d":
                offsets = new[] { -2, 0, 0, -1, -2, -2 }; break;
            case "open e":
                offsets = new[] { 0, 2, 2, 1, 0, 0 }; break;
            case "dadgad":
                offsets = new[] { -2, 0, 0, 0, -2, -2 }; break;
            default:
                Debug.WriteLine("Rocksmith RS1 unknown tuning '" + name + "'; using standard.");
                return;
        }
        for (int i = 0; i < track.StringCount; i++) track.Tuning[i] += offsets[i];
    }

    private static List<PhraseRange> BuildRanges(XElement root, int maxLevel)
    {
        var phrases = Items(root, "phrases", "phrase").ToList();
        var its = Items(root, "phraseIterations", "phraseIteration")
            .Where(x => Num(x, "time", -1) >= 0)
            .OrderBy(x => Num(x, "time")).ToList();
        var ranges = new List<PhraseRange>();
        for (int i = 0; i < its.Count; i++)
        {
            int id = Int(its[i], "phraseId", -1);
            var p = id >= 0 && id < phrases.Count ? phrases[id] : null;
            ranges.Add(new PhraseRange
            {
                Start = Num(its[i], "time"),
                End = i + 1 < its.Count ? Num(its[i + 1], "time") : double.PositiveInfinity,
                Difficulty = Math.Max(0, Int(p, "maxDifficulty", maxLevel)),
                Solo = Flag(p, "solo")
            });
        }
        return ranges;
    }

    private static int DifficultyAt(double time, List<PhraseRange> ranges, List<int> levels)
    {
        int wanted = levels.Last();
        foreach (var p in ranges)
        {
            if (time < p.Start) break;
            wanted = p.Difficulty;
        }
        // A level can be absent from an arrangement. Use the highest existing
        // level <= the phrase's authored maximum; never merge levels.
        return levels.Where(d => d <= wanted).DefaultIfEmpty(levels[0]).Max();
    }

    private static void AddProNote(ProInstrumentTrack track, XElement e,
        double time, int str, int fret, bool single)
    {
        if (time < 0 || str < 0 || str >= track.StringCount || fret < 0 || fret > 127)
            return;
        double sustain = single ? Math.Max(0, Num(e, "sustain")) : 0;
        float bend = single ? (float)Math.Max(0, Num(e, "bend")) : 0;
        int slide = single ? Int(e, "slideTo", -1) : -1;
        var n = new ProInstrumentNote
        {
            StringIndex = str,
            Fret = fret,
            NoteStart = time,
            NoteEnd = time + sustain,
            Ticks = (long)Math.Round(time * 1000000.0),
            IsIgnored = Flag(e, "ignore"),
            IsMuted = Flag(e, "mute") || Flag(e, "fretHandMute"),
            IsPalmMuted = Flag(e, "palmMute"),
            IsAccent = Flag(e, "accent"),
            IsHammerOn = single && Flag(e, "hammerOn"),
            IsPullOff = single && Flag(e, "pullOff"),
            IsHarmonic = single && Flag(e, "harmonic"),
            IsPinchHarmonic = single && Flag(e, "pinchHarmonic"),
            IsTap = single && Flag(e, "tap"),
            IsTremolo = single && Flag(e, "tremolo"),
            IsVibrato = single && Int(e, "vibrato") > 0,
            VibratoStrength = single ? Int(e, "vibrato") : 0,
            IsSlap = single && Flag(e, "slap"),
            IsPop = single && (Flag(e, "pluck") || Flag(e, "pop")),
            IsBend = bend > 0
        };
        n.IsHOPO = n.IsHammerOn || n.IsPullOff || (single && Flag(e, "hopo"));
        if (bend > 0)
        {
            n.NativeBendStrength = bend;
            n.BendAmount = bend;
        }
        if (slide >= 0)
        {
            n.IsSlide = true;
            n.SlideToFret = slide;
            n.SlideDirection = Math.Sign(slide - fret);
        }

        // Use the same internal mask conventions as our RS2014 adapter.
        uint mask = 0;
        if (n.IsMuted) mask |= 0x00000008;
        if (n.IsTremolo) mask |= 0x00000010;
        if (n.IsHarmonic) mask |= 0x00000020;
        if (n.IsPalmMuted) mask |= 0x00000040;
        if (n.IsSlap) mask |= 0x00000080;
        if (n.IsPop) mask |= 0x00000100;
        if (n.IsHammerOn) mask |= 0x00000200;
        if (n.IsPullOff) mask |= 0x00000400;
        if (n.IsSlide) mask |= 0x00000800;
        if (n.IsBend) mask |= 0x00001000;
        if (n.IsTap) mask |= 0x00004000;
        if (n.IsPinchHarmonic) mask |= 0x00008000;
        if (n.IsVibrato) mask |= 0x00010000;
        if (n.IsIgnored) mask |= 0x00040000;
        if (n.IsAccent) mask |= 0x04000000;
        n.NativeNoteMask = mask;
        track.ChartedNotes.Add(n);
    }

    private static void AddSolo(ProInstrumentTrack track, double start, double end)
    {
        if (start < 0 || end <= start || double.IsInfinity(end)) return;
        if (!track.ChartedNotes.Any(n => !n.IsGhost && n.NoteStart >= start && n.NoteStart < end))
            return;
        var previous = track.Solos.LastOrDefault();
        if (previous != null && start <= previous.MarkerEnd + .001)
            previous.MarkerEnd = Math.Max(previous.MarkerEnd, end);
        else
            track.Solos.Add(new SpecialMarker { MarkerBegin = start, MarkerEnd = end });
    }

    private static void ReadSolos(XElement root, ProInstrumentTrack track, List<PhraseRange> ranges)
    {
        double end = Number(Value(root, "songLength"), 0);
        if (track.ChartedNotes.Count > 0)
            end = Math.Max(end, track.ChartedNotes.Max(n => n.NoteEnd));
        foreach (var p in ranges.Where(p => p.Solo))
            AddSolo(track, p.Start, Math.Min(p.End, end));
        if (track.Solos.Count != 0 || track.StringCount != 6) return;
        // Some RS1 arrangements have all phrase solo flags unset.
        var sections = Items(root, "sections", "section")
            .OrderBy(x => Num(x, "startTime", -1)).ToList();
        for (int i = 0; i < sections.Count; i++)
        {
            if ((Attr(sections[i], "name") ?? "").IndexOf("solo",
                StringComparison.OrdinalIgnoreCase) < 0) continue;
            AddSolo(track, Num(sections[i], "startTime", -1),
                i + 1 < sections.Count ? Num(sections[i + 1], "startTime") : end);
        }
    }

    private static ProInstrumentTrack ReadArrangement(string folder, string role,
        string name, int strings, JObject manifest)
    {
        var track = Empty(name, strings);
        string path = ChartFile(folder, role);
        if (!File.Exists(path)) return track;
        try
        {
            var root = LoadXml(path);
            if (root.Name.LocalName != "song") return track;
            track.SourceTrack = path;
            track.CapoFret = Math.Max(0, (int)Number(Value(root, "capo"), 0));
            ApplyTuning(root, manifest, track);

            var chords = Items(root, "chordTemplates", "chordTemplate").Select(e =>
                new Chord
                {
                    Name = Attr(e, "chordName") ?? "",
                    Frets = Enumerable.Range(0, strings).Select(i =>
                        Int(e, "fret" + i, -1)).ToArray()
                }).ToList();
            var levelElements = Items(root, "levels", "level").ToList();
            var levels = levelElements.Select(e => Int(e, "difficulty", -1))
                .Where(d => d >= 0).Distinct().OrderBy(d => d).ToList();
            if (levels.Count == 0) return track;
            var ranges = BuildRanges(root, levels.Last());
            var names = new Dictionary<double, string>();

            foreach (var level in levelElements)
            {
                int difficulty = Int(level, "difficulty", -1);
                if (difficulty < 0) continue;
                foreach (var e in Items(level, "notes", "note"))
                {
                    double time = Num(e, "time", -1);
                    if (time < 0 || DifficultyAt(time, ranges, levels) != difficulty) continue;
                    AddProNote(track, e, time, Int(e, "string", -1), Int(e, "fret", -1), true);
                }
                foreach (var e in Items(level, "chords", "chord"))
                {
                    double time = Num(e, "time", -1);
                    if (time < 0 || DifficultyAt(time, ranges, levels) != difficulty) continue;
                    int id = Int(e, "chordId", -1);
                    if (id < 0 || id >= chords.Count) continue;
                    var c = chords[id];
                    for (int str = 0; str < strings; str++)
                        if (c.Frets[str] >= 0)
                            AddProNote(track, e, time, str, c.Frets[str], false);
                    if (!string.IsNullOrWhiteSpace(c.Name)) names[time] = c.Name;
                }
            }

            foreach (var group in track.ChartedNotes.OrderBy(n => n.NoteStart)
                .ThenBy(n => n.StringIndex).GroupBy(n => n.NoteStart))
            {
                var notes = group.GroupBy(n => n.StringIndex)
                    .Select(g => g.OrderByDescending(n => n.NoteEnd).First()).ToList();
                var ev = new ProInstrumentEvent
                {
                    NoteStart = group.Key,
                    NoteEnd = notes.Max(n => n.NoteEnd),
                    Ticks = notes[0].Ticks,
                    Notes = notes
                };
                string authored;
                if (ev.IsChord && names.TryGetValue(group.Key, out authored))
                    ev.AuthoredChordName = authored;
                if (ev.IsChord) ev.ChordName = ProChordNames.GetChordName(ev, track.Tuning, track.CapoFret);
                track.Events.Add(ev);
            }
            track.ChartedNotes = track.Events.SelectMany(e => e.Notes).ToList();
            ReadSolos(root, track, ranges);
            Debug.WriteLine("Rocksmith RS1 " + role + ": " + track.Events.Count +
                " events, " + track.ChartedNotes.Count + " string notes, " + track.Solos.Count + " solos.");
            return track;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Rocksmith RS1 " + role + ": " + ex);
            return Empty(name, strings);
        }
    }

    // Call in the same place where RS2014 calls ReadProInstruments.
    public static bool ReadProInstruments(string folder, out ProInstrumentTrack guitar,
        out ProInstrumentTrack bass, out ProInstrumentTrack rhythm)
    {
        var manifest = ReadManifest(folder);
        guitar = ReadArrangement(folder, "lead", "Pro Guitar", 6, manifest);
        bass = ReadArrangement(folder, "bass", "Pro Bass", 4, manifest);
        rhythm = ReadArrangement(folder, "rhythm", "Pro Rhythm", 6, manifest);
        return guitar.ChartedNotes.Count > 0 || bass.ChartedNotes.Count > 0 ||
            rhythm.ChartedNotes.Count > 0;
    }
}
