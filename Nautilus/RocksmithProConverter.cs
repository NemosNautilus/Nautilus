using Nautilus;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// Rocksmith 2014 PC instrument SNG reader. Binary layout reference:
// https://github.com/sandiz/psarcjs/blob/master/src/sngparser.ts
public static class RocksmithProConverter
{
    private sealed class Chord { public int[] Frets; public string Name; }
    private sealed class Raw
    {
        public float Time;
        public float Sustain;
        public float Bend;

        public int String;
        public int Fret;

        public int Slide;
        public int UnpitchedSlide;

        public int LeftHand;
        public int Tap;
        public int PickDirection;
        public int Slap;
        public int Pluck;
        public int Vibrato;

        public uint Mask;
        public uint Flags;

        public uint ChordId;
        public uint ChordNoteId;
        public uint PhraseId;
        public uint Iteration;
    }
    private static void Advance(BinaryReader r, long n)
    {
        if (n < 0 || n > r.BaseStream.Length - r.BaseStream.Position) throw new InvalidDataException("Truncated SNG.");
        r.BaseStream.Position += n;
    }
    private static int Count(BinaryReader r, int size)
    {
        uint n = r.ReadUInt32();
        if (n > int.MaxValue || (long)n * size > r.BaseStream.Length - r.BaseStream.Position) throw new InvalidDataException("Invalid SNG count.");
        return (int)n;
    }
    private static void Skip(BinaryReader r, int size) { Advance(r, (long)Count(r, size) * size); }
    private static string Text(BinaryReader r, int n) { return Encoding.UTF8.GetString(r.ReadBytes(n)).Split('\0')[0]; }
    private static ProInstrumentTrack Empty(string name, int strings)
    {
        return new ProInstrumentTrack
        {
            Name = name,
            StringCount = strings,
            FretCount = 24,
            Tuning = strings == 4 ? new[] { 28, 33, 38, 43 } : new[] { 40, 45, 50, 55, 59, 64 }
        };
    }
    public static bool ReadProInstruments(
        string folder,
        out ProInstrumentTrack guitar,
        out ProInstrumentTrack bass,
        out ProInstrumentTrack rhythm)
    {
        guitar = ReadArrangement(
            folder, "lead", "Pro Guitar", 6);

        bass = ReadArrangement(
            folder, "bass", "Pro Bass", 4);

        rhythm = ReadArrangement(
            folder, "rhythm", "Pro Rhythm", 6);

        return guitar.ChartedNotes.Count > 0 ||
               bass.ChartedNotes.Count > 0 ||
               rhythm.ChartedNotes.Count > 0;
    }

    private static ProInstrumentTrack ReadArrangement(
        string folder, string suffix,
        string name, int strings)
    {
        var track = Empty(name, strings);

        try
        {
            string path = Path.Combine(
                folder, suffix + ".sng");

            if (!File.Exists(path))
                return track;

            track.SourceTrack = path;

            Parse(
                RocksmithConverter2014.DecodeSng(
                    File.ReadAllBytes(path)),
                track);

            return track;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                "Rocksmith " + suffix + ": " + ex);

            return Empty(name, strings);
        }
    }

    private sealed class ChordTechniques
    {
        public uint[] Masks = new uint[6];

        public float[] BendStrengths = new float[6];

        public int[] Slides = new int[6];

        public int[] UnpitchedSlides = new int[6];

        public int[] Vibrato = new int[6];
    }

    private sealed class Section
    {
        public string Name;
        public uint Number;
        public float Start;
        public float End;

    }
    private static void Parse(byte[] bytes, ProInstrumentTrack track)
    {
        var chords = new List<Chord>();
        var selected = new List<Raw>();
        var chordTechniques = new List<ChordTechniques>();
        var phrases = new List<Phrase>();
        var phraseIterations = new List<PhraseIteration>();
        var sections = new List<Section>();
        var arpeggioFingerprints = new List<Fingerprint>();
        using (var r = new BinaryReader(new MemoryStream(bytes, false)))
        {
            // Beat records remain unchanged.
            Skip(r, 16);

            // Read native phrase definitions.
            int phraseCount = Count(r, 44);

            for (int i = 0; i < phraseCount; i++)
            {
                var phrase = new Phrase
                {
                    IsSolo = r.ReadByte() != 0
                };

                // Disparity, ignore, padding,
                // maximum difficulty and iteration links.
                Advance(r, 11);

                phrase.Name = Text(r, 32);

                phrases.Add(phrase);
            }
            int n = Count(r, 72);
            for (int i = 0; i < n; i++)
            {
                Advance(r, 4);
                var c = new Chord { Frets = new int[6] };
                for (int j = 0; j < 6; j++) c.Frets[j] = r.ReadSByte();
                Advance(r, 30); c.Name = Text(r, 32); chords.Add(c);
            }
            int chordTechniqueCount = Count(r, 2376);

            for (int i = 0; i < chordTechniqueCount; i++)
            {
                var techniques = new ChordTechniques();

                // Individual string technique masks.
                for (int str = 0; str < 6; str++)
                {
                    techniques.Masks[str] = r.ReadUInt32();
                }

                // Each string contains 32 bend point slots,
                // followed by the number of valid bend points.
                for (int str = 0; str < 6; str++)
                {
                    var strengths = new float[32];

                    for (int b = 0; b < 32; b++)
                    {
                        r.ReadSingle(); // Bend point time.

                        strengths[b] = r.ReadSingle();

                        Advance(r, 4); // Additional bend data.
                    }

                    uint validPoints = r.ReadUInt32();

                    if (validPoints > 32)
                    {
                        throw new InvalidDataException(
                            "Invalid Rocksmith chord bend count.");
                    }

                    float maxBend = 0f;

                    for (int b = 0; b < validPoints; b++)
                    {
                        float strength = strengths[b];

                        if (!float.IsNaN(strength) &&
                            !float.IsInfinity(strength))
                        {
                            maxBend = Math.Max(maxBend, strength);
                        }
                    }

                    techniques.BendStrengths[str] = maxBend;
                }

                // Individual pitched slide destinations.
                for (int str = 0; str < 6; str++)
                {
                    techniques.Slides[str] = r.ReadSByte();
                }

                // Individual unpitched slide destinations.
                for (int str = 0; str < 6; str++)
                {
                    techniques.UnpitchedSlides[str] = r.ReadSByte();
                }

                // Individual vibrato strengths.
                for (int str = 0; str < 6; str++)
                {
                    techniques.Vibrato[str] = r.ReadInt16();
                }

                chordTechniques.Add(techniques);
            }
            if (r.ReadUInt32() != 0) throw new InvalidDataException("Expected instrument SNG, not vocals.");
            var difficulty = new List<uint>();

            n = Count(r, 24);

            for (int i = 0; i < n; i++)
            {
                var iteration = new PhraseIteration
                {
                    PhraseId = r.ReadUInt32(),

                    Start = r.ReadSingle(),

                    End = r.ReadSingle()
                };

                // Skip the two lower difficulty selections.
                Advance(r, 8);

                iteration.Difficulty = r.ReadUInt32();

                phraseIterations.Add(iteration);

                // Preserve existing difficulty selection.
                difficulty.Add(iteration.Difficulty);
            }
            Skip(r, 16);
            n = Count(r, 8);
            for (int i = 0; i < n; i++) { Advance(r, 4); Skip(r, 4); }
            Skip(r, 260); // Actions
            Skip(r, 260); // Events
            Skip(r, 8);   // Tones
            Skip(r, 8);   // DNA

            int sectionCount = Count(r, 88);

            for (int i = 0; i < sectionCount; i++)
            {
                var section = new Section
                {
                    Name = Text(r, 32),
                    Number = r.ReadUInt32(),
                    Start = r.ReadSingle(),
                    End = r.ReadSingle()
                };

                // Phrase iteration IDs and string masks.
                Advance(r, 44);

                sections.Add(section);
            }
            n = Count(r, 4);
            for (int level = 0; level < n; level++)
            {
                uint d = r.ReadUInt32();

                Skip(r, 28); // Anchors.
                Skip(r, 12); // Anchor extensions.

                Skip(r, 20); // Ordinary chord fingerprints.

                // Dedicated arpeggio fingerprints.
                int arpeggioCount = Count(r, 20);

                for (int a = 0; a < arpeggioCount; a++)
                {
                    var fingerprint = new Fingerprint
                    {
                        ChordId = r.ReadUInt32(),
                        Difficulty = d,
                        Start = r.ReadSingle(),
                        End = r.ReadSingle()
                    };

                    Advance(r, 8);

                    arpeggioFingerprints.Add(fingerprint);
                }
                int count = Count(r, 67);
                for (int i = 0; i < count; i++)
                {
                    var note = new Raw();

                    // Native technique bitmask and flags.
                    note.Mask = r.ReadUInt32();
                    note.Flags = r.ReadUInt32();

                    Advance(r, 4); // Note hash.

                    note.Time = r.ReadSingle();

                    note.String = r.ReadSByte();
                    note.Fret = r.ReadSByte();

                    Advance(r, 2); // Anchor fret and width.

                    note.ChordId = r.ReadUInt32();
                    note.ChordNoteId = r.ReadUInt32();

                    note.PhraseId = r.ReadUInt32();
                    note.Iteration = r.ReadUInt32();

                    // Fingerprint IDs and linked-note indices.
                    Advance(r, 10);

                    note.Slide = r.ReadSByte();
                    note.UnpitchedSlide = r.ReadSByte();

                    note.LeftHand = r.ReadSByte();
                    note.Tap = r.ReadSByte();
                    note.PickDirection = r.ReadSByte();
                    note.Slap = r.ReadSByte();
                    note.Pluck = r.ReadSByte();

                    note.Vibrato = r.ReadInt16();

                    note.Sustain = r.ReadSingle();
                    note.Bend = r.ReadSingle();

                    // Variable-length bend curve.
                    // We'll parse these separately in a later phase.
                    Skip(r, 12);

                    if (note.Iteration >= difficulty.Count)
                    {
                        throw new InvalidDataException(
                            "Invalid phrase iteration.");
                    }

                    // Preserve our existing highest-difficulty selection.
                    if (d == difficulty[(int)note.Iteration])
                    {
                        selected.Add(note);
                    }
                }
                Skip(r, 4); Skip(r, 4); Skip(r, 4);
            }
            Advance(r, 40); // Score fields, first beat, start time.

            int capo = r.ReadSByte();

            track.CapoFret = Math.Max(0, capo);

            Advance(r, 32); // Last conversion date.
            Advance(r, 6);  // Part and song length.
            int tunings = Count(r, 2);
            if (tunings < track.StringCount) throw new InvalidDataException("Missing tuning.");
            for (int i = 0; i < tunings; i++) { int offset = r.ReadInt16(); if (i < track.StringCount) track.Tuning[i] += offset; }
            Advance(r, 12);
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Unexpected SNG trailing data.");
        }
        var names = new Dictionary<double, string>();
        foreach (var raw in selected.OrderBy(x => x.Time))
        {
            if (float.IsNaN(raw.Time) || float.IsInfinity(raw.Time) || raw.Time < 0 || float.IsNaN(raw.Sustain) || float.IsInfinity(raw.Sustain) || raw.Sustain < 0) throw new InvalidDataException("Invalid note timing.");
            if (raw.ChordId != uint.MaxValue)
            {
                if (raw.ChordId >= chords.Count) throw new InvalidDataException("Invalid chord ID.");
                var chord = chords[(int)raw.ChordId];

                ChordTechniques techniques = null;

                if (raw.ChordNoteId != uint.MaxValue)
                {
                    if (raw.ChordNoteId >= chordTechniques.Count)
                    {
                        throw new InvalidDataException(
                            "Invalid Rocksmith chord note ID.");
                    }

                    techniques =
                        chordTechniques[(int)raw.ChordNoteId];
                }

                for (int i = 0; i < track.StringCount; i++)
                {
                    if (chord.Frets[i] < 0)
                        continue;

                    Add(
                        track,
                        raw,
                        i,
                        chord.Frets[i],
                        false,
                        techniques);
                }
                if (!string.IsNullOrWhiteSpace(chord.Name)) names[raw.Time] = chord.Name;
            }
            else if (raw.String >= 0 && raw.String < track.StringCount && raw.Fret >= 0) Add(track, raw, raw.String, raw.Fret, true);
        }
        track.ChartedNotes = track.ChartedNotes.OrderBy(x => x.NoteStart).ThenBy(x => x.StringIndex).ToList();
        foreach (var group in track.ChartedNotes.GroupBy(x => x.NoteStart))
        {
            var notes = group.GroupBy(x => x.StringIndex).Select(x => x.OrderByDescending(y => y.NoteEnd).First()).ToList();
            var ev = new ProInstrumentEvent { NoteStart = group.Key, NoteEnd = notes.Max(x => x.NoteEnd), Ticks = notes[0].Ticks, Notes = notes };
            string name;
            if (ev.IsChord && names.TryGetValue(group.Key, out name)) ev.AuthoredChordName = name;
            if (ev.IsChord) ev.ChordName = ProChordNames.GetChordName(ev, track.Tuning, track.CapoFret);
            track.Events.Add(ev);
        }
        track.ChartedNotes = track.Events.SelectMany(x => x.Notes).ToList();
        ReadRocksmithSolos(track, phrases, phraseIterations);
        // Fallback for charts without native solo flags.
        if (track.Solos.Count == 0 && track.StringCount == 6) //default to no bass solo unless explicitly marked on the flag
        {
            ReadRocksmithSectionSolos(track, sections);
        }
        BuildRocksmithArpeggios(
            track,
            chords,
            arpeggioFingerprints,
            phraseIterations);
    }

    private static void BuildRocksmithArpeggios(
    ProInstrumentTrack track,
    List<Chord> chords,
    List<Fingerprint> fingerprints,
    List<PhraseIteration> iterations)
    {
        track.ArpeggioShapes.Clear();
        track.Arpeggios.Clear();

        if (track.ChartedNotes.Count == 0)
            return;

        var shapes = new List<ProArpeggioShape>();

        foreach (var fp in fingerprints)
        {
            if (fp.ChordId >= chords.Count)
                continue;

            if (float.IsNaN(fp.Start) ||
                float.IsInfinity(fp.Start) ||
                float.IsNaN(fp.End) ||
                float.IsInfinity(fp.End) ||
                fp.Start < 0 ||
                fp.End <= fp.Start)
            {
                continue;
            }

            var chord = chords[(int)fp.ChordId];

            int[] frets = chord.Frets
                .Take(track.StringCount)
                .ToArray();

            // A fingering guide must contain at least
            // two usable strings.
            if (frets.Count(f => f >= 0) < 2)
                continue;

            string chordName = chord.Name ?? "";

            // Calculate a name if none was authored.
            if (string.IsNullOrWhiteSpace(chordName))
            {
                var chordEvent = new ProInstrumentEvent();

                for (int str = 0; str < frets.Length; str++)
                {
                    if (frets[str] < 0)
                        continue;

                    chordEvent.Notes.Add(
                        new ProInstrumentNote
                        {
                            StringIndex = str,
                            Fret = frets[str]
                        });
                }

                chordName = ProChordNames.GetChordName(
                    chordEvent, track.Tuning, track.CapoFret);
            }

            foreach (var iteration in iterations)
            {
                // Same difficulty selection as playable notes.
                if (iteration.Difficulty != fp.Difficulty)
                    continue;

                if (iteration.End <= fp.Start ||
                    iteration.Start >= fp.End)
                {
                    continue;
                }

                double start = Math.Max(
                    fp.Start, iteration.Start);

                double end = Math.Min(
                    fp.End, iteration.End);

                if (end <= start)
                    continue;

                shapes.Add(new ProArpeggioShape
                {
                    Start = start,
                    End = end,
                    ChordName = chordName,
                    Frets = frets
                });
            }
        }

        // Merge consecutive portions of identical hand shapes.
        foreach (var shape in shapes
            .OrderBy(s => s.Start)
            .ThenBy(s => s.End))
        {
            var previous =
                track.ArpeggioShapes.LastOrDefault();

            if (previous != null &&
                shape.Start <= previous.End + 0.001 &&
                previous.Frets.SequenceEqual(shape.Frets) &&
                previous.ChordName == shape.ChordName)
            {
                previous.End = Math.Max(
                    previous.End, shape.End);
            }
            else
            {
                track.ArpeggioShapes.Add(shape);
            }
        }

        // Populate our existing arpeggio marker collection.
        foreach (var shape in track.ArpeggioShapes)
        {
            track.Arpeggios.Add(new SpecialMarker
            {
                MarkerBegin = shape.Start,
                MarkerEnd = shape.End
            });
        }
    }

    private sealed class Fingerprint
    {
        public uint ChordId;
        public uint Difficulty;

        public float Start;
        public float End;
    }

    private static bool IsSoloName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        return name.IndexOf(
            "solo",
            StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void ReadRocksmithSectionSolos(
    ProInstrumentTrack track,
    List<Section> sections)
    {
        if (track.ChartedNotes.Count == 0)
            return;

        foreach (var section in sections)
        {
            if (!IsSoloName(section.Name))
                continue;

            double start = section.Start;
            double end = section.End;

            if (double.IsNaN(start) ||
                double.IsInfinity(start) ||
                double.IsNaN(end) ||
                double.IsInfinity(end) ||
                start < 0 ||
                end <= start)
            {
                continue;
            }

            bool hasNotes = track.ChartedNotes.Any(n =>
                !n.IsGhost &&
                n.NoteStart >= start &&
                n.NoteStart < end);

            if (!hasNotes)
                continue;

            track.Solos.Add(new SpecialMarker
            {
                MarkerBegin = start,
                MarkerEnd = end
            });
        }
    }

    private static void ReadRocksmithSolos(
    ProInstrumentTrack track,
    List<Phrase> phrases,
    List<PhraseIteration> iterations)
    {
        track.Solos.Clear();

        if (track.ChartedNotes.Count == 0)
            return;

        foreach (var iteration in iterations.OrderBy(x => x.Start))
        {
            if (iteration.PhraseId >= phrases.Count)
                continue;

            var phrase = phrases[(int)iteration.PhraseId];

            if (!phrase.IsSolo)
                continue;

            double start = iteration.Start;
            double end = iteration.End;

            if (double.IsNaN(start) ||
                double.IsInfinity(start) ||
                double.IsNaN(end) ||
                double.IsInfinity(end) ||
                start < 0 ||
                end <= start)
            {
                continue;
            }

            // Merge consecutive solo phrases into
            // one continuous solo region.
            var previous = track.Solos.LastOrDefault();

            if (previous != null &&
                start <= previous.MarkerEnd + 0.001)
            {
                previous.MarkerEnd = Math.Max(
                    previous.MarkerEnd, end);
            }
            else
            {
                track.Solos.Add(new SpecialMarker
                {
                    MarkerBegin = start,
                    MarkerEnd = end
                });
            }
        }
    }

    private const uint RS_FRETHANDMUTE = 0x00000008;
    private const uint RS_TREMOLO = 0x00000010;
    private const uint RS_HARMONIC = 0x00000020;
    private const uint RS_PALMMUTE = 0x00000040;
    private const uint RS_SLAP = 0x00000080;
    private const uint RS_POP = 0x00000100;
    private const uint RS_HAMMERON = 0x00000200;
    private const uint RS_PULLOFF = 0x00000400;
    private const uint RS_SLIDE = 0x00000800;
    private const uint RS_BEND = 0x00001000;
    private const uint RS_TAP = 0x00004000;
    private const uint RS_PINCHHARMONIC = 0x00008000;
    private const uint RS_VIBRATO = 0x00010000;
    private const uint RS_MUTE = 0x00020000;
    private const uint RS_IGNORE = 0x00040000;
    private const uint RS_UNPITCHEDSLIDE = 0x00400000;
    private const uint RS_ACCENT = 0x04000000;
    private const uint RS_PARENT = 0x08000000;
    private const uint RS_CHILD = 0x10000000;
    private const uint RS_ARPEGGIO = 0x20000000;

    private static bool HasMask(uint mask, uint flag)
    {
        return (mask & flag) != 0;
    }

    private sealed class Phrase
    {
        public bool IsSolo;
        public string Name;
    }

    private sealed class PhraseIteration
    {
        public uint PhraseId;
        public float Start;
        public float End;
        public uint Difficulty;
    }

    private static void Add(
    ProInstrumentTrack track,
    Raw raw,
    int str,
    int fret,
    bool single,
    ChordTechniques techniques = null)
    {
        // Only inherit appropriate chord-wide techniques.
        uint mask = single
            ? raw.Mask
            : raw.Mask & (
                RS_FRETHANDMUTE |
                RS_MUTE |
                RS_PALMMUTE |
                RS_ACCENT |
                RS_IGNORE |
                RS_PARENT |
                RS_CHILD);

        int slide = single ? raw.Slide : -1;

        int unpitchedSlide =
            single ? raw.UnpitchedSlide : -1;

        float bend = single ? raw.Bend : 0f;

        int vibrato = single ? raw.Vibrato : 0;

        // Merge the individual string techniques.
        if (!single && techniques != null)
        {
            mask |= techniques.Masks[str];

            slide = techniques.Slides[str];

            unpitchedSlide =
                techniques.UnpitchedSlides[str];

            bend = techniques.BendStrengths[str];

            vibrato = techniques.Vibrato[str];
        }

        var note = new ProInstrumentNote
        {
            StringIndex = str,

            Fret = fret,

            NoteStart = raw.Time,

            NoteEnd =
                (double)raw.Time + raw.Sustain,

            Ticks = (long)Math.Round(
                raw.Time * 1000000.0),

            NativeNoteMask = mask,

            // Muting.
            IsMuted = HasMask(mask,
                RS_FRETHANDMUTE | RS_MUTE),

            IsPalmMuted =
                HasMask(mask, RS_PALMMUTE),

            // Articulation.
            IsAccent =
                HasMask(mask, RS_ACCENT),

            IsIgnored =
                HasMask(mask, RS_IGNORE),

            IsLinkedParent =
                HasMask(mask, RS_PARENT),

            IsLinkedChild =
                HasMask(mask, RS_CHILD),

            // HOPOs.
            IsHammerOn =
                HasMask(mask, RS_HAMMERON),

            IsPullOff =
                HasMask(mask, RS_PULLOFF),

            // Harmonics.
            IsHarmonic =
                HasMask(mask, RS_HARMONIC),

            IsPinchHarmonic =
                HasMask(mask, RS_PINCHHARMONIC),

            // Other techniques.
            IsTap =
                HasMask(mask, RS_TAP),

            IsTremolo =
                HasMask(mask, RS_TREMOLO),

            IsVibrato =
                HasMask(mask, RS_VIBRATO),

            VibratoStrength = vibrato,

            IsSlap =
                HasMask(mask, RS_SLAP),

            IsPop =
                HasMask(mask, RS_POP),

            IsBend =
                HasMask(mask, RS_BEND) ||
                bend > 0
        };

        note.IsHOPO =
            note.IsHammerOn || note.IsPullOff;

        if (note.IsBend &&
            bend > 0 &&
            !float.IsNaN(bend) &&
            !float.IsInfinity(bend))
        {
            note.NativeBendStrength = bend;
            note.BendAmount = bend;
        }

        // Pitched slide.
        if (slide >= 0 &&
            (single || HasMask(mask, RS_SLIDE)))
        {
            note.IsSlide = true;

            note.SlideToFret = slide;

            note.SlideDirection =
                Math.Sign(slide - fret);
        }

        // Unpitched slide.
        if (unpitchedSlide >= 0 &&
            HasMask(mask, RS_UNPITCHEDSLIDE))
        {
            note.IsSlide = true;

            note.IsUnpitchedSlide = true;

            note.UnpitchedSlideToFret =
                unpitchedSlide;

            if (note.SlideToFret < 0)
            {
                note.SlideDirection =
                    Math.Sign(unpitchedSlide - fret);
            }
        }

        track.ChartedNotes.Add(note);
    }

    public static void ExtractProInstruments(
    RocksmithPsarc archive, string outputFolder)
    {
        Directory.CreateDirectory(outputFolder);

        foreach (string arrangement in new[]
        {
        "lead", "bass", "rhythm"
    })
        {
            string outputFile = Path.Combine(
                outputFolder, arrangement + ".sng");

            // Prevent leftover charts from previous songs.
            if (File.Exists(outputFile))
                File.Delete(outputFile);

            var entry = archive.Files.FirstOrDefault(f =>
                f.Path.IndexOf("/generic/",
                    StringComparison.OrdinalIgnoreCase) >= 0 &&
                f.Path.EndsWith("_" + arrangement + ".sng",
                    StringComparison.OrdinalIgnoreCase));

            if (entry != null)
            {
                archive.ExtractFile(entry.Path, outputFile);
            }
        }
    }
}
