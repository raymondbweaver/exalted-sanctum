using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Particles
    {

        private sealed class Entrance { public EntranceDef Def; public Vector2 At; public float Start; public WorldObject Target; }
        private readonly List<Entrance> entrances = new List<Entrance>();
        private Entrance ownEntrance;
        private WorldObject ownTarget;
        private WorldObject shownTarget;
        private float shownAt = -100f;
        private readonly List<SpriteRenderer> entranceSprites = new List<SpriteRenderer>();
        private readonly List<EntranceFx.Piece> pieces = new List<EntranceFx.Piece>();

        public void PlayEntrance(EntranceDef def, WorldObject target, Vector2 at)
        {
            if (def == null || off) return;
            var en = new Entrance { Def = def, At = target != null ? target.Position : at, Start = Time.time, Target = target };
            entrances.Add(en);
            if (target != null && target.IsSelf)
            {
                if (target == shownTarget && Time.time - shownAt < 5f) FromFirstFrame(en);
                else { ownEntrance = en; ownTarget = target; }
            }
            else if (target != null) AudioManager.PlayAfter("other_warp_done", EntranceFx.SoundAt(def), 0.05f);
            HideFor(en, target);
        }

        private static void HideFor(Entrance en, WorldObject target)
        {
            if (target == null) return;
            target.Entrance = en.Def; target.EntranceStart = en.Start;
            FlashOn(target, Color.white, EntranceRules.WhiteTime, 1f, en.Start + en.Def.ReturnAt, true);
        }

        private static void FromFirstFrame(Entrance en)
        {
            en.Start = Time.time - (en.Def.BeamColor >= 0 ? EntranceRules.BeamFall - 0.33f : 0f);
        }

        public void EntranceAtLift(WorldObject me)
        {
            shownTarget = me; shownAt = Time.time;
            var en = ownEntrance;
            ownEntrance = null;
            if (en == null || me == null || ownTarget != me || Time.time - en.Start > 5f) return;
            entrances.Remove(en);
            FromFirstFrame(en);
            en.At = me.Position;
            entrances.Add(en);
            HideFor(en, me);
        }

        private void DrawEntrances(float now, Quaternion rot)
        {
            int used = 0;
            for (int i = entrances.Count - 1; i >= 0; i--)
            {
                var en = entrances[i];
                float t = now - en.Start;
                if (t > en.Def.Length) { entrances.RemoveAt(i); continue; }
                if (en.Target != null) en.At = en.Target.Position;
                pieces.Clear();
                EntranceFx.Sample(en.Def, t, pieces);
                foreach (var pc in pieces)
                {
                    var w = WorldView.ToWorld(en.At + pc.Ground); w.z = -pc.Z;
                    int order = WorldView.DepthOrder(w) + 2;
                    if (pc.Square) { Square(w, rot * Vector3.right, rot * Vector3.up, pc.Size, pc.Color, order); continue; }
                    if (pc.Bar)
                    {
                        w.z = 0f;
                        Quad(BatchFor(order), w, rot * Vector3.right, rot * Vector3.up, pc.Across - pc.BarWidth / 2f, pc.Z, pc.Across + pc.BarWidth / 2f, pc.Z + pc.BarHeight, pc.Color);
                        continue;
                    }
                    var sp = EntranceFx.Picture(sheets, pc.Sheet, pc.Cell, pc.Width, pc.Height);
                    if (sp == null) continue;
                    if (used == entranceSprites.Count)
                    {
                        var go = new GameObject("entrance");
                        go.transform.SetParent(root, false);
                        entranceSprites.Add(go.AddComponent<SpriteRenderer>());
                    }
                    var r = entranceSprites[used++];
                    r.sprite = sp; r.color = pc.Color; r.sortingOrder = order;
                    r.transform.SetPositionAndRotation(w, rot);
                    r.transform.localScale = Vector3.one * (pc.Size / 100f * WorldView.SpriteUnit);
                    if (!r.enabled) r.enabled = true;
                }
            }
            for (int i = used; i < entranceSprites.Count; i++) if (entranceSprites[i].enabled) entranceSprites[i].enabled = false;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
