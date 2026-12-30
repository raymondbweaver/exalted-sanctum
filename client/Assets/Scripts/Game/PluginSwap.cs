using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{

    public sealed partial class GameData
    {
        internal void SwapPlugins()
        {
            var gone = new List<int>();
            foreach (var o in Objects) if (PluginAssets.IsObject(o.Key) && PluginAssets.IsNamed(o.Value.Id)) gone.Add(o.Key);
            foreach (int type in gone) { ObjectsById.Remove(Objects[type].Id); Objects.Remove(type); Forge.Remove(type); }
            SkinOrder.RemoveAll(gone.Contains);
            CoverNamed.Clear();
            gone.Clear();
            foreach (var g in Grounds) if (PluginAssets.IsGround(g.Key) && PluginAssets.IsNamed(g.Value.Id)) gone.Add(g.Key);
            foreach (int type in gone) Grounds.Remove(type);
            foreach (var name in PluginAssets.AndDefinitions(new string[0]))
                try { AddPluginDocument(AssetFiles.ReadBytes(name)); }
                catch (Exception e) { Debug.LogWarning("Skipped " + name + ": " + e.Message); }
            Compact();
            Dye.Use(DyeMotions);
            playable = null; createOrder = null;
        }
    }

    public sealed partial class WorldView
    {
        internal void SwapPlugins()
        {
            DropPlugins(groundAnims); DropPlugins(groundPixels); DropPlugins(edgeSets); DropPlugins(groundColors);
            foreach (int type in new List<int>(objectColors.Keys)) if (PluginAssets.IsObject(type)) objectColors.Remove(type);
            blendedTiles.Clear(); compositeTiles.Clear(); edgedTiles.Clear();
            hallPool = null; hexForms = null;
            PluginEffectsView.SwapPlugins();
            PluginLooksView.SwapPlugins();
            PluginBeneathView.Clear();
            PluginTrailView.Clear();
        }

        private static void DropPlugins<T>(Dictionary<int, T> grounds)
        {
            foreach (int type in new List<int>(grounds.Keys)) if (PluginAssets.IsGround(type)) grounds.Remove(type);
        }
    }

    public sealed partial class Sidebar
    {
        internal void SwapPlugins()
        {
            itemTip = null;
            giveAll = null; giveResults.Clear();
            marketItems = null; marketFound.Clear();
            clothDyes = accessoryDyes = null;
            forgeLabelIcons = null; portalByDungeon = null; wardrobeSkins = null; formBySkin = null;
            usableClassCache.Clear();
        }
    }

    public sealed partial class MapEditor
    {
        internal void SwapPlugins()
        {
            catalog = null; allGrounds = allObjects = null;
            groundsById.Clear();
            foreach (var g in data.Grounds.Values) if (g.Id.Length > 0) groundsById[g.Id] = g;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
