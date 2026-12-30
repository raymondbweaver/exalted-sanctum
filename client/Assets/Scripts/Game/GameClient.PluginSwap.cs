using System.Collections;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private const float SwapSeconds = 90f, CarryOnSeconds = 330f, WatchSeconds = 300f, WatchEvery = 4f, AgainSeconds = 2f;
        private const int SwapsInARow = 3;
        private float carryOnUntil = -1f;
        private int swapsInARow;
        private int contentWatch;

        private void ContentRefused(string words)
        {
            Disconnect();
            world.Clear(); combat.Clear(); me = null;
            if (content == null || ++swapsInARow > SwapsInARow) { ContentFailed(words); return; }
            BeginLoading("New content");
            loadTip = "Getting this server's new content...";
            screen = Screen.Connecting; status = "";
            StartCoroutine(FetchAndGoOn(words));
        }

        private IEnumerator FetchAndGoOn(string words)
        {
            int generation = connectionGeneration;
            float until = Time.realtimeSinceStartup + SwapSeconds;
            while (true)
            {
                double t = LoadTimes.Now;
                var set = PluginContent.Of(host, platformPort);
                yield return Watched(set.Core(), () =>
                {
                    if (generation == connectionGeneration && set.Progress >= 0f) loadTip = "Getting this server's new content: " + (int)(set.Progress * 100f) + "%";
                });
                if (generation != connectionGeneration) yield break;
                if (set.Current && set.Revision != PluginAssets.Revision) { LogContent(set, t); Swap(set); break; }
                if (set.Outcome == ContentSync.Outcome.Refused || Time.realtimeSinceStartup > until) { LogContent(set, t); ContentFailed(PluginAssets.ProblemOf(set) ?? words); yield break; }
                yield return new WaitForSecondsRealtime(AgainSeconds);
                if (generation != connectionGeneration) yield break;
            }
            Connect(host, gamePort);
        }

        private void ContentFailed(string words)
        {
            swapsInARow = 0;
            Fail(words);
            statusTitle = "New content";
        }

        private void Swap(PluginContent set)
        {
            double t = LoadTimes.Now;
            string was = PluginAssets.Revision;
            content = set;
            PluginAssets.Mount(set);
            AudioManager.DropPluginSounds();
            sheets.SwapPlugins();
            data.SwapPlugins();
            CharAnim.DropPlugins(); EnchantWeapons.DropPlugins();
            world.SwapPlugins(); sidebar.SwapPlugins(); mapEditor.SwapPlugins();
            emotes = null;
            HelloPacket.DefaultContent = PluginAssets.Revision;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[content] swapped '{0}' for '{1}' in {2:0} ms", was, set.Revision, LoadTimes.Now - t));
            StartCoroutine(FetchPluginSounds());
        }

        private void Lost(string message)
        {
            bool playing = pendingCharId >= 0 && pendingCreateType < 0;
            int charId = pendingCharId;
            if (CarryOn(message)) return;
            Fail(message);
            if (playing && content != null && account != null) StartCoroutine(WatchContent(charId, ++contentWatch));
        }

        private IEnumerator WatchContent(int charId, int watch)
        {
            float until = Time.realtimeSinceStartup + WatchSeconds;
            while (Time.realtimeSinceStartup < until)
            {
                yield return new WaitForSecondsRealtime(WatchEvery);
                if (watch != contentWatch || screen != Screen.Characters) yield break;
                var asked = new string[1];
                yield return PluginContent.Ask(host, platformPort, r => asked[0] = r);
                string now = asked[0];
                if (now == null || now == PluginAssets.Revision) continue;
                var set = PluginContent.Of(host, platformPort);
                double t = LoadTimes.Now;
                yield return set.Core();
                if (watch != contentWatch || screen != Screen.Characters) yield break;
                if (!set.Current || set.Revision == PluginAssets.Revision) continue;
                LogContent(set, t);
                Swap(set);
                if (creating || accountOpen || busy || legends.Open || deleteCharacter != null || graveyardCharacter != null || dead != null) yield break;
                carryOnUntil = switchUntil = Time.time + CarryOnSeconds;
                Debug.Log("[content] the server is back with new content: going on with character " + charId);
                StartPlaying(charId, -1);
                yield break;
            }
        }

        private bool CarryOn(string why)
        {
            if (Time.time >= carryOnUntil) return false;
            Debug.Log("[content] not there yet (" + why + "), trying again");
            Disconnect();
            screen = Screen.Connecting; status = "";
            switchRetryAt = Time.time + AgainSeconds;
            return true;
        }

        private void EnteredAfterSwap() { carryOnUntil = -1f; swapsInARow = 0; contentWatch++; }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
