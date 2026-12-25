using Nautilus.Cysharp.Collections;
using Nautilus.Sng;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System;

namespace Nautilus
{
    public static class SngDecode
    {
        public static async Task DecodeSng(
    Stream sngStream, string folderOutPath)
        {
            using (var sngFile = SngSerializer.LoadSngFile(sngStream))
            {
                var root = Path.GetFullPath(folderOutPath);

                Directory.CreateDirectory(root);

                var rootPrefix = root.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;

                SerializeMetadata(
                    sngFile, Path.Combine(root, "song.ini"));

                foreach (var pair in sngFile.Files)
                {
                    var relative = pair.Key.Replace('\\', '/');

                    var filePath = Path.GetFullPath(
                        Path.Combine(root, relative));

                    if (!filePath.StartsWith(
                        rootPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException(
                            "Invalid SNG archive path: " + pair.Key);
                    }

                    Directory.CreateDirectory(
                        Path.GetDirectoryName(filePath));

                    await pair.Value.WriteToFileAsync(filePath)
                        .ConfigureAwait(true);
                }
            }
        }

        private static void SerializeMetadata(SngFile sngFile, string savePath)
        {
            KnownKeys.ValidateKeys(sngFile.Metadata);

            IniFile iniFile = new IniFile();
            foreach (KeyValuePair<string, string> pair in sngFile.Metadata) // ✅ Fix: Explicitly use KeyValuePair
            {
                string key = pair.Key;   // ✅ Fix: Extract key explicitly
                string value = pair.Value; // ✅ Fix: Extract value explicitly

                iniFile.SetString("song", key, value);
            }

            iniFile.Save(savePath);
        }
    }
}
