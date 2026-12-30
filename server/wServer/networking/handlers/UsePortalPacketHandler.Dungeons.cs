using System.Collections.Generic;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        internal static readonly HashSet<ushort> Opens = new HashSet<ushort>
        {
            0x0703, 0x0712, 0x071c, 0x0704, 0x071d, 0x0753, 0x1756, 0x0750, 0x0720, 0x072f,
            0x071e, 0x0242,
            0x071b,
            0x0718,
            0x0719,
            0x5f34,
            0x075c,
            0x0798,
            0x070c,
            0x0734,
            0x071a,
            0x0733,
            0x3962,
            0xab56,
            0x0890,
            0xbd02,
            0x0739,
            0x0741,
            0x25b9,
            0x023e,
            0x184a,
            0x0d7b,
            0x0d89,
            0x075d,
            0x074a,
            0x011d,
            0x4b66,
            0x10a3,
            0x09fa,
            0x072e,
            0xb26f,
            0x5c8b,
            0x0137,
            0x6392,
            0x273a,
            0x65ee,
            0x3a0d,
            0x087c,
            0x2353,
            0x7466,
            0x369f,
            0x4fdf,
            0x65de, 0x6610, 0x660f, 0x65db, 0x52a, 0x52c, 0x52b, 0x529, 0xcb87, 0xcb88, 0x771, 0x2fb, 0x40e,
            0xc268,
            0xcad2,
            0xabd2,
            0x4550,
            0xc500,
            0xc119,
            0x7096,
            0xb217,
            0x074b,
            0x0730,
            0x2001,
            0x2291,
            0x9cfd,
            0x7fb8,
            0x3d72,
            0x0717,
            0x0742,
            0x246c,
            0x246b,
            0x5e2e,
            0x6d99,
            0xfe25,
            0x727e,
            0xf5a1,
            0xb024,
            0xb063,
            0x4c03,
            0xb013,
            0x3cce,
        };

        internal static readonly HashSet<ushort> WinterOnly = new HashSet<ushort> { 0x3cce };
#pragma warning disable CS0649
        internal static string WinterSetting;
#pragma warning restore CS0649

        internal static string SeasonRefusal(ushort portal, wServer.realm.RealmManager manager)
        {
            if (!WinterOnly.Contains(portal)) return null;
            bool winter = WinterSetting == null ? wServer.realm.Season.WinterActive : wServer.realm.Season.WinterAt(System.DateTime.UtcNow, WinterSetting);
            return winter ? null : manager.GameData.Portals[portal].DungeonName + " opens only in winter.";
        }

        internal static string NotInGame(string dungeon)
        {
            return dungeon + " is not in the game yet.";
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
