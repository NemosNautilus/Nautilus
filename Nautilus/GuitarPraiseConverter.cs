using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NAudio.Midi;
using System.Globalization;
using Un4seen.Bass;
using System.Runtime.InteropServices;

public static class GuitarPraiseConverter
{
    public sealed class GuitarPraiseSong
    {
        public string SongID { get; internal set; }
        public string Title { get; internal set; }
        public string Artist { get; internal set; }
        public string Album { get; internal set; }
        public string Source { get; internal set; }

        public string DirectoryPath { get; internal set; }
        public string MasterPath { get; internal set; }

        public string BackingAudioPath { get; internal set; }
        public string GuitarAudioPath { get; internal set; }
        public string BassAudioPath { get; internal set; }

        public string GuitarChartPath { get; internal set; }
        public string BassChartPath { get; internal set; }

        public string LyricsPath { get; internal set; }
        public string AlbumArtPath { get; internal set; }
        public string PreviewPath { get; internal set; }

        public int Year { get; internal set; }
        public int LengthMs { get; internal set; }
    }

    private static Dictionary<string, XElement> _songDatabase;

    private const int MidiPPQN = 1000;
    private const int MidiTempo = 1000000;
    private const int DefaultNoteLengthMs = 50;

    public static int GetAudioLengthMs(string path)
    {
        byte[] data = DecodeAudio(path);

        GCHandle handle = GCHandle.Alloc(
            data, GCHandleType.Pinned);

        int stream = 0;

        try
        {
            stream = Bass.BASS_StreamCreateFile(
                handle.AddrOfPinnedObject(),
                0L,
                data.LongLength,
                BASSFlag.BASS_STREAM_DECODE);

            if (stream == 0)
            {
                throw new InvalidOperationException(
                    "BASS error: " +
                    Bass.BASS_ErrorGetCode());
            }

            long bytes = Bass.BASS_ChannelGetLength(stream);

            if (bytes < 0)
                return 0;

            double seconds =
                Bass.BASS_ChannelBytes2Seconds(
                    stream, bytes);

            return seconds > 0
                ? (int)Math.Round(seconds * 1000.0)
                : 0;
        }
        finally
        {
            if (stream != 0)
                Bass.BASS_StreamFree(stream);

            if (handle.IsAllocated)
                handle.Free();
        }
    }

    private static int GetMidiPitch(string token)
    {
        switch (token.ToLowerInvariant())
        {
            case "left": return 96;
            case "down": return 97;
            case "up": return 98;
            case "right": return 99;
            case "five": return 100;
            default: return -1;
        }
    }

    private static XDocument LoadChartXml(string path)
    {
        string text = File.ReadAllText(path);

        text = text
            .Replace("version='1.1'", "version='1.0'")
            .Replace("version=\"1.1\"", "version=\"1.0\"");

        // Repair unescaped ampersands if present.
        text = Regex.Replace(
            text,
            @"&(?!amp;|lt;|gt;|quot;|apos;|#\d+;|#x[0-9a-fA-F]+;)",
            "&amp;");

        return XDocument.Parse(text);
    }

    private static void ReadInstrumentChart(
    string path,
    List<MidiEvent> track)
    {
        if (string.IsNullOrEmpty(path) ||
            !File.Exists(path))
        {
            return;
        }

        var doc = LoadChartXml(path);

        if (doc.Root == null)
            return;

        int noteCount = 0;
        int chordCount = 0;
        int sustainCount = 0;

        foreach (var entry in doc.Root.Elements())
        {
            if (!TryReadMilliseconds(
                entry.Element("target"), out long start))
            {
                continue;
            }

            if (start < 0)
                continue;

            long end = start + DefaultNoteLengthMs;

            bool sustain = TryReadMilliseconds(
                entry.Element("end"), out long authoredEnd)
                && authoredEnd > start;

            if (sustain)
                end = authoredEnd;

            string[] tokens = entry.Name.LocalName.Split(
                new[] { '_' },
                StringSplitOptions.RemoveEmptyEntries);

            var pitches = tokens
                .Select(GetMidiPitch)
                .Where(p => p >= 96 && p <= 100)
                .Distinct()
                .ToList();

            if (pitches.Count == 0)
                continue;

            foreach (int pitch in pitches)
            {
                AddNote(track, pitch, start, end);
                noteCount++;
            }

            if (pitches.Count > 1)
                chordCount++;

            if (sustain)
                sustainCount++;
        }
    }

    private static void ReadLyrics(
    string path,
    List<MidiEvent> track)
    {
        if (string.IsNullOrEmpty(path) ||
            !File.Exists(path))
        {
            return;
        }

        var doc = LoadChartXml(path);

        if (doc.Root == null)
            return;

        long start = -1;
        string text = "";

        int phraseCount = 0;

        foreach (var element in doc.Root.Elements())
        {
            switch (element.Name.LocalName.ToLowerInvariant())
            {
                case "show":

                    start = TryReadMilliseconds(
                        element, out long show)
                        ? show
                        : -1;

                    text = "";
                    break;

                case "text":

                    text = element.Value.Trim();
                    break;

                case "remove":

                    if (start >= 0 &&
                        !string.IsNullOrWhiteSpace(text) &&
                        TryReadMilliseconds(
                            element, out long end) &&
                        end > start)
                    {
                        // Vocal phrase marker.
                        AddNote(track, 105, start, end);

                        // Full lyric phrase.
                        track.Add(new TextEvent(
                            text,
                            MetaEventType.Lyric,
                            start));

                        phraseCount++;
                    }

                    start = -1;
                    text = "";
                    break;
            }
        }
    }

    public static bool CreateMidi(
    GuitarPraiseSong song,
    string output)
    {
        if (song == null)
            return false;

        try
        {
            var midi = new MidiEventCollection(
                1, MidiPPQN);

            var conductor = new List<MidiEvent>
        {
            new TextEvent(
                "TEMPO",
                MetaEventType.SequenceTrackName,
                0),

            new TempoEvent(MidiTempo, 0),

            new TimeSignatureEvent(
                0, 4, 2, 24, 8)
        };

            var guitar = new List<MidiEvent>
        {
            new TextEvent(
                "PART GUITAR",
                MetaEventType.SequenceTrackName,
                0)
        };

            var bass = new List<MidiEvent>
        {
            new TextEvent(
                "PART BASS",
                MetaEventType.SequenceTrackName,
                0)
        };

            var vocals = new List<MidiEvent>
        {
            new TextEvent(
                "PART VOCALS",
                MetaEventType.SequenceTrackName,
                0)
        };

            var events = new List<MidiEvent>
        {
            new TextEvent(
                "EVENTS",
                MetaEventType.SequenceTrackName,
                0)
        };

            ReadInstrumentChart(
                song.GuitarChartPath, guitar);

            ReadInstrumentChart(
                song.BassChartPath, bass);

            ReadLyrics(
                song.LyricsPath, vocals);

            long lastEvent = guitar
                .Concat(bass)
                .Concat(vocals)
                .Max(e => e.AbsoluteTime);

            long endTick = Math.Max(
                lastEvent, song.LengthMs);

            events.Add(new TextEvent(
                "[end]",
                MetaEventType.TextEvent,
                endTick));

            FinishTrack(midi, conductor);
            FinishTrack(midi, guitar);
            FinishTrack(midi, bass);
            FinishTrack(midi, vocals);
            FinishTrack(midi, events);

            MidiFile.Export(output, midi);

            return File.Exists(output);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Guitar Praise MIDI conversion failed: " + ex);
            return false;
        }
    }

    private static bool TryReadMilliseconds(
        XElement element,
        out long milliseconds)
    {
        milliseconds = 0;

        if (element == null)
            return false;

        return long.TryParse(
            element.Value.Trim(),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out milliseconds);
    }

    private static void AddNote(
    List<MidiEvent> track,
    int pitch,
    long start,
    long end)
    {
        int length = checked(
            (int)Math.Max(1, end - start));

        var note = new NoteOnEvent(
            start, 1, pitch, 100, length);

        track.Add(note);
        track.Add(note.OffEvent);
    }

    private static void FinishTrack(
        MidiEventCollection midi,
        List<MidiEvent> track)
    {
        var sorted = track
            .OrderBy(e => e.AbsoluteTime)
            .ThenBy(e =>
                e is NoteEvent &&
                !(e is NoteOnEvent) ? 0 : 1)
            .ToList();

        sorted.Add(new MetaEvent(
            MetaEventType.EndTrack,
            0,
            sorted.LastOrDefault()?.AbsoluteTime ?? 0));

        midi.AddTrack(sorted);
    }

    public static GuitarPraiseSong ReadSong(string path, bool calculateLength = true)
    {
        if (!File.Exists(path))
            return null;

        string songID = GetSongID(path);

        if (string.IsNullOrEmpty(songID))
            return null;

        string directory = Path.GetDirectoryName(
            Path.GetFullPath(path));

        string backingAudio = FindFile(
            directory,
            "GPM" + songID + ".dpo");

        if (backingAudio == null)
            return null;

        XElement metadata = null;

        if (_songDatabase != null)
        {
            _songDatabase.TryGetValue(
                songID, out metadata);
        }

        int year = 0;

        if (metadata != null)
        {
            int.TryParse(GetValue(metadata, "year"), out year);
        }

        var song = new GuitarPraiseSong
        {
            SongID = songID,

            Title = metadata != null
                ? GetValue(metadata, "title")
                : "Song " + songID,

            Artist = metadata != null
                ? GetValue(metadata, "artist")
                : "Unknown Artist",

            Album = metadata != null
                ? GetValue(metadata, "album")
                : "",

            Source = metadata != null
                ? GetValue(metadata, "source")
                : "Guitar Praise",

            DirectoryPath = directory,

            BackingAudioPath = backingAudio,

            GuitarAudioPath = FindAudio(
                directory, "GPG", songID),

            BassAudioPath = FindAudio(
                directory, "GPB", songID),

            GuitarChartPath = FindChart(
                directory, "GPG", songID),

            BassChartPath = FindChart(
                directory, "GPB", songID),

            LyricsPath = FindFile(
                directory,
                "GPL" + songID + ".xml"),

            AlbumArtPath = FindFile(
                directory,
                "GPK" + songID + ".jpg")
                ?? FindFile(
                    directory,
                    "GPC" + songID + ".png"),

            PreviewPath = FindFile(
                directory,
                "GPP" + songID + ".dpo"),

            Year = year,
            LengthMs = calculateLength
                ? GetAudioLengthMs(backingAudio)
                : 0
        };

        return song;
    }

    public static void LoadSongDatabase(string path)
    {
        var doc = XDocument.Load(path);

        _songDatabase = doc.Root
            .Elements("song")
            .Where(s => s.Attribute("id") != null)
            .ToDictionary(
                s => (string)s.Attribute("id"),
                s => s,
                StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsMainAudioFile(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        return Regex.IsMatch(
            Path.GetFileName(path),
            @"^GPM\d{5}\.dpo$",
            RegexOptions.IgnoreCase);
    }

    public static string GetSongID(string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        var match = Regex.Match(
            Path.GetFileName(path),
            @"^(?:GPM|GPP|GPG|GPB)(\d{5})(?:_\d+)?\.dpo$",
            RegexOptions.IgnoreCase);

        return match.Success
            ? match.Groups[1].Value
            : null;
    }

    private static string GetValue(
        XElement element, string name)
    {
        return ((string)element.Element(name) ?? "").Trim();
    }

    private static string FindFile(
        string directory, string filename)
    {
        if (string.IsNullOrWhiteSpace(filename) ||
            !Directory.Exists(directory))
        {
            return null;
        }

        string path = Path.Combine(
            directory, Path.GetFileName(filename));

        if (File.Exists(path))
            return path;

        return Directory
            .EnumerateFiles(directory)
            .FirstOrDefault(f =>
                string.Equals(
                    Path.GetFileName(f),
                    filename,
                    StringComparison.OrdinalIgnoreCase));
    }

    private static string FindAudio(
        string directory,
        string prefix,
        string songID)
    {
        // Use the original game's fallback variant first.
        foreach (int variant in new[] { 1, 0, 2, 3 })
        {
            string path = FindFile(
                directory,
                prefix + songID + "_" + variant + ".dpo");

            if (path != null)
                return path;
        }

        return null;
    }

    private static string FindChart(
        string directory,
        string prefix,
        string songID)
    {
        // Prefer Expert, falling back to lower
        // difficulties if necessary.
        for (int difficulty = 3;
             difficulty >= 0;
             difficulty--)
        {
            string path = FindFile(
                directory,
                prefix + songID + "_" +
                difficulty + ".xml");

            if (path != null)
                return path;
        }

        return null;
    }

    public static bool IsGuitarPraiseAudio(byte[] data)
    {
        return data != null &&
               data.Length >= 4 &&
               data[0] == 0x45 &&
               data[1] == 0x6D &&
               data[2] == 0x6D &&
               data[3] == 0x59;
    }

    public static byte[] DecodeAudio(string path)
    {
        byte[] data = File.ReadAllBytes(path);

        if (data.Length < 4)
        {
            throw new InvalidDataException(
                "Invalid Guitar Praise audio file.");
        }

        // Also accept an already decoded Ogg.
        if (data[0] == 'O' &&
            data[1] == 'g' &&
            data[2] == 'g' &&
            data[3] == 'S')
        {
            return data;
        }

        if (!IsGuitarPraiseAudio(data))
        {
            throw new InvalidDataException(
                "Unrecognized Guitar Praise audio: " +
                path);
        }

        // Decode in place to avoid allocating
        // a second large byte array.
        for (int i = 0; i < data.Length; i++)
        {
            data[i] ^= 0x0A;
        }

        return data;
    }
}