using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

// Xbox 360 Rock Revolution, August 3 prototype. Call on a worker thread.
// Decode returns role -> PCM WAV path. Caller owns the returned scratch files.
// Pass the path of s####.fsb, not the _FE or _Drums bank.
public static class RockRevolutionAudio
{
    private static string FFmpegPath
    {
        get
        {
            var bundled = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "bin", "ffmpeg.exe");

            return File.Exists(bundled)
                ? bundled
                : "ffmpeg.exe";
        }
    }

    public static Dictionary<string, string> Decode(
    string mainBank, string scratch)
    {
        string id = Path.GetFileNameWithoutExtension(mainBank);

        if (!Regex.IsMatch(id, @"^s[0-9]{4}$",
                RegexOptions.IgnoreCase) ||
            !string.Equals(Path.GetExtension(mainBank), ".fsb",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Expected s####.fsb", "mainBank");
        }

        string drums = Path.Combine(
            Path.GetDirectoryName(Path.GetFullPath(mainBank)),
            id + "_Drums.fsb");

        string dir = Path.Combine(
            Path.GetFullPath(scratch),
            id + "-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(dir);

        var files = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        var jobs = new List<Action>();

        try
        {
            ReadBank(mainBank, dir, files, jobs);
            ReadBank(drums, dir, files, jobs);

            if (files.Count != 4)
                throw new InvalidDataException(
                    "Expected four distinct stems.");

            // Decode all four stems concurrently
            Parallel.Invoke(jobs.ToArray());

            foreach (string path in files.Values)
            {
                DeleteTemp(Path.ChangeExtension(path, ".xma"));
            }

            return files;
        }
        catch
        {
            foreach (string path in files.Values)
            {
                DeleteTemp(path);
                DeleteTemp(Path.ChangeExtension(path, ".xma"));
            }

            try
            {
                Directory.Delete(dir);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            throw;
        }
    }

    static void DeleteTemp(string path)
    {
        try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    static string Role(string name)
    {
        string stem = Path.GetFileNameWithoutExtension(name);
        switch (stem.Substring(stem.LastIndexOf('_') + 1).ToLowerInvariant())
        {
            case "bass": return "bass";
            case "guitar": case "guitars": return "guitar";
            case "drum": case "drums": case "livedrums": return "drums";
            case "mixminus": return "backing";
            default: throw new InvalidDataException("Unknown stem: " + name);
        }
    }

    static void ReadBank(string path, string dir,
    Dictionary<string, string> files, List<Action> jobs)
    {
        using (var r = new BinaryReader(File.OpenRead(path)))
        {
            var s = r.BaseStream;
            if (r.ReadUInt32() != 0x33425346) throw new InvalidDataException("Expected FSB3.");
            int count = r.ReadInt32();
            long data = 24L + r.ReadUInt32();
            long end = data + r.ReadUInt32();
            if (count < 1 || count > 4 || end > s.Length || r.ReadUInt32() != 0x30001 || r.ReadUInt32() != 0)
                throw new InvalidDataException("Unsupported bank: " + path);
            long header = 24;
            for (int i = 0; i < count; i++)
            {
                s.Position = header;
                int size = r.ReadUInt16();
                if (size < 80 || header + size > data) throw new InvalidDataException("Invalid sample header.");
                string name = Encoding.ASCII.GetString(r.ReadBytes(30)).Split('\0')[0];
                int frames = r.ReadInt32();
                int bytes = r.ReadInt32();
                s.Position = header + 48;
                uint mode = r.ReadUInt32();
                int rate = r.ReadInt32();
                s.Position = header + 62;
                if (r.ReadUInt16() != 2 || mode != 0x1002040 || (rate != 48000 && rate != 44100) ||
                    frames <= 0 || bytes <= 0 || bytes % 2048 != 0 || data + bytes > end)
                    throw new InvalidDataException("Unsupported XMA parameters: " + name);
                string role = Role(name);
                string wav = Path.Combine(dir, role + ".wav");
                string xma = Path.Combine(dir, role + ".xma");
                files.Add(role, wav);
                s.Position = data;
                try
                {
                    using (var w = new BinaryWriter(File.Open(xma, FileMode.CreateNew)))
                    {
                        // RIFF with a 32-byte XMA1 format block, one stereo stream.
                        w.Write(0x46464952); w.Write(checked(bytes + 52));
                        w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(32);
                        w.Write((ushort)0x165); w.Write((ushort)16); w.Write(0);
                        w.Write((ushort)1); w.Write((byte)0); w.Write((byte)2);
                        w.Write(0); w.Write(rate); w.Write(0); w.Write(0);
                        w.Write((byte)0); w.Write((byte)2); w.Write((ushort)3);
                        w.Write(0x61746164); w.Write(bytes);
                        byte[] buffer = new byte[65536];
                        for (int left = bytes; left > 0;)
                        {
                            int n = s.Read(buffer, 0, Math.Min(left, buffer.Length));
                            if (n == 0) throw new EndOfStreamException();
                            w.Write(buffer, 0, n);
                            left -= n;
                        }
                    }
                    jobs.Add(() =>
                    {
                        var start = new ProcessStartInfo(FFmpegPath,
                            "-nostdin -v error -xerror -n -i \"" + xma +
                            "\" -c:a pcm_s16le -bitexact \"" + wav + "\"")
                        {
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardError = true
                        };

                        using (var p = Process.Start(start))
                        {
                            string error = p.StandardError.ReadToEnd();

                            p.WaitForExit();

                            if (p.ExitCode != 0)
                                throw new InvalidDataException(
                                    name + ": " + error);
                        }

                        // Validate decoded sample count
                        long actual = (new FileInfo(wav).Length - 44) / 4;

                        if (actual != frames)
                            throw new InvalidDataException(
                                name + ": expected " + frames +
                                ", got " + actual);
                    });
                }
                catch
                {
                    DeleteTemp(xma);
                    throw;
                }
                header += size;
                data += bytes;
            }
        }
    }

    public static bool IsFFmpegAvailable()
    {
        try
        {
            using (var process = Process.Start(new ProcessStartInfo
            {
                FileName = FFmpegPath,
                Arguments = "-version",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            }))
            {
                process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return process.ExitCode == 0;
            }
        }
        catch
        {
            return false;
        }
    }
}
