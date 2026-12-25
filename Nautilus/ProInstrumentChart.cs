using Nautilus;
using System.Collections.Generic;

namespace Nautilus
{
    public class ProArpeggioShape
    {
        public double Start { get; set; }
        public double End { get; set; }

        public string ChordName { get; set; } = "";

        // -1 means the string is not part of the shape.
        // 0 means an open string.
        public int[] Frets { get; set; }
    }

    public class ProInstrumentNote
    {
        public bool IsHammerOn { get; set; }
        public bool IsPullOff { get; set; }

        public bool IsUnpitchedSlide { get; set; }
        public int UnpitchedSlideToFret { get; set; } = -1;

        public bool IsLinkedParent { get; set; }
        public bool IsLinkedChild { get; set; }

        public bool IsIgnored { get; set; }

        // Preserve the original Rocksmith technique mask.
        public uint NativeNoteMask { get; set; }

        public int VibratoStrength { get; set; }
        public bool IsWideVibrato { get; set; }
        public bool IsBendRelease { get; set; }
        public bool IsPreBend { get; set; }
        public bool IsHoldBend { get; set; }

        public bool IsExtendedNote { get; set; }
        public bool IsTappedHarmonic { get; set; }

        public bool IsSlideIn { get; set; }
        public bool IsSlideOut { get; set; }

        public int FingerNumber { get; set; } = -1;

        public float? NativeBendStrength { get; set; }

        public int StringIndex { get; set; }
        public int Fret { get; set; }

        public double NoteStart { get; set; }
        public double NoteEnd { get; set; }

        public double NoteLength
        {
            get { return NoteEnd - NoteStart; }
        }

        public bool IsBend { get; set; }
        public bool IsPinchHarmonic { get; set; }

        // -1 = slide down, 0 = unspecified, 1 = slide up
        public int SlideDirection { get; set; }

        public bool IsReverseSlide { get; set; }

        public long Ticks { get; set; }

        public bool IsMuted { get; set; }
        public bool IsGhost { get; set; }
        public bool IsHOPO { get; set; }
        public bool IsHarmonic { get; set; }
        public bool IsPalmMuted { get; set; }
        public bool IsSlide { get; set; }
        public bool IsTap { get; set; }

        public bool HasOD { get; set; }

        public int SlideToFret { get; set; } = -1;

        // Preserve the original RB3 information
        public int MidiChannel { get; set; }
        public int MidiVelocity { get; set; }

        public bool IsVibrato { get; set; }
        public bool IsTremolo { get; set; }
        public bool IsTrill { get; set; }

        public bool IsSlap { get; set; }
        public bool IsPop { get; set; }
        public bool IsAccent { get; set; }

        // Null means the source format does not specify
        // the exact bend amount in semitones.
        public float? BendAmount { get; set; }
    }

    public class ProInstrumentEvent
    {
        public bool IsArpeggio { get; set; }
        public bool IsTremolo { get; set; }
        public bool IsTrill { get; set; }
        public bool IsSolo { get; set; }
        public double NoteStart { get; set; }
        public double NoteEnd { get; set; }
        public long Ticks { get; set; }

        public int ChordRoot { get; set; } = -1;
        public bool HideChordName { get; set; }
        public bool PreferFlats { get; set; }
        public bool IsSlashChord { get; set; }

        public string AuthoredChordName { get; set; } = "";

        public string ChordName { get; set; } = "";

        public List<ProInstrumentNote> Notes { get; set; }
            = new List<ProInstrumentNote>();

        public bool IsChord
        {
            get { return Notes.Count > 1; }
        }
    }

    public class ProInstrumentTrack
    {
        public List<SpecialMarker> Tremolos { get; set; }
    = new List<SpecialMarker>();

        public List<SpecialMarker> Trills { get; set; }
            = new List<SpecialMarker>();
        public List<ProArpeggioShape> ArpeggioShapes { get; set; }
    = new List<ProArpeggioShape>();
        public int CapoFret { get; set; } = 0;
        public string Name { get; set; }
        public int StringCount { get; set; }
        public int FretCount { get; set; }

        public int[] Tuning { get; set; }

        public List<SpecialMarker> Arpeggios { get; set; }
            = new List<SpecialMarker>();

        public string SourceTrack { get; set; }

        public List<ProInstrumentNote> ChartedNotes { get; set; }
            = new List<ProInstrumentNote>();

        public List<ProInstrumentEvent> Events { get; set; }
            = new List<ProInstrumentEvent>();

        public List<SpecialMarker> Overdrive { get; set; }
            = new List<SpecialMarker>();

        public List<SpecialMarker> Solos { get; set; }
            = new List<SpecialMarker>();
    }
}