using System.IO;
using System.IO.Compression;

namespace db
{
    public static class Zlib
    {
        public static byte[] Compress(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true))
                    z.Write(data, 0, data.Length);
                return ms.ToArray();
            }
        }

        public static byte[] Decompress(byte[] data)
        {
            using (var z = new ZLibStream(new MemoryStream(data), CompressionMode.Decompress))
            using (var ms = new MemoryStream())
            {
                z.CopyTo(ms, data.Length < 0x4000 ? 0x1000 : 0x10000);
                return ms.ToArray();
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
