using System;
using System.Collections;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient : MonoBehaviour, ICombatHost
    {
        private const float HoldSeconds = 2.2f, FadeSeconds = 0.7f;
        private static readonly Color SplashBack = new Color(0.12f, 0.04f, 0.18f);
        private bool booting = true, splashSkipped;
        private Texture2D splashTex;
        private float splashShownAt, splashReleasedAt = -1f;
        private int splashPictureFrom = int.MaxValue;

        private void BeginSplash()
        {
            splashShownAt = Time.realtimeSinceStartup;
            var args = Environment.GetCommandLineArgs();
            splashSkipped = Array.IndexOf(args, "-uicheck") >= 0 || Array.IndexOf(args, "-rendercheck") >= 0 || Array.IndexOf(args, "-audiocheck") >= 0;
            try
            {
                bool forCheck = false;
                if ((!splashSkipped || forCheck) && AssetFiles.Exists("UI/Menus/Splash.png"))
                {
                    splashTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                    splashTex.LoadImage(AssetFiles.ReadBytes("UI/Menus/Splash.png"), !forCheck);
                }
            }
            catch (Exception e) { Debug.LogWarning("Splash: " + e.Message); splashTex = null; }
        }

        private IEnumerator BootAfterFirstFrame()
        {
            yield return new WaitForEndOfFrame();
            yield return null;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebPlayer.Install();
            yield return WebPlayer.LoadConfig();
            WebPlayer.Status = "Downloading the game's files..."; WebPlayer.Progress = 0f;
            yield return AssetFiles.Load(p => { WebPlayer.Status = "Downloading the game's files: " + (int)(p * 100f) + "%"; WebPlayer.Progress = p * WebDownloadShare; });
            if (AssetFiles.LoadError != null) { WebPlayer.Status = AssetFiles.LoadError; WebPlayer.Progress = -1f; yield break; }
            WebPlayer.Status = "Loading..."; WebPlayer.Progress = WebDownloadShare;
            yield return null;
            if (splashTex == null && AssetFiles.Exists("UI/Menus/Splash.png"))
            {
                splashTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                splashTex.LoadImage(AssetFiles.ReadBytes("UI/Menus/Splash.png"), true);
            }
#endif
            yield return FetchPlugins();
            double t = LoadTimes.Now;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[load] data starts {0:0} ms after the process", Time.realtimeSinceStartup * 1000f));
            var files = GameData.ReadDataFiles(true);
            splashPictureFrom = Time.frameCount + 3;
            int cap = Application.targetFrameRate, vsync = QualitySettings.vSyncCount, frames = 0;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30;
            System.Threading.Tasks.Task<GameData> load = null;
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    if (load.IsFaulted || load.Result != null || !files.Unread) break;
                    GameData.ReadBytes(files);
                }
                load = Offload.NoThreads ? LoadHere(files) : System.Threading.Tasks.Task.Run(() => GameData.Load(files));
                while (!load.IsCompleted)
                {
                    frames++;
                    yield return null;
                }
            }
            QualitySettings.vSyncCount = vsync; Application.targetFrameRate = cap;
            if (load.IsFaulted) Debug.LogWarning("The data did not load on a worker (" + load.Exception.GetBaseException().Message + "); loading it here");
            else bootData = load.Result;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[load] data: {0:0} ms on a worker, {1} splash frames drawn meanwhile", LoadTimes.Now - t, frames));
#if UNITY_WEBGL && !UNITY_EDITOR
            WebPlayer.Progress = WebDataShare;
#endif
            Boot();
        }

        private GameData bootData;

        private static System.Threading.Tasks.Task<GameData> LoadHere(GameData.DataFiles files)
        {
            try { return System.Threading.Tasks.Task.FromResult(GameData.Load(files)); }
            catch (Exception e) { return System.Threading.Tasks.Task.FromException<GameData>(e); }
        }

        internal bool SplashOver;

        private void ReleaseSplash()
        {
            if (splashTex != null) { Destroy(splashTex); splashTex = null; }
            splashReleasedAt = -1f; splashSkipped = true;
        }

        private void BootDone()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            StartCoroutine(BootDoneAfterSounds());
#else
            FinishBoot();
#endif
        }

        private void FinishBoot()
        {
            booting = false;
            splashReleasedAt = Time.realtimeSinceStartup;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private const float WebDownloadShare = 0.6f, WebDataShare = 0.65f;

        private IEnumerator BootDoneAfterSounds()
        {
            float p;
            while ((p = AudioManager.EffectsProgress()) < 1f)
            {
                WebPlayer.Status = "Loading sounds: " + (int)(p * 100f) + "%";
                WebPlayer.Progress = WebDataShare + (1f - WebDataShare) * p;
                yield return null;
            }
            WebPlayer.Status = null; WebPlayer.Progress = -1f;
            FinishBoot();
        }
#endif

        private void DrawSplash(float alpha)
        {
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            var old = GUI.color;
            GUI.color = new Color(SplashBack.r, SplashBack.g, SplashBack.b, alpha);
            GuiBatch.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            if (splashTex != null && (!booting || Time.frameCount >= splashPictureFrom))
            {
                float s = Mathf.Max(w / splashTex.width, h / splashTex.height);
                float dw = splashTex.width * s, dh = splashTex.height * s;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GuiBatch.DrawTexture(new Rect((w - dw) / 2f, (h - dh) / 2f, dw, dh), splashTex);
            }
            if (booting && WebPlayer.Status != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(new Rect(20f, h - 60f, w - 40f, 40f), WebPlayer.Status, new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true });
                if (WebPlayer.Progress >= 0f)
                {
                    float bw = Mathf.Min(480f, w * 0.6f), bx = (w - bw) / 2f, by = h - 78f;
                    GUI.color = new Color(0f, 0f, 0f, 0.6f * alpha);
                    GuiBatch.DrawTexture(new Rect(bx - 2f, by - 2f, bw + 4f, 14f), Texture2D.whiteTexture);
                    GUI.color = new Color(0.78f, 0.62f, 1f, alpha);
                    GuiBatch.DrawTexture(new Rect(bx, by, bw * Mathf.Clamp01(WebPlayer.Progress), 10f), Texture2D.whiteTexture);
                }
            }
            GUI.color = old;
        }

        private void DrawSplashFade()
        {
            if (splashReleasedAt < 0f || splashSkipped) return;
            float fadeFrom = Mathf.Max(splashReleasedAt, splashShownAt + HoldSeconds);
            float t = (Time.realtimeSinceStartup - fadeFrom) / FadeSeconds;
            if (t >= 1f)
            {
                if (splashTex != null) { Destroy(splashTex); splashTex = null; }
                splashReleasedAt = -1f; splashSkipped = true;
                return;
            }
            DrawSplash(1f - Mathf.Clamp01(t));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
