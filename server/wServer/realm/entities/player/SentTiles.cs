namespace wServer.realm.entities
{
    internal sealed class SentTiles
    {
        private const int Shift = 6, Side = 1 << Shift, Mask = Side - 1;
        private readonly byte[][] blocks;
        private readonly int blocksWide;
        public readonly int Width, Height;

        public SentTiles(int width, int height)
        {
            Width = width;
            Height = height;
            blocksWide = (width + Mask) >> Shift;
            blocks = new byte[blocksWide * ((height + Mask) >> Shift)][];
        }

        public byte this[int x, int y]
        {
            get
            {
                var b = blocks[(y >> Shift) * blocksWide + (x >> Shift)];
                return b == null ? (byte)0 : b[((y & Mask) << Shift) | (x & Mask)];
            }
            set
            {
                int i = (y >> Shift) * blocksWide + (x >> Shift);
                var b = blocks[i];
                if (b == null)
                {
                    if (value == 0) return;
                    blocks[i] = b = new byte[Side * Side];
                }
                b[((y & Mask) << Shift) | (x & Mask)] = value;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
