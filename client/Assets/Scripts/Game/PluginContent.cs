using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal abstract class PluginContent
    {
        public ContentSync.Outcome Outcome = ContentSync.Outcome.Offline;
        public bool MediaTried, MediaWhole;

        public abstract ContentCatalog Catalog { get; }
        public abstract string Error { get; }
        public abstract int Downloaded { get; }
        public abstract float Progress { get; }
        public string Revision { get { return Catalog != null ? Catalog.Revision : ""; } }
        public bool Current { get { return Outcome == ContentSync.Outcome.Ready || Outcome == ContentSync.Outcome.None; } }

        public abstract IEnumerator Core();
        public abstract IEnumerator Media();
        public abstract string PlaceOf(ContentFile f);
        public abstract byte[] Read(string place);
        public abstract IEnumerator SoundUrl(string place, Action<string> done);
        public virtual void Free(string url) { }

        public static PluginContent Of(string host, int port)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebContent();
#else
            return new DiskContent(host, port);
#endif
        }

        public static IEnumerator Ask(string host, int port, Action<string> done)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            yield return WebContent.AskRevision(done);
#else
            var work = Task.Run(() => ContentSync.Ask(new PlatformSession(host, port).BaseUrl));
            while (!work.IsCompleted) yield return null;
            done(work.IsFaulted ? null : work.Result);
#endif
        }
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    internal sealed class DiskContent : PluginContent
    {
        private readonly string host, folder;
        private readonly int port;
        private volatile ContentSync sync;
        private string failed;

        public DiskContent(string host, int port)
        {
            this.host = host; this.port = port;
            folder = Path.Combine(Application.persistentDataPath, "content");
        }

        public override ContentCatalog Catalog { get { return sync != null ? sync.Catalog : null; } }
        public override string Error { get { return failed ?? (sync != null ? sync.Error : ""); } }
        public override int Downloaded { get { return sync != null ? sync.Downloaded : 0; } }
        public override float Progress { get { return sync != null ? sync.Progress : -1f; } }

        public override IEnumerator Core()
        {
            var work = Task.Run(() =>
            {
                sync = new ContentSync(new PlatformSession(host, port).BaseUrl, folder);
                return sync.Core();
            });
            while (!work.IsCompleted) yield return null;
            if (work.IsFaulted) failed = work.Exception.GetBaseException().Message;
            else Outcome = work.Result;
        }

        public override IEnumerator Media()
        {
            MediaTried = false;
            var work = Task.Run(() => sync == null || sync.Media());
            while (!work.IsCompleted) yield return null;
            if (work.IsFaulted) failed = work.Exception.GetBaseException().Message;
            MediaWhole = !work.IsFaulted && work.Result;
            MediaTried = true;
        }

        public override string PlaceOf(ContentFile f)
        {
            var path = sync.PathOf(f);
            return File.Exists(path) ? path : null;
        }

        public override byte[] Read(string place) { return File.ReadAllBytes(place); }

        public override IEnumerator SoundUrl(string place, Action<string> done) { done(new Uri(place).AbsoluteUri); yield break; }
    }
#endif
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
