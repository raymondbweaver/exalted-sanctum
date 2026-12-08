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
                z.CopyTo(ms);
                return ms.ToArray();
            }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
