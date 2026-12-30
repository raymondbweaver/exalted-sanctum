using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {

        private void OpenAccount()
        {
            if (busy) return;
            accountOpen = screen == Screen.Playing && dead == null;
            accountPanel.InWorld = accountOpen;
            status = "";
            accountPanel.Open(host, platformPort, user, platform);
            if (accountOpen) { chatOpen = false; KeyboardMouseInput.Typing = true; }
            else screen = Screen.Account;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused && accountPanel != null && (accountOpen || screen == Screen.Account)) accountPanel.ReturnedToGame();
        }
        private void RedeemLaunch(string ticket)
        {
            if (busy) return;
            busy = true; status = "Signing in...";
            var h = host; var p = apiPort;
            Offload.Run(() =>
            {
                try
                {
                    var session = new PlatformSession(h, platformPort);
                    session.RedeemLaunch(ticket);
                    var acc = new AccountApi(h, p, session).ListCharacters(session.Username, null);
                    mainThread.Enqueue(() =>
                    {
                        platform = session; user = session.Username; pass = "";
                        account = acc; busy = false; status = "";
                        SaveLogin(); screen = Screen.Characters;
                        var last = LastPlayed(acc);
                        Debug.Log("Launch ticket redeemed for " + user + (last != null ? ", playing character " + last.Id : ", no living character"));
                        if (last != null) StartPlaying(last.Id, -1);
                        else OpenCreateIfNoCharacter();
                    });
                }
                catch (Exception ex) { mainThread.Enqueue(() => { busy = false; status = Short(ex); if (ex is ClientUpdateRequiredException) { statusTitle = "Update needed"; statusLink = Website; } }); }
            });
        }

        private void Login(bool autoPlay = false)
        {
            if (busy) return;
            busy = true; status = "Logging in...";
            var h = host; var p = apiPort; var u = user; var pw = pass;
            Offload.Run(() =>
            {
                try
                {
                    var session = new PlatformSession(h, platformPort);
                    session.Login(u, pw);
                    var acc = new AccountApi(h, p, session).ListCharacters(session.Username, null);
                    mainThread.Enqueue(() =>
                    {
                        platform = session; pass = ""; user = session.Username;
                        account = acc; busy = false; status = "";
                        SaveLogin();
                        screen = Screen.Characters;
                        if (autoPlay) AutoPlay();
                        else OpenCreateIfNoCharacter();
                    });
                }
                catch (Exception ex) { mainThread.Enqueue(() => { busy = false; status = Short(ex); }); }
            });
        }

        private void SaveLogin()
        {
            PlayerPrefs.SetInt("remember", remember ? 1 : 0);
            if (remember) { PlayerPrefs.SetString("host", host); PlayerPrefs.SetString("user", user); PlayerPrefs.DeleteKey("pass"); }
            else { PlayerPrefs.DeleteKey("host"); PlayerPrefs.DeleteKey("user"); PlayerPrefs.DeleteKey("pass"); }
            PlayerPrefs.Save();
        }

        private void Logout()
        {
            if (busy) return;
            refreshTicket++;
            var session = platform;
            platform = null; account = null; pass = "";
            Disconnect(); screen = Screen.Login; statusTitle = "Logout";
            busy = true; status = "Signing out...";
            Offload.Run(() =>
            {
                var message = "";
                try { if (session != null) session.Logout(); }
                catch (Exception ex) { message = "Signed out locally. " + Short(ex); }
                mainThread.Enqueue(() => { busy = false; status = message; });
            });
        }

        private void Register()
        {
            if (busy) return;
            busy = true; status = "Registering...";
            var h = host; var p = apiPort; var u = user; var pw = pass; var em = email;
            Offload.Run(() =>
            {
                try
                {
                    var err = new AccountApi(h, p).Register("", u, pw, em);
                    mainThread.Enqueue(() => { busy = false; status = err ?? "Account created. Now log in."; });
                }
                catch (Exception ex) { mainThread.Enqueue(() => { busy = false; status = Short(ex); }); }
            });
        }

        private void ChooseName()
        {
            if (busy || string.IsNullOrEmpty(newName)) return;
            busy = true; status = "Setting name...";
            var h = host; var p = apiPort; var u = user; var pw = pass; var nn = newName;
            Offload.Run(() =>
            {
                try
                {
                    var err = new AccountApi(h, p, platform).SetName(u, pw, nn);
                    mainThread.Enqueue(() => { busy = false; status = err ?? "Name set."; if (err == null) RefreshAccount(); });
                }
                catch (Exception ex) { mainThread.Enqueue(() => { busy = false; status = Short(ex); }); }
            });
        }

        private int refreshTicket;

        private void RefreshAccount()
        {
            var h = host; var p = apiPort; var u = user; var pw = pass; var session = platform;
            int ticket = ++refreshTicket;
            charsPanel.Refreshing = true;
            Offload.Run(() =>
            {
                AccountInfo refreshed = null; string error = null;
                try { refreshed = new AccountApi(h, p, session).ListCharacters(u, pw); }
                catch (Exception ex) { error = Short(ex); }
                mainThread.Enqueue(() =>
                {
                    if (ticket != refreshTicket) return;
                    charsPanel.Refreshing = false;
                    if (refreshed != null) { account = refreshed; charsPanel.Status = ""; }
                    else charsPanel.Status = "Could not refresh characters. Close and reopen to retry. " + error;
                });
            });
        }
        private static ExaltedSanctum.Protocol.CharacterInfo LastPlayed(AccountInfo acc)
        {
            ExaltedSanctum.Protocol.CharacterInfo best = null;
            foreach (var c in acc.Characters)
                if (!c.Dead && (best == null || c.LastSeen > best.LastSeen)) best = c;
            return best;
        }

        private void AutoPlay()
        {
            foreach (var c in account.Characters) if (!c.Dead) { StartPlaying(c.Id, -1); return; }
            StartPlaying(-1, 0x030e);
        }

        private static string Short(Exception ex)
        {
            var m = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            return m.Length > 160 ? m.Substring(0, 160) : m;
        }

        private void StartPlaying(int charId, int createType, bool screenUp = false)
        {
            dead = null;
            AudioManager.Play("char_select");
            pendingGameId = FirstWorld(createType); pendingCharId = charId; pendingCreateType = createType;
            if (!screenUp) { BeginLoading(pendingGameId == TutorialId ? "Tutorial" : "Exalted Sanctum"); LoadTimes.Begin("play from the character screen"); }
            Connect(host, gamePort);
        }

        private void Connect(string gameHost, int port = 2050)
        {
            Disconnect();
            screen = Screen.Connecting; status = "Connecting...";
            world.Clear(); combat.Clear();
            me = null; myObjectId = -1;
            mySummons.Clear();
            var gameId = pendingGameId;
            var session = platform;
            var generation = connectionGeneration;
            Offload.Run(() =>
            {
                GameConnection c = null;
                try
                {
                    LoadTimes.Mark("ticket asked");
                    var hello = session.WorldHello(gameId);
                    LoadTimes.Mark("ticket came");
                    c = new GameConnection();
#if UNITY_WEBGL && !UNITY_EDITOR
                    c.Connect(WebPlayer.GameAddress(gameHost, port), port);
#else
                    c.Connect(gameHost, port);
#endif
                    c.Send(hello);
                    LoadTimes.Mark("Hello sent");
                    var connected = c;
                    mainThread.Enqueue(() =>
                    {
                        if (generation != connectionGeneration) { connected.Dispose(); return; }
                        con = connected; con.HoldSends = true;
                        netStep = new NetworkStep(); lastRttMs = -1; updatesToAck = 0; enemyShotsHandled = 0; enemyShotUnknown = false;
                    });
                }
                catch (Exception ex)
                {
                    if (c != null) c.Dispose();
                    mainThread.Enqueue(() => { if (generation == connectionGeneration && !CarryOn(Short(ex))) Fail("Could not connect: " + Short(ex)); });
                }
            });
        }

        private void Disconnect()
        {
            if (legends != null) legends.Close();
            accountOpen = false; deleteCharacter = null; graveyardCharacter = null; KeyboardMouseInput.Typing = false;
            mapLoad.Reset(); leftAt = -1f;
            connectionGeneration++;
            if (con != null) { con.Dispose(); con = null; }
        }

        private static bool SwitchHeld(string message)
        {
            return message != null && (message.StartsWith("Account in use") || message == "Failed to Connect.");
        }

        private void Fail(string message)
        {
            switchUntil = switchRetryAt = carryOnUntil = -1f;
            Debug.Log("Connection ended in " + (mapName ?? "?") + ": " + message);
            Disconnect();
            world.Clear(); combat.Clear();
            statusTitle = "Disconnected"; status = message; statusLink = null;
            screen = account != null ? Screen.Characters : Screen.Login;
            if (account != null) RefreshAccount();
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
