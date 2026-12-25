using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NAudio.Midi;

public class RockRevolutionSong
{
    public string SongID;
    public string Artist;
    public string Title;
    public int Year;

    public int GuitarDifficulty;
    public int BassDifficulty;
    public int DrumsDifficulty;

    public int PreviewStart;
    public int PreviewEnd;
    public int Length;

    public double BPM;

    public string Gender;
    public string FSBPath;
    public string MIDIPath;

    public static bool IsSongFile(string path)
    {
        string file = Path.GetFileName(path) ?? "";

        if (Regex.IsMatch(file, @"^s[0-9]{4}\.lua$",
            RegexOptions.IgnoreCase))
        {
            return true;
        }

        // Hidden song in the August 3, 2008 prototype
        return file.Equals("s1024.fsb",
                   StringComparison.OrdinalIgnoreCase)
            && !File.Exists(Path.ChangeExtension(path, ".lua"))
            && File.Exists(Path.ChangeExtension(path, null) + "_Drums.fsb")
            && IsKnown1024(path);
    }

    private static bool IsKnown1024(string path)
    {
        const string hash = "267B2436E896B6EBA51B7F13479BDA79ABF4491574B486F34CD527C194E55F68";

        try
        {
            using (var stream = File.OpenRead(path))
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                return stream.Length == 10046928 &&
                    BitConverter.ToString(sha.ComputeHash(stream))
                        .Replace("-", "") == hash;
            }
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static double ReadBpm(string path)
    {
        if (!File.Exists(path)) return 120.0;

        var midi = new MidiFile(path, false);
        var track = midi.Events[0];

        int ppq = midi.DeltaTicksPerQuarterNote;

        if (ppq <= 0 || track.Count == 0)
            return 120.0;

        long end = track.Max(e => e.AbsoluteTime);
        long last = 0;

        double elapsed = 0;
        int tempo = 500000;

        foreach (var change in track.OfType<TempoEvent>())
        {
            elapsed += (change.AbsoluteTime - last)
                * (double)tempo / ppq;

            last = change.AbsoluteTime;

            if (change.MicrosecondsPerQuarterNote > 0)
                tempo = change.MicrosecondsPerQuarterNote;
        }

        elapsed += (end - last) * (double)tempo / ppq;

        return elapsed > 0
            ? Math.Round(60000000.0 * end / ppq / elapsed, 2)
            : 120.0;
    }

    public static RockRevolutionSong Read(string lua)
    {
        var root = Path.ChangeExtension(Path.GetFullPath(lua), null);
        var id = Path.GetFileName(root);

        var bin = Path.Combine(Path.GetDirectoryName(root),
            "English_" + id + "_Strings.bin");

        var luaPath = root + ".lua";

        // Removed song from the August 3, 2008 prototype.
        // Audio and charts remain on disc, but metadata is missing.
        if (id.Equals("s1024", StringComparison.OrdinalIgnoreCase) &&
            (!File.Exists(luaPath) || !File.Exists(bin)) &&
            IsKnown1024(root + ".fsb"))
        {
            return new RockRevolutionSong
            {
                SongID = id,
                Artist = "The Smashing Pumpkins",
                Title = "Bullet with Butterfly Wings",
                Year = 1995,
                Gender = "male",

                // Estimated from comparable Expert charts
                GuitarDifficulty = 4,
                BassDifficulty = 3,
                DrumsDifficulty = 3,

                PreviewStart = 47560,
                PreviewEnd = 62773,

                FSBPath = root + ".fsb",
                MIDIPath = root + "_control.mid",

                BPM = ReadBpm(root + "_control.mid"),

                Length = Math.Max(
                    BankLength(root + ".fsb"),
                    BankLength(root + "_Drums.fsb"))
            };
        }

        var names = File.ReadAllText(bin, Encoding.UTF8).Split('\0');

        if (names.Length < 2 ||
            string.IsNullOrWhiteSpace(names[0]) ||
            string.IsNullOrWhiteSpace(names[1]))
        {
            throw new InvalidDataException("Missing artist or title for " + id);
        }

        var text = File.ReadAllText(luaPath);

        string Field(string key)
        {
            var m = Regex.Match(text,
                @"(?m)^[ \t]*" + key + @"\s*=\s*([^\r\n-]+)");

            if (!m.Success)
                throw new InvalidDataException(id + ": missing " + key);

            return m.Groups[1].Value.Trim();
        }

        int[] Values(string key)
        {
            return Field(key)
                .Trim('{', '}', ' ')
                .Split(',')
                .Select(int.Parse)
                .ToArray();
        }

        int TimeMs(string key)
        {
            var t = Values(key);
            return checked((t[0] * 60 + t[1]) * 1000 + t[2]);
        }

        return new RockRevolutionSong
        {
            SongID = id,
            Artist = names[0].Trim(),
            Title = names[1].Trim(),
            Year = int.Parse(Field("Year")),

            Gender = Field("SingerSex") == "Sex.kFemale"
                ? "female"
                : "male",

            GuitarDifficulty = Values("GuitarDifficulty").Last(),
            BassDifficulty = Values("BassDifficulty").Last(),
            DrumsDifficulty = Values("DrumDifficulty").Last(),

            PreviewStart = TimeMs("PreviewStartTime"),
            PreviewEnd = TimeMs("PreviewStopTime"),
            BPM = ReadBpm(root + "_control.mid"),

            FSBPath = root + ".fsb",
            MIDIPath = root + "_control.mid",

            Length = Math.Max(
                BankLength(root + ".fsb"),
                BankLength(root + "_Drums.fsb"))
        };
    }

    private static int BankLength(string path)
    {
        using (var r = new BinaryReader(File.OpenRead(path)))
        {
            if (r.ReadUInt32() != 0x33425346)
                throw new InvalidDataException(path);

            int count = r.ReadInt32();
            long end = 24L + r.ReadUInt32();

            if (count < 1 || count > 4 ||
                end + r.ReadUInt32() > r.BaseStream.Length)
            {
                throw new InvalidDataException(path);
            }

            long offset = 24;
            int length = 0;

            for (int i = 0; i < count; i++)
            {
                r.BaseStream.Position = offset;

                int size = r.ReadUInt16();

                if (size < 80 || offset + size > end)
                    throw new InvalidDataException(path);

                r.BaseStream.Position = offset + 32;
                int samples = r.ReadInt32();

                r.BaseStream.Position = offset + 52;
                int rate = r.ReadInt32();

                if (samples <= 0 || rate <= 0)
                    throw new InvalidDataException(path);

                length = Math.Max(length,
                    checked((int)Math.Round(samples * 1000.0 / rate)));

                offset += size;
            }

            return length;
        }
    }
}