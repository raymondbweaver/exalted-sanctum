using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private const float LoadSpinnerSize = 0.1058f;

        private static void LoadTextRise(float shown, float H, out float titleA, out float titleDy, out float tipA, out float tipDy)
        {
            float a = Mathf.Clamp01(shown / 0.1f), q = Mathf.Clamp01(shown / 0.2f);
            titleA = 1f - (1f - a) * (1f - a);
            titleDy = 40f / 1442f * H * (1f - q) * (1f - q);
            float t = shown - 1f / 30f;
            tipA = Mathf.Clamp01(t / 0.2f);
            float r = Mathf.Clamp01(t / 0.3f);
            tipDy = 15f / 1442f * H * (1f - r) * (1f - r);
        }

        public const float ArrivedSeconds = 3.43f;

        private void DecodeRealmAhead()
        {
            foreach (var info in data.Objects.Values)
            {
                if (!info.InRealm) continue;
                sheets.DecodeAhead(info.Texture.Sheet);
                foreach (var t in info.Textures) sheets.DecodeAhead(t.Sheet);
                foreach (var p in info.Projectiles)
                {
                    ObjectInfo art;
                    if (!string.IsNullOrEmpty(p.ObjectId) && data.ObjectsById.TryGetValue(p.ObjectId, out art)) sheets.DecodeAhead(art.Texture.Sheet);
                }
            }
            foreach (var f in RealmSheetsLearned()) sheets.DecodeFileAhead(f);
            if (sheets.NeededFiles == null) sheets.NeededFiles = new System.Collections.Generic.HashSet<string>();
        }

        private static string RealmSheetsPath { get { return System.IO.Path.Combine(Application.persistentDataPath, "realm-sheets.txt"); } }
        private System.Collections.Generic.HashSet<string> realmSheets;

        private System.Collections.Generic.HashSet<string> RealmSheetsLearned()
        {
            if (realmSheets != null) return realmSheets;
            realmSheets = new System.Collections.Generic.HashSet<string>();
            try { if (System.IO.File.Exists(RealmSheetsPath)) foreach (var l in System.IO.File.ReadAllLines(RealmSheetsPath)) if (l.Trim().Length > 0) realmSheets.Add(l.Trim()); }
            catch (System.Exception e) { Debug.LogWarning("realm-sheets.txt not read: " + e.Message); }
            return realmSheets;
        }

        private void KeepRealmSheets()
        {
            var needed = sheets != null ? sheets.NeededFiles : null;
            if (needed == null) return;
            sheets.NeededFiles = null;
            int was = RealmSheetsLearned().Count;
            realmSheets.UnionWith(needed);
            if (realmSheets.Count == was) return;
            try { System.IO.File.WriteAllLines(RealmSheetsPath, new System.Collections.Generic.List<string>(realmSheets).ToArray()); }
            catch (System.Exception e) { Debug.LogWarning("realm-sheets.txt not written: " + e.Message); }
        }

        private float LoadElapsed()
        {
            return Time.time - loadStarted;
        }

        private void ArrivedNotice()
        {
            if (mapName == "Vault") Notices.Add("Connecting to " + mapName, Notices.Kind.Plain, ArrivedSeconds);
            MenuUi.ReleaseBig();
            ReleaseSplash();
        }

    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
