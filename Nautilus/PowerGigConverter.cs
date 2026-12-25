using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NAudio.Midi;

public static class PowerGigConverter
{
    private static readonly string[] Difficulties =
    {
        "easy", "medium", "hard", "expert"
    };

    private static readonly int[] DifficultyBases =
    {
        60, 72, 84, 96
    };

    private static readonly Dictionary<int, int> GuitarMap =
        new Dictionary<int, int>
    {
        { 60, -1 }, // Open
        { 62, 0 },  // Green
        { 64, 1 },  // Red
        { 65, 2 },  // Yellow
        { 67, 3 },  // Blue
        { 69, 4 }   // Orange
    };

    private static readonly Dictionary<int, int> DrumMap =
        new Dictionary<int, int>
    {
        { 69, 0 }, // Kick
        { 64, 1 }, // Red
        { 65, 2 }, // Yellow
        { 67, 3 }, // Blue
        { 62, 4 }  // Green
    };

    public static bool ConvertPowerGigMidi(
        string inputMidi,
        string outputMidi,
        string xmlFile)
    {
        if (!File.Exists(inputMidi))
            return false;

        var source = new MidiFile(inputMidi, false);
        int resolution = source.DeltaTicksPerQuarterNote;

        var output = new MidiEventCollection(1, resolution);

        // Preserve tempo map and time signatures
        var tempoTrack = output.AddTrack();

        for (int i = 0; i < source.Tracks; i++)
        {
            foreach (var ev in source.Events[i])
            {
                if (ev is TempoEvent || ev is TimeSignatureEvent)
                {
                    tempoTrack.Add(ev);
                }
            }
        }

        // Create Rock Band instrument tracks
        var guitarTrack = output.AddTrack();
        guitarTrack.Add(new TextEvent(
            "PART GUITAR", MetaEventType.SequenceTrackName, 0));

        var drumTrack = output.AddTrack();
        drumTrack.Add(new TextEvent(
            "PART DRUMS", MetaEventType.SequenceTrackName, 0));

        var sustainThresholds = GetSustainThresholds(
            xmlFile, resolution);

        for (int i = 0; i < Difficulties.Length; i++)
        {
            string difficulty = Difficulties[i];
            int baseNote = DifficultyBases[i];

            var guitar = FindTrack(
                source, "guitar_1_" + difficulty);

            var drums = FindTrack(
                source, "drums_1_" + difficulty);

            if (guitar != null)
            {
                ConvertGuitar(
                    guitar,
                    guitarTrack,
                    baseNote,
                    sustainThresholds[i],
                    resolution);
            }

            if (drums != null)
            {
                ConvertDrums(
                    drums,
                    drumTrack,
                    baseNote,
                    resolution);
            }
        }

        var vocals = FindTrack(source, "vocals_1_expert");

        if (vocals != null)
        {
            var vocalTrack = output.AddTrack();

            vocalTrack.Add(new TextEvent(
                "PART VOCALS",
                MetaEventType.SequenceTrackName, 0));

            ConvertVocals(vocals, vocalTrack);
        }

        output.PrepareForExport();

        MidiFile.Export(outputMidi, output);

        return File.Exists(outputMidi);
    }

    private static void ConvertVocals(
    IList<MidiEvent> source,
    IList<MidiEvent> output)
    {
        var notes = new List<VocalGem>();
        var phraseEnds = new List<long>();
        var lyrics = GetPowerGigLyrics(source);

        bool freestyle = false;

        // Collect phrase boundaries
        foreach (var ev in source.OfType<TextEvent>())
        {
            if (ev.MetaEventType == MetaEventType.TextEvent)
            {
                if (ev.Text.Trim() == "\\r" ||
                    ev.Text == "\r")
                {
                    phraseEnds.Add(ev.AbsoluteTime);
                }
            }
        }

        // Collect playable vocal notes
        foreach (var ev in source.OrderBy(e => e.AbsoluteTime)
            .ThenBy(e => e is ControlChangeEvent ? 0 : 1))
        {
            var cc = ev as ControlChangeEvent;

            if (cc != null)
            {
                if ((int)cc.Controller == 64)
                    freestyle = cc.ControllerValue != 0;

                continue;
            }

            var note = ev as NoteOnEvent;

            if (note == null ||
                note.Velocity == 0 ||
                note.OffEvent == null ||
                freestyle)
                continue;

            bool talky = note.NoteNumber == 0;

            if (!talky &&
                (note.NoteNumber < 36 ||
                 note.NoteNumber > 84))
                continue;

            string lyric;

            lyrics.TryGetValue(note.AbsoluteTime, out lyric);

            bool slide = string.IsNullOrEmpty(lyric) ||
                         lyric == "*";

            if (talky && slide)
                continue;

            notes.Add(new VocalGem
            {
                Time = note.AbsoluteTime,
                Length = Math.Max(1, note.NoteLength),
                Pitch = talky ? 60 : note.NoteNumber,
                Lyric = slide ? "+" : lyric,
                Talky = talky,
                Slide = slide
            });
        }

        // Export vocal pitches and lyrics
        foreach (var note in notes)
        {
            string lyric = note.Lyric;

            // Rock Band talky notation
            if (note.Talky && !lyric.EndsWith("#"))
                lyric += "#";

            AddNote(output,
                note.Time,
                note.Pitch,
                note.Length);

            output.Add(new TextEvent(
                lyric,
                MetaEventType.Lyric,
                note.Time));
        }

        AddVocalPhrases(notes, phraseEnds, output);
    }

    private static Dictionary<long, string> GetPowerGigLyrics(
    IList<MidiEvent> source)
    {
        var lyrics = new Dictionary<long, string>();

        foreach (var ev in source.OfType<TextEvent>())
        {
            if (ev.MetaEventType != MetaEventType.Lyric)
                continue;

            string raw = ev.Text;
            string lyric = raw.Trim();

            // Preserve slide markers and empty lyrics
            if (string.IsNullOrEmpty(lyric) || lyric == "*")
            {
                lyrics[ev.AbsoluteTime] = lyric;
                continue;
            }

            // Power Gig uses trailing spaces to mark word endings.
            // No trailing space means the next syllable is connected.
            bool continues = !char.IsWhiteSpace(raw[raw.Length - 1]);

            if (continues && !lyric.EndsWith("-"))
            {
                lyric += "-";
            }

            lyrics[ev.AbsoluteTime] = lyric;
        }

        return lyrics;
    }

    private static void AddVocalPhrases(
    List<VocalGem> notes,
    List<long> phraseEnds,
    IList<MidiEvent> output)
    {
        if (notes.Count == 0)
            return;

        phraseEnds = phraseEnds
            .Distinct()
            .OrderBy(t => t)
            .ToList();

        int index = 0;

        foreach (long boundary in phraseEnds)
        {
            int first = index;

            while (index < notes.Count &&
                   notes[index].Time <= boundary)
            {
                index++;
            }

            if (index == first)
                continue;

            AddVocalPhrase(
                notes, first, index, output);
        }

        // Handle remaining notes after the final boundary
        if (index < notes.Count)
        {
            AddVocalPhrase(
                notes, index, notes.Count, output);
        }
    }

    private static void AddVocalPhrase(
        List<VocalGem> notes,
        int first,
        int endExclusive,
        IList<MidiEvent> output)
    {
        // A continuation note shouldn't start a phrase
        while (first < endExclusive &&
               notes[first].Slide)
        {
            first++;
        }

        if (first >= endExclusive)
            return;

        long start = notes[first].Time;
        long end = start;

        for (int i = first; i < endExclusive; i++)
        {
            end = Math.Max(end, notes[i].End);
        }

        int length = (int)Math.Max(1, end - start);

        // Rock Band player 1 vocal phrase
        AddNote(output, start, 105, length);
    }

    private static IList<MidiEvent> FindTrack(
        MidiFile midi, string name)
    {
        for (int i = 0; i < midi.Tracks; i++)
        {
            foreach (var ev in midi.Events[i])
            {
                var text = ev as TextEvent;

                if (text != null &&
                    text.MetaEventType ==
                        MetaEventType.SequenceTrackName &&
                    string.Equals(text.Text, name,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return midi.Events[i];
                }
            }
        }

        return null;
    }

    private static int[] GetSustainThresholds(
        string xmlFile, int resolution)
    {
        var thresholds = new int[]
        {
            resolution,
            resolution,
            resolution,
            resolution
        };

        if (!File.Exists(xmlFile))
            return thresholds;

        var xml = XDocument.Load(xmlFile);

        var sustain = xml.Descendants("guitar")
            .Elements("sustain_threshold")
            .FirstOrDefault();

        if (sustain == null)
            return thresholds;

        for (int i = 0; i < Difficulties.Length; i++)
        {
            var attribute = sustain.Attribute(Difficulties[i]);

            int ticks;

            if (attribute != null &&
                int.TryParse(attribute.Value, out ticks))
            {
                thresholds[i] = (int)Math.Round(
                    ticks * resolution / 960.0);
            }
        }

        return thresholds;
    }

    private static void ConvertGuitar(
        IList<MidiEvent> source,
        IList<MidiEvent> output,
        int baseNote,
        int sustainThreshold,
        int resolution)
    {
        bool hopo = false;

        var hopoMarkers = new HashSet<long>();

        foreach (var ev in source.OrderBy(e => e.AbsoluteTime)
            .ThenBy(e => e is ControlChangeEvent ? 0 : 1))
        {
            var cc = ev as ControlChangeEvent;

            if (cc != null && (int)cc.Controller == 68)
            {
                hopo = cc.ControllerValue != 0;
                continue;
            }

            var note = ev as NoteOnEvent;

            if (note == null || note.Velocity == 0 ||
                note.OffEvent == null)
                continue;

            int mapped;

            if (!GuitarMap.TryGetValue(
                note.NoteNumber, out mapped))
                continue;

            int minLength = Math.Max(1, resolution / 32);

            int length = note.NoteLength < sustainThreshold
                ? minLength
                : note.NoteLength;

            AddNote(
                output,
                note.AbsoluteTime,
                baseNote + mapped,
                length);

            // Forced HOPO marker
            if (hopo && hopoMarkers.Add(note.AbsoluteTime))
            {
                AddNote(output, note.AbsoluteTime, baseNote + 5, minLength);
            }
        }
    }

    private static void ConvertDrums(
        IList<MidiEvent> source,
        IList<MidiEvent> output,
        int baseNote,
        int resolution)
    {
        int length = Math.Max(1, resolution / 32);

        foreach (var note in source.OfType<NoteOnEvent>())
        {
            if (note.Velocity == 0)
                continue;

            int mapped;

            if (!DrumMap.TryGetValue(
                note.NoteNumber, out mapped))
                continue;

            AddNote(
                output,
                note.AbsoluteTime,
                baseNote + mapped,
                length);
        }
    }

    private static void AddNote(
        IList<MidiEvent> track,
        long time,
        int pitch,
        int length)
    {
        var note = new NoteOnEvent(
            time, 1, pitch, 100, length);

        track.Add(note);
        track.Add(note.OffEvent);
    }

    private sealed class VocalGem
    {
        public long Time;
        public int Length;
        public int Pitch;
        public string Lyric;
        public bool Talky;
        public bool Slide;

        public long End
        {
            get { return Time + Length; }
        }
    }
}