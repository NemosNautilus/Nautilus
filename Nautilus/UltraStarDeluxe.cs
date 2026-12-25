using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NAudio.Midi;

namespace Nautilus
{
    public sealed class UltraStarSong
    {
        public string ChartFile = "", Version = "", Title = "", Artist = "", Album = "";
        public string Genre = "", Charter = "", Language = "";
        public int Year;
        public string AudioFile = "", VocalsFile = "", InstrumentalFile = "";
        public string CoverFile = "", BackgroundFile = "", VideoFile = "";
        public double BPM, Gap, VideoGap, PreviewStart; // GAP ms; VIDEOGAP and PREVIEWSTART seconds (legacy/v1)
        public readonly List<UltraStarVocalPart> VocalParts = new List<UltraStarVocalPart>();
        public List<UltraStarPhrase> Phrases { get { return VocalParts[0].Phrases; } }
        public bool IsDuet { get { return VocalParts.Count > 1; } }
        public int FormatMajor;
        public readonly List<string> Warnings = new List<string>();
        public int NoteCount { get { return VocalParts.Sum(v => v.NoteCount); } }
        public double BeatMilliseconds { get { return (FormatMajor == 2 ? 60000.0 : 15000.0) / BPM; } }
        public double BeatToMilliseconds(long beat) { return Gap + beat * BeatMilliseconds; }
    }

    public sealed class UltraStarVocalPart
    {
        public int PartNumber;
        public string SingerName = "";
        public readonly List<UltraStarPhrase> Phrases = new List<UltraStarPhrase>();
        public int NoteCount { get { return Phrases.Sum(p => p.Notes.Count); } }
    }

    public sealed class UltraStarPhrase
    {
        public readonly List<UltraStarNote> Notes = new List<UltraStarNote>();
        public long? EndBeat;
    }

    public sealed class UltraStarNote
    {
        public char Type;
        public long StartBeat, Length;
        public int Pitch;
        public string Lyric = "";
        public bool IsTalkie { get { return Type == 'R' || Type == 'G' || Type == 'F'; } }
        public bool IsSlide { get { return Lyric.Trim() == "~"; } }
    }

    public static class UltraStarReader
    {
        private const int PPQN = 1000;
        // Consume exactly one separator after pitch: remaining whitespace belongs to lyric.
        private static readonly Regex NotePattern = new Regex(
            @"^([:*FRG])\s+([+-]?\d+)\s+(\d+)\s+([+-]?\d+)[ \t](.*)$",
            RegexOptions.CultureInvariant);
        private static readonly Regex BreakPattern = new Regex(@"^-(?:\s+([+-]?\d+))?\s*$", RegexOptions.CultureInvariant);

        private static string[] ReadLines(string path)
        {
            try { return File.ReadAllLines(path, new UTF8Encoding(false, true)); }
            catch (DecoderFallbackException) { return File.ReadAllLines(path, Encoding.GetEncoding(1252)); }
        }

        // Recognition is deliberately independent of asset existence or supported chart features.
        public static bool IsUltraStarFile(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".txt", StringComparison.OrdinalIgnoreCase)) return false;
            try
            {
                var lines = ReadLines(path);
                var h = ReadHeaders(lines);
                return h.ContainsKey("TITLE") && h.ContainsKey("ARTIST") && h.ContainsKey("BPM") &&
                    (h.ContainsKey("AUDIO") || h.ContainsKey("MP3")) &&
                    lines.Any(l => NotePattern.IsMatch(l.TrimStart()));
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static Dictionary<string, string> ReadHeaders(IEnumerable<string> lines)
        {
            var h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in lines)
            {
                string line = raw.TrimStart('\uFEFF', ' ', '\t');
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (!line.StartsWith("#", StringComparison.Ordinal)) break;
                int colon = line.IndexOf(':');
                if (colon > 1) h[line.Substring(1, colon - 1).Trim()] = line.Substring(colon + 1).Trim();
            }
            return h;
        }

        private static string Get(Dictionary<string, string> h, string key)
        {
            string v;
            return h.TryGetValue(key, out v) ? v : "";
        }

        private static double Number(Dictionary<string, string> h, string key, double fallback = 0)
        {
            string v = Get(h, key);
            if (v.Length == 0) return fallback;
            double n;
            if (!double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out n) ||
                double.IsNaN(n) || double.IsInfinity(n)) throw new InvalidDataException("Invalid UltraStar #" + key + ": " + v);
            return n;
        }

        private static string Asset(string directory, string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "" : Path.GetFullPath(Path.Combine(directory, value));
        }

        public static UltraStarSong ReadSong(string path)
        {
            string[] lines = ReadLines(path);
            var h = ReadHeaders(lines);
            var song = new UltraStarSong();
            song.ChartFile = Path.GetFullPath(path);
            song.Version = Get(h, "VERSION");
            song.Title = Get(h, "TITLE"); song.Artist = Get(h, "ARTIST");
            song.Album = Get(h, "ALBUM"); song.Genre = Get(h, "GENRE");
            song.Charter = Get(h, "CREATOR"); song.Language = Get(h, "LANGUAGE");
            int.TryParse(Get(h, "YEAR"), NumberStyles.Integer, CultureInfo.InvariantCulture, out song.Year);
            if (song.Title.Length == 0 || song.Artist.Length == 0) throw new InvalidDataException("Missing UltraStar TITLE or ARTIST.");
            if (song.Version.Length > 0)
            {
                Version version;
                if (!Version.TryParse(song.Version, out version) || version.Major < 1 || version.Major > 2)
                    throw new NotSupportedException("Unsupported UltraStar version: " + song.Version);
                song.FormatMajor = version.Major;
            }
            string relative = Get(h, "RELATIVE");
            if (relative.Equals("YES", StringComparison.OrdinalIgnoreCase) || relative.Equals("TRUE", StringComparison.OrdinalIgnoreCase) || relative == "1")
                throw new NotSupportedException("Relative UltraStar timing is not supported yet.");
            song.BPM = Number(h, "BPM");
            if (song.BPM <= 0) throw new InvalidDataException("Missing or invalid UltraStar BPM.");
            song.Gap = Number(h, "GAP"); song.VideoGap = Number(h, "VIDEOGAP");
            song.PreviewStart = Number(h, "PREVIEWSTART");
            if (song.FormatMajor == 2) { song.VideoGap /= 1000.0; song.PreviewStart /= 1000.0; }
            string directory = Path.GetDirectoryName(song.ChartFile);
            string audio = Get(h, "AUDIO");
            if (audio.Length == 0) audio = Get(h, "MP3");
            song.AudioFile = Asset(directory, audio);
            song.VocalsFile = Asset(directory, Get(h, "VOCALS"));
            song.InstrumentalFile = Asset(directory, Get(h, "INSTRUMENTAL"));
            song.CoverFile = Asset(directory, Get(h, "COVER"));
            song.BackgroundFile = Asset(directory, Get(h, "BACKGROUND"));
            song.VideoFile = Asset(directory, Get(h, "VIDEO"));
            // Separate pending phrase and ordering state for every source voice.
            // A voice change does not end a phrase.
            var parts = new SortedDictionary<int, UltraStarVocalPart>();
            var pending = new Dictionary<int, UltraStarPhrase>();
            var lastStart = new Dictionary<int, long>();
            int active = 1;
            bool ended = false;
            bool sharedLegacy = song.FormatMajor == 0 && !h.ContainsKey("P3");
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimStart('\uFEFF', ' ', '\t');
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal)) continue;
                if (line.TrimEnd() == "E") { ended = true; break; }
                var player = Regex.Match(line, @"^P\s*([1-9])\s*$");
                if (player.Success)
                {
                    active = int.Parse(player.Groups[1].Value, CultureInfo.InvariantCulture);
                    continue;
                }
                if (Regex.IsMatch(line, @"^B\s"))
                    throw new NotSupportedException("Variable BPM event at line " + (i + 1));
                if (!parts.ContainsKey(active))
                {
                    string name = Get(h, "P" + active);
                    if (name.Length == 0) name = Get(h, "DUETSINGERP" + active);
                    parts.Add(active, new UltraStarVocalPart { PartNumber = active, SingerName = name });
                    pending.Add(active, new UltraStarPhrase());
                    lastStart.Add(active, long.MinValue);
                }
                var phrase = pending[active];
                var m = NotePattern.Match(line);
                if (m.Success)
                {
                    var n = new UltraStarNote
                    {
                        Type = m.Groups[1].Value[0],
                        StartBeat = long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                        Length = long.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                        Pitch = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture),
                        Lyric = m.Groups[5].Value
                    };
                    if (n.Length <= 0 || n.StartBeat < lastStart[active])
                        throw new InvalidDataException("Invalid or out-of-order note in P" + active + " at line " + (i + 1));
                    lastStart[active] = n.StartBeat;
                    phrase.Notes.Add(n);
                    continue;
                }
                m = BreakPattern.Match(line);
                if (m.Success)
                {
                    if (m.Groups[1].Success) phrase.EndBeat = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    if (phrase.Notes.Count > 0) parts[active].Phrases.Add(phrase);
                    pending[active] = new UltraStarPhrase();
                    continue;
                }
                throw new InvalidDataException("Unsupported UltraStar event at line " + (i + 1) + ": " + line);
            }
            foreach (var entry in pending)
                if (entry.Value.Notes.Count > 0) parts[entry.Key].Phrases.Add(entry.Value);
            // Old unversioned P3 means shared P1/P2; named P3 or versioned P3 is independent.
            UltraStarVocalPart shared;
            if (sharedLegacy && parts.TryGetValue(3, out shared) && shared.NoteCount > 0)
            {
                for (int voice = 1; voice <= 2; voice++)
                {
                    UltraStarVocalPart part;
                    if (!parts.TryGetValue(voice, out part))
                    {
                        string name = Get(h, "P" + voice);
                        if (name.Length == 0) name = Get(h, "DUETSINGERP" + voice);
                        part = new UltraStarVocalPart { PartNumber = voice, SingerName = name };
                        parts.Add(voice, part);
                    }
                    part.Phrases.AddRange(shared.Phrases);
                    part.Phrases.Sort((x, y) => x.Notes[0].StartBeat.CompareTo(y.Notes[0].StartBeat));
                }
                parts.Remove(3);
                song.Warnings.Add("Legacy unversioned P3 interpreted as shared P1/P2 vocals.");
            }
            song.VocalParts.AddRange(parts.Values.Where(v => v.NoteCount > 0));
            if (song.VocalParts.Count > 3)
                throw new NotSupportedException("cPlayer supports at most three independent UltraStar voices.");
            if (!ended && song.FormatMajor != 2) song.Warnings.Add("Chart has no E terminator.");
            if (song.NoteCount == 0) throw new InvalidDataException("No UltraStar vocal notes found.");
            return song;
        }

        private static long Tick(UltraStarSong song, long beat)
        {
            double ms = song.BeatToMilliseconds(beat);
            return checked((long)Math.Round(ms, MidpointRounding.AwayFromZero));
        }

        // Existing cPlayer ProcessLine joins hyphenated lyric tokens and removes '+' and '#'.
        private static string MidiLyric(IList<UltraStarNote> notes, int i)
        {
            var n = notes[i];
            string lyric = n.Lyric.Trim();

            if (n.IsSlide) return n.IsTalkie ? "+#" : "+";

            // UltraStar literal hyphens must remain visible in Rock Band.
            lyric = lyric.Replace("-", "=");

            // Check for a word boundary after the current syllable.
            bool wordBoundary = n.Lyric.Length > 0 &&
                char.IsWhiteSpace(n.Lyric[n.Lyric.Length - 1]);

            int j = i + 1;

            // Preserve whitespace carried by melisma notes.
            while (j < notes.Count && notes[j].IsSlide)
            {
                string slide = notes[j].Lyric;

                if (slide.Length > 0 &&
                    (char.IsWhiteSpace(slide[0]) ||
                     char.IsWhiteSpace(slide[slide.Length - 1])))
                {
                    wordBoundary = true;
                }

                j++;
            }

            // Check whether the next actual syllable starts a new word.
            if (j < notes.Count && notes[j].Lyric.Length > 0)
            {
                if (char.IsWhiteSpace(notes[j].Lyric[0]))
                {
                    wordBoundary = true;
                }

                if (!wordBoundary && lyric.Length > 0 &&
                    !lyric.EndsWith("=", StringComparison.Ordinal))
                {
                    lyric += "-";
                }
            }

            if (n.IsTalkie) lyric += "#";

            return lyric;
        }

        private static void AddNote(List<MidiEvent> track, int pitch, long start, long end)
        {
            var note = new NoteOnEvent(start, 1, pitch, 100, checked((int)Math.Max(1L, end - start)));
            track.Add(note); track.Add(note.OffEvent);
        }

        private static void Finish(MidiEventCollection midi, List<MidiEvent> track)
        {
            var sorted = track.OrderBy(e => e.AbsoluteTime)
                .ThenBy(e => e.CommandCode == MidiCommandCode.NoteOff ? 0 : 1).ToList();
            sorted.Add(new MetaEvent(MetaEventType.EndTrack, 0, sorted.Last().AbsoluteTime));
            midi.AddTrack(sorted);
        }

        // Returns true on success. Invalid input throws with diagnostic details.
        public static bool CreateMidi(UltraStarSong song, string outputPath)
        {
            if (song == null) throw new ArgumentNullException("song");
            if (string.Equals(Path.GetFullPath(outputPath), song.ChartFile, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("MIDI output cannot overwrite the source chart.");
            var midi = new MidiEventCollection(1, PPQN);
            var conductor = new List<MidiEvent> { new NAudio.Midi.TempoEvent(1000000, 0) };
            Finish(midi, conductor);
            WriteVocalTrack(midi, song, song.VocalParts[0], "PART VOCALS", true);
            if (song.IsDuet)
                for (int i = 0; i < song.VocalParts.Count; i++)
                    WriteVocalTrack(midi, song, song.VocalParts[i], "HARM" + (i + 1), i != 0);
            MidiFile.Export(outputPath, midi);
            return true;
        }

        private static void WriteVocalTrack(MidiEventCollection midi, UltraStarSong song,
            UltraStarVocalPart part, string trackName, bool reportWarnings)
        {
            var vocal = new List<MidiEvent> { new TextEvent(trackName, MetaEventType.SequenceTrackName, 0) };
            int folded = 0, clipped = 0, skipped = 0, shortened = 0;
            long previousEnd = 0;
            for (int p = 0; p < part.Phrases.Count; p++)
            {
                var phrase = part.Phrases[p];
                var notes = phrase.Notes;
                long first = long.MaxValue, last = 0;
                for (int i = 0; i < notes.Count; i++)
                {
                    var n = notes[i];
                    long start = Tick(song, n.StartBeat), end = Tick(song, checked(n.StartBeat + n.Length));
                    if (end <= 0) { skipped++; continue; }
                    if (start < 0) { start = 0; clipped++; }
                    if (start < previousEnd) throw new InvalidDataException("Overlapping UltraStar notes at beat " + n.StartBeat);
                    end = Math.Max(start + 1, end);
                    // A sub-ms quantization collision is resolved by shortening the earlier note.
                    if (i + 1 < notes.Count)
                    {
                        long next = Tick(song, notes[i + 1].StartBeat);
                        if (next > start && next < end && n.StartBeat + n.Length <= notes[i + 1].StartBeat)
                        { end = next; shortened++; }
                    }
                    long pitch = (long)n.Pitch + 60;
                    if (pitch < 36 || pitch > 84)
                    {
                        if (n.IsTalkie) pitch = 60;
                        else { pitch = 60 + ((pitch % 12 + 12) % 12); folded++; }
                    }
                    AddNote(vocal, (int)pitch, start, end);
                    string lyric = MidiLyric(notes, i);
                    if (lyric.Length > 0) vocal.Add(new TextEvent(lyric, MetaEventType.Lyric, start));
                    first = Math.Min(first, start); last = Math.Max(last, end); previousEnd = end;
                }
                if (first == long.MaxValue) continue;
                long phraseEnd = phrase.EndBeat.HasValue ? Math.Max(last, Tick(song, phrase.EndBeat.Value)) : last;
                if (p + 1 < part.Phrases.Count)
                    phraseEnd = Math.Max(last, Math.Min(phraseEnd, Math.Max(0, Tick(song, part.Phrases[p + 1].Notes[0].StartBeat))));
                AddNote(vocal, 105, first, phraseEnd);
            }
            if (vocal.Count == 1) throw new InvalidDataException("No notes remain at or after audio start.");
            if (reportWarnings && folded > 0) song.Warnings.Add(folded + " pitched notes octave-folded into cPlayer's 36-84 MIDI range.");
            if (reportWarnings && clipped + skipped > 0) song.Warnings.Add("Negative timing: " + clipped + " notes clipped, " + skipped + " skipped.");
            if (reportWarnings && shortened > 0) song.Warnings.Add(shortened + " notes shortened due to rounding.");
            Finish(midi, vocal);
        }
    }
}
