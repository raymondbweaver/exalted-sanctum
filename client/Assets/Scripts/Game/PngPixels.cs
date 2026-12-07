using System;
using System.IO;
using System.IO.Compression;

namespace ExaltedSanctum.Game
{
    public static class PngPixels
    {
        private static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };

        public static bool Size(byte[] png, out int width, out int height)
        {
            width = height = 0;
            if (png == null || png.Length < 24) return false;
            for (int i = 0; i < 8; i++) if (png[i] != Signature[i]) return false;
            width = BigEndian(png, 16); height = BigEndian(png, 20);
            return width > 0 && height > 0;
        }

        public static bool Readable(byte[] png)
        {
            int w, h;
            if (!Size(png, out w, out h) || png.Length < 29) return false;
            int depth = png[24], colour = png[25], interlace = png[28];
            return depth == 8 && interlace == 0 && (colour == 6 || colour == 2 || colour == 3);
        }

        public static byte[] Decode(byte[] png, out int width, out int height)
        {
            if (!Readable(png)) { width = height = 0; return null; }
            Size(png, out width, out height);
            int colour = png[25];
            int channels = colour == 6 ? 4 : colour == 2 ? 3 : 1;
            byte[] palette = null, alpha = null;
            var idat = new MemoryStream();
            int pos = 8;
            while (pos + 8 <= png.Length)
            {
                int len = BigEndian(png, pos);
                if (len < 0 || pos + 12 + (long)len > png.Length) return null;
                uint type = (uint)BigEndian(png, pos + 4);
                int data = pos + 8;
                if (type == 0x49444154) idat.Write(png, data, len);
                else if (type == 0x504C5445) { palette = new byte[len]; Buffer.BlockCopy(png, data, palette, 0, len); }
                else if (type == 0x74524E53) { alpha = new byte[len]; Buffer.BlockCopy(png, data, alpha, 0, len); }
                else if (type == 0x49454E44) break;
                pos = data + len + 4;
            }
            if (colour == 3 && palette == null) return null;
            if (colour == 2 && alpha != null) return null;

            int stride = width * channels;
            var raw = new byte[(long)(stride + 1) * height];
            idat.Position = 2;
            using (var z = new DeflateStream(idat, CompressionMode.Decompress))
            {
                int got = 0;
                while (got < raw.Length) { int n = z.Read(raw, got, raw.Length - got); if (n <= 0) break; got += n; }
                if (got < raw.Length) return null;
            }

            var px = new byte[(long)width * height * 4];
            var prev = new byte[stride];
            var line = new byte[stride];
            for (int y = 0; y < height; y++)
            {
                int src = y * (stride + 1);
                int filter = raw[src++];
                Unfilter(filter, raw, src, line, prev, stride, channels);
                int dst = (height - 1 - y) * width * 4;
                if (channels == 4) Buffer.BlockCopy(line, 0, px, dst, stride);
                else if (channels == 3)
                    for (int x = 0, s = 0; x < width; x++, s += 3, dst += 4) { px[dst] = line[s]; px[dst + 1] = line[s + 1]; px[dst + 2] = line[s + 2]; px[dst + 3] = 255; }
                else
                    for (int x = 0; x < width; x++, dst += 4)
                    {
                        int i = line[x], p = i * 3;
                        if (p + 2 >= palette.Length) { px[dst] = px[dst + 1] = px[dst + 2] = 0; px[dst + 3] = 255; continue; }
                        px[dst] = palette[p]; px[dst + 1] = palette[p + 1]; px[dst + 2] = palette[p + 2];
                        px[dst + 3] = alpha != null && i < alpha.Length ? alpha[i] : (byte)255;
                    }
                var t = prev; prev = line; line = t;
            }
            return px;
        }

        private static void Unfilter(int filter, byte[] raw, int src, byte[] line, byte[] prev, int stride, int bpp)
        {
            switch (filter)
            {
                case 0: Buffer.BlockCopy(raw, src, line, 0, stride); break;
                case 1:
                    for (int i = 0; i < stride; i++) line[i] = (byte)(raw[src + i] + (i >= bpp ? line[i - bpp] : 0));
                    break;
                case 2:
                    for (int i = 0; i < stride; i++) line[i] = (byte)(raw[src + i] + prev[i]);
                    break;
                case 3:
                    for (int i = 0; i < stride; i++) line[i] = (byte)(raw[src + i] + (((i >= bpp ? line[i - bpp] : 0) + prev[i]) >> 1));
                    break;
                case 4:
                    for (int i = 0; i < stride; i++)
                    {
                        int a = i >= bpp ? line[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0;
                        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                        line[i] = (byte)(raw[src + i] + (pa <= pb && pa <= pc ? a : pb <= pc ? b : c));
                    }
                    break;
                default: throw new InvalidDataException("PNG filter " + filter);
            }
        }

        private static int BigEndian(byte[] b, int at) { return (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3]; }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
