using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// XPR2 header interpretation adapted from BFForever (PikminGuts92).
// Xbox 360 tiled address calculation as used by BFForever, credited there to UModel.
// See upstream projects for license and attribution information.
public static class GameTexture
{
    public static bool ConvertToPng(string xprPath, string pngPath)
    {
        try
        {
            using (var bitmap = Decode(xprPath))
                bitmap.Save(pngPath, ImageFormat.Png);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("BandFuse texture: " + ex);
            return false;
        }
    }

    public static Bitmap Decode(string xprPath)
    {
        byte[] d = File.ReadAllBytes(xprPath);
        if (d.Length < 32 || U32(d, 0) != 0x58505232)
            throw new InvalidDataException("Not an XPR2 file.");
        int header = checked((int)U32(d, 4) + 12);
        int size = checked((int)U32(d, 8));
        int count = checked((int)U32(d, 12));
        if (header < 32 || (long)header + size > d.Length || count != 1 || U32(d, 16) != 0x54583244)
            throw new InvalidDataException("Expected a single TX2D texture.");
        int info = checked((int)U32(d, 20) + 45);
        if (info < 0 || (long)info + 7 > header)
            throw new InvalidDataException("Invalid texture descriptor.");
        int start = checked(header + (U16(d, info) << 8));
        int format = d[info + 2];
        int height = (U16(d, info + 3) + 1) << 3;
        int width = (U16(d, info + 5) + 1) & 0x1fff;
        if (width <= 0 || height <= 0 || width > 8192 || height > 8192)
            throw new InvalidDataException("Invalid texture dimensions.");
        if (format != 0x52 && format != 0x53 && format != 0x54)
            throw new NotSupportedException("Unsupported texture format: " + format.ToString("X2"));
        return DecodeTexture(d, start, width, height,
    format, header + size, true);
    }

    private static Bitmap DecodeTexture(
    byte[] d, int start, int width, int height,
    int format, int dataEnd, bool xbox360)
    {
        int bpb = format == 0x52 ? 8 : 16;
        int bw = (width + 3) / 4, bh = (height + 3) / 4;
        byte[] pixels = new byte[checked(width * height * 4)];
        byte[] block = new byte[bpb];
        int[] colors = new int[4];
        int[] alpha = new int[8];
        for (int by = 0; by < bh; by++)
            for (int bx = 0; bx < bw; bx++)
            {
                int blockIndex = xbox360
                ? TiledOffset(bx, by, bw, bpb == 8 ? 3 : 4)
                : by * bw + bx;

                int pos = checked(start + blockIndex * bpb);

                if (pos < start || (long)pos + bpb > dataEnd)
                    throw new InvalidDataException("Texture block outside data.");

                if (xbox360)
                {
                    // Xbox 360 textures require byte swapping
                    for (int i = 0; i < bpb; i += 2)
                    {
                        block[i] = d[pos + i + 1];
                        block[i + 1] = d[pos + i];
                    }
                }
                else
                {
                    // Standard DDS textures are already in linear order
                    Buffer.BlockCopy(d, pos, block, 0, bpb);
                }
                int c = bpb - 8;
                int c0 = block[c] | (block[c + 1] << 8);
                int c1 = block[c + 2] | (block[c + 3] << 8);
                colors[0] = Rgb565(c0); colors[1] = Rgb565(c1);
                bool four = format != 0x52 || c0 > c1;
                colors[2] = Mix(colors[0], colors[1], four ? 2 : 1, 1);
                colors[3] = four ? Mix(colors[0], colors[1], 1, 2) : 0;
                uint indices = (uint)(block[c + 4] | block[c + 5] << 8 | block[c + 6] << 16 | block[c + 7] << 24);
                ulong abits = 0;
                if (format == 0x53)
                    for (int i = 0; i < 8; i++) abits |= (ulong)block[i] << (8 * i);
                if (format == 0x54)
                {
                    alpha[0] = block[0]; alpha[1] = block[1];
                    if (alpha[0] > alpha[1])
                        for (int i = 1; i <= 6; i++) alpha[i + 1] = ((7 - i) * alpha[0] + i * alpha[1]) / 7;
                    else
                    {
                        for (int i = 1; i <= 4; i++) alpha[i + 1] = ((5 - i) * alpha[0] + i * alpha[1]) / 5;
                        alpha[6] = 0; alpha[7] = 255;
                    }
                    for (int i = 0; i < 6; i++) abits |= (ulong)block[i + 2] << (8 * i);
                }
                for (int i = 0; i < 16; i++)
                {
                    int x = bx * 4 + i % 4, y = by * 4 + i / 4;
                    if (x >= width || y >= height) continue;
                    int ci = (int)((indices >> (2 * i)) & 3);
                    int rgb = colors[ci];
                    int a = format == 0x53 ? (int)((abits >> (4 * i)) & 15) * 17 :
                            format == 0x54 ? alpha[(int)((abits >> (3 * i)) & 7)] :
                            (!four && ci == 3 ? 0 : 255);
                    int p = (y * width + x) * 4;
                    pixels[p] = (byte)rgb; pixels[p + 1] = (byte)(rgb >> 8);
                    pixels[p + 2] = (byte)(rgb >> 16); pixels[p + 3] = (byte)a;
                }
            }
        var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        try
        {
            var bd = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < height; y++)
                    Marshal.Copy(pixels, y * width * 4, IntPtr.Add(bd.Scan0, y * bd.Stride), width * 4);
            }
            finally { bmp.UnlockBits(bd); }
            return bmp;
        }
        catch { bmp.Dispose(); throw; }
    }

    public static bool ConvertDdsToPng(
    string ddsPath, string pngPath)
    {
        try
        {
            using (var bitmap = DecodeDds(ddsPath))
            {
                bitmap.Save(pngPath, ImageFormat.Png);
            }

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                "DDS texture: " + ex);

            return false;
        }
    }

    public static Bitmap DecodeDds(string ddsPath)
    {
        return DecodeDds(File.ReadAllBytes(ddsPath));
    }

    public static bool ConvertDdsToPng(byte[] data, string pngPath)
    {
        try
        {
            using (var bitmap = DecodeDds(data))
            {
                bitmap.Save(pngPath, ImageFormat.Png);
            }

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                "DDS texture: " + ex);

            return false;
        }
    }

    public static Bitmap DecodeDds(byte[] d)
    {

        if (d.Length < 128 ||
            BitConverter.ToUInt32(d, 0) != 0x20534444)
        {
            throw new InvalidDataException("Not a DDS file.");
        }

        if (BitConverter.ToUInt32(d, 4) != 124 ||
            BitConverter.ToUInt32(d, 76) != 32)
        {
            throw new InvalidDataException("Invalid DDS header.");
        }

        int height = BitConverter.ToInt32(d, 12);
        int width = BitConverter.ToInt32(d, 16);

        if (width <= 0 || height <= 0 ||
            width > 8192 || height > 8192)
        {
            throw new InvalidDataException("Invalid DDS dimensions.");
        }

        uint pixelFlags = BitConverter.ToUInt32(d, 80);

        if ((pixelFlags & 0x4) == 0)
        {
            throw new NotSupportedException("Expected a FourCC-compressed DDS texture.");
        }

        string fourCC = System.Text.Encoding.ASCII.GetString(
            d, 84, 4);

        int format;

        switch (fourCC)
        {
            case "DXT1":
                format = 0x52;
                break;

            case "DXT3":
                format = 0x53;
                break;

            case "DXT5":
                format = 0x54;
                break;

            default:
                throw new NotSupportedException("Unsupported DDS format: " + fourCC);
        }

        int bpb = format == 0x52 ? 8 : 16;

        int dataSize = checked(
            ((width + 3) / 4) *
            ((height + 3) / 4) * bpb);

        int dataEnd = checked(128 + dataSize);

        if (dataEnd > d.Length)
        {
            throw new InvalidDataException("Incomplete DDS texture data.");
        }

        return DecodeTexture(d, 128, width, height,
            format, dataEnd, false);
    }

    private static int U16(byte[] d, int p) { return d[p] << 8 | d[p + 1]; }
    private static uint U32(byte[] d, int p) { return (uint)d[p] << 24 | (uint)d[p + 1] << 16 | (uint)d[p + 2] << 8 | d[p + 3]; }
    private static int Rgb565(int n)
    {
        int r = (n >> 11) & 31, g = (n >> 5) & 63, b = n & 31;
        return ((r << 3 | r >> 2) << 16) | ((g << 2 | g >> 4) << 8) | (b << 3 | b >> 2);
    }
    private static int Mix(int a, int b, int wa, int wb)
    {
        int r = (((a >> 16 & 255) * wa + (b >> 16 & 255) * wb) / (wa + wb));
        int g = (((a >> 8 & 255) * wa + (b >> 8 & 255) * wb) / (wa + wb));
        int bl = (((a & 255) * wa + (b & 255) * wb) / (wa + wb));
        return r << 16 | g << 8 | bl;
    }
    private static int TiledOffset(
    int x, int y, int width, int logBpb)
    {
        int aligned = (width + 31) & ~31;

        int macro = ((x >> 5) +
            (y >> 5) * (aligned >> 5)) << (logBpb + 7);

        int micro = ((x & 7) +
            ((y & 6) << 2)) << logBpb;

        int o = macro +
            ((micro & ~15) << 1) +
            (micro & 15) +
            ((y & 8) << (3 + logBpb)) +
            ((y & 1) << 4);

        return (((o & ~511) << 3) +
            ((y & 16) << 7) +
            ((o & 448) << 2) +
            (((((y & 8) >> 2) + (x >> 3)) & 3) << 6) +
            (o & 63)) >> logBpb;
    }
}
