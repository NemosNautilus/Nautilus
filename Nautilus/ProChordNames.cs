using System.Collections.Generic;
using System.Linq;

namespace Nautilus
{
    public static class ProChordNames
    {
        private static readonly string[] Sharps =
        {
            "C", "C#", "D", "D#", "E", "F",
            "F#", "G", "G#", "A", "A#", "B"
        };

        private static readonly string[] Flats =
        {
            "C", "Db", "D", "Eb", "E", "F",
            "Gb", "G", "Ab", "A", "Bb", "B"
        };

        private static readonly Dictionary<int, string>
            ChordTypes = new Dictionary<int, string>
        {
            { Mask(0, 7), "5" },

            { Mask(0, 4, 7), "" },
            { Mask(0, 3, 7), "m" },

            { Mask(0, 3, 6), "dim" },
            { Mask(0, 4, 8), "aug" },

            { Mask(0, 2, 7), "sus2" },
            { Mask(0, 5, 7), "sus4" },

            { Mask(0, 4, 7, 9), "6" },
            { Mask(0, 3, 7, 9), "m6" },

            { Mask(0, 4, 7, 10), "7" },
            { Mask(0, 4, 7, 11), "maj7" },
            { Mask(0, 3, 7, 10), "m7" },
            { Mask(0, 3, 7, 11), "mMaj7" },

            { Mask(0, 3, 6, 9), "dim7" },
            { Mask(0, 3, 6, 10), "m7b5" },

            { Mask(0, 2, 4, 7), "add9" },
            { Mask(0, 2, 3, 7), "madd9" },

            { Mask(0, 2, 4, 7, 10), "9" },
            { Mask(0, 2, 4, 7, 11), "maj9" },
            { Mask(0, 2, 3, 7, 10), "m9" },

            { Mask(0, 5, 7, 10), "7sus4" },

            // Common voicings with omitted fifths.
            { Mask(0, 4, 10), "7" },
            { Mask(0, 4, 11), "maj7" },
            { Mask(0, 3, 10), "m7" },

            // Additional suspended chords
            { Mask(0, 2, 7, 10), "7sus2" },

            // Augmented and altered seventh chords
            { Mask(0, 4, 8, 10), "7#5" },
            { Mask(0, 4, 6, 10), "7b5" },
            { Mask(0, 4, 8, 11), "maj7#5" },

            // Sixth / ninth chords
            { Mask(0, 2, 4, 7, 9), "6/9" },

            // Extended chords
            { Mask(0, 2, 4, 5, 7, 10), "11" },
            { Mask(0, 2, 3, 5, 7, 10), "m11" },
            { Mask(0, 2, 4, 7, 9, 10), "13" },

            // Additional omitted-fifth voicings
            { Mask(0, 2, 4), "add9" },
            { Mask(0, 2, 3), "madd9" },
            { Mask(0, 2, 4, 10), "9" },
            { Mask(0, 2, 3, 10), "m9" },
            { Mask(0, 2, 4, 11), "maj9" },
            { Mask(0, 4, 9, 10), "13" }
        };

        private static int PitchClass(int pitch)
        {
            return ((pitch % 12) + 12) % 12;
        }

        private static bool TryGetChordSuffix(
        int[] pitches, int root, out string suffix)
        {
            int mask = Mask(pitches
                .Select(p => PitchClass(p - root))
                .ToArray());

            return ChordTypes.TryGetValue(
                mask, out suffix);
        }

        private static int Mask(params int[] notes)
        {
            int mask = 0;

            foreach (int note in notes)
                mask |= 1 << PitchClass(note);

            return mask;
        }

        public static string GetPitchName(
            int pitch, bool preferFlats = false)
        {
            return (preferFlats ? Flats : Sharps)
                [PitchClass(pitch)];
        }

        public static string GetChordName(
            ProInstrumentEvent chartEvent,
            int[] tuning, int capoFret = 0)
        {
            if (chartEvent.HideChordName)
                return "";

            if (!string.IsNullOrWhiteSpace(
                chartEvent.AuthoredChordName))
            {
                return chartEvent.AuthoredChordName;
            }

            if (tuning == null)
                return "";

            var notes = chartEvent.Notes
                .Where(n =>
                    !n.IsMuted &&
                    !n.IsGhost &&
                    n.Fret >= 0 &&
                    n.StringIndex >= 0 &&
                    n.StringIndex < tuning.Length)
                .OrderBy(n => n.StringIndex)
                .ToList();

            if (notes.Count < 2)
                return "";

            int[] pitches = notes
                .Select(n =>
                    tuning[n.StringIndex] +
                    (n.Fret == 0 ? capoFret : n.Fret))
                .ToArray();

            int bassPitch = PitchClass(pitches[0]);

            var chordPitches = chartEvent.IsSlashChord
                ? pitches.Skip(1).ToArray()
                : pitches;

            if (chordPitches.Length < 2)
                return "";

            int[] pitchClasses = chordPitches
                .Select(PitchClass)
                .Distinct()
                .ToArray();

            if (pitchClasses.Length < 2)
                return "";

            var candidates = new List<int>();

            // Prefer the authored root whenever available.
            if (chartEvent.ChordRoot >= 0)
            {
                candidates.Add(
                    PitchClass(chartEvent.ChordRoot));
            }
            else
            {
                candidates.Add(
                    PitchClass(chordPitches[0]));

                candidates.AddRange(pitchClasses);
            }

            foreach (int root in candidates.Distinct())
            {
                if (!TryGetChordSuffix(
                    pitchClasses, root, out string suffix))
                {
                    // Fallback when excluding the bass string
                    // prevents recognition of a slash chord.
                    if (!chartEvent.IsSlashChord ||
                        !TryGetChordSuffix(pitches, root, out suffix))
                    {
                        continue;
                    }
                }

                string name = GetPitchName(
                    root, chartEvent.PreferFlats)
                    + suffix;

                if (chartEvent.IsSlashChord &&
                    bassPitch != root)
                {
                    name += "/" + GetPitchName(
                        bassPitch,
                        chartEvent.PreferFlats);
                }

                return name;
            }

            // Unknown chord: show frets without
            // assigning a potentially incorrect name.
            return "";
        }
    }
}