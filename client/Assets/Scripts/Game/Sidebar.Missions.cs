using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color MsBarBack = new Color32(0x3E, 0x3E, 0x3E, 255), MsBarDone = new Color32(0xEC, 0xAA, 0x1C, 255),
            MsBarOpen = new Color32(0x47, 0x8B, 0xC4, 255), MsYellow = new Color32(0xFA, 0xF2, 0x3D, 255), MsTipHead = new Color32(0x37, 0x4E, 0x4B, 255),
            MsTipBody = new Color32(0x51, 0x71, 0x6E, 255), MsCardHead = new Color32(0x35, 0x4D, 0x4D, 255), MsCardBody = new Color32(0x50, 0x70, 0x6D, 255),
            MsCardEdge = new Color32(0x9B, 0xC0, 0xBF, 255), MsDoneEdge = new Color32(0xA0, 0xA0, 0xA0, 255), MsLabel = new Color32(0xD2, 0xDC, 0xDA, 255),
            MsBack = new Color32(0x33, 0x33, 0x33, 255), MsTop = new Color32(0x23, 0x21, 0x22, 255), MsDrop = new Color32(0x56, 0x56, 0x56, 255),
            MsPopBox = new Color32(0x19, 0x18, 0x1B, 255), MsSlot = new Color32(0x25, 0x23, 0x24, 255), MsHeader = new Color32(0xFC, 0x86, 0x42, 255);
        private static readonly Rect MissionsWindow = new Rect(-244f, 44f, 240f, 403f);
        private const float MsTipW = 292f, MsCardW = 200f, MsCardH = 221f;

        private bool missionsWindow, missionsOthersWere, missionBrowser;
        private int missionScroll, missionTree, missionBrowserRow;
        private readonly List<int> missionSeasons = new List<int>();
        private readonly Dictionary<long, MissionState> missionStates = new Dictionary<long, MissionState>();
        private float missionListAt;
        private byte missionRequest;
        private readonly Dictionary<byte, MissionDef> missionPending = new Dictionary<byte, MissionDef>();
        private readonly Queue<MissionDef> missionClaimNext = new Queue<MissionDef>();
        private readonly Queue<MissionDef> missionClaimedPopups = new Queue<MissionDef>();

        private static MissionTable missionTable;
        internal static MissionTable MissionData
        {
            get
            {
                if (missionTable == null)
                {
                    try { missionTable = MissionTable.ParseText(AssetFiles.ReadText("Data/exalt_missions.xml")); }
                    catch (System.Exception ex) { Debug.LogWarning("exalt_missions.xml: " + ex.Message); missionTable = new MissionTable(); }
                }
                return missionTable;
            }
        }

        internal bool MissionsOpen { get { return missionsWindow; } }
        internal bool MissionBrowserOpen { get { return missionBrowser; } }

        public void ToggleMissions()
        {
            missionsWindow = !missionsWindow;
            if (missionsWindow) { attrWindow = exaltWindow = petOverview = false; missionScroll = 0; }
        }

        public void OnMissionList(MissionListPacket p)
        {
            var states = new List<MissionState>();
            MissionText.ReadList(p.Text, missionSeasons, states);
            missionStates.Clear();
            foreach (var s in states) missionStates[MissionText.Key(s.Season, s.Id)] = s;
            missionListAt = Time.unscaledTime;
            if (missionTree >= missionSeasons.Count) missionTree = 0;
        }

        public void OnMissionProgress(MissionProgressPacket p)
        {
            foreach (var kv in MissionText.ReadProgress(p.Text))
            {
                int season = (int)(kv.Key >> 32), id = (int)(uint)kv.Key;
                var def = MissionData.Get(season, id);
                if (def == null) continue;
                var st = MissionStateOf(def);
                for (int i = 0; i < def.Conds.Count; i++) st.Progress[i] = Mathf.Min(def.Conds[i].Amount, st.Progress[i] + kv.Value[i]);
            }
        }

        public void OnClaimMissionResult(ClaimMissionResultPacket p)
        {
            MissionDef def;
            if (!missionPending.TryGetValue(p.Request, out def)) return;
            missionPending.Remove(p.Request);
            if (!p.Success) { missionClaimNext.Clear(); AudioManager.Play("error"); return; }
            AudioManager.Play("button_click");
            missionClaimedPopups.Enqueue(def);
            while (missionClaimNext.Count > 0)
            {
                var next = missionClaimNext.Dequeue();
                if (MissionComplete(next)) { SendMissionClaim(next); break; }
            }
        }

        private MissionState MissionStateOf(MissionDef def)
        {
            MissionState st;
            long key = MissionText.Key(def.Season, def.Id);
            if (!missionStates.TryGetValue(key, out st)) missionStates[key] = st = new MissionState { Season = def.Season, Id = def.Id };
            return st;
        }

        private int MissionWaitSeconds(MissionState st)
        {
            if (!st.Claimed || st.ReopenSeconds <= 0) return 0;
            return Mathf.Max(0, st.ReopenSeconds - (int)(Time.unscaledTime - missionListAt));
        }

        private bool MissionClosed(MissionDef def)
        {
            var st = MissionStateOf(def);
            return st.Claimed && (!def.Repeatable || MissionWaitSeconds(st) > 0);
        }

        private bool MissionComplete(MissionDef def) { return !MissionClosed(def) && new MissionState { Progress = MissionStateOf(def).Progress }.Complete(def); }

        private void SendMissionClaim(MissionDef def)
        {
            missionRequest++;
            missionPending[missionRequest] = def;
            host.Send(new ClaimMissionPacket { Season = def.Season, Mission = def.Id, Request = missionRequest });
        }

        private void ClaimMission(MissionDef def)
        {
            if (missionPending.Count > 0 || !MissionComplete(def)) return;
            missionClaimNext.Clear();
            SendMissionClaim(def);
        }

        private void ClaimAllMissions(IEnumerable<MissionDef> defs)
        {
            if (missionPending.Count > 0) return;
            missionClaimNext.Clear();
            foreach (var d in defs.Where(MissionComplete)) missionClaimNext.Enqueue(d);
            if (missionClaimNext.Count > 0) SendMissionClaim(missionClaimNext.Dequeue());
        }

        private IEnumerable<MissionSeason> OpenMissionSeasons
        {
            get { foreach (int id in missionSeasons) { var s = MissionData.Season(id); if (s != null) yield return s; } }
        }

        private ObjectInfo MissionRewardInfo(MissionReward r)
        {
            ObjectInfo info;
            return data.ObjectsById.TryGetValue(r.Item, out info) ? info : null;
        }

        private static string ItemName(ObjectInfo info) { return string.IsNullOrEmpty(info.DisplayId) ? info.Id : info.DisplayId; }

        private void MissionIcon(Rect r, MissionDef def)
        {
            var info = def.Rewards.Count > 0 ? MissionRewardInfo(def.Rewards[0]) : null;
            if (info != null) MissionPicture(r, info);
        }

        private void MissionPicture(Rect r, ObjectInfo info)
        {
            var sp = sheets.Picture(info);
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
        }

        internal static string MissionTimeText(long seconds)
        {
            if (seconds <= 0) return "";
            long d = seconds / 86400, h = seconds / 3600 % 24, m = seconds / 60 % 60, s = seconds % 60;
            if (d > 0) return d + "d " + h + "h";
            if (h > 0) return h + "h " + m + "m";
            return m + "m " + s + "s";
        }

        internal static long MissionSeasonLeft(MissionSeason s, System.DateTime utc)
        {
            if (s.Active != "winter") return 0;
            if (utc.Month != 12 && !(utc.Month == 1 && utc.Day <= 30)) return 0;
            var end = new System.DateTime(utc.Month == 12 ? utc.Year + 1 : utc.Year, 1, 31, 0, 0, 0, System.DateTimeKind.Utc);
            return (long)(end - utc).TotalSeconds;
        }

        private static void MissionBar(Rect bar, int n, int m, bool countInside, float countSize)
        {
            Fill(bar, MsBarBack);
            float part = Mathf.Clamp01(n / (float)Mathf.Max(1, m));
            if (part > 0f) Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), n >= m ? MsBarDone : MsBarOpen);
            string count = n + " / " + m;
            if (countInside) HudArt.Text(new Rect(bar.x, bar.y - 1f, bar.width, bar.height), count, countSize, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Numbers);
            else HudArt.Text(new Rect(bar.xMax + 2f, bar.center.y - 8f, 44f, 16f), count, countSize, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
        }

        private void DrawMissionsBox()
        {
            const string desc = "Click to see all currently tracked missions.";
            var r = new Rect(-238f, 213f, 236f, 30f + HudArt.Height(desc, 16f, 210f) + 18f);
            Fill(new Rect(r.x, r.y, r.width, 30f), new Color32(0x1F, 0x1F, 0x21, 255));
            Fill(new Rect(r.x, r.y + 30f, r.width, r.height - 30f), new Color32(0x2D, 0x2D, 0x2D, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y - 2f, r.width - 32f, 30f), "Current Missions", 21f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(new Rect(r.x + 16f, r.y + 38f, r.width - 28f, r.height - 44f), desc, 16f, new Color32(0x5D, 0x5D, 0x5D, 255), TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            TooltipFrame(r);
        }

        private void DrawMissionsWindow(Vector2 mouse, Event e)
        {
            bool others = attrWindow || exaltWindow || petOverview || marketOpen;
            if (others && !missionsOthersWere) missionsWindow = false;
            missionsOthersWere = others;
            if (!missionsWindow || VaultOpen) return;
            var w = MissionsWindow;
            bool over = w.Contains(mouse);
            if (over) KeyboardMouseInput.Dragging = true;
            HudArt.Sliced(w, "side_back");
            HudArt.Text(new Rect(w.x, w.y + 7f, w.width, 36f), "Current Missions", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);

            var view = new Rect(w.x + 2f, w.y + 46.24f, w.width - 4f, w.height - 100.63f);
            var rows = new List<KeyValuePair<float, System.Action<float>>>();
            var now = System.DateTime.UtcNow;
            if (SeasonView.Season.Length > 0)
            {
                MissionTimeRow(rows, view, SeasonView.Season, SeasonView.SeasonLeft, MsYellow);
                if (SeasonView.PassOpen) MissionTimeRow(rows, view, SeasonView.PassName, SeasonView.PassLeft, BpTime);
            }
            foreach (var s in OpenMissionSeasons)
            {
                if (s.Name.Length == 0 || SeasonView.Season.Length > 0) continue;
                var season = s;
                rows.Add(new KeyValuePair<float, System.Action<float>>(20f, y =>
                {
                    HudArt.Text(new Rect(view.x + 12f, y, 150f, 18f), season.Name, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                    HudArt.Text(new Rect(view.xMax - 82f, y, 70f, 18f), MissionTimeText(MissionSeasonLeft(season, now)), 16f, MsYellow, TextAnchor.MiddleRight, HudArt.Look.Plain);
                }));
            }
            MissionDef hover = null;
            foreach (var s in OpenMissionSeasons)
            {
                if (s.Missions.Count == 0) continue;
                var season = s;
                rows.Add(new KeyValuePair<float, System.Action<float>>(29f, y =>
                {
                    var h = new Rect(view.x + 6f, y + 3f, 198.33f, 23.46f);
                    HudArt.Draw(h, "mission_headerBackground");
                    HudArt.Text(new Rect(h.x + 6.47f, h.y + 2f, h.width - 12.94f, 18f), season.Tree, 16f, MsHeader, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                }));
                foreach (var d in s.Missions)
                {
                    var def = d;
                    rows.Add(new KeyValuePair<float, System.Action<float>>(MissionSlotHeight(def) + 4f, y =>
                    {
                        var r = new Rect(view.x + 2f, y, 232f, MissionSlotHeight(def));
                        DrawMissionSlot(r, def);
                        if (r.Contains(mouse)) hover = def;
                    }));
                }
            }
            if (over && e.type == EventType.ScrollWheel)
            {
                missionScroll = Mathf.Clamp(missionScroll + (e.delta.y > 0 ? 1 : -1), 0, Mathf.Max(0, rows.Count - 1));
                e.Use();
            }
            missionScroll = Mathf.Clamp(missionScroll, 0, Mathf.Max(0, rows.Count - 1));
            float ry = view.y + 2f;
            for (int i = missionScroll; i < rows.Count; i++)
            {
                if (ry + rows[i].Key > view.yMax + 4f) break;
                rows[i].Value(ry);
                ry += rows[i].Key;
            }
            if (rows.Count == 0)
                HudArt.Text(new Rect(view.x + 12f, view.y + 8f, view.width - 24f, 60f), "There is no season with missions running now.", 16f, MenuUi.Grey, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);

            var seeAll = new Rect(w.center.x - 109.9f, w.yMax - 27.6f - 20.84f, 219.8f, 41.68f);
            bool seeHot = seeAll.Contains(mouse);
            HudArt.Sliced(seeAll, "button_secondary");
            if (seeHot) HudArt.Sliced(seeAll, "button_hover");
            HudArt.Text(new Rect(seeAll.x, seeAll.y - 1f, seeAll.width, seeAll.height), "See All", 21f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (seeHot && e.type == EventType.MouseDown && e.button == 0) { OpenMissionBrowser(); AudioManager.Click(); e.Use(); }
            if (hover != null && e.type == EventType.Repaint) DrawMissionTip(hover, mouse, -(UnityEngine.Screen.width - Width * Scale) / Scale, Height);
        }

        private static void MissionTimeRow(List<KeyValuePair<float, System.Action<float>>> rows, Rect view, string name, long left, Color color)
        {
            rows.Add(new KeyValuePair<float, System.Action<float>>(20f, y =>
            {
                HudArt.Text(new Rect(view.x + 12f, y, 150f, 18f), name, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                HudArt.Text(new Rect(view.xMax - 82f, y, 70f, 18f), MissionTimeText(left), 16f, color, TextAnchor.MiddleRight, HudArt.Look.Plain);
            }));
        }

        private float MissionSlotHeight(MissionDef def)
        {
            float h = 6f;
            foreach (var c in def.Conds) h += HudArt.Height(c.Display, 14f, 180f) + 12f + 5f;
            return Mathf.Max(40f, h + 4f);
        }

        private void DrawMissionSlot(Rect r, MissionDef def)
        {
            var st = MissionStateOf(def);
            bool closed = MissionClosed(def), claimable = MissionComplete(def);
            HudArt.Sliced(r, claimable ? "mission_hud_claim" : "mission_hud_open");
            MissionIcon(new Rect(r.x + 16.92f - 12.2f, r.center.y - 12.2f, 24.45f, 24.45f), def);
            float y = r.y + 5f;
            for (int i = 0; i < def.Conds.Count; i++)
            {
                var c = def.Conds[i];
                float th = HudArt.Height(c.Display, 14f, 180f);
                HudArt.Text(new Rect(r.x + 41f, y, 185f, th), c.Display, 14f, Color.white, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
                y += th + 1f;
                MissionBar(new Rect(r.x + 41f, y, 169f, 12f), closed ? 0 : st.Progress[i], c.Amount, true, 12f);
                y += 12f + 4f;
            }
        }

        private void DrawMissionTip(MissionDef def, Vector2 mouse, float minX, float maxY)
        {
            var st = MissionStateOf(def);
            bool closed = MissionClosed(def), claimable = MissionComplete(def);
            const float inner = MsTipW - 32f;
            float descH = HudArt.Height(def.Desc, 15f, inner);
            string repeat = def.Repeatable ? "Starts again " + MissionText.Interval(def.IntervalHours) + " after every claiming." : "";
            int wait = MissionWaitSeconds(st);
            if (closed) repeat = def.Repeatable ? "Starts again in " + MissionTimeText(wait) + "." : "Rewards claimed.";
            float repeatH = repeat.Length > 0 ? HudArt.Height(repeat, 15f, inner - 22f) + 4f : 0f;
            float condH = 0f;
            foreach (var c in def.Conds) condH += HudArt.Height(c.Display, 14f, inner - 10f) + 14f;
            float h = 44f + 6f + descH + 4f + repeatH + 20f + condH + 6f + 20f + (def.Rewards.Count + (def.Bxp > 0 ? 1 : 0)) * 26f + 10f;
            float x = mouse.x - 15f - MsTipW;
            if (x < minX + 4f) x = mouse.x + 15f;
            var r = new Rect(x, Mathf.Clamp(mouse.y + 15f, 8f, maxY - h - 8f), MsTipW, h);
            Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), claimable ? MsYellow : closed ? MsDoneEdge : MsCardEdge);
            Fill(new Rect(r.x, r.y, r.width, 44f), MsTipHead);
            Fill(new Rect(r.x, r.y + 44f, r.width, r.height - 44f), MsTipBody);
            MissionIcon(new Rect(r.x + 10f, r.y + 6f, 32f, 32f), def);
            HudArt.Text(new Rect(r.x + 50f, r.y, r.width - 58f, 44f), def.Name, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            float y = r.y + 50f;
            HudArt.Text(new Rect(r.x + 12f, y, inner, descH), def.Desc, 15f, Color.white, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            y += descH + 4f;
            if (repeat.Length > 0)
            {
                HudArt.Draw(new Rect(r.x + 12f, y + 1f, 17.6f, 15f), "clock_repeat_icon", MsYellow);
                HudArt.Text(new Rect(r.x + 34f, y, inner - 22f, repeatH), repeat, 15f, MsYellow, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
                y += repeatH;
            }
            HudArt.Text(new Rect(r.x + 12f, y, inner, 18f), "Completion", 14f, MsLabel, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            y += 20f;
            for (int i = 0; i < def.Conds.Count; i++)
            {
                var c = def.Conds[i];
                float th = HudArt.Height(c.Display, 14f, inner - 10f);
                HudArt.Text(new Rect(r.x + 17f, y, inner - 10f, th), c.Display, 14f, Color.white, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
                y += th + 2f;
                MissionBar(new Rect(r.x + 17f, y, inner - 44f, 6f), closed ? 0 : st.Progress[i], c.Amount, false, 12f);
                y += 12f;
            }
            y += 6f;
            HudArt.Text(new Rect(r.x + 12f, y, inner, 18f), "Rewards", 14f, MsLabel, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            y += 20f;
            foreach (var reward in def.Rewards)
            {
                var info = MissionRewardInfo(reward);
                if (info != null) MissionPicture(new Rect(r.x + 12f, y, 24f, 24f), info);
                string name = (info != null ? ItemName(info) : reward.Item) + " <color=#FAF23D>x" + reward.Amount + "</color>";
                HudArt.Text(new Rect(r.x + 42f, y, inner - 30f, 24f), name, 15f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                y += 26f;
            }
            if (def.Bxp > 0)
            {
                HudArt.Draw(new Rect(r.x + 14f, y + 2f, 20f, 20f), "icon_bxp");
                HudArt.Text(new Rect(r.x + 42f, y, inner - 30f, 24f), "Battle Pass <color=#FAF23D>" + def.Bxp + " BXP</color>", 15f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            }
        }

        private void OpenMissionBrowser()
        {
            missionBrowser = true;
            missionBrowserRow = 0;
            if (missionTree >= missionSeasons.Count) missionTree = 0;
        }

        public void DrawMissionScreens(WorldObject me)
        {
            if (!missionBrowser && missionClaimedPopups.Count == 0) return;
            if (me == null) { missionBrowser = false; missionClaimedPopups.Clear(); return; }
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            bool popup = missionClaimedPopups.Count > 0;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (popup) missionClaimedPopups.Dequeue(); else missionBrowser = false;
                e.Use();
            }
            else
            {
                if (missionBrowser) DrawMissionBrowser(e, popup);
                if (missionClaimedPopups.Count > 0) DrawMissionClaimedPopup();
            }
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
            GUI.matrix = saved;
        }

        private void DrawMissionBrowser(Event e, bool popup)
        {
            float W = MenuUi.W, H = MenuUi.H;
            var mouse = popup ? new Vector2(-9999f, -9999f) : MenuUi.Mouse;
            var win = new Rect(W / 2f - 427.5f, 21f, 855f, 561f);
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
            MenuUi.Fill(win, MsBack);
            ForgeSliced(win, "popup frame");
            var top = new Rect(win.x + 25f, win.y + 14f, win.width - 50f, 58f);
            MenuUi.Fill(top, MsTop);
            var seasons = OpenMissionSeasons.Where(s => s.Missions.Count > 0).ToList();
            var season = seasons.Count > 0 ? seasons[Mathf.Clamp(missionTree, 0, seasons.Count - 1)] : null;
            var drop = new Rect(win.x + 39f, win.y + 24f, 325f, 38f);
            MenuUi.Fill(drop, MsDrop);
            MenuUi.Text(new Rect(drop.x + 9f, drop.y, drop.width - 40f, drop.height), season != null ? season.Tree : "No missions", 24f, Color.white);
            MenuUi.Text(new Rect(drop.xMax - 30f, drop.y, 22f, drop.height), "▼", 14f, Color.white, TextAnchor.MiddleCenter);
            if (seasons.Count > 1 && MenuUi.Clicked(drop)) { missionTree = (missionTree + 1) % seasons.Count; missionBrowserRow = 0; AudioManager.Click(); }
            var missions = season != null ? season.Missions : new List<MissionDef>();
            if (MenuUi.Button(new Rect(win.x + 430f, win.y + 28f, 129f, 30f), "Claim All Rewards", "button_primary", 15f, !popup && missionPending.Count == 0 && missions.Any(MissionComplete)))
                ClaimAllMissions(missions);
            MenuUi.Button(new Rect(win.x + 576f, win.y + 28f, 122f, 30f), "Switch to graph", "button_secondary", 15f, false);
            if (MenuUi.Button(new Rect(win.x + 714f, win.y + 28f, 98f, 30f), "Close", "button_red", 16f, !popup)) missionBrowser = false;

            var content = new Rect(win.x + 25f, win.y + 79f, win.width - 50f, 471f);
            MenuUi.Fill(content, new Color32(0x26, 0x26, 0x26, 255));
            int rowsTotal = (missions.Count + 2) / 3, rowsShown = Mathf.Max(1, (int)((content.height - 8f) / (MsCardH + 10f)));
            if (content.Contains(mouse) && e.type == EventType.ScrollWheel)
                missionBrowserRow = Mathf.Clamp(missionBrowserRow + (e.delta.y > 0 ? 1 : -1), 0, Mathf.Max(0, rowsTotal - rowsShown));
            MissionDef hover = null;
            BeginViewport(content);
            for (int i = missionBrowserRow * 3; i < missions.Count; i++)
            {
                int row = i / 3 - missionBrowserRow, col = i % 3;
                var card = new Rect(content.x + 4f + col * (MsCardW + 9f), content.y + 4f + row * (MsCardH + 10f), MsCardW, MsCardH);
                if (card.y > content.yMax) break;
                DrawMissionCard(card, missions[i]);
                if (card.Contains(mouse) && content.Contains(mouse))
                {
                    hover = missions[i];
                    if (!popup && MenuUi.Clicked(card) && MissionComplete(hover)) { ClaimMission(hover); AudioManager.Click(); }
                }
            }
            GUI.EndClip();
            if (hover != null && e.type == EventType.Repaint)
            {
                var m = mouse;
                InCanvasUnits(() => DrawMissionTip(hover, m, 0f, H));
            }
        }

        private void DrawMissionCard(Rect r, MissionDef def)
        {
            var st = MissionStateOf(def);
            bool closed = MissionClosed(def), claimable = MissionComplete(def);
            MenuUi.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), claimable ? MsYellow : closed ? MsDoneEdge : MsCardEdge);
            MenuUi.Fill(new Rect(r.x, r.y, r.width, 44f), MsCardHead);
            MenuUi.Fill(new Rect(r.x, r.y + 44f, r.width, r.height - 44f), MsCardBody);
            var first = def.Rewards.Count > 0 ? MissionRewardInfo(def.Rewards[0]) : null;
            MenuUi.Text(new Rect(r.x + 46f, r.y + 2f, r.width - (def.Repeatable ? 72f : 50f), 40f), def.Name, 16f, Color.white, TextAnchor.MiddleLeft, true);
            if (def.Repeatable) ForgeImage(new Rect(r.xMax - 24f, r.y + 23f, 17.6f, 15f), "clock_repeat_icon");
            float y = r.y + 50f;
            float dh = MenuUi.TextHeight(def.Desc, 12f, r.width - 20f);
            MenuUi.Text(new Rect(r.x + 10f, y, r.width - 20f, dh), def.Desc, 12f, Color.white, TextAnchor.UpperLeft, true);
            y += dh + 2f;
            MenuUi.Text(new Rect(r.x + 10f, y, r.width - 20f, 14f), "Completion", 12f, MsLabel);
            y += 15f;
            for (int i = 0; i < def.Conds.Count && y < r.yMax - 60f; i++)
            {
                var c = def.Conds[i];
                float th = MenuUi.TextHeight(c.Display, 12f, r.width - 30f);
                MenuUi.Text(new Rect(r.x + 15f, y, r.width - 30f, th), c.Display, 12f, Color.white, TextAnchor.UpperLeft, true);
                y += th + 1f;
                int n = closed ? 0 : st.Progress[i];
                var bar = new Rect(r.x + 15f, y + 1f, r.width - 62f, 5f);
                MenuUi.Fill(bar, MsBarBack);
                float part = Mathf.Clamp01(n / (float)Mathf.Max(1, c.Amount));
                if (part > 0f) MenuUi.Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), n >= c.Amount ? MsBarDone : MsBarOpen);
                MenuUi.Text(new Rect(bar.xMax + 2f, bar.center.y - 7f, 40f, 14f), n + " / " + c.Amount, 10f, Color.white);
                y += 10f;
            }
            int wait = MissionWaitSeconds(st);
            float ry = r.yMax - 62f;
            if (closed) MenuUi.Text(new Rect(r.x + 10f, ry - 16f, r.width - 20f, 14f), def.Repeatable ? "Starts again in " + MissionTimeText(wait) : "Rewards claimed", 11f, MsYellow);
            MenuUi.Text(new Rect(r.x + 10f, ry, r.width - 20f, 14f), "Rewards:", 11f, Color.white);
            for (int i = 0; i < def.Rewards.Count && i < 6; i++)
            {
                var info = MissionRewardInfo(def.Rewards[i]);
                var slot = new Rect(r.x + 10f + i * 32f, ry + 18f, 28f, 28f);
                if (info != null) AlPicture(slot, info);
                MenuUi.Text(new Rect(slot.x, slot.yMax - 11f, slot.width - 1f, 11f), "x" + def.Rewards[i].Amount, 9f, Color.white, TextAnchor.MiddleRight);
            }
            if (def.Bxp > 0)
            {
                var slot = new Rect(r.x + 10f + Mathf.Min(6, def.Rewards.Count) * 32f + 6f, ry + 18f, 28f, 28f);
                ForgeImage(new Rect(slot.x + 4f, slot.y, 20f, 20f), "icon_bxp");
                MenuUi.Text(new Rect(slot.x - 6f, slot.yMax - 10f, slot.width + 12f, 11f), def.Bxp.ToString(), 9f, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void DrawMissionClaimedPopup()
        {
            float W = MenuUi.W, H = MenuUi.H;
            var def = missionClaimedPopups.Peek();
            var r = new Rect(W / 2f - 244f, H / 2f - 161f, 488f, 322f);
            MenuUi.Popup(r, "Mission rewards claimed");
            var nameBox = new Rect(r.x + 18f, r.y + 53f, r.width - 36f, 52f);
            MenuUi.Fill(nameBox, MsPopBox);
            MenuUi.Text(nameBox, def.Name, 22f, MsYellow, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(r.x + 20f, r.y + 128f, r.width - 40f, 30f), def.Desc, 15f, Color.white, TextAnchor.MiddleCenter, true);
            var strip = new Rect(r.x + 18f, r.y + 177f, r.width - 36f, 87f);
            MenuUi.Fill(strip, MsPopBox);
            int n = def.Rewards.Count + (def.Bxp > 0 ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                var slot = new Rect(strip.center.x - n * 44f + i * 88f + 2f, strip.y + 4f, 84f, 79f);
                MenuUi.Fill(slot, MsSlot);
                if (i == def.Rewards.Count)
                {
                    ForgeImage(new Rect(slot.center.x - 13f, slot.y + 9f, 26f, 26f), "icon_bxp");
                    MenuUi.Text(new Rect(slot.x + 2f, slot.y + 40f, slot.width - 4f, 36f), def.Bxp + " BXP", 11f, Color.white, TextAnchor.UpperCenter, true);
                    continue;
                }
                var info = MissionRewardInfo(def.Rewards[i]);
                if (info != null) AlPicture(new Rect(slot.center.x - 16f, slot.y + 6f, 32f, 32f), info);
                string label = (info != null ? ItemName(info) : def.Rewards[i].Item) + " x" + def.Rewards[i].Amount;
                MenuUi.Text(new Rect(slot.x + 2f, slot.y + 40f, slot.width - 4f, 36f), label, 11f, Color.white, TextAnchor.UpperCenter, true);
            }
            if (MenuUi.Button(new Rect(r.center.x - 88f, r.y + 274f, 176f, 28f), "OK")) missionClaimedPopups.Dequeue();
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
