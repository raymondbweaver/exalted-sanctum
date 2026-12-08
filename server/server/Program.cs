using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Threading;
using db;
using log4net;
using log4net.Config;
using System.Diagnostics;

namespace server
{
    internal class Program
    {
        private static HttpListener listener;

        internal static SimpleSettings Settings;
        internal static XmlData GameData;

        private static readonly ILog log = LogManager.GetLogger("Server");

        public static string ReleaseVersion()
        {
            try { return File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VERSION")).Trim(); }
            catch (Exception) { return "?"; }
        }

        private static void Main(string[] args)
        {
            GlobalContext.Properties["LogName"] = "server";
            GlobalContext.Properties["PerfName"] = "perf";
            XmlConfigurator.ConfigureAndWatch(new FileInfo("log4net.config"));

            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.Name = "Entry";

            using (Settings = new SimpleSettings("server"))
            {
                if (!Database.MigrateAtStart(Settings.GetValue("conn"), Settings.GetValue<bool>("schemaAhead", "false"), ReleaseVersion()))
                {
                    LogManager.Shutdown();
                    Environment.Exit(1);
                }
                if (Array.IndexOf(args, "--migrate") >= 0) return;
                GameData = new XmlData();
                var port = Settings.GetValue<int>("port", "8080");

                RequestHandler.LoadHandlers();
                clientError.add.StartSweeps();

                listener = new HttpListener();
                var bindHost = Settings.GetValue<string>("bindHost", "+");
                listener.Prefixes.Add("http://" + bindHost + ":" + port + "/");
                RequireHttps = Settings.GetValue<bool>("requireHttps", "false");
                int newFame;
                Database.NewAccountFame = int.TryParse((Settings.GetValue<string>("newAccountFame", "0") ?? "").Trim(), out newFame) ? Math.Max(0, newFame) : 0;
                Database.NewAccountClassesUnlocked = Settings.GetValue<string>("newAccountClasses", "exalt").Trim().Equals("unlocked", StringComparison.OrdinalIgnoreCase);
                PasswordSignIn = Settings.GetValue<string>("passwordSignIn", "loopback").Trim() != "off";
                listener.Start();

                listener.BeginGetContext(ListenerCallback, null);
                Console.CancelKeyPress += (sender, e) => e.Cancel = true;
                log.Info("Exalted Sanctum v" + ReleaseVersion() + ", listening at port " + port + "..." + (RequireHttps ? " requireHttps: loopback callers only, passwords only through the platform's HTTPS proxy" : ""));

                db.StopSignal.Wait();

                log.Info("Terminating...");
                listener.Stop();
                GameData.Dispose();
            }
        }

        private static void ListenerCallback(IAsyncResult ar)
        {
            if (!listener.IsListening) return;
            var context = listener.EndGetContext(ar);
            listener.BeginGetContext(ListenerCallback, null);
            ProcessRequest(context);
        }

        internal static bool RequireHttps;

        internal static bool PasswordSignIn;

        internal static bool AdmitsCaller(System.Net.IPEndPoint remote)
        {
            if (remote == null) return false;
            return RequireHttps ? System.Net.IPAddress.IsLoopback(remote.Address) : ExaltedSanctum.Protocol.PrivateNetwork.IsPrivate(remote.Address);
        }

        private static void ProcessRequest(HttpListenerContext context)
        {
            try
            {
                if (!AdmitsCaller(context.Request.RemoteEndPoint))
                {
                    log.WarnFormat("{0} {1} from {2} -> 403, {3}", context.Request.HttpMethod, RequestHandler.LogSafe(context.Request.Url.LocalPath), context.Request.RemoteEndPoint,
                        RequireHttps ? "not loopback (requireHttps: the platform's HTTPS proxy is the only way in)" : "not a home-network address");
                    context.Response.StatusCode = 403;
                    context.Response.StatusDescription = "Forbidden";
                    context.Response.Close();
                    return;
                }
                var handler = RequestHandler.GetHandler(context);
                if (handler != null)
                    handler.HandleASync();
                else
                {
                    log.WarnFormat("{0} {1} from {2} -> 400, no handler for this route", context.Request.HttpMethod, RequestHandler.LogSafe(context.Request.Url.LocalPath), context.Request.RemoteEndPoint);
                    context.Response.StatusCode = 400;
                    context.Response.StatusDescription = "Bad request";
                    using (var wtr = new StreamWriter(context.Response.OutputStream))
                        wtr.Write("<h1>Bad request</h1>");
                    context.Response.Close();
                }
            }
            catch (Exception ex)
            {
                var id = RequestHandler.NewErrorRef();
                log.Error("Dispatch failed for " + context.Request.HttpMethod + " " + RequestHandler.LogSafe(context.Request.Url.LocalPath) + " from " + context.Request.RemoteEndPoint + " (ref " + id + ")", ex);
                try
                {
                    using (var wtr = new StreamWriter(context.Response.OutputStream))
                        wtr.Write("<Error>Internal Error (ref " + id + ")</Error>");
                    context.Response.Close();
                }
                catch (Exception) { }
            }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
