using System;
using System.Collections;
using System.Globalization;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private PluginContent content;

        private IEnumerator FetchPlugins()
        {
            if (splashSkipped) yield break;
            var args = Environment.GetCommandLineArgs();
#if !UNITY_WEBGL || UNITY_EDITOR
            ReadLogin(args);
#endif
            double t = LoadTimes.Now;
            var set = PluginContent.Of(host, platformPort);
            yield return Watched(set.Core(), () =>
            {
                float p = set.Progress;
                WebPlayer.Status = p < 0f ? null : "Downloading new content: " + (int)(p * 100f) + "%";
                WebPlayer.Progress = p;
            });
            WebPlayer.Status = null; WebPlayer.Progress = -1f;
            PluginAssets.Mount(set);
            content = set;
            LogContent(set, t);
        }

        private IEnumerator Watched(IEnumerator step, Action look)
        {
            bool done = false;
            StartCoroutine(Then(step, () => done = true));
            while (!done) { look(); yield return null; }
        }

        private static IEnumerator Then(IEnumerator step, Action after) { yield return step; after(); }

        private static void LogContent(PluginContent set, double from)
        {
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[content] {0}: revision '{1}', {2} files fetched, {3:0} ms{4}",
                set.Outcome, set.Revision, set.Downloaded, LoadTimes.Now - from, set.Current ? "" : " (" + set.Error + ")"));
        }

        private bool fetchingSounds;

        private IEnumerator FetchPluginSounds()
        {
            var set = content;
            if (set == null || set.Catalog == null || fetchingSounds) yield break;
            fetchingSounds = true;
            int before = set.Downloaded;
            yield return set.Media();
            fetchingSounds = false;
            if (set != content) { StartCoroutine(FetchPluginSounds()); yield break; }
            if (!set.MediaWhole) Debug.LogWarning("[content] some sounds could not be fetched: " + set.Error);
            PluginAssets.MountMedia(set);
            Debug.Log("[content] sounds: " + (set.Downloaded - before) + " files fetched");
            AudioManager.AddPluginSounds();
        }

        private const float ContentWaitSeconds = 60f, PortalReach = 2f;
        private int waitPortal = -1;
        private float waitPortalUntil;

        private bool ContentWhole { get { return content == null || content.Catalog == null || content.MediaWhole; } }

        private bool WaitsForContent(ClientPacket packet)
        {
            var up = packet as UsePortalPacket;
            if (up == null || ContentWhole) return false;
            var o = world.Find(up.ObjectId);
            if (o == null || o.Info == null || !PluginAssets.IsObject(o.Info.Type) || o.Info.TeleportingPortal) return false;
            if (waitPortal == o.Id) return true;
            waitPortal = o.Id; waitPortalUntil = Time.time + ContentWaitSeconds;
            Debug.Log("[content] waiting at the portal " + o.Info.Id);
            Notices.Add("Getting the sounds of this place. You go in as soon as they are here.", Notices.Kind.Plain, 5f);
            StartCoroutine(FetchPluginSounds());
            return true;
        }

        private void StepPortalWait()
        {
            if (waitPortal < 0) return;
            int id = waitPortal;
            var o = screen == Screen.Playing && dead == null ? world.Find(id) : null;
            if (o == null || Vector2.Distance(o.Position, myPos) > PortalReach) { waitPortal = -1; return; }
            if (ContentWhole)
            {
                waitPortal = -1;
                Debug.Log("[content] in: the portal " + o.Info.Id + " is used now");
                ((ICombatHost)this).Send(new UsePortalPacket { ObjectId = id });
            }
            else if (Time.time > waitPortalUntil || (!fetchingSounds && content.MediaTried))
            {
                waitPortal = -1;
                Notices.Add("The sounds of this place could not be downloaded. Try the portal again in a moment.", Notices.Kind.Error, 5f);
            }
        }

        private void AnswerMapInfo(MapInfoPacket m, Action answer)
        {
            if (ContentWhole || !PluginAssets.IsNamed(m.Music)) { answer(); return; }
            StartCoroutine(AnswerWhenWhole(m, answer));
        }

        private IEnumerator AnswerWhenWhole(MapInfoPacket m, Action answer)
        {
            int generation = connectionGeneration;
            float until = Time.time + ContentWaitSeconds;
            loadTip = "Getting the sounds of this place...";
            Debug.Log("[content] " + m.Name + " waits for its sounds");
            StartCoroutine(FetchPluginSounds());
            while (!ContentWhole && Time.time < until && (fetchingSounds || !content.MediaTried) && generation == connectionGeneration) yield return null;
            if (generation != connectionGeneration) yield break;
            if (!ContentWhole) { Fail("The sounds of this place could not be downloaded. Try again in a moment."); statusTitle = "New content"; yield break; }
            AudioManager.PlayWorldMusic(m.Music, m.Name);
            answer();
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
