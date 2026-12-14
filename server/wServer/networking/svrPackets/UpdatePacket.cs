using wServer.realm.terrain;
using db;

namespace wServer.networking.svrPackets
{
    public class UpdatePacket : ServerPacket
    {
        public TileData[] Tiles { get; set; }
        public ObjectDef[] NewObjects { get; set; }
        public int[] RemovedObjectIds { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Update; }
        }

        public override Packet CreateInstance()
        {
            return new UpdatePacket();
        }

        protected override void Read(NReader rdr)
        {
            Tiles = new TileData[rdr.ReadCountCompressed(4)];
            int x = 0, y = 0;
            for (int i = 0; i < Tiles.Length; i++)
            {
                x += rdr.ReadCompressed();
                y += rdr.ReadCompressed();
                Tiles[i] = new TileData { X = (short) x, Y = (short) y, Tile = (Tile) rdr.ReadUInt16() };
            }

            NewObjects = new ObjectDef[rdr.ReadCountCompressed(12)];
            for (int i = 0; i < NewObjects.Length; i++)
                NewObjects[i] = ObjectDef.Read(rdr);

            RemovedObjectIds = new int[rdr.ReadCountCompressed(1)];
            for (int i = 0; i < RemovedObjectIds.Length; i++)
                RemovedObjectIds[i] = rdr.ReadCompressed();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteCompressed(Tiles.Length);
            int x = 0, y = 0;
            foreach (TileData i in Tiles)
            {
                wtr.WriteCompressed(i.X - x);
                wtr.WriteCompressed(i.Y - y);
                wtr.Write((ushort) i.Tile);
                x = i.X;
                y = i.Y;
            }
            wtr.WriteCompressed(NewObjects.Length);
            foreach (ObjectDef i in NewObjects)
            {
                i.Write(wtr);
            }
            wtr.WriteCompressed(RemovedObjectIds.Length);
            foreach (int i in RemovedObjectIds)
            {
                wtr.WriteCompressed(i);
            }
        }

        public struct TileData
        {
            public Tile Tile;
            public short X;
            public short Y;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
