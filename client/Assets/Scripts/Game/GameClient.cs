using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient : MonoBehaviour, ICombatHost
    {
        private enum Screen { Login, Characters, Connecting, Playing, Account }

        private const int NexusId = -2;

        private Screen screen = Screen.Login;
        private string host = "127.0.0.1", user = "", pass = "", email = "", newName = "", status = "";
        private int apiPort = 8080, gamePort = 2050, platformPort = 8090;
        private bool busy, remember = true;
        private AccountInfo account;
        private PlatformSession platform;
        private AccountPanel accountPanel;
        private bool accountOpen;
        private LegendsPanel legends;
        private bool legendsWasOpen;
        private int connectionGeneration;

        private SheetLibrary sheets;
        private GameData data;
        private WorldView world;
        private CombatSystem combat;
        private Minimap minimap;
        private DrunkBlur drunk;
        private MotionBlur motionBlur;
        private Sidebar sidebar;
        private Camera cam;
        private Font uiFont;

        private GameConnection con;
        private float switchHeldSince = -1f;
        private bool switchSent;
        private readonly HashSet<int> mySummons = new HashSet<int>();
        private float nextSteer;
        private int pendingGameId = NexusId;
        private int pendingCharId = -1;
        private int pendingCreateType = -1;
        private int myObjectId = -1;
        private WorldObject me;
        private Vector2 myPos;
        private string mapName = "";
        private sealed class ChatLine
        {
            public string Name, Text, Recipient, Title = ""; public int Stars = -1; public float Time;
            public readonly string[] Rich = new string[2], RichName = new string[2]; public readonly int[] RichKey = new int[2];
        }
        private readonly List<ChatLine> chat = new List<ChatLine>();
        private GUIStyle chatStyle, chatHint;
        private readonly List<ChatLine> chatShown = new List<ChatLine>();
        private readonly List<float> chatHeights = new List<float>();
        private string chatHintText; private KeyCode chatHintKey;
        private Func<int, WorldObject> findObject;
        private const float ChatShownSeconds = 20f;
        private int tickCount;
        private float tickSeconds;
        private int lastTickId = -1;
        private readonly MoveRecords moveRecords = new MoveRecords();
        private readonly WalkGround walkGround = new WalkGround();
        private int lastFrameMs = -1;
        private Particles.Dash dash;
        private int dashState, dashCoolMs;
        private int prevFrameMs;
        private int sinkLevel;
        private int sinkMs;

        internal static int NowMs { get { return (int)(Time.realtimeSinceStartupAsDouble * 1000.0); } }
        private const int SinkMax = 18;

        private readonly Offload.Queue mainThread = new Offload.Queue();

        private IGameInput controls = new KeyboardMouseInput();
        private GameMenu menu;
        private Hud hud;
        private readonly GoldShop goldShop = new GoldShop();
        private CharactersPanel charsPanel;
        private int switchId = -1;
        private int switchCreateType = -1;
        private float switchUntil = -1f, switchRetryAt = -1f;
        private const float SwitchHoldSeconds = 5f, SwitchRetrySeconds = 0.1f;

        private bool InCharactersArea => CharactersAreaFor(mapName);
        internal static bool CharactersAreaFor(string map) { return map == "Nexus" || map == "Vault" || (map != null && map.StartsWith("Guild Hall", StringComparison.Ordinal)); }
        private bool CanUseCharacters => screen == Screen.Playing && con != null && InCharactersArea;
        private bool CreatingInWorld => creating && screen == Screen.Playing;

        private int hpBarsBeforeToggle;

        private void ToggleHpBars()
        {
            int bars = Options.Int("hpBars", 0);
            if (bars != 3) { hpBarsBeforeToggle = bars; Options.SetInt("hpBars", 3); }
            else Options.SetInt("hpBars", hpBarsBeforeToggle);
        }

        private void OpenLegends()
        {
            if (account == null) return;
            legends.Show(host, apiPort, account.AccountId);
            chatOpen = false; charsPanel.Open = false; KeyboardMouseInput.Typing = true;
        }

        private void SwitchCharacter(int charId)
        {
            if (!CanUseCharacters) return;
            Debug.Log("Character switcher: leaving " + mapName + " to play character " + charId + " in the Nexus");
            LoadTimes.Begin("character switch");
            Disconnect();
            world.Clear(); combat.Clear(); me = null;
            RefreshAccount();
            BeginLoading("Nexus");
            screen = Screen.Connecting; status = "Connecting...";
            switchId = charId; switchUntil = Time.time + SwitchHoldSeconds;
        }

        private void NewCharacterFromGame()
        {
            if (!CanUseCharacters) return;
            RefreshAccount();
            creating = true; createClass = -1; createScroll = -1f; status = "";
            charsPanel.Open = false; chatOpen = false; KeyboardMouseInput.Typing = true;
        }

        private void CloseCreateInWorld()
        {
            creating = false; status = ""; KeyboardMouseInput.Typing = false;
        }

        private void CreateFromGame(int classType)
        {
            creating = false;
            Debug.Log("Character switcher: leaving " + mapName + " to create a new character in the Nexus");
            LoadTimes.Begin("new character");
            Disconnect();
            world.Clear(); combat.Clear(); me = null;
            BeginLoading("Nexus");
            screen = Screen.Connecting; status = "Connecting...";
            switchCreateType = classType; switchUntil = Time.time + SwitchHoldSeconds;
        }

        private void BuySlot()
        {
            if (account == null || busy) return;
            busy = true;
            var h = host; var p = apiPort; var u = user; var pw = pass;
            Offload.Run(() =>
            {
                string err;
                try { err = new AccountApi(h, p, platform).PurchaseCharSlot(u, pw); }
                catch (Exception ex) { err = Short(ex); }
                mainThread.Enqueue(() =>
                {
                    busy = false;
                    charsPanel.Status = err ?? "Character slot bought.";
                    statusTitle = "Buy Character Slot"; status = charsPanel.Status;
                    if (err == null) { if (account != null) account.MaxChars++; RefreshAccount(); }
                });
            });
        }

        private void CallApi(Func<AccountApi, string, string, object> call, Action<object, string> done)
        {
            var h = host; var p = apiPort; var u = user; var pw = pass;
            Offload.Run(() =>
            {
                object result = null; string error = null;
                try { result = call(new AccountApi(h, p, platform), u, pw); }
                catch (Exception ex) { error = Short(ex); }
                mainThread.Enqueue(() => done(result, error));
            });
        }

        private bool CanGiveItems { get { return account != null && account.Rank >= 7; } }

        internal void StepSink(int tickMs)
        {
            var under = world.GroundAt(myPos.x, myPos.y);
            if (under != null && under.Sinking) { sinkMs += Math.Max(0, tickMs); sinkLevel = Math.Min(SinkMax, Math.Max(1, (sinkMs + SinkStepMs - 1) / SinkStepMs)); }
            else { sinkMs = 0; sinkLevel = 0; }
            world.OwnSinkLevel = sinkLevel;
        }
        private const int SinkStepMs = 200;

        WorldObject ICombatHost.Me { get { return me; } }
        Vector2 ICombatHost.MyPosition { get { return myPos; } }
        int ICombatHost.NowMs { get { return (int)(Time.realtimeSinceStartup * 1000f); } }
        int ICombatHost.Stat(StatsType type) { return Stat(type); }
        void ICombatHost.Send(ClientPacket packet) { if (con != null) { LogLeaving(packet, "the sidebar"); con.Send(packet); LeaveOnSend(packet); } }

        private void LogLeaving(ClientPacket packet, string from)
        {
            if (packet is EscapePacket) Debug.Log("Escape to the Nexus sent from " + from + " in " + mapName);
            else if (packet is UsePortalPacket up) { var o = world.Find(up.ObjectId); Debug.Log("UsePortal sent from " + from + " in " + mapName + ": " + (o != null && o.Info != null ? o.Info.Id : "object " + up.ObjectId)); }
        }
        void ICombatHost.SendNow(ClientPacket packet)
        {
            if (con == null) return;
            con.Send(packet);
            try { con.FlushSends(); }
            catch (Exception) { }
        }

        private Vector2 dashFrom, dashTo;
        private float dashAt = -1f, dashFlight, dashSafeUntil, dashTrailAt = -1f;
        private int dashPostMs;
        private Color dashColor;
        void ICombatHost.StartDash(Vector2 to, float tilesPerMs, int postCondMs, Color color)
        {
            dashFrom = myPos; dashTo = to; dashAt = Time.time; dashPostMs = postCondMs; dashColor = color;
            dashFlight = Vector2.Distance(myPos, to) / Mathf.Max(0.0001f, tilesPerMs) / 1000f;
            dashTrailAt = Time.time + 0.4f * dashFlight;
        }
        bool ICombatHost.Dashing { get { return dashAt >= 0f; } }
        bool ICombatHost.DashUnhittable { get { return dashAt >= 0f || Time.time < dashSafeUntil; } }

        private void DashStep()
        {
            float t = dashFlight > 0f ? (Time.time - dashAt) / dashFlight : 1f;
            myPos = world.MovePlayer(myPos, Vector2.Lerp(dashFrom, dashTo, Mathf.Min(1f, t)));
            if (t >= 1f || Vector2.Distance(myPos, dashTo) < 0.01f || Time.time - dashAt > dashFlight + 0.4f) EndDash();
        }

        private void EndDash()
        {
            if (dashAt < 0f) return;
            dashAt = -1f;
            dashSafeUntil = Time.time + dashPostMs / 1000f;
            ((ICombatHost)this).SendNow(new DashEndPacket { Time = NowMs });
            sidebar.DashEnded();
        }

        private void Start()
        {
            if (VideoSettings.CheckRun) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = VideoSettings.CheckFrameRate; UnityEngine.Screen.SetResolution(2560, 1600, FullScreenMode.FullScreenWindow); }
            BeginSplash();
            StartCoroutine(BootAfterFirstFrame());
            Notices.DeathIcon = DeathNoticeIcon;
        }

        private Sprite DeathNoticeIcon(int graveType)
        {
            ObjectInfo grave;
            if (data == null || WorldView.Current == null) return null;
            if (graveType > 0 && data.Objects.TryGetValue(graveType, out grave) && grave.Texture.IsValid) return WorldView.Current.PictureOfInfo(grave);
            return data.ObjectsById.TryGetValue("Gravestone 11", out grave) ? WorldView.Current.PictureOfInfo(grave) : null;
        }

        private void Boot()
        {
            HelloPacket.DefaultRelease = Application.version;
            double bootAt = LoadTimes.Now, t = bootAt;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[load] boot starts {0:0} ms after the process", Time.realtimeSinceStartup * 1000f));
            sheets = new SheetLibrary();
            LoadTimes.Phase("sheets", t); t = LoadTimes.Now;
            sheets.PrefetchFiles();
            Application.quitting += KeepRealmSheets;
            data = bootData ?? GameData.LoadFromStreamingAssets(); bootData = null;
            LoadTimes.Phase("data (left to load at boot)", t); t = LoadTimes.Now;

            var camGo = new GameObject("Camera");
            cam = camGo.AddComponent<Camera>();
            drunk = camGo.AddComponent<DrunkBlur>(); drunk.enabled = false;
            motionBlur = camGo.AddComponent<MotionBlur>(); motionBlur.enabled = false;
            cam.orthographic = true;
            cam.allowHDR = false; cam.allowMSAA = false;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            new GameObject("Audio").AddComponent<AudioManager>();
            world = new WorldView(sheets, data);
            mapLoad = new MapLoad(world);
            combat = new CombatSystem(data, sheets, world, this);
            combat.PetStasisHit = OnPetStasisHit;
            minimap = new Minimap(world);
            sidebar = new Sidebar(sheets, data, world, minimap, this);
            sidebar.Combat = combat;
            hud = new Hud(sheets, data);
            hud.OpenGoldShop = goldShop.Show;
            sidebar.OpenGoldShop = goldShop.Show;
            minimap.QuestId = () => hud.QuestObjectId;
            world.QuestShown = hud.IsQuest;
            charsPanel = new CharactersPanel(data, sheets)
            {
                Account = () => account, CurrentCharId = () => pendingCharId,
                Play = SwitchCharacter, NewCharacter = NewCharacterFromGame, BuySlot = BuySlot, Delete = BeginDeleteCharacter, ViewDeath = OpenGraveyardCharacter
            };
            hud.OpenCharacters = () => { if (!CanUseCharacters) return; charsPanel.Open = !charsPanel.Open; charsPanel.Status = ""; if (charsPanel.Open) RefreshAccount(); };
            legends = new LegendsPanel(data, sheets, action => mainThread.Enqueue(action)) { ItemTooltip = (type, mouse, w, h) => sidebar.DrawInspectionTooltip(type, mouse, w, h) };
            LoadTimes.Phase("camera, world and panels", t); t = LoadTimes.Now;
            MakeMapEditor();
            menu = new GameMenu { Notify = text => AddChat(text), CanGiveItems = () => CanGiveItems, OpenAccount = OpenAccount, OpenLegends = OpenLegends, LeaveWorld = () => Fail("") };
            accountPanel = new AccountPanel(action => mainThread.Enqueue(action),
                () => { accountOpen = false; KeyboardMouseInput.Typing = false; if (screen != Screen.Playing) { screen = account != null ? Screen.Characters : Screen.Login; if (account != null) RefreshAccount(); } },
                message =>
                {
                    accountOpen = false; KeyboardMouseInput.Typing = false; refreshTicket++; Disconnect(); platform = null; account = null; pass = "";
                    screen = Screen.Login; busy = false; status = message;
                });
            accountPanel.LeaveWorld = () => { accountOpen = false; KeyboardMouseInput.Typing = false; Fail(""); };
            accountPanel.Info = () => account; accountPanel.Icon = index => { var icon = sheets.Get("exaltLofiObj3", index); return icon != null ? icon.texture : null; };
            GameMenu.ApplyQuality();
            sidebar.OpenMenu = menu.OpenMenu;
            sidebar.CallApi = CallApi;
            sidebar.CharacterId = () => pendingCharId;
            sidebar.OwnedSkins = () => account?.OwnedSkins;
            sidebar.ChatLine = text => AddChat("*Client*", text);
            hud.OpenPlayerMenu = o => sidebar.OpenPlayerMenu(o);
            WorldView.Yaw = Options.DefaultYaw;
            WorldView.Zoom = Options.ZoomFactor(Options.ZoomIndex);

            useGUILayout = false;
            var a = Environment.GetCommandLineArgs();
            remember = PlayerPrefs.GetInt("remember", 1) == 1;
            if (remember)
            {
                host = PlayerPrefs.GetString("host", host);
                user = PlayerPrefs.GetString("user", "");
                PlayerPrefs.DeleteKey("pass");
            }
            var serverFile = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "server.txt");
            if (System.IO.File.Exists(serverFile))
            {
                var named = System.IO.File.ReadAllText(serverFile).Trim();
                if (named.Length > 0) host = named;
            }
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-host") host = a[i + 1];
#if UNITY_WEBGL && !UNITY_EDITOR
            WebPlayer.Apply(ref host, ref apiPort, ref gamePort, ref platformPort);
            WebPlayer.KeepAnswering(HiddenStep);
#endif
            PlayerPrefs.DeleteKey("pass");
            PlayerPrefs.Save();
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-launchTicket") RedeemLaunch(a[i + 1]);
            LoadTimes.Phase("map editor, menus and the rest", t);
            LoadTimes.Phase("boot", bootAt);
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[load] boot done {0:0} ms after the process", Time.realtimeSinceStartup * 1000f));
            BootDone();
        }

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

        private static readonly string[] EffectNames =
        {
            null, "Quiet", "Weak", "Slowed", "Sick", "Dazed", "Stunned", "Blind", "Hallucinating", "Drunk", "Confused", null, "Invisible", "Paralyzed",
            "Speedy", "Bleeding", null, "Healing", "Damaging", "Berserk", null, "Stasis", null, null, "Invulnerable", "Armored", "Armor Broken",
            null, null, "Unstable", "Darkness"
        };
        private static readonly bool[] EffectGood = new bool[31];
        static GameClient() { foreach (var i in new[] { 12, 14, 17, 18, 19, 24, 25 }) EffectGood[i] = true; }
        private static readonly string[] EffectNames2 = BuildEffectNames2();
        private static string[] BuildEffectNames2()
        {
            var n = new string[32];
            n[3] = "Petrified"; n[6] = "Curse"; n[16] = "Silenced"; n[17] = "Exposed"; n[18] = "Energized"; n[27] = "Inspired"; n[29] = "Drought";
            return n;
        }
        private const int EffectGood2 = CombatSystem.Fx2Inspired | CombatSystem.Fx2Energized;

        private void ShowPetStasis(WorldObject pet, int fxBefore)
        {
            int fx, owner;
            if (me == null || !pet.Stats.TryGetValue(StatsType.Effects, out fx) || (fx & ~fxBefore & (1 << 21)) == 0) return;
            if (Time.time - petStasisHitAt < PetStasisHitHolds) return;
            if (pet.Stats.TryGetValue(StatsType.PetOwner, out owner) && owner == me.Id)
                combat.ShowText(me, "Pet Stasis", new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
        }

        private float petStasisHitAt = -10f;
        private const float PetStasisHitHolds = 1f;

        private void OnPetStasisHit()
        {
            if (me == null) return;
            int owner;
            foreach (var o in world.Objects)
            {
                if (o.Info == null || o.Info.Class != "Pet" || !o.Stats.TryGetValue(StatsType.PetOwner, out owner) || owner != me.Id) continue;
                combat.ShowText(me, "Pet Stasis", new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
                petStasisHitAt = Time.time;
                return;
            }
        }

        private void ShowNewEffects(WorldObject o, int before, int after, int before2, int after2)
        {
            int started = after & ~before;
            for (int i = 1; i < EffectNames.Length; i++)
            {
                if ((started & (1 << i)) == 0 || EffectNames[i] == null || EffectGood[i]) continue;
                combat.ShowText(o, EffectNames[i], EffectGood[i] ? new Color32(0xFF, 0xE0, 0x30, 255) : new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
            }
            int started2 = after2 & ~before2;
            for (int i = 0; i < EffectNames2.Length; i++)
            {
                if ((started2 & (1 << i)) == 0 || EffectNames2[i] == null || (EffectGood2 & (1 << i)) != 0) continue;
                bool good = (EffectGood2 & (1 << i)) != 0;
                combat.ShowText(o, EffectNames2[i], good ? new Color32(0xFF, 0xE0, 0x30, 255) : new Color32(0xFF, 0x30, 0x30, 255), CombatSystem.TextKind.Condition);
            }
        }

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
                    mainThread.Enqueue(() => { if (generation == connectionGeneration) Fail("Could not connect: " + Short(ex)); });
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
            switchUntil = switchRetryAt = -1f;
            Debug.Log("Connection ended in " + (mapName ?? "?") + ": " + message);
            Disconnect();
            world.Clear(); combat.Clear();
            statusTitle = "Disconnected"; status = message; statusLink = null;
            screen = account != null ? Screen.Characters : Screen.Login;
            if (account != null) RefreshAccount();
        }

        private const int MaxPacketsPerFrame = 2000;
        private int updatesToAck, enemyShotsHandled;
        private bool enemyShotUnknown;
        private bool packetBacklog;
        private int lastRttMs = -1;

        private NetworkStep netStep = new NetworkStep();
        private readonly PacketLatency netLatency = new PacketLatency();
        private readonly UpdateAckPacket updateAck = new UpdateAckPacket();
        private readonly ShotCountPacket shotCount = new ShotCountPacket();
        private readonly MovePacket move = new MovePacket();
        private readonly TimedPosition[][] moveArrays = new TimedPosition[32][];
        private TimedPosition[] MoveArray(int n)
        {
            if (n >= moveArrays.Length) return new TimedPosition[n];
            return moveArrays[n] ?? (moveArrays[n] = new TimedPosition[n]);
        }
        private readonly int[] levelStatsBefore = new int[LevelStats.Length];

        private void HiddenStep()
        {
            if (booting || con == null || NowMs - updateRanMs < 700) return;
            HandlePackets();
        }
        private int updateRanMs, lastRecordMs;

        private void HandlePackets()
        {
            if (con == null) return;
            bool read = netStep.Frame(NowMs) || packetBacklog;
            bool step = netStep.SendDue;
            packetBacklog = false;
            if (step)
            {
                try
                {
                    for (; updatesToAck > 0; updatesToAck--) con.Send(updateAck);
                    if (enemyShotsHandled > 0)
                    {
                        shotCount.Time = enemyShotUnknown ? -1 : NowMs; shotCount.Count = (short)Math.Min(short.MaxValue, enemyShotsHandled);
                        con.Send(shotCount);
                        enemyShotsHandled = 0; enemyShotUnknown = false;
                    }
                }
                catch (Exception ex) { Fail("Disconnected: " + Short(ex)); return; }
            }
            FrameLog.Site("packets:answers");
            if (read) DispatchPackets();
            if (con == null || !step) return;
            try { con.FlushSends(); }
            catch (Exception ex) { Fail("Disconnected: " + Short(ex)); }
        }

        private void DispatchPackets()
        {
            for (int n = 0; ; n++)
            {
                if (n >= MaxPacketsPerFrame) { packetBacklog = true; return; }
                ServerPacket p;
                try { p = con.Poll(); }
                catch (Exception ex)
                {
                    if (dead != null) { Disconnect(); return; }
                    if (ex.InnerException is System.IO.InternalBufferOverflowException) { Fail("Disconnected: " + Short(ex)); return; }
                    Fail(screen == Screen.Playing ? "Disconnected: " + Short(ex) : "Server closed the connection (is the display name chosen?)"); return;
                }
                if (p == null) return;
                FrameLog.Site("packets:poll");
                try { Handle(p); }
                catch (Exception ex) { Debug.LogError("Error handling " + p.GetType().Name + ": " + ex); }
                PacketSite(p);
                netLatency.Applied(p.ArrivedMs, GameConnection.ClockMs);
                if (con == null) return;
            }
        }

        private void Handle(ServerPacket p)
        {
            switch (p)
            {
                case MapInfoPacket m:
                    switchUntil = -1f;
                    mapName = m.Name; Debug.Log("MapInfo name: \"" + mapName + "\"");
                    KeepRealmSheets();
                    if (Hud.IsRealm(mapName)) DecodeRealmAhead();
                    LoadTimes.Mark("MapInfo " + m.Name);
                    MapEditorWorld(m.Name);
                    charsPanel.Open = false; creating = false; goldShop.Open = false;
                    deleteCharacter = null; graveyardCharacter = null;
                    KeyboardMouseInput.Typing = false;
                    sidebar.AllowTeleport = m.AllowTeleport;
                    sidebar.AreaMaxPlayers = m.MaxPlayers; sidebar.AreaDifficulty = m.Difficulty;
                    sidebar.AreaMods = m.DungeonMods ?? "";
                    loadDifficulty = m.Difficulty; loadDifficultyAt = Time.time;
                    data.KeyStars = m.KeyStars;
                    hud.ClearQuests(); hud.EnteredAt = Time.time;
                    if (Hud.IsRealm(m.Name)) hud.SetLogOpen(Options.Bool(OptionRows.ExpandLogOption, true));
                    sidebar.ResetSocial();
                    world.BeginMap(m.Width, m.Height);
                    walkGround.Reset();
                    dash = null; dashAt = -1f; dashTrailAt = -1f;
                    combat.BeginConnection(m.Seed);
                    world.SetWeather(m.Weather, m.Background);
                    world.PlayerOnTopOff = WorldView.PlayerOnTopSafeMap(m.Name);
                    cam.backgroundColor = Weather.ClearColor(m.Background);
                    deathTrackHeld = false;
                    AudioManager.PlayMusic(m.Music, m.Name);
                    foreach (var xml in m.ClientXml) { try { data.AddXml(xml); } catch (Exception) { } }
                    foreach (var xml in m.ExtraXml) { try { data.AddXml(xml); } catch (Exception) { } }
                    LoadTimes.Mark("MapInfo handled (" + m.ClientXml.Length + " + " + m.ExtraXml.Length + " XML)");
                    if (pendingCreateType >= 0) { con.Send(new CreatePacket { ObjectType = (ushort)pendingCreateType, SkinType = (ushort)ChosenSkin(pendingCreateType) }); pendingCreateType = -1; }
                    else con.Send(new LoadPacket { CharacterId = pendingCharId });
                    status = "Loading " + m.Name + "...";
                    break;

                case CreateSuccessPacket cs:
                    myObjectId = cs.ObjectId; pendingCharId = cs.CharacterId;
                    viewRadiusSent = 0;
                    RefreshAccount();
                    break;

                case UpdatePacket u:
                    updatesToAck++;
                    PosLog.Update(u);
                    mapLoad.Update(u.Tiles);
                    FrameLog.Site("packets:update:tiles");
                    foreach (var d in u.NewObjects)
                    {
                        var o = world.Add(d);
                        if (d.Stats.Id == myObjectId)
                        {
                            me = o; me.IsSelf = true; myPos = o.Position;
                            LoadTimes.Mark("our player arrived, " + u.Tiles.Length + " tiles in its update");
                            moveRecords.Take(NowMs); moveRecords.LastClear = -1; lastFrameMs = -1;
                            if (screen != Screen.Connecting) EnterWorld();
                            else if (MapLoad.IsWholeMap(u.Tiles)) mapLoad.BeginHold(Time.time, MapLoad.MoreToCome(u.Tiles));
                            else EnterWorld();
                        }
                        else if (o != null && o.Info != null && o.Info.Loot && me != null && Vector2.Distance(o.Position, myPos) < 10f) AudioManager.Play("loot_appears");
                    }
                    FrameLog.Site("packets:update:new");
                    foreach (var id in u.RemovedObjectIds) world.Drop(id, myPos);
                    break;

                case NewTickPacket t:
                    tickCount++;
                    PosLog.Tick(t);
                    lastRttMs = t.ServerLastRttMs;
                    mapLoad.Tick();
                    foreach (var s in t.Statuses)
                    {
                        var o = world.Find(s.Id);
                        if (o == null) continue;
                        int maxHpBefore; o.Stats.TryGetValue(StatsType.MaximumHP, out maxHpBefore);
                        int hpBefore = 0; bool hadHp = o == me && o.Stats.TryGetValue(StatsType.HP, out hpBefore);
                        int levelBefore = 0; int[] statsBefore = null;
                        if (o == me && o.Stats.TryGetValue(StatsType.Level, out levelBefore))
                        {
                            statsBefore = levelStatsBefore;
                            for (int i = 0; i < LevelStats.Length; i++) o.Stats.TryGetValue(LevelStats[i], out statsBefore[i]);
                        }
                        int xpBefore = 0, fxBefore = 0, fx2Before = 0, fameBefore = 0;
                        if (o == me) { o.Stats.TryGetValue(StatsType.Experience, out xpBefore); o.Stats.TryGetValue(StatsType.Effects, out fxBefore); o.Stats.TryGetValue(StatsType.Effects2, out fx2Before); o.Stats.TryGetValue(StatsType.Fame, out fameBefore); }
                        bool pet = o.Info != null && o.Info.Class == "Pet";
                        if (pet) o.Stats.TryGetValue(StatsType.Effects, out fxBefore);
                        WorldView.ApplyStats(o, s);
                        if (pet) ShowPetStasis(o, fxBefore);
                        if (o.Dead) combat.OnStats(o, s);
                        if (o == me)
                        {
                            sidebar.OnMyStats(me, s);
                            int xpAfter, fxAfter, hpNow;
                            int lvlNow; o.Stats.TryGetValue(StatsType.Level, out lvlNow);
                            int fameAfter; o.Stats.TryGetValue(StatsType.Fame, out fameAfter);
                            if (lvlNow >= 20)
                            {
                                if (fameAfter > fameBefore && fameBefore > 0 && Options.Bool(OptionRows.FameGainOption, true)) combat.ShowText(o, "+" + (fameAfter - fameBefore) + " Fame", new Color32(0xF7, 0x93, 0x1E, 255));
                            }
                            else if (o.Stats.TryGetValue(StatsType.Experience, out xpAfter) && xpAfter > xpBefore && xpBefore > 0) combat.ShowText(o, "+" + (xpAfter - xpBefore), new Color32(0xB0, 0x60, 0xFF, 255));
                            if (hadHp && o.Stats.TryGetValue(StatsType.HP, out hpNow) && hpNow - hpBefore >= 12) combat.ShowText(o, "+" + (hpNow - hpBefore), new Color32(0x6F, 0xE0, 0x3F, 255));
                            int fx2After; o.Stats.TryGetValue(StatsType.Effects2, out fx2After);
                            if (!o.Stats.TryGetValue(StatsType.Effects, out fxAfter)) fxAfter = fxBefore;
                            ShowNewEffects(o, fxBefore, fxAfter, fx2Before, fx2After);
                        }
                        int levelAfter;
                        if (statsBefore != null && o.Stats.TryGetValue(StatsType.Level, out levelAfter) && levelAfter > levelBefore)
                        {
                            var parts = new List<string>();
                            for (int i = 0; i < LevelStats.Length; i++)
                            {
                                int after; o.Stats.TryGetValue(LevelStats[i], out after);
                                if (after > statsBefore[i]) parts.Add("+" + (after - statsBefore[i]) + " " + LevelStatNames[i]);
                            }
                            levelUpText = "Reached level " + levelAfter + "! " + string.Join(", ", parts);
                            levelUpUntil = Time.time + 9f;
                            Notices.Add(levelUpText, Notices.Kind.LevelUp);
                            AudioManager.Play("level_up");
                            combat.ShowText(o, "Level Up!", new Color32(0xC0, 0x70, 0xFF, 255), CombatSystem.TextKind.LevelUp);
                            combat.LevelUpEffect(o);
                        }
                        int hpAfter;
                        if (hadHp && o.Stats.TryGetValue(StatsType.HP, out hpAfter) && hpAfter < hpBefore)
                        {
                            int maxHpAfter; o.Stats.TryGetValue(StatsType.MaximumHP, out maxHpAfter);
                            int damage = HealthChange.UnreportedDamage(hpBefore, hpAfter, maxHpBefore, maxHpAfter, combat.DamageShown);
                            if (damage > 0)
                            {
                                combat.ShowDamage(o, damage, hpAfter);
                                if (o.Info != null && Time.time - combat.LastHitMe > 0.4f && HealthChange.HitSoundHeard(o == me, o.Info.IsPlayer, s.Position.X - myPos.x, s.Position.Y - myPos.y)) AudioManager.Play(o.Info.HitSound);
                            }
                        }
                        if (o != me) o.OnTick(new Vector2(s.Position.X, s.Position.Y), t.TickTime, t.TickId, lastTickId, prevFrameMs);
                    }
                    lastTickId = t.TickId;
                    tickSeconds = t.TickTime / 1000f;
                    WorldObject.LastTickId = lastTickId;
                    combat.DamageShown = 0;
                    StepSink(t.TickTime);
                    {
                        int now = NowMs, at = lastFrameMs < 0 ? now : lastFrameMs;
                        if (at < lastRecordMs) at = lastRecordMs;
                        lastRecordMs = at;
                        var recs = moveRecords.Records;
                        var walked = MoveArray(recs.Count + 1);
                        for (int i = 0; i < recs.Count; i++) walked[i] = new TimedPosition { Time = recs[i].Time, Position = new Position(recs[i].X, recs[i].Y) };
                        walked[recs.Count] = new TimedPosition { Time = at, Position = new Position(myPos.x, myPos.y) };
                        moveRecords.Clear(now);
                        move.TickId = t.TickId; move.Time = now; move.Position = new Position(myPos.x, myPos.y); move.Records = walked;
                        con.Send(move);
                        var under = world.GroundAt(myPos.x, myPos.y);
                        walkGround.Moved(under != null ? under.Speed : 1f);
                    }
                    break;

                case PingPacket pg:
                    con.Send(new PongPacket { Serial = pg.Serial, Time = (int)(Time.realtimeSinceStartup * 1000f) });
                    break;

                case GotoPacket g:
                    PosLog.Goto(g);
                    if (g.ObjectId == myObjectId) { EndDash(); myPos = new Vector2(g.Position.X, g.Position.Y); moveRecords.Take(NowMs); GotoToMe(); }
                    else { var o = world.Find(g.ObjectId); if (o != null) o.Snap(new Vector2(g.Position.X, g.Position.Y)); }
                    con.Send(new GotoAckPacket { Time = (int)(Time.realtimeSinceStartup * 1000f) });
                    break;

                case ReconnectPacket rc:
                    Debug.Log("Reconnect from " + mapName + " to " + rc.Name + " (" + rc.GameId + ")");
                    LoadTimes.Begin(mapName + " to " + rc.Name);
                    pendingGameId = rc.GameId; pendingCreateType = -1;
                    ReconnectAnswered(rc.Name);
                    Connect(string.IsNullOrEmpty(rc.Host) ? host : rc.Host, rc.Port > 0 ? rc.Port : gamePort);
                    status = "Connecting to " + rc.Name;
                    break;

                case MultiShootPacket ms:
                    { var shooter = world.Find(ms.OwnerId); enemyShotsHandled++; if (shooter == null) enemyShotUnknown = true; combat.OnEnemyShot(ms, shooter); }
                    break;

                case AllyShootPacket asp:
                    combat.OnAllyShot(asp, world.Find(asp.OwnerId), asp.OwnerId == myObjectId);
                    break;

                case ShootPacket sh:
                    combat.OnAbilityShot(sh, world.Find(sh.OwnerId), sh.OwnerId == myObjectId);
                    break;

                case ShowEffectPacket se:
                    if (se.EffectType == 37 && se.TargetId == myObjectId && sidebar.ChannelConfirmed()) break;
                    if (se.EffectType == 35 && (se.A << 24 | se.R << 16 | se.G << 8 | se.B) == myObjectId) mySummons.Add(se.TargetId);
                    combat.OnShowEffect(se, world.Find(se.TargetId));
                    break;

                case AOEPacket aoe:
                    combat.OnAoe(aoe);
                    con.Send(new AOEAckPacket { Time = NowMs, Position = new Position(myPos.x, myPos.y) });
                    break;

                case DamagePacket dm:
                    combat.OnDamage(dm);
                    break;

                case BuyResultPacket br:
                    if (br.Result != 0) sidebar.OnBuyRefused(br);
                    else Notices.Add(string.IsNullOrEmpty(br.Message) ? "Purchased." : br.Message, Notices.Kind.Good);
                    break;

                case TypedNotificationPacket tn:
                    Notices.OnTyped(tn);
                    if (tn.Type == NoticeType.Victory) { SendVictoryEmote(); hud.OnVictory(tn.Text, mapName); }
                    break;

                case NotificationPacket nt:
                    combat.OnNotification(nt);
                    break;

                case TextPacket tx:
                    LeaveRefused(tx.Name, tx.Stars, tx.Text);
                    FrameLog.Site("packets:text:leave");
                    if (tx.ObjectId > 0 && sidebar.IsIgnored(tx.ObjectId)) break;
                    if (ChatFromStranger(tx) && (tx.Stars < Options.ChatStars || !Options.Bool("chatAll", true))) break;
                    if (tx.ObjectId != myObjectId && !string.IsNullOrEmpty(tx.Name) && "*#@!".IndexOf(tx.Name[0]) < 0 && !string.IsNullOrEmpty(tx.Recipient))
                    {
                        if (tx.Recipient == "*Guild*" ? !Options.Bool("chatGuild", true) : tx.Recipient != "*Party*" && tx.Recipient != "*All*" && !Options.Bool("chatWhisper", true)) break;
                    }
                    if (Options.Bool("filterLanguage", true) && !string.IsNullOrEmpty(tx.CleanText) && tx.ObjectId != myObjectId) tx.Text = tx.CleanText;
                    FrameLog.Site("packets:text:filters");
                    string speakerTitle = SpeakerTitle(tx);
                    FrameLog.Site("packets:text:title");
                    AddChat(tx.Name, tx.Text, tx.Recipient, tx.Stars, speakerTitle);
                    FrameLog.Site("packets:text:add");
                    mapEditor.ServerText(tx.Name, tx.Text);
                    if (tx.ObjectId > 0 && tx.BubbleTime > 0 && !string.IsNullOrEmpty(string.IsNullOrEmpty(tx.CleanText) ? tx.Text : tx.CleanText))
                    {
                        bubbles[tx.ObjectId] = new KeyValuePair<string, float>(string.IsNullOrEmpty(tx.CleanText) ? tx.Text : tx.CleanText, Time.time + (EmoteOnly(tx.Text) ? 3.5f : Mathf.Max(3f, tx.BubbleTime)));
                        string rcp = tx.Recipient ?? "";
                        bubbleKind[tx.ObjectId] = (tx.Name ?? "").StartsWith("#") ? 1 : rcp == "*Guild*" ? 2 : rcp == "*Party*" ? 3 : rcp.Length > 0 ? 4 : 0;
                    }
                    break;

                case FailurePacket f:
                    if (Time.time < switchUntil && SwitchHeld(f.Message))
                    {
                        Debug.Log("Character switcher: the server still holds the last session (" + f.Message + "), trying again");
                        Disconnect();
                        screen = Screen.Connecting; status = "Connecting...";
                        switchRetryAt = Time.time + SwitchRetrySeconds;
                    }
                    else if (f.ErrorId == 4) { Fail(f.Message); statusTitle = "Update needed"; statusLink = Website; }
                    else Fail("Server: " + f.Message);
                    break;

                case TradeRequestedPacket tr: sidebar.OnTradeRequested(tr.Name); break;
                case TradeStartPacket ts: sidebar.OnTradeStart(ts); break;
                case TradeChangedPacket tc: sidebar.OnTradeChanged(tc); break;
                case TradeAcceptedPacket ta: sidebar.OnTradeAccepted(ta); break;
                case TradeDonePacket td: sidebar.OnTradeDone(td); break;
                case MarketTradeResultPacket mr: sidebar.OnMarketResult(mr); break;
                case InvitedToPartyPacket ip: sidebar.OnInvitedToParty(ip); break;
                case PartyInfoPacket pi: sidebar.OnPartyInfo(pi); break;
                case InvitedToGuildPacket ig: sidebar.OnInvitedToGuild(ig); break;
                case CreateGuildResultPacket cg: sidebar.OnGuildResult(cg); break;
                case NameResultPacket nr: sidebar.OnNameResult(nr); break;
                case AccountListPacket al: sidebar.OnAccountList(al); break;
                case ItemResultPacket irs: sidebar.OnItemResult(irs); break;
                case GetTextInputPacket gti: sidebar.OnGetTextInput(gti); break;
                case TextBoxPacket tb: sidebar.OnTextBox(tb); break;

                case VaultContentPacket vc: sidebar.SetVault(vc); break;
                case PotionContentPacket pc: sidebar.SetPotions(pc); break;
                case GiftContentPacket gc: sidebar.SetGifts(gc); break;
                case ForgeChestContentPacket fcc: sidebar.SetForgeChest(fcc); break;
                case ChestContentsPacket chc: sidebar.OnChestContents(chc); break;
                case ChestResultPacket chr: sidebar.OnChestResult(chr); break;
                case ForgeStatePacket fs: sidebar.SetForgeState(fs); break;
                case ForgeUnlockedBlueprintsPacket fb: sidebar.SetForgeBlueprints(fb); break;
                case ForgeResultPacket fr: sidebar.SetForgeResult(fr); break;
                case EnchantStatePacket es: sidebar.SetEnchantState(es); break;
                case EnchantResultPacket er: sidebar.SetEnchantResult(er); break;
                case KeyRefineResultPacket kr: sidebar.SetKeyRefineResult(kr); break;
                case DungeonEventsPacket de: sidebar.SetDungeonEvents(de.Text); break;
                case HatchPetPacket hp: sidebar.OnHatchPet(hp); break;
                case ActivePetPacket ap: sidebar.OnActivePet(ap.InstanceId); break;
                case PetYardUpdatePacket py: sidebar.OnPetYardUpdate(py); break;
                case QuestFetchResponsePacket qf: sidebar.OnQuestFetch(qf); break;
                case QuestRedeemResponsePacket qr: sidebar.OnQuestRedeem(qr); break;
                case LoginCalendarPacket lc: sidebar.OnLoginCalendar(lc); break;
                case AccountLevelRewardResultPacket alr: sidebar.OnAccountLevelReward(alr); break;
                case DeletePetPacket dp: sidebar.OnDeletePet(dp); break;
                case EvolvedPetPacket ep: sidebar.OnEvolvedPet(ep); break;
                case PetUpgradeResultPacket pr: sidebar.OnPetUpgradeResult(pr); break;
                case SkinResultPacket sr: sidebar.OnSkinResult(sr); break;
                case WardrobeTabsStatePacket wt: sidebar.OnWardrobeTabs(wt); break;
                case OwnedEmotesPacket oe: OnOwnedEmotes(oe); break;
                case ShopResultPacket shop: sidebar.OnShopResult(shop); break;
                case AcceleratorsPacket acc: hud.OnAccelerators(acc); break;
                case EmoteShowPacket es: OnEmoteShow(es); break;
                case CustomizeResultPacket cr: sidebar.OnCustomizeResult(cr); break;
                case EntranceResultPacket er: sidebar.OnEntranceResult(er); break;
                case NewAbilityPacket na: sidebar.OnNewAbility(na); break;
                case InvResultPacket ir:
                    if (ir.Result != 0) AudioManager.Play("error");
                    break;

                case PlaySoundPacket ps:
                    {
                        var o = world.Find(ps.OwnerId); string name;
                        if (o != null && o.Info != null && o.Info.Sounds.TryGetValue(ps.SoundId, out name)) AudioManager.Play(name);
                        break;
                    }

                case SwitchMusicPacket sm:
                    AudioManager.PlayMusic(sm.Music);
                    break;

                case QuestObjIdPacket qp:
                    hud.AddQuest(qp.ObjectId);
                    break;

                case DeathPacket d:
                    dead = new DeathInfo
                    {
                        Killer = string.IsNullOrEmpty(d.Killer) ? "an unknown enemy" : d.Killer, Name = me != null ? me.Name : "", Level = Stat(StatsType.Level),
                        Class = me != null ? me.Info : null, Picture = me != null ? world.PictureOf(me) : null, Fame = Stat(StatsType.Fame), Started = Time.time, When = DateTime.Now,
                        Shots = SessionStats.ShotsFired, Hits = SessionStats.Hits, Potions = SessionStats.PotionsDrunk
                    };
                    int accountLevel;
                    if (me != null && me.Stats.TryGetValue(StatsType.AccountLevel, out accountLevel)) dead.AccountLevel = accountLevel;
                    int alxpNow;
                    if (me != null && me.Stats.TryGetValue(StatsType.AccountXp, out alxpNow))
                    {
                        dead.AlxpAfter = alxpNow;
                        long before = Hud.AccountXpBefore(Time.time);
                        dead.AlxpBefore = before >= 0 && before <= alxpNow ? before : alxpNow;
                    }
                    chatOpen = false; KeyboardMouseInput.Typing = false; KeyboardMouseInput.Dragging = false;
                    CancelLeaving("died");
                    DeathAudioStart();
                    if (account != null && pendingCharId > 0) FetchFameDetails(dead, account.AccountId, pendingCharId);
                    Disconnect();
                    RefreshAccount();
                    break;
            }
        }

        private bool ChatFromStranger(TextPacket tx)
        {
            if (tx.Stars < 0 || tx.ObjectId < 0 || tx.ObjectId == myObjectId || !string.IsNullOrEmpty(tx.Recipient)) return false;
            return string.IsNullOrEmpty(tx.Name) || "*#@!".IndexOf(tx.Name[0]) < 0;
        }

        private void AddChat(string name, string text, string recipient = "", int stars = -1, string title = "")
        {
            chat.Add(new ChatLine { Name = name ?? "", Text = text ?? "", Recipient = recipient ?? "", Title = title ?? "", Stars = stars, Time = Time.time });
            if (chat.Count > 150) chat.RemoveAt(0);
            chatScroll = 0;
            bool tell = !string.IsNullOrEmpty(recipient) && !recipient.StartsWith("*");
            if (tell)
            {
                string mine = me != null ? me.Name : "";
                string other = string.Equals(StripRankMark(name), mine, StringComparison.OrdinalIgnoreCase) ? recipient : StripRankMark(name);
                if (!string.IsNullOrEmpty(other)) { tellPartners.Remove(other); tellPartners.Add(other); tellCycle = -1; }
            }
        }

        private readonly List<string> tellPartners = new List<string>();
        private int tellCycle = -1;
        private int chatScroll;
        private readonly List<string> sentHistory = new List<string>();
        private int historyIndex = -1;

        private static string StripRankMark(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            name = name.TrimStart('@', '!', '#');
            int close = name.IndexOf("] ", StringComparison.Ordinal);
            return name.StartsWith("[") && close > 0 ? name.Substring(close + 2) : name;
        }

        private static bool ChatKey(Event e, Act a)
        {
            var k = Options.Key(a);
            if (e.type != EventType.KeyDown || k == KeyCode.None) return false;
            if (k > KeyCode.Space && (int)k < 127) return char.ToLowerInvariant(e.character) == (char)k;
            return e.keyCode == k;
        }

        private readonly Dictionary<int, KeyValuePair<string, float>> bubbles = new Dictionary<int, KeyValuePair<string, float>>();
        private readonly Dictionary<int, int> bubbleKind = new Dictionary<int, int>();

        private string levelUpText = "";
        private float levelUpUntil;
        private static readonly StatsType[] LevelStats = { StatsType.MaximumHP, StatsType.MaximumMP, StatsType.Attack, StatsType.Defense, StatsType.Speed, StatsType.Dexterity, StatsType.Vitality, StatsType.Wisdom };
        private static readonly string[] LevelStatNames = { "HP", "MP", "ATT", "DEF", "SPD", "DEX", "VIT", "WIS" };

        private void AddChat(string text) { AddChat("", text); }

        private static readonly Vector2[] OutlineOffsets = { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1), new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1) };

        internal static string LevelOrFame(int level, int fame) { return level >= 20 ? fame + " Fame" : level.ToString(); }

        internal static void OutlinedLabel(Rect r, string text, GUIStyle style, Color color)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, color.a);
            foreach (var o in OutlineOffsets)
                TmpGui.Label(new Rect(r.x + o.x, r.y + o.y, r.width, r.height), text, style);
            GUI.color = color;
            TmpGui.Label(r, text, style);
            GUI.color = old;
        }

        internal static float TextK { get { return Mathf.Max(1f, UnityEngine.Screen.height / 1000f); } }

        private const float ChatBoxW = 420f, ChatBoxH = 360f, ChatInputH = 22f, ChatInset = 4f, ChatMaxCharacters = 128;

        private static float ChatUnit { get { return UnityEngine.Screen.height / 700f; } }

        private static readonly Color32 ChatSystemInk = new Color32(0xD4, 0xDE, 0x09, 255);
        private static readonly Color32 ChatNameInk = new Color32(0xF0, 0xE8, 0x08, 255);
        private static readonly Color32 ChatNpcInk = new Color32(0xF0, 0x78, 0x00, 255);

        private static string Hex(Color32 c) { return "#" + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2"); }
        private static string Plain(string s) { return (s ?? "").Replace("<", "‹"); }

        private string ChatRich(ChatLine line, string myName, int indentSpaces, bool black)
        {
            int slot = black ? 1 : 0, key = indentSpaces * 4 + (Sidebar.ShowTitles ? 2 : 0) + (Options.Bool(HideChatEmotesOption, false) ? 1 : 0);
            if (line.Rich[slot] != null && line.RichKey[slot] == key && string.Equals(line.RichName[slot], myName, StringComparison.Ordinal)) return line.Rich[slot];
            string made = BuildChatRich(line, myName, indentSpaces, black);
            line.Rich[slot] = made; line.RichKey[slot] = key; line.RichName[slot] = myName;
            return made;
        }

        private string BuildChatRich(ChatLine line, string myName, int indentSpaces, bool black)
        {
            string name = line.Name, rec = line.Recipient;
            Color32 nameInk = ChatNameInk, textInk = new Color32(255, 255, 255, 255);
            string label = null;
            string text = Plain(WithEmoteGaps(line.Text)).Replace("{c}", "").Replace("{/c}", "");
            if (name == "*Client*" || name.Length == 0) textInk = ChatSystemInk;
            else if (name == "*Help*") textInk = new Color32(0xFF, 0x57, 0x05, 255);
            else if (name == "*Error*") textInk = new Color32(0xFF, 0x26, 0x26, 255);
            else
            {
                bool npc = name.StartsWith("#");
                string shown = Plain(npc ? name.Substring(1) : name.TrimStart('@', '!'));
                bool mine = !npc && string.Equals(StripRankMark(name), myName, StringComparison.OrdinalIgnoreCase);
                nameInk = npc ? ChatNpcInk : ChatNameInk;
                if (name.StartsWith("@")) nameInk = new Color32(255, 255, 255, 255);
                else if (name.StartsWith("!")) nameInk = new Color32(255, 0, 255, 255);
                if (rec == "*Guild*") textInk = new Color32(0xA6, 0xFF, 0x5C, 255);
                else if (rec == "*Party*") { nameInk = new Color32(0x73, 0x73, 0xF7, 255); textInk = new Color32(0xAB, 0xAB, 0xF5, 255); }
                else if (rec == "*All*") { nameInk = new Color32(0xFF, 0x9A, 0x3C, 255); textInk = new Color32(0xFF, 0xC8, 0x8A, 255); shown = "All] [" + shown; }
                else if (!string.IsNullOrEmpty(rec)) { textInk = new Color32(0x00, 0xF0, 0xFF, 255); if (mine) shown = "To: " + Plain(rec); }
                label = "[" + shown + (shown.StartsWith("To: ") ? "" : ChatTitle(line)) + "]: ";
            }
            string pad = indentSpaces > 0 ? new string(' ', indentSpaces) : "";
            Color32 black32 = new Color32(0, 0, 0, 255);
            string a = Hex(black ? black32 : nameInk), b = Hex(black ? black32 : textInk);
            return pad + (label != null ? "<color=" + a + ">" + label + "</color>" : "") + "<color=" + b + ">" + text + "</color>";
        }

        private void DrawChat()
        {
            var e = Event.current;
            float u = ChatUnit, H = UnityEngine.Screen.height;
            var box = new Rect(ChatInset * u, H - (ChatInset + ChatBoxH) * u, ChatBoxW * u, ChatBoxH * u);
            float inputTop = H - (ChatInset + ChatInputH) * u;
            float linesBottom = inputTop - 5f * u;
            int chatPx = Mathf.RoundToInt(OptionRows.ChatFontSize * H / 600f);
            if (chatStyle == null || chatStyle.fontSize != chatPx || chatStyle.font == null)
            {
                chatStyle = new GUIStyle(GUI.skin.label) { font = UiText.GetFont(UiText.UbuntuFont), fontSize = chatPx, wordWrap = true, richText = true, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), alignment = TextAnchor.UpperLeft, margin = new RectOffset(0, 0, 0, 0) };
                chatHint = new GUIStyle(chatStyle) { wordWrap = false, alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(14f * H / 600f) };
            }
            var style = chatStyle;
            float wrapW = (ChatBoxW - 10f) * u, pitch = 22f * u;
            float areaH = linesBottom - box.y;
            string myName = me != null ? me.Name : "";
            float starW = 17f * u;
            int indent = Mathf.CeilToInt(starW / Mathf.Max(1f, TmpGui.CalcSize(style, " ").x));

            var shown = chatShown; var heights = chatHeights; float used = 0f;
            shown.Clear(); heights.Clear();
            chatScroll = Mathf.Clamp(chatScroll, 0, Mathf.Max(0, chat.Count - 1));
            for (int i = chat.Count - 1 - chatScroll; i >= 0; i--)
            {
                var line = chat[i];
                float age = Time.time - line.Time;
                if (!chatOpen && chatScroll == 0 && age > ChatShownSeconds) break;
                bool star = line.Stars >= 0 && line.Name.Length > 0 && !line.Name.StartsWith("#") && !line.Name.StartsWith("*");
                float h = Mathf.Max(pitch, TmpGui.CalcHeight(style, ChatRich(line, myName, star ? indent : 0, false), wrapW) + 2f * u);
                if (used + h > areaH && shown.Count > 0) break;
                shown.Add(line); heights.Add(h); used += h;
            }

            if (chatOpen)
            {
                var old0 = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.55f); GuiBatch.DrawTexture(new Rect(box.x, box.y, box.width, linesBottom - box.y + 2f * u), Texture2D.whiteTexture);
                GUI.color = new Color(0f, 0f, 0f, 0.85f); GuiBatch.DrawTexture(new Rect(box.x, inputTop, box.width + 22.7f * u, ChatInputH * u), Texture2D.whiteTexture);
                GUI.color = old0;
                if (e.type == EventType.ScrollWheel && new Rect(box.x, box.y, box.width, box.height).Contains(e.mousePosition))
                {
                    chatScroll = Mathf.Max(0, chatScroll - Mathf.RoundToInt(Mathf.Sign(e.delta.y) * 3f)); e.Use();
                }
                DrawChatBar(box, linesBottom, u, shown.Count);
            }
            else
            {
                var chatKey = Options.Key(Act.Chat);
                if (chatHintText == null || chatHintKey != chatKey) { chatHintKey = chatKey; chatHintText = "[" + Options.KeyName(chatKey) + "] To Chat"; }
                UiText.Flat(new Rect(box.x + 49.9f * u, H - (ChatInset + ChatInputH) * u, 300f * u, ChatInputH * u), chatHintText, chatHint, new Color(1f, 1f, 1f, 0.5f));
            }

            var old = GUI.color;
            float y = linesBottom;
            for (int n = 0; n < shown.Count; n++)
            {
                var line = shown[n]; float h = heights[n];
                y -= h;
                float age = Time.time - line.Time;
                float alpha = chatOpen || chatScroll > 0 || age <= ChatShownSeconds ? 1f : 0f;
                if (alpha <= 0f) continue;
                bool star = line.Stars >= 0 && line.Name.Length > 0 && !line.Name.StartsWith("#") && !line.Name.StartsWith("*");
                var r = new Rect(box.x + 5f * u, y + 1f * u, wrapW, h);
                string rich = ChatRich(line, myName, star ? indent : 0, false);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                if (TmpGui.Enabled) TmpGui.Label(r, rich, style, UiText.UbuntuUnderlay);
                else { string shadow = ChatRich(line, myName, star ? indent : 0, true); foreach (var o in OutlineOffsets) TmpGui.Label(new Rect(r.x + o.x, r.y + o.y, r.width, r.height), shadow, style); TmpGui.Label(r, rich, style); }
                DrawChatEmotes(line, rich, r, style, u, alpha);
                if (star)
                {
                    if (starTexture == null) MakeStarTextures();
                    float s = 15f * u, sy = r.y + (pitch - 2f * u - s) / 2f - 3f * u;
                    GUI.color = new Color(1f, 1f, 1f, alpha); GuiBatch.DrawTexture(new Rect(r.x, sy, s, s), starBackground);
                    var sc = Sidebar.StarColor(line.Stars, data); sc.a = alpha;
                    GUI.color = sc; GuiBatch.DrawTexture(new Rect(r.x + 1, sy + 1, s - 2, s - 2), starTexture);
                }
            }
            GUI.color = old;
            DrawChatButtons(box, u, H, style);
        }

        private void DrawChatBar(Rect box, float linesBottom, float u, int fits)
        {
            int most = chat.Count - 1;
            if (fits <= 0 || chat.Count <= fits) return;
            float k = MenuUi.K;
            var track = new Rect((box.x - 2f * u) / k, box.y / k, 4f * u / k, (linesBottom - box.y) / k);
            float len = Mathf.Max(10f, track.height * fits / chat.Count);
            float top = most - Mathf.Clamp(chatScroll, 0, most);
            var mouse = MenuUi.Mouse;
            top = ScrollDrag.Update("chat", track, ScrollDrag.Handle(track, len, top, most, true), top, most, fits, true, mouse);
            chatScroll = Mathf.Clamp(most - Mathf.RoundToInt(top), 0, most);
            var grip = ScrollDrag.Handle(track, len, most - chatScroll, most, true);
            MenuUi.Fill(grip, ScrollDrag.Tint("chat", grip, true, mouse));
        }

        private void DrawChatButtons(Rect box, float u, float H, GUIStyle style)
        {
            var e = Event.current;
            var oldM = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1f));
            float top = H / u - ChatInset - ChatInputH, left = ChatInset;
            var social = new Rect(left, top, 22f, 22f);
            var party = new Rect(left + 22.3f, top, 22f, 22f);
            var mouse = e.mousePosition;
            string tip = null;
            if (!chatOpen)
            {
                ChatButton(social, "icon_socials_0", "Social", mouse, ref tip);
                ChatButton(party, "icon_socials_1", "Party", mouse, ref tip);
            }
            if (sidebar.HasInvites && !chatOpen)
                HudArt.Draw(new Rect(social.center.x + 6f - 4f, social.center.y - 8f - 4f, 8f, 8f), "circle", new Color32(0x14, 0x8D, 0xFF, 255));
            if (tip != null)
            {
                if (chatTipStyle == null || chatTipStyle.font != style.font) chatTipStyle = new GUIStyle(style) { fontSize = 13, wordWrap = false, alignment = TextAnchor.LowerLeft };
                OutlinedLabel(new Rect(left, top - 20f, 120f, 18f), tip, chatTipStyle, Color.white);
            }
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                if (chatOpen) { }
                else if (social.Contains(mouse)) { sidebar.ToggleSocial(); e.Use(); }
                else if (party.Contains(mouse)) { sidebar.TogglePartyFinder(); e.Use(); }
            }
            GUI.matrix = oldM;
        }

        private static void ChatButton(Rect r, string icon, string name, Vector2 mouse, ref string tip)
        {
            bool over = r.Contains(mouse);
            if (over) { tip = name; KeyboardMouseInput.Dragging = true; var oc = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.25f); GuiBatch.DrawTexture(r, Texture2D.whiteTexture); GUI.color = oc; }
            HudArt.Draw(new Rect(r.center.x - 10f, r.center.y - 10f, 20f, 20f), icon);
        }
        private GUIStyle chatTipStyle;

        private readonly Dictionary<string, string> signTexts = new Dictionary<string, string>();

        private void DrawSigns()
        {
            foreach (var o in world.Objects)
            {
                if (o.Info == null || o.Info.Class != "Sign" || string.IsNullOrEmpty(o.Name)) continue;
                float px = Mathf.Max(8f, 24f * WorldView.SizePercent(o) / 20f * WorldView.Zoom * 0.93f);
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position));
                if (sp.z < 0 || sp.x < -300 || sp.x > UnityEngine.Screen.width + 300 || sp.y < -100 || sp.y > UnityEngine.Screen.height + 100) continue;
                string text;
                if (!signTexts.TryGetValue(o.Name, out text)) { if (signTexts.Count >= 256) signTexts.Clear(); signTexts[o.Name] = text = SignText(o.Name); }
                var size = UiText.Measure(text, UiText.NameTag, px);
                UiText.Draw(new Rect(sp.x - size.x / 2f, UnityEngine.Screen.height - sp.y - size.y / 2f, size.x + 4, size.y), text, UiText.NameTag, Color.white, px, TextAnchor.UpperCenter);
            }
        }

        internal static string SignText(string name)
        {
            return ExaltedSanctum.Protocol.SignKeys.Resolve(name, act => Options.KeyName(Options.Key((Act)System.Enum.Parse(typeof(Act), act))))
                ?? name.Replace("|", "\n");
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            bool sidebarDue = Sidebar.PaintedFrame >= Time.frameCount - 1 && screen == Screen.Playing && me != null && dead == null && !accountOpen
                && deleteCharacter == null && graveyardCharacter == null && !creating && !mapEditor.Open && !legends.Open && (!menu.Open || menu.Paused)
                && !ExaltedSanctum.UI.CanvasUi.HidesImmediateUi;
            WorldView.CutAtSidebar(cam, sidebarDue && !(drunk != null && drunk.enabled) && !(motionBlur != null && motionBlur.enabled));
        }

        private void Update()
        {
            if (booting) return;
            updateRanMs = NowMs;
            if (Options.Down(Act.Fullscreen) && !KeyboardMouseInput.Typing) VideoSettings.ToggleFullscreen();

            prevFrameMs = WorldObject.FrameMs;
            WorldObject.FrameMs = NowMs;
            if (prevFrameMs == 0) prevFrameMs = WorldObject.FrameMs;

            FrameLog.SiteStart();
            Action a;
            while (mainThread.TryDequeue(out a)) a();
            LayoutForCheck();
            FrameLog.Site("update:queue");
            FrameLog.Begin(FrameLog.Update);
            FrameLog.Begin(FrameLog.Packets); HandlePackets(); FrameLog.End(FrameLog.Packets);
            FrameLog.Site("update:packets");
            CheckLeaving();
            mapLoad.Apply();
            if (accountOpen && (screen != Screen.Playing || dead != null)) { accountOpen = false; KeyboardMouseInput.Typing = false; }
            if (mapEditor.Open && (screen != Screen.Playing || dead != null)) mapEditor.Close();
            ReopenMapEditor();
            if (accountOpen || deleteCharacter != null || graveyardCharacter != null || legends.Open || mapEditor.Open || CreatingInWorld) KeyboardMouseInput.Typing = true;
            else if (legendsWasOpen) KeyboardMouseInput.Typing = false;
            legendsWasOpen = legends.Open || mapEditor.Open;

            if (screen == Screen.Login) deathTrackHeld = false;
            if ((screen == Screen.Login || screen == Screen.Characters) && dead == null && !deathTrackHeld) AudioManager.PlayMusic("Menu");
            if (switchId >= 0) { int id = switchId; switchId = -1; StartPlaying(id, -1, true); }
            if (switchCreateType >= 0) { int type = switchCreateType; switchCreateType = -1; StartPlaying(-1, type, true); }
            if (switchRetryAt >= 0f && Time.time >= switchRetryAt) { switchRetryAt = -1f; Connect(host, gamePort); }
            if (dead != null) {  }
            else if (screen == Screen.Playing && me != null) { FrameLog.Site("update:pre"); UpdatePlaying(); CheckIdle(); FrameLog.Site("update:idle"); }
            else if (mapLoad.Holding && me != null)
            {
                world.Tick(me);
                WorldView.AimCamera(cam, WorldView.ToWorld(myPos));
                int waiting = mapLoad.Waiting;
                float held = mapLoad.HoldSeconds(Time.time);
                string why = mapLoad.Lift(Time.time);
                if (why != null)
                {
                    Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "Loading screen lifted ({0}): {1:0.00} s after the first chunk, {2} tiles waiting, {3} of {4} tiles in",
                        why, held, waiting, world.GroundCount, world.MapW * world.MapH));
                    EnterWorld();
                }
            }
            else if (cam != null) { WorldView.AimCamera(cam, Vector3.zero); if (drunk != null) drunk.enabled = false; KeyboardMouseInput.Confused = false; WorldView.Hallucinating = false; }
            FrameLog.End(FrameLog.Update);
        }

        private float lastActivity;
        private Vector3 lastMouse;
        private int idleWarned;
        internal static float IdleMinuteSeconds = 60f;

        private void CheckIdle()
        {
            if (Input.anyKeyDown || (Input.mousePosition - lastMouse).sqrMagnitude > 0.01f || Input.GetAxisRaw("Mouse ScrollWheel") != 0f)
            {
                lastActivity = Time.time; idleWarned = 0;
            }
            lastMouse = Input.mousePosition;
            if (lastActivity <= 0f) lastActivity = Time.time;
            float minutes = (Time.time - lastActivity) / IdleMinuteSeconds;
            if (minutes >= 20f)
            {
                Fail("You were disconnected for being idle for 20 minutes.");
                lastActivity = 0f; idleWarned = 0;
            }
            else if (minutes >= 15f && idleWarned < 15) { idleWarned = 15; AddChat("*Client*", "You have been idle for 15 minutes, you will disconnected if you are idle for more than 20 minutes."); }
            else if (minutes >= 10f && idleWarned < 10) { idleWarned = 10; AddChat("*Client*", "You have been idle for 10 minutes, you will disconnected if you are idle for more than 20 minutes."); }
        }

        private void UpdatePlaying()
        {
            if (controls.RotateDirection != 0f) WorldView.Yaw -= controls.RotateDirection * Options.RotationSpeed * Time.deltaTime;
            if (controls.ZoomStep != 0)
            {
                Options.SetInt("zoomIdx", Mathf.Clamp(Options.ZoomIndex + controls.ZoomStep, 0, Options.ZoomLevels.Length - 1));
            }
            WorldView.Zoom = Options.ZoomFactor(Options.ZoomIndex);
            SyncViewRadius();
            motionBlur.enabled = Options.Bool("motionBlur", false) && GraphicsPreset.Current == GraphicsPreset.High;
            if (controls.ResetViewPressed) WorldView.Yaw = Options.DefaultYaw;

            int frameMs = WorldObject.FrameMs, dtMs = lastFrameMs < 0 ? 0 : Math.Min(1000, frameMs - lastFrameMs);
            lastFrameMs = frameMs;
            float dt = dtMs / 1000f;
            var dir = controls.MoveDirection;
            int fxMove; me.Stats.TryGetValue(StatsType.Effects, out fxMove);
            bool frozen = (fxMove & ((1 << 21) | (1 << 13))) != 0 || (Stat(StatsType.Effects2) & CombatSystem.Fx2Petrified) != 0;
            var tile = world.GroundAt(myPos.x, myPos.y);
            Vector2 push = Vector2.zero;
            if (tile != null && tile.Push && !frozen) push = -new Vector2(tile.AnimateDx, tile.AnimateDy) * dt;
            if (frozen) dir = Vector2.zero;
            if (Particles.PendingDash != null)
            {
                if (dashAt < 0f) { dash = Particles.PendingDash; dashState = 0; dashCoolMs = 200; }
                Particles.PendingDash = null;
            }
            if (dash != null)
            {
                if (dashState == 2) { dashCoolMs -= dtMs; if (dashCoolMs <= 0) dash = null; }
                else
                {
                    var goal = dashState == 0 ? dash.From : dash.To;
                    float d = Vector2.Distance(myPos, goal);
                    var toward = d > 0.001f ? (goal - myPos) / d : Vector2.zero;
                    float perMs = (dashState == 0 ? 0.02f : dash.Speed * 0.001f) * Mathf.Clamp01(d * d);
                    if (d < 0.25f)
                    {
                        if (dashState == 0) world.Fx.DashTrail(dash.Color, dash.From, dash.To);
                        dashState++;
                    }
                    myPos = world.MovePlayer(myPos, myPos + toward * perMs * dtMs);
                }
            }
            if (dashTrailAt >= 0f && Time.time >= dashTrailAt) { dashTrailAt = -1f; world.Fx.DashTrail(dashColor, dashFrom, dashTo); }
            if (dashAt >= 0f) DashStep();
            else if (dash == null && (dir.sqrMagnitude > 0.0001f || push.sqrMagnitude > 0f))
            {
                float r = WorldView.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
                float wx = dir.x, wy = -dir.y;
                dir = new Vector2(wx * c - wy * s, -(wx * s + wy * c));
                dir.Normalize();
                if ((Stat(StatsType.Effects) & CombatSystem.FxUnstable) != 0)
                {
                    float wob = UnityEngine.Random.Range(-1f, 1f) * 15f * Mathf.Deg2Rad, wc = Mathf.Cos(wob), ws = Mathf.Sin(wob);
                    dir = new Vector2(dir.x * wc - dir.y * ws, dir.x * ws + dir.y * wc);
                }
                int speed = Stat(StatsType.Speed);
                float tilesPerSecond = 4f + 5.6f * (speed / 75f);
                int fx; me.Stats.TryGetValue(StatsType.Effects, out fx);
                if ((fx & (1 << 3)) != 0) tilesPerSecond = 4f;
                else if ((fx & (1 << 14)) != 0) tilesPerSecond *= 1.5f;
                float tileSpeed = walkGround.For(tile != null ? tile.Speed : 1f);
                if (sinkLevel > 0 && tile != null) tileSpeed = 0.1f + (1f - sinkLevel / (float)SinkMax) * (tileSpeed - 0.1f);
                tilesPerSecond *= tileSpeed;
                if (tilesPerSecond > 0f) me.WalkPeriodMs = CharAnim.PlayerWalkPeriodMs(tilesPerSecond / 1000f);
                var step = dir * tilesPerSecond * dt + push;
                myPos = world.MovePlayer(myPos, myPos + step);
            }
            FrameLog.Site("input:walk");
            moveRecords.Add(frameMs, myPos.x, myPos.y);
            me.Snap(myPos);
            FrameLog.Site("input:records");
            { int fxNow; me.Stats.TryGetValue(StatsType.Effects, out fxNow); if (drunk != null) drunk.enabled = (fxNow & (1 << 9)) != 0; KeyboardMouseInput.Confused = (fxNow & (1 << 10)) != 0; WorldView.Hallucinating = (fxNow & (1 << 8)) != 0; }

            if (!menu.Open && !accountOpen && !legends.Open && !mapEditor.Open && deleteCharacter == null && graveyardCharacter == null && !creating) minimap.HandleWheel();
            FrameLog.Site("input:wheel");
            UpdateEmotes();
            FrameLog.Site("input:emotes");
            if (sidebar.HoldingAbility && !Options.Held(Act.Ability)) sidebar.ReleaseAbility(myPos + KeyboardMouseInput.MouseOffset());
            if (!KeyboardMouseInput.Typing)
            {
                if (Options.Down(Act.Ability) && (Options.Key(Act.Ability) < KeyCode.Mouse0 || Input.mousePosition.x < UnityEngine.Screen.width - Sidebar.PixelWidth)) sidebar.UseSlot(1, myPos + KeyboardMouseInput.MouseOffset());
                if (Options.Held(Act.SwitchAbility))
                {
                    float hold = sidebar.AbilitySwitchTime();
                    if (switchHeldSince < 0) switchHeldSince = Time.time;
                    if (!switchSent && hold >= 0 && Time.time - switchHeldSince >= hold && con != null)
                    {
                        var cursor = myPos + KeyboardMouseInput.MouseOffset();
                        con.Send(new SwitchAbilityPacket { Time = NowMs, Position = new Position(cursor.x, cursor.y) });
                        switchSent = true;
                    }
                }
                else { switchHeldSince = -1f; switchSent = false; }
                SteerSummons();
                bool interacting = Options.Down(Act.Interact) && sidebar.CanInteract;
                if (interacting) sidebar.Interact();
                for (int i = 0; i < 3; i++)
                    if (Options.Down(Act.QuickSlot1 + i) && !(interacting && Options.Key(Act.QuickSlot1 + i) == Options.Key(Act.Interact))) sidebar.UseQuickSlot(i, myPos);
                if (Options.Down(Act.MiniZoomIn) || Input.GetKeyDown(KeyCode.KeypadPlus)) minimap.ZoomIn();
                if (Options.Down(Act.MiniZoomOut) || Input.GetKeyDown(KeyCode.KeypadMinus)) minimap.ZoomOut();
                if (Options.Down(Act.Autofire)) KeyboardMouseInput.AutoFire = !KeyboardMouseInput.AutoFire;
                if (Options.Down(Act.ToggleCentering)) Options.SetBool("centerOnPlayer", !Options.Bool("centerOnPlayer", true));
                if (Options.Down(Act.OptionsMenu)) menu.OpenOptions();
                if (Options.Down(Act.SwitchTabs)) sidebar.ToggleAttributes();
                if (Options.Down(Act.GiveItem) && CanGiveItems) sidebar.OpenGive();
                if (Options.Down(Act.Market)) sidebar.ToggleMarket();
                if (Options.Down(Act.ShowFriendList)) sidebar.ToggleSocial();
                if (Options.Down(Act.ToggleHpBars)) ToggleHpBars();
                if (Options.Down(Act.ToggleLog)) hud.ToggleLog();
                if (Options.Down(Act.ShowLegends)) OpenLegends();
                if (Options.Down(Act.ShowPetInfo)) sidebar.TogglePetOverview(me);
                if (Options.Down(Act.PartyFinder)) sidebar.TogglePartyFinder();
                if (!emoteWheelOpen) for (int i = 0; i < 8; i++) if (Options.Down(Act.Slot1 + i)) sidebar.ActivateTabSlot(i, myPos);
                if (!emoteWheelOpen) for (int i = 0; i < 8; i++) if (Options.Down(Act.BackpackSlot1 + i)) sidebar.ActivateBackpackSlot(i, myPos);
            }

            if (controls.NexusPressed && con != null) { var esc = new EscapePacket(); LogLeaving(esc, "the Escape To Nexus key"); con.Send(esc); LeaveOnSend(esc); }

            float aim;
            FrameLog.Site("update:input");
            if (controls.FireHeld && controls.TryGetAimAngle(cam, myPos, out aim)) { combat.TryFire(aim); combat.HoldAttackPose(); }
            FrameLog.Site("combat:fire");
            FrameLog.Begin(FrameLog.Combat); combat.Update(); FrameLog.End(FrameLog.Combat);
            FrameLog.Site("combat:update");
            sidebar.UpdateOwnMp();
            sidebar.UpdateUseNotices();
            FrameLog.Site("update:sidebar");

            FrameLog.Begin(FrameLog.WorldTick); world.Tick(me); FrameLog.End(FrameLog.WorldTick);
            FrameLog.Site("world:tick");

            WorldView.AimCamera(cam, WorldView.ToWorld(myPos));
        }

        private int Stat(StatsType t)
        {
            int v;
            return me != null && me.Stats.TryGetValue(t, out v) ? v : 0;
        }

        private void OnDestroy() { Disconnect(); }

        private bool firstWorldFrame;

        private void OnGUI()
        {
            if (SkipsPass(Event.current)) { FrameLog.GuiSkipped((int)Event.current.rawType); return; }
            FrameLog.Begin(FrameLog.Gui);
            FrameLog.SiteStart();
            GuiBatch.BeginPass();
            try { DrawGui(); }
            finally { GuiBatch.Flush(); GuiBatch.EndPass(); }
            FrameLog.Site("gui:flush");
            if (Event.current.isMouse) NotePress(Event.current);
            if (firstWorldFrame && Event.current.type == EventType.Repaint) { firstWorldFrame = false; LoadTimes.End("first frame drawn"); }
            FrameLog.End(FrameLog.Gui);
            FrameLog.GuiEvent((int)Event.current.rawType);
            InputPassesForCheck();
        }

        partial void LayoutForCheck();
        partial void PacketSite(ServerPacket p);
        partial void InputPassesForCheck();

        private void DrawGui()
        {
            if (booting || SplashOver) { DrawSplash(1f); return; }
            bool press = Event.current.type == EventType.MouseDown;
            if (ExaltedSanctum.UI.CanvasUi.HidesImmediateUi) { Cursor.visible = true; return; }
            if (screen != Screen.Playing || legends.Open || mapEditor.Open || accountOpen || deleteCharacter != null || graveyardCharacter != null || creating) Cursor.visible = true;
            if (uiFont == null) uiFont = UiText.GetFont(UiText.ChronoFont);
            var skin = GUI.skin;
            if (skin.font != uiFont) skin.font = uiFont;
            if (skin.label.font != uiFont) skin.label.font = uiFont;
            if (skin.button.font != uiFont) skin.button.font = uiFont;
            if (skin.textField.font != uiFont) skin.textField.font = uiFont;
            GUI.skin.label.fontSize = 14; GUI.skin.button.fontSize = 14; GUI.skin.textField.fontSize = 14;
            FrameLog.Site("gui:skin");
            if (legends.Open) { ScaledUi(() => legends.Draw(UiW, UiH)); return; }
            if (mapEditor.Open && screen == Screen.Playing) { mapEditor.Draw(); return; }
            switch (screen)
            {
                case Screen.Login: DrawLogin(); DrawSplashFade(); break;
                case Screen.Account: DrawLandingBackground(); accountPanel.Draw(); break;
                case Screen.Characters: DrawCharacters(); break;
                case Screen.Connecting: DrawLoading(); break;
                case Screen.Playing: if (dead != null) { DrawHudUnderDeath(); DrawDeath(); } else if (accountOpen) accountPanel.Draw(); else if (deleteCharacter != null) DrawDeleteCharacter(); else if (graveyardCharacter != null) ScaledUi(() => DrawGraveyardCharacter(UiW, UiH)); else if (creating) DrawCharacters(); else DrawHud(); break;
            }
            if (press) AudioManager.QuietClick = false;
            FrameLog.Site("gui:end");
        }

        private string loadTitle = "Exalted Sanctum", loadTip = MapTips["Init Game"][0];
        private float loadStarted;

        private MapLoad mapLoad;

        private void BeginLoading(string title)
        {
            loadTitle = string.IsNullOrEmpty(title) ? "Exalted Sanctum" : title;
            loadTip = PickTip(loadTitle);
            loadStarted = Time.time; loadTextHeld = 0f;
            loadDifficulty = -1;
            mapLoad.Reset();
        }

        private void GotoToMe()
        {
        }

        private void EnterWorld()
        {
            screen = Screen.Playing; status = ""; AudioManager.PlayAfterFrame("other_warp_done", AudioManager.MapEntrySoundDelay);
            LoadTimes.Mark("world shown"); firstWorldFrame = LoadTimes.Running;
            world.Fx.EntranceAtLift(me);
            ArrivedNotice();
        }

        private const float LoadTextDelay = 0.7f;
        private static readonly Vector3[] LoadDiamonds = { new Vector3(773, 88, 93), new Vector3(1737, 858, 94), new Vector3(1380, 1225, 94) };
        private static readonly Vector3[] LoadSquares = { new Vector3(1027, 85, 17), new Vector3(1398, 98, 17), new Vector3(709, 247, 17), new Vector3(1634, 455, 17), new Vector3(755, 690, 17), new Vector3(1879, 714, 17), new Vector3(1880, 1102, 17) };

        private void DrawLoading(float alpha = 1f)
        {
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;
            float u = H / 1250f, cx0 = W / 2f - 1000f * u;
            var old = GUI.color; var matrix = GUI.matrix;
            var white = Texture2D.whiteTexture;
            GUI.color = new Color(0.016f, 0.016f, 0.016f, alpha); GuiBatch.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = new Color(0.07f, 0.07f, 0.07f, alpha);
            foreach (var d in LoadDiamonds)
            {
                float x = cx0 + d.x * u, y = d.y * u, s = d.z * u / 1.4142f;
                GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
                GuiBatch.DrawTexture(new Rect(x - s, y - s, 2 * s, 2 * s), white);
                GUI.matrix = matrix;
            }
            GUI.color = new Color(0.075f, 0.075f, 0.075f, alpha);
            foreach (var q in LoadSquares) GuiBatch.DrawTexture(new Rect(cx0 + (q.x - q.z) * u, (q.y - q.z) * u, 2 * q.z * u, 2 * q.z * u), white);
            GUI.color = new Color(0.33f, 0.33f, 0.33f, alpha);
            float m = 20f * u, t = Mathf.Max(2f, 3f * u), gap = 70f * u;
            GuiBatch.DrawTexture(new Rect(m + gap, m, W - 2 * (m + gap), t), white); GuiBatch.DrawTexture(new Rect(m + gap, H - m - t, W - 2 * (m + gap), t), white);
            GuiBatch.DrawTexture(new Rect(m, m + gap, t, H - 2 * (m + gap)), white); GuiBatch.DrawTexture(new Rect(W - m - t, m + gap, t, H - 2 * (m + gap)), white);
            float n = 34f * u;
            foreach (var c in new[] { new Vector2(m, m), new Vector2(W - m - n, m), new Vector2(m, H - m - n), new Vector2(W - m - n, H - m - n) })
            {
                GuiBatch.DrawTexture(new Rect(c.x, c.y, n, t), white); GuiBatch.DrawTexture(new Rect(c.x, c.y, t, n), white);
                GuiBatch.DrawTexture(new Rect(c.x, c.y + n - t, n, t), white); GuiBatch.DrawTexture(new Rect(c.x + n - t, c.y, t, n), white);
            }
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float elapsed = LoadElapsed();
            WindowFade.Spinner(new Vector2(W / 2f, H / 2f), LoadSpinnerSize * H, elapsed);
            GUI.color = old;
            float textDelay = LoadTextDelay + loadTextHeld;
            if (elapsed >= textDelay)
            {
                float cu = H / DeathUi.CanvasH, shown = elapsed - textDelay;
                var title = DeathUi.S(Mathf.RoundToInt(48f * cu));
                var tip = DeathUi.S(Mathf.RoundToInt(26f * cu));
                float titleA, titleDy, tipA, tipDy;
                LoadTextRise(shown, H, out titleA, out titleDy, out tipA, out tipDy);
                UiText.Flat(new Rect(0, H * 0.59f - 30f * u + titleDy, W, 60f * u), loadTitle, title, new Color(0xFC / 255f, 0xC2 / 255f, 0f, alpha * titleA));
                float tipY = H * 0.654f - 20f * u;
                if (loadDifficulty > 0)
                {
                    float rowY = H * 0.59f + titleDy + LoadRowBelowTitle * cu;
                    LoadDifficultyRow(new Vector2(W / 2f, rowY), cu, loadDifficulty / 1000f, Time.time - Mathf.Max(loadDifficultyAt, loadStarted + textDelay), alpha);
                    tipY = rowY + LoadTipBelowRow * cu - 20f * u;
                }
                if (Options.Bool(OptionRows.ShowTipsOption, true)) UiText.Flat(new Rect(0, tipY + tipDy, W, 40f * u), loadTip, tip, new Color(0.773f, 0.773f, 0.773f, alpha * tipA));
            }
            if (elapsed > 10f)
                UiText.Flat(new Rect(0, H - 90f * u, W, 40f * u), "Loading the character takes longer than usual...", DeathUi.S(Mathf.RoundToInt(18f * H / DeathUi.CanvasH)), new Color(0.6f, 0.6f, 0.6f, alpha));
        }

        private void DrawCenter(string text)
        {
            TmpGui.Label(new Rect(0, UnityEngine.Screen.height / 2 - 15, UnityEngine.Screen.width, 30), "<size=22>" + text + "</size>", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true });
        }

        private float uiK = 1f;
        private float UiW { get { return UnityEngine.Screen.width / uiK; } }
        private float UiH { get { return UnityEngine.Screen.height / uiK; } }

        private void ScaledUi(Action draw)
        {
            uiK = Mathf.Max(1f, UnityEngine.Screen.height / 900f);
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiK, uiK, 1f));
            draw();
            GUI.matrix = saved;
        }

        private sealed class DeathInfo
        {
            public string Killer, Name; public int Level, Fame, Shots, Hits, Potions; public ObjectInfo Class; public Sprite Picture; public float Started; public DateTime When;
            public int AccountLevel = AccountLevels.Default;
            public long AlxpBefore = -1, AlxpAfter = -1;
            public int BarLevelShown = -1;
            public FameDetails Details;
        }

        private void FetchFameDetails(DeathInfo info, int accountId, int charId)
        {
            var h = host; var p = apiPort;
            Offload.Run(() =>
            {
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    Offload.Sleep(attempt == 0 ? 400 : 900);
                    try
                    {
                        var d = new AccountApi(h, p).GetFame(accountId, charId);
                        mainThread.Enqueue(() => info.Details = d);
                        return;
                    }
                    catch (Exception) { }
                }
            });
        }
        private DeathInfo dead;

        private readonly DeathUi.View deathView = new DeathUi.View();

        private void DrawDeath()
        {
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;
            Cursor.visible = true;
            float t = Time.time - dead.Started;
            var old = GUI.color;
            float tint = Mathf.Clamp01((t - 0.5f) / 0.7f);
            DeathUi.Fill(new Rect(0, 0, W, H), new Color(0.16f, 0.0f, 0.03f, 0.68f * tint));
            float gh = 148.5f * H / DeathUi.CanvasH;
            var grad = DeathUi.Tex("pause_gradient");
            if (grad != null)
            {
                GUI.color = new Color(1f, 1f, 1f, tint);
                GuiBatch.DrawTexture(new Rect(8, H - gh, W - 16, gh), grad, ScaleMode.StretchToFill);
                GuiBatch.DrawTextureWithTexCoords(new Rect(8, 0, W - 16, gh), grad, new Rect(0, 1, 1, -1));
                GUI.color = old;
            }
            float m = 6f, th = 2f; var frame = new Color(0.8f, 0.1f, 0.12f, tint);
            DeathUi.Fill(new Rect(m, m, W - 2 * m, th), frame); DeathUi.Fill(new Rect(m, H - m - th, W - 2 * m, th), frame);
            DeathUi.Fill(new Rect(m, m, th, H - 2 * m), frame); DeathUi.Fill(new Rect(W - m - th, m, th, H - 2 * m), frame);
            var deco = DeathUi.Tex("death_deco");
            if (deco != null)
            {
                float dh = 32f * H / DeathUi.CanvasH;
                DeathUi.Sliced(new Rect(8, 8, W - 16, dh), "death_deco", new Color(1f, 1f, 1f, tint));
                GuiBatch.DrawTextureWithTexCoords(new Rect(8, H - 8 - dh, W - 16, dh), deco, new Rect(0, 1, 1, -1));
            }

            float k = H / DeathUi.CanvasH, cw = W / k;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            var mouse = MenuUi.Mouse;
            float cx = cw / 2f;
            var v = deathView;
            v.Title = "You died!"; v.Killed = DeathUi.KilledLine(dead.When, dead.Killer);
            v.Info = dead.Name + ", Level " + dead.Level + " " + (dead.Class != null ? dead.Class.ClassName : "");
            v.Details = dead.Details; v.Loading = dead.Details == null; v.Total = dead.Details != null ? dead.Details.TotalFame : dead.Fame;
            float shown = Mathf.Lerp(0f, v.Total, Mathf.Clamp01((t - 1.7f) / 0.9f));
            float first = Mathf.Clamp01(t / 0.2f);
            var fade = new[] { first, Mathf.Clamp01((t - 1.6f) / 0.5f), Mathf.Clamp01((t - 1.7f) / 0.3f), first };
            DeathUi.DrawBody(v, cw, false, fade, shown, mouse, (r, a) =>
            {
                if (dead.Class == null || !dead.Class.Texture.IsValid) return;
                var sp = dead.Picture ?? sheets.Get(dead.Class.Texture.Sheet, dead.Class.Texture.Index);
                if (sp != null) { GUI.color = new Color(1f, 1f, 1f, a); GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit); GUI.color = old; }
            });
            DrawDeathAccountBar(dead, t, first);
            bool open = deathView.Expanded;
            float shift = 0f;
            float tail = Mathf.Clamp01((t - 3.5f) / 0.5f);
            if (tail <= 0f) { GUI.matrix = matrix; return; }

            var alive = new List<ExaltedSanctum.Protocol.CharacterInfo>();
            if (account != null) foreach (var c in account.Characters) if (!c.Dead) alive.Add(c);
            var white = new Color(1f, 1f, 1f, tail);
            if (open) { }
            else if (alive.Count > 0)
            {
                DeathUi.Label(new Rect(0, 404f + shift - 10, cw, 20), "Continue with:", 18, new Color(0.79f, 0.78f, 0.79f, tail));
                float cell = 56f, icon = 44f, viewW = Mathf.Min(cw - 200f, alive.Count * cell), startX = cx - viewW / 2f, y0 = 452f + shift;
                float max = Mathf.Max(0f, alive.Count * cell - viewW);
                var strip = new Rect(startX, y0 - 30f, viewW, 60f);
                if (strip.Contains(mouse) && Event.current.type == EventType.ScrollWheel) { deathStrip = Mathf.Clamp(deathStrip + Event.current.delta.y * 20f, 0f, max); Event.current.Use(); }
                deathStrip = Mathf.Clamp(deathStrip, 0f, max);
                if (max > 0f)
                {
                    var track = new Rect(strip.x, strip.yMax - 2.5f, strip.width, 10f);
                    float hw = Mathf.Max(20f, track.width * viewW / (alive.Count * cell));
                    deathStrip = ScrollDrag.Update("death.strip", track, ScrollDrag.Handle(track, hw, deathStrip, max, false), deathStrip, max, viewW, false, mouse);
                    DeathUi.Sliced(track, "attributes_stats_list_dynamic", new Color32(0x32, 0x32, 0x32, (byte)(255 * tail)));
                    DeathUi.Sliced(ScrollDrag.Handle(track, hw, deathStrip, max, false), "attributes_stats_list_dynamic", new Color32(0xB3, 0xB3, 0xB3, (byte)(255 * tail)));
                }
                string hover = null; hoverChar = null;
                GUI.BeginGroup(strip);
                for (int i = 0; i < alive.Count; i++)
                {
                    var r = new Rect(i * cell + (cell - icon) / 2f - deathStrip, (strip.height - icon) / 2f, icon, icon);
                    bool over = (strip.Contains(mouse) && new Rect(strip.x + r.x, strip.y + r.y, r.width, r.height).Contains(mouse)) || i == deathHoverForced;
                    GUI.color = new Color(1f, 1f, 1f, tail * (over ? 1f : 0.9f));
                    ObjectInfo info; data.Objects.TryGetValue(alive[i].ObjectType, out info);
                    DrawCharacterBox(r, alive[i], info);
                    GUI.color = old;
                    if (over) { hover = (info != null ? info.ClassName : "") + " " + LevelOrFame(alive[i].Level, alive[i].Fame); hoverChar = alive[i]; hoverAt = new Vector2(strip.x + r.center.x, strip.y); }
                    if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { DeathAudioLeave(); StartPlaying(alive[i].Id, -1); Event.current.Use(); }
                }
                GUI.EndGroup();
                if (hover != null) DeathUi.Label(new Rect(0, y0 + 34f, cw, 18), hover, 16, new Color(0.85f, 0.85f, 0.85f, tail));
            }
            else
            {
                DeathUi.Label(new Rect(0, 404f + shift - 12, cw, 24), "Continue by starting a new Character.", 18, white);
                var arrow = DeathUi.Tex("death_fame_arrow");
                if (arrow != null) { GUI.color = white; GUIUtility.RotateAroundPivot(180f, new Vector2(cx, 444f + shift)); GuiBatch.DrawTexture(new Rect(cx - 5f, 440f + shift, 10, 8), arrow); GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f)); GUI.color = old; }
            }
            float by = 514f + shift;
            if (DeathUi.Button(new Rect(cx - 93, by - 15, 186, 30), "New Character", "button_primary", mouse, tail)) { DeathAudioLeave(); dead = null; RefreshAccount(); creating = true; createClass = -1; screen = Screen.Characters; }
            else if (DeathUi.Button(new Rect(cx - 93, by + 25, 186, 30), "Legends", "button_secondary", mouse, tail)) { OpenLegends(); }
            GUI.matrix = matrix;
            DrawDeathCard();
        }
        private void DrawDeathAccountBar(DeathInfo d, float t, float fade)
        {
            const float start = 2.6f, levelsPerSecond = 0.5f;
            var track = Sidebar.AccountTrack;
            int level = d.AccountLevel;
            float frac = 0f;
            long into = 0, span = 0;
            bool points = d.AlxpAfter >= 0 && track.MaxLevel > 0;
            if (points)
            {
                float from = DeathBarPos(track, d.AlxpBefore), to = DeathBarPos(track, d.AlxpAfter);
                float pos = to <= from ? to : Mathf.Min(to, from + Mathf.Max(0f, t - start) * levelsPerSecond);
                level = Mathf.Min(track.MaxLevel, Mathf.FloorToInt(pos + 1e-4f));
                frac = level >= track.MaxLevel ? 1f : Mathf.Clamp01(pos - level);
                span = level >= track.MaxLevel ? 0 : track.Threshold(level + 1) - track.Threshold(level);
                into = pos >= to - 1e-4f ? Math.Max(0, d.AlxpAfter - track.Threshold(level)) : (long)(frac * span);
                if (d.BarLevelShown < 0) d.BarLevelShown = Mathf.FloorToInt(from + 1e-4f);
                if (level > d.BarLevelShown) { d.BarLevelShown = level; AudioManager.Play("loot_appears"); DeathBarCrossed = true; }
            }
            var bar = new Rect(165.8f - 97.8f, 45.3f - 16.25f, 195.6f, 32.5f);
            var white = new Color(1f, 1f, 1f, fade);
            Hud.AtlasSliced(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), "gui_bar_border", new Color32(0xF5, 0xC9, 0x09, (byte)(255 * fade)));
            Hud.AtlasSliced(bar, "gui_bar_empty", new Color32(0x49, 0x49, 0x49, (byte)(255 * fade)));
            if (frac > 0f)
                Hud.AtlasSliced(new Rect(bar.x, bar.y + 0.8f, bar.width * frac, bar.height - 1.6f), "gui_bar_masked", new Color32(0xCF, 0x97, 0x27, (byte)(255 * fade)));
            var icon = new Rect(bar.x - 22f - 20f, bar.center.y + 0.5f - 20f, 40f, 40f);
            var next = new Rect(bar.xMax + 22f - 20f, icon.y, 40f, 40f);
            Hud.AtlasIconTinted(icon, "campaign_tierIcon", white);
            Hud.AtlasIconTinted(next, "campaign_tierIcon_locked", white);
            DeathUi.Label(icon, level.ToString(System.Globalization.CultureInfo.InvariantCulture), 18, white);
            DeathUi.Label(next, (level + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), 18, white);
            string label = points && span > 0 ? DeathBarNumber(into) + "/" + DeathBarNumber(span) : "";
            if (label.Length > 0) DeathUi.Label(new Rect(bar.x + 2f, bar.center.y - 1f - 10f, bar.width - 4f, 20f), label, 16, white);
            DeathUi.Label(new Rect(bar.center.x - 74f, bar.yMax + 2f, 148f, 20f), "Account Level", 18, white);
            if (d.BarLevelShown >= 0 && level > Mathf.FloorToInt(DeathBarPos(track, d.AlxpBefore) + 1e-4f))
                DeathUi.Label(new Rect(bar.center.x - 103.95f, bar.yMax + 35.1f - 10.25f, 207.9f, 20.5f), "New Reward Unlocked!", 18, new Color(1f, 0.8f, 0.1f, fade));
            DeathAccountBarForCheck = bar; DeathAccountLevelsForCheck = level + ">" + (level + 1); DeathAccountPointsForCheck = label; DeathAccountFillForCheck = frac;
        }

        private static float DeathBarPos(AccountLevelTrack track, long alxp)
        {
            int level = track.LevelFor(alxp);
            long into, span;
            track.Progress(alxp, out into, out span);
            return span > 0 ? level + (float)into / span : level;
        }

        internal static string DeathBarNumber(long v)
        {
            return v >= 100000 ? (v / 1000).ToString(System.Globalization.CultureInfo.InvariantCulture) + "K" : v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        internal Rect DeathAccountBarForCheck;
        internal string DeathAccountLevelsForCheck = "";
        internal string DeathAccountPointsForCheck = "";
        internal float DeathAccountFillForCheck;
        internal bool DeathBarCrossed;

        private float deathStrip;
        private ExaltedSanctum.Protocol.CharacterInfo hoverChar; private Vector2 hoverAt;
        private int deathHoverForced = -1;

        private void DrawDeathCard()
        {
            var c = hoverChar; hoverChar = null;
            if (c == null || account == null) return;
            charsPanel.DrawCardAt(c, account, new Vector2(hoverAt.x - 191f, hoverAt.y - 262f - 12f));
        }

        private int AliveCount() { int n = 0; if (account != null) foreach (var c in account.Characters) if (!c.Dead) n++; return n; }

        private bool creating;
        private int createClass = -1;
        private float createScroll;

        private bool ClassAvailable(ObjectInfo info)
        {
            string state;
            return account != null && account.ClassAvailability.TryGetValue(info.Id, out state) && state == "unrestricted";
        }
        private List<ObjectInfo> PlayableClasses() { return data.PlayableClasses(); }
        private List<ObjectInfo> CreateClasses() { return data.CreateClasses(); }

        private static string UnlockText(ObjectInfo info)
        {
            if (info.Unlocks.Count == 0) return "";
            var names = new List<string>();
            foreach (var u in info.Unlocks) names.Add(u.ClassId.TrimStart('_'));
            return "Reach level " + info.Unlocks[0].Level + " with " + string.Join(" and ", names);
        }

        private void DrawCharacterBox(Rect r, ExaltedSanctum.Protocol.CharacterInfo c, ObjectInfo info)
        {
            var sp = CharAnim.PortraitFor(sheets, data, info, c.Skin, c.Tex1, c.Tex2);
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
        }

        private ExaltedSanctum.Protocol.CharacterInfo deleteCharacter;
        private bool deleteLeavesWorld;
        private void DeleteConfirmedCharacter()
        {
            if (busy || deleteCharacter == null) return;
            bool currentDelete = deleteLeavesWorld;
            if (currentDelete && screen == Screen.Playing)
            {
                var target = deleteCharacter;
                Disconnect(); world.Clear(); combat.Clear(); me = null;
                deleteCharacter = target; screen = Screen.Characters; charsPanel.Open = false;
            }
            busy = true; status = ""; refreshTicket++;
            var charId = deleteCharacter.Id; var name = user; var session = platform; var serverHost = host; var port = apiPort;
            Offload.Run(() =>
            {
                string error = null; AccountInfo refreshed = null; bool deleted = false;
                try
                {
                    var api = new AccountApi(serverHost, port, session);
                    if (currentDelete)
                    {
                        var timeout = System.Diagnostics.Stopwatch.StartNew();
                        int polls = 0;
                        while (api.ListCharacters(name, null).ActiveCharacterId != 0)
                        {
                            if (timeout.ElapsedMilliseconds > 5000 || ++polls > 50) throw new InvalidOperationException("The character is still leaving the world. Please try again.");
                            Offload.Sleep(100);
                        }
                    }
                    error = api.DeleteCharacter(name, charId); deleted = error == null;
                    if (deleted) refreshed = api.ListCharacters(name, null);
                }
                catch (Exception ex) { error = Short(ex); }
                mainThread.Enqueue(() =>
                {
                    busy = false;
                    if (deleted)
                    {
                        deleteCharacter = null; KeyboardMouseInput.Typing = false; charsPanel.Refreshing = false;
                        if (refreshed != null) account = refreshed;
                        else { account.Characters.RemoveAll(c => c.Id == charId); RefreshAccount(); }
                        if (currentDelete) { creating = true; createClass = -1; screen = Screen.Characters; }
                        statusTitle = "Verify Deletion"; status = refreshed != null ? "Character deleted." : "Character deleted. Refreshing your list…";
                    }
                    else status = error ?? "Could not delete the character. Please try again.";
                });
            });
        }
        private ExaltedSanctum.Protocol.CharacterInfo graveyardCharacter;
        private FameDetails graveyardDetails;
        private bool graveyardLoading, graveyardExpanded;
        private string graveyardError = "";
        private Vector2 graveyardScroll;
        private void OpenGraveyardCharacter(ExaltedSanctum.Protocol.CharacterInfo character)
        {
            if ((screen == Screen.Playing && !CanUseCharacters) || !character.Dead || busy) return;
            graveyardCharacter = character; graveyardExpanded = false; graveyardDetails = null; graveyardLoading = true; graveyardError = ""; graveyardScroll = Vector2.zero;
            KeyboardMouseInput.Typing = true;
            var accountId = account.AccountId; var serverHost = host; var port = apiPort;
            Offload.Run(() =>
            {
                FameDetails details = null; string error = null;
                try { details = new AccountApi(serverHost, port).GetFame(accountId, character.Id); }
                catch (Exception ex) { error = Short(ex); }
                mainThread.Enqueue(() =>
                {
                    if (graveyardCharacter != character) return;
                    graveyardDetails = details; graveyardError = error ?? ""; graveyardLoading = false;
                });
            });
        }
        private readonly DeathUi.View graveView = new DeathUi.View();
        private void DrawGraveyardCharacter(float width, float height)
        {
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height, k = H / DeathUi.CanvasH, cw = W / k;
            var matrix = GUI.matrix; var old = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            DeathUi.Fill(new Rect(0, 0, cw, DeathUi.CanvasH), new Color(0.04f, 0.02f, 0.02f, 0.92f));
            var mouse = new Vector2(Input.mousePosition.x, H - Input.mousePosition.y) / k;
            var c = graveyardCharacter; ObjectInfo info; data.Objects.TryGetValue(c.ObjectType, out info);
            var v = graveView;
            v.Title = "Dead!";
            v.Killed = c.DeathTime > 0 ? DeathUi.KilledLine(DateTimeOffset.FromUnixTimeSeconds(c.DeathTime).LocalDateTime, c.Killer) : "killed by " + c.Killer;
            v.Info = account.Name + ", " + (c.Level > 0 ? "Level " + c.Level : "Level unknown") + " " + (info != null ? info.ClassName : "Character");
            v.Details = graveyardDetails; v.Loading = graveyardLoading; v.Total = graveyardDetails != null ? graveyardDetails.TotalFame : c.DeathFame;
            v.Expanded = graveyardExpanded; v.Scroll = graveyardScroll;
            DeathUi.DrawBody(v, cw, true, new[] { 1f, 1f, 1f, 1f }, v.Total, mouse, (r, a) => DrawCharacterBox(r, c, info));
            graveyardExpanded = v.Expanded; graveyardScroll = v.Scroll;
            float by = 514f;
            if (DeathUi.Button(new Rect(cw / 2f - 93, by - 15, 186, 30), "Close", "button_red", mouse) || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape))
            { graveyardCharacter = null; KeyboardMouseInput.Typing = false; Event.current.Use(); }
            GUI.matrix = matrix; GUI.color = old;
        }

        private static readonly Dictionary<int, Texture2D> radialTextures = new Dictionary<int, Texture2D>();

        private static Texture2D RadialTexture(float inner, float outer)
        {
            int key = Mathf.RoundToInt(inner * 100f) * 1000 + Mathf.RoundToInt(outer * 100f);
            Texture2D t;
            if (radialTextures.TryGetValue(key, out t) && t != null) return t;
            const int n = 128;
            t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, r));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            t.SetPixels32(px); t.Apply(false, true);
            radialTextures[key] = t;
            return t;
        }

        private static Texture2D darknessTexture;

        private static Texture2D DarknessTexture()
        {
            if (darknessTexture != null) return darknessTexture;
            const int n = 256;
            darknessTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float mask = d < 0.19f ? 0.49f * Mathf.Pow(1f - d / 0.19f, 1.3f) : 0f;
                    px[y * n + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(0.984f * (1f - mask) * 255f));
                }
            darknessTexture.SetPixels32(px); darknessTexture.Apply(false, true);
            return darknessTexture;
        }

        private static Texture2D lowHpTexture;

        private static Texture2D LowHpTexture()
        {
            if (lowHpTexture != null) return lowHpTexture;
            const int n = 128;
            const float edge = 0.451f * (1f - 0.35f);
            lowHpTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = new Color32(255, 0, 0, (byte)Mathf.RoundToInt(r <= 1f ? edge * r * 255f : 0f));
                }
            lowHpTexture.SetPixels32(px); lowHpTexture.Apply(false, true);
            return lowHpTexture;
        }

        private float lowHpSince = -1f;

        public static float LowHpPulse(float t)
        {
            t = Mathf.Repeat(t, 2f);
            float k = t < 1f ? t : 2f - t;
            return 0.25f + 0.75f * k * k * (3f - 2f * k);
        }

        private void DrawScreenEffects()
        {
            if (me == null) return;
            var area = new Rect(0, 0, UnityEngine.Screen.width - Sidebar.PixelWidth, UnityEngine.Screen.height);
            var old = GUI.color;
            int fx = Stat(StatsType.Effects);
            if ((fx & (1 << 21)) != 0)
            {
                GUI.color = new Color(0.5f, 0.52f, 0.58f, 0.55f); GuiBatch.DrawTexture(area, Texture2D.whiteTexture);
            }
            if ((fx & CombatSystem.FxDarkness) != 0)
            {
                var at = DrunkBlur.Project(cam, WorldView.ToWorld(me.Position));
                float cx = at.x, cy = UnityEngine.Screen.height - at.y;
                GUI.BeginGroup(area);
                GUI.color = Color.white;
                GuiBatch.DrawTexture(new Rect(cx - area.width, cy - area.height, area.width * 2f, area.height * 2f), DarknessTexture());
                GUI.EndGroup();
            }
            if ((fx & (1 << 7)) != 0)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.85f); GuiBatch.DrawTexture(area, Texture2D.whiteTexture);
            }
            int hp = Stat(StatsType.HP), maxHp = Stat(StatsType.MaximumHP);
            if (maxHp > 0 && hp > 0 && hp <= maxHp * 0.2f)
            {
                if (lowHpSince < 0f) lowHpSince = Time.time;
                float k = Sidebar.Scale, canvasW = UnityEngine.Screen.width / k;
                GUI.color = new Color(1f, 1f, 1f, LowHpPulse(Time.time - lowHpSince));
                GuiBatch.DrawTexture(new Rect(-150f * k, -200f * k, (0.812125f * canvasW + 300f) * k, 1000f * k), LowHpTexture());
            }
            else lowHpSince = -1f;
            GUI.color = old;
        }

        private void DrawHudUnderDeath()
        {
            if (me == null || Event.current.type != EventType.Repaint) return;
            DrawHud(true);
            float tint = Mathf.Clamp01((Time.time - dead.Started - 0.5f) / 0.7f);
            DeathUi.Fill(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), new Color(0.42f, 0.42f, 0.42f, 0.55f * tint));
        }

        private Material screenTintMat;

        private void DrawHud(bool frozen = false)
        {
            var lbl = GUI.skin.label;
            if (starTexture == null) MakeStarTextures();

            if (!frozen && !menu.Open) goldShop.TakeInput();
            FrameLog.Site("hud:goldinput");
            if (Time.time < Particles.ScreenTintEnd && Event.current.type == EventType.Repaint)
            {
                var view = new Rect(0, 0, UnityEngine.Screen.width - Sidebar.PixelWidth, UnityEngine.Screen.height);
                if (screenTintMat == null) { var sh = Shader.Find("ExaltedSanctum/GUI Multiply"); if (sh != null) screenTintMat = new Material(sh); }
                if (screenTintMat != null)
                {
                    GuiBatch.Flush();
                    screenTintMat.SetColor("_Color", Particles.ScreenMultiplier);
                    Graphics.DrawTexture(view, Texture2D.whiteTexture, screenTintMat);
                }
                else
                {
                    var old = GUI.color;
                    GUI.color = Particles.ScreenTint;
                    GuiBatch.DrawTexture(view, Texture2D.whiteTexture);
                    GUI.color = old;
                }
            }
            FrameLog.Begin(FrameLog.GuiHud);
            var oldMatrix = GUI.matrix;
            float k = Sidebar.Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            var questObj = hud.QuestObjectId > 0 ? world.Find(hud.QuestObjectId) : null;
            hud.CharactersArea = InCharactersArea;
            var sw = CharactersPanel.PanelRect; float swk = MenuUi.K / k;
            hud.NoticeCover = CanUseCharacters && !frozen && charsPanel.Open ? new Rect(sw.x * swk, sw.y * swk, sw.width * swk, sw.height * swk) : new Rect();
            FrameLog.Site("hud:setup");
            hud.Draw(me, mapName, (UnityEngine.Screen.width - Sidebar.PixelWidth) / k, Stat(StatsType.Level));
            FrameLog.Site("hud:draw");
            var eventClicked = hud.DrawEvents(me, mapName, !frozen && !menu.Open);
            if (eventClicked == Hud.EventButton.Shop) sidebar.OpenShop();
            else if (eventClicked == Hud.EventButton.Customize) sidebar.ShowDyes();
            else if (eventClicked == Hud.EventButton.AccountLevel) sidebar.OpenAccountLevels();
            FrameLog.Site("hud:giftshop");
            if (findObject == null) findObject = world.Find;
            if (Options.Bool(OptionRows.BossBarsOption, true)) hud.DrawBossBars(findObject, me, (UnityEngine.Screen.width - Sidebar.PixelWidth) / k);
            sidebar.DrawDungeonModsView((UnityEngine.Screen.width - Sidebar.PixelWidth) / k, mapName, !frozen && !menu.Open);
            GUI.matrix = oldMatrix;
            FrameLog.Site("hud:bossbars");
            DrawPerfReadout();
            FrameLog.Site("hud:stats");
            hud.DrawQuestMarker(cam, questObj);
            FrameLog.Site("hud:quest");
            hud.DrawStrangerArrows(cam, world.Players, me);
            hud.DrawPartyArrows(cam, sidebar.PartyMembers());
            FrameLog.Site("hud:party");
            FrameLog.End(FrameLog.GuiHud);

            FrameLog.Begin(FrameLog.GuiOverlays); combat.DrawOverlays(cam); FrameLog.End(FrameLog.GuiOverlays);
            FrameLog.Site("combat:overlays");

            DrawScreenEffects();
            FrameLog.Site("gui:screenfx");

            FrameLog.Begin(FrameLog.GuiChat);
            if (Options.Bool("showChat", true)) DrawChat();
            FrameLog.End(FrameLog.GuiChat);
            FrameLog.Site("gui:chat");
            DrawSigns();
            FrameLog.Site("gui:signs");

            FrameLog.Begin(FrameLog.GuiNames);
            if (Options.Bool("playerNames", true) && !Options.Bool("hidePlayers", false)) DrawPlayerNames();
            FrameLog.Site("names:players");
            DrawPortalNames();
            DrawHoverLabels();
            FrameLog.Site("names:portals");
            if (Options.Bool("bubbles", true)) DrawBubbles();
            DrawEmoteWheel();
            DrawShopBalloons();
            FrameLog.Site("names:bubbles");
            DrawHelperDialog();
            FrameLog.End(FrameLog.GuiNames);
            FrameLog.Site("names:helper");
            FrameLog.Begin(FrameLog.GuiSidebar);
            sidebar.AreaName = mapName;
            sidebar.IsAdmin = account != null && account.Admin;
            sidebar.IsStaff = account != null && account.Staff;
            if (account != null) sidebar.Account = account;
            WireWardrobeEmotes();
            if (sidebar.OpenNews == null) sidebar.OpenNews = OpenGameNews;
            if (sidebar.OpenGold == null) sidebar.OpenGold = goldShop.Show;
            sidebar.NewsShown = InGameNewsUp;
            sidebar.TutorialPromptsForCheck.DoneStage = account != null ? account.TutorialStage : 0;
            if (sidebar.PrefillChat == null) sidebar.PrefillChat = text => { chatOpen = true; chatFocus = true; chatText = text; };
            bool menuOpen = menu.Open;
            FrameLog.Site("sidebar:wiring");
            if (menuOpen && menu.Paused && Event.current.type == EventType.Repaint)
            {
                Sidebar.Inert = true;
                try { sidebar.Draw(me, myPos); }
                finally { Sidebar.Inert = false; }
            }
            if (!menuOpen)
            {
                sidebar.Draw(me, myPos);
                FrameLog.Site("sidebar:draw");
                if (CanUseCharacters && !frozen) charsPanel.Draw();
                FrameLog.Site("sidebar:chars");
                sidebar.DrawRitualPopup(me);
                sidebar.DrawForgePopup(me);
                sidebar.DrawEnchantPopup(me);
                sidebar.DrawHatchPopup();
                sidebar.DrawPetScreens(me);
                sidebar.DrawSkinRecyclePopup();
                sidebar.DrawKeyRefinePopup(me);
                sidebar.DrawChestChoicePopup();
                sidebar.DrawInfoPopup();
                sidebar.DrawAccountUnlockPopup(me);
                sidebar.DrawPlayerWardrobe(me);
                sidebar.DrawDailyQuests(me);
                sidebar.DrawLoginCalendar(me);
                sidebar.DrawAccountLevels(me);
                sidebar.DrawShop(me);
                DrawGameNews();
                sidebar.DrawDyes(me);
                FrameLog.Site("sidebar:popups");
                if (sidebar.WantsKeyboard) { chatOpen = false; KeyboardMouseInput.Typing = true; }
                else if (!frozen) HandleChatBox();
                if (!frozen) goldShop.Draw();
                FrameLog.Site("gui:chatbox");
            }
            else KeyboardMouseInput.Typing = true;
            FrameLog.End(FrameLog.GuiSidebar);
            if (!menuOpen) HelperDialogClick();
            if (frozen) return;
            menu.Draw();
            FrameLog.Site("gui:menu");
            if (!menuOpen && !menu.Open && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { if (!sidebar.CloseWindows()) menu.OpenMenu(); Event.current.Use(); }
            DrawCursor(menu.Open);
            FrameLog.Site("gui:cursor");
        }

        private void SteerSummons()
        {
            if (Options.Down(Act.SummonAutoControl)) Options.SetBool("alwaysControlSummons", !Options.Bool("alwaysControlSummons", false));
            bool held = Options.Held(Act.ControlSummons) || Options.Bool("alwaysControlSummons", false);
            if (!held || con == null || mySummons.Count == 0 || Time.time < nextSteer) return;
            nextSteer = Time.time + 0.1f;
            var cursor = myPos + KeyboardMouseInput.MouseOffset();
            mySummons.RemoveWhere(id => world.Find(id) == null);
            foreach (int id in mySummons)
            {
                var o = world.Find(id);
                if (o.Info != null && o.Info.FollowMouse)
                    con.Send(new CreepMovePacket { ObjectId = id, Time = NowMs, Position = new Position(cursor.x, cursor.y) });
            }
        }

        private Texture2D crosshair;

        private void DrawCursor(bool everywhere)
        {
            bool overGame = Input.mousePosition.x < UnityEngine.Screen.width - Sidebar.PixelWidth && Input.mousePosition.x >= 0 && Input.mousePosition.y >= 0
                && Input.mousePosition.y <= UnityEngine.Screen.height && screen == Screen.Playing;
            overGame |= everywhere;
            if (Cursor.visible == overGame) Cursor.visible = !overGame;
            if (!overGame) return;
            float size = 22f * Options.Float("cursorSize", 8f) / 8f;
            var m = Event.current.mousePosition;
            GuiBatch.DrawTexture(new Rect(m.x - size / 2f, m.y - size / 2f, size, size), GameMenu.CursorTexture(Options.Int("cursor", 0)));
        }

        private int PlayerClassCount()
        {
            int n = 0;
            foreach (var info in data.Objects.Values) if (info.IsPlayer) n++;
            return Mathf.Max(1, n);
        }

        private bool chatOpen, chatFocus;
        private int chatDeselect;
        private string chatText = "";

        private void HandleChatBox()
        {
            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (!chatOpen)
            {
                if (ChatKey(e, Act.Chat) || (enter && Options.Key(Act.Chat) == KeyCode.Return)) { chatOpen = true; chatFocus = true; chatText = ""; e.Use(); }
                else if (ChatKey(e, Act.ChatCommand) && !menu.Open) { chatOpen = true; chatFocus = true; chatText = "/"; e.Use(); }
                else if (ChatKey(e, Act.GuildChat) && !menu.Open) { chatOpen = true; chatFocus = true; chatText = "/g "; historyIndex = -1; e.Use(); }
                else if (ChatKey(e, Act.PartyChat) && !menu.Open) { chatOpen = true; chatFocus = true; chatText = "/p "; historyIndex = -1; e.Use(); }
                else if (e.type == EventType.KeyDown && !menu.Open && (e.modifiers & ~(EventModifiers.Shift | EventModifiers.CapsLock | EventModifiers.Numeric | EventModifiers.FunctionKey)) == 0)
                {
                    if (ChatKey(e, Act.Tell))
                    {
                        if (tellPartners.Count > 0)
                        {
                            int dir = (e.modifiers & EventModifiers.Shift) != 0 ? 1 : -1;
                            tellCycle = tellCycle < 0 ? (dir < 0 ? tellPartners.Count - 1 : 0) : (tellCycle + dir + tellPartners.Count) % tellPartners.Count;
                            chatOpen = true; chatFocus = true; chatText = "/tell " + tellPartners[tellCycle] + " "; historyIndex = -1;
                        }
                        e.Use();
                    }
                    else if (ChatKey(e, Act.ScrollChatUp)) { chatScroll += 7; e.Use(); }
                    else if (ChatKey(e, Act.ScrollChatDown)) { chatScroll = Mathf.Max(0, chatScroll - 7); e.Use(); }
                }
            }
            else if (enter)
            {
                if (chatText.Trim() == "/idletest")
                {
                    IdleMinuteSeconds = IdleMinuteSeconds < 2f ? 60f : 1f;
                    AddChat("*Client*", IdleMinuteSeconds < 2f ? "Idle test on: stay still for 20 seconds." : "Idle test off.");
                }
                else if (chatText.StartsWith("/sound ", StringComparison.OrdinalIgnoreCase)) AddChat("*Client*", AudioManager.Play(chatText.Substring(7).Trim()) ? "Playing." : "No such sound (or it is still loading).");
                else if (chatText.StartsWith("/music ", StringComparison.OrdinalIgnoreCase)) AddChat("*Client*", AudioManager.PlayMusic(chatText.Substring(7).Trim()) ? "Changing the music." : "No such track.");
                else if (chatText.Trim() == "/audio") AddChat("*Client*", AudioManager.Status());
                else if (chatText.Trim().Equals("/market", StringComparison.OrdinalIgnoreCase)) sidebar.OpenMarket();
                else if (chatText.Trim().Equals("/dyes", StringComparison.OrdinalIgnoreCase)) sidebar.ShowDyes();
                else if (chatText.Trim() == "/giveitem")
                {
                    if (CanGiveItems) sidebar.OpenGive(); else AddChat("*Client*", "Give Item needs rank 7.");
                }
                else if (chatText.Trim() == "/editor") OpenMapEditor();
                else if (EmoteChatCommand(chatText.Trim())) { }
                else if (LogChatCommand(chatText.Trim())) { }
                else if (chatText.Trim().Length > 0 && con != null)
                {
                    con.Send(new PlayerTextPacket { Text = chatText });
                    if (chatText.StartsWith("/tell ", StringComparison.OrdinalIgnoreCase) || chatText.StartsWith("/t ", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = chatText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length > 2) { tellPartners.Remove(parts[1]); tellPartners.Add(parts[1]); tellCycle = -1; }
                    }
                    if (sentHistory.Count == 0 || sentHistory[sentHistory.Count - 1] != chatText) sentHistory.Add(chatText);
                    if (sentHistory.Count > 10) sentHistory.RemoveAt(0);
                }
                historyIndex = -1;
                chatOpen = false; chatText = ""; GUI.FocusControl(null); e.Use();
            }
            else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { chatOpen = false; GUI.FocusControl(null); e.Use(); }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow) && sentHistory.Count > 0)
            {
                historyIndex = e.keyCode == KeyCode.UpArrow ? (historyIndex < 0 ? sentHistory.Count - 1 : Mathf.Max(0, historyIndex - 1)) : (historyIndex < 0 ? -1 : historyIndex + 1);
                if (historyIndex >= sentHistory.Count) historyIndex = -1;
                chatText = historyIndex < 0 ? "" : sentHistory[historyIndex]; chatFocus = true; chatDeselect = 3; e.Use();
            }
            else if (ChatKey(e, Act.Tell) && tellPartners.Count > 0)
            {
                int dir = (e.modifiers & EventModifiers.Shift) != 0 ? 1 : -1;
                tellCycle = tellCycle < 0 ? (dir < 0 ? tellPartners.Count - 1 : 0) : (tellCycle + dir + tellPartners.Count) % tellPartners.Count;
                chatText = "/tell " + tellPartners[tellCycle] + " "; chatFocus = true; chatDeselect = 3; e.Use();
            }
            else if (ChatKey(e, Act.ScrollChatUp)) { chatScroll += 7; e.Use(); }
            else if (ChatKey(e, Act.ScrollChatDown)) { chatScroll = Mathf.Max(0, chatScroll - 7); e.Use(); }
            KeyboardMouseInput.Typing = chatOpen || menu.Open;
            if (!chatOpen) return;

            float cu = ChatUnit, fu = UnityEngine.Screen.height / 600f;
            var style = new GUIStyle(GUI.skin.textField) { font = UiText.GetFont(UiText.UbuntuFont), fontSize = Mathf.RoundToInt(14f * fu), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(Mathf.RoundToInt(8f * cu), Mathf.RoundToInt(34f * cu), 0, 0) };
            style.normal.background = null; style.focused.background = null; style.hover.background = null; style.active.background = null;
            style.normal.textColor = style.focused.textColor = style.hover.textColor = style.active.textColor = Color.white;
            var rect = new Rect(ChatInset * cu, UnityEngine.Screen.height - (ChatInset + ChatInputH) * cu, (ChatBoxW + 22.7f) * cu, ChatInputH * cu);
            GUI.SetNextControlName("chatinput");
            chatText = TmpGui.TextField(rect, chatText, (int)ChatMaxCharacters, style);
            TmpGui.Label(new Rect(rect.xMax - 40f * cu, rect.y, 32f * cu, rect.height), ((int)ChatMaxCharacters - chatText.Length).ToString(), new GUIStyle(style) { fontSize = Mathf.RoundToInt(10f * fu), alignment = TextAnchor.MiddleRight, padding = new RectOffset(0, 0, 0, 0), normal = { textColor = new Color(0.5f, 0.5f, 0.5f, 0.5f) } });
            if (chatFocus)
            {
                GUI.FocusControl("chatinput");
                if (GUI.GetNameOfFocusedControl() == "chatinput")
                {
                    chatFocus = false; chatDeselect = 3;
                }
            }
            if (chatDeselect > 0 && GUI.GetNameOfFocusedControl() == "chatinput")
            {
                var editor = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
                if (editor != null) { editor.text = chatText; editor.cursorIndex = editor.selectIndex = chatText.Length; }
                if (e.type == EventType.Repaint) chatDeselect--;
            }
        }

        private Texture2D starTexture, starBackground;

        private void MakeStarTextures()
        {
            const int n = 32;
            starTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            starBackground = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = (i % 2 == 0 ? 0.46f : 0.19f) * n;
                poly[i] = new Vector2(n / 2f + Mathf.Cos(a) * r, n / 2f + 1f + Mathf.Sin(a) * r);
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = false;
                    for (int i = 0, j = 9; i < 10; j = i++)
                        if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
                    starTexture.SetPixel(x, y, inside ? Color.white : new Color(1, 1, 1, 0));
                    bool disc = Vector2.Distance(p, new Vector2(n / 2f, n / 2f)) < n / 2f - 0.5f;
                    starBackground.SetPixel(x, y, disc ? new Color(0, 0, 0, 0.4f) : new Color(0, 0, 0, 0));
                }
            starTexture.Apply(); starBackground.Apply();
            GuiAtlas.Allow(starTexture); GuiAtlas.Allow(starBackground);
        }

        private void DrawPortalNames()
        {
            float px = UiText.Px(UiText.NameTag, WorldView.ScreenPixelsPerTile * WorldView.Zoom);
            foreach (var o in world.Objects)
            {
                if (o.Info == null || !o.Info.NexusPortal || string.IsNullOrEmpty(o.Name)) continue;
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position));
                if (sp.z < 0) continue;
                var size = UiText.Measure(o.Name, UiText.NameTag, px);
                UiText.Draw(new Rect(sp.x - size.x / 2f, UnityEngine.Screen.height - sp.y + 3f, size.x + 4, size.y), o.Name, UiText.NameTag, Color.white, px);
            }
        }

        public static string OverheadName(WorldObject o)
        {
            if (o.Info == null) return null;
            if (o.Info.IsPlayer) return string.IsNullOrEmpty(o.Name) ? null : o.Name;
            if (!o.Info.ShowName) return null;
            return string.IsNullOrEmpty(o.Name) ? null : o.Name;
        }

        private void DrawPlayerNames()
        {
            if (starTexture == null) MakeStarTextures();
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            float namePx = UiText.Px(UiText.NameTag, tile);
            int bars = Options.Int("hpBars", 0);

            foreach (var o in world.Objects)
            {
                if (o == me || o.Dead || o.Unseen || OverheadName(o) == null || EntranceFx.Hiding(o)) continue;
                float k, below = 0.12f;
                if (CombatSystem.HasHpBar(o, me, bars, out k)) below += 0.25f * k;
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position) - WorldView.Up * below);
                if (sp.z < 0) continue;
                if (!o.Info.IsPlayer)
                {
                    string shown = OverheadName(o);
                    var plain = UiText.Measure(shown, UiText.NameTag, namePx);
                    UiText.Draw(new Rect(sp.x - plain.x / 2f, UnityEngine.Screen.height - sp.y, plain.x + 4, plain.y), shown, UiText.NameTag, Color.white, namePx);
                    continue;
                }

                int stars;
                o.Stats.TryGetValue(StatsType.Stars, out stars);
                Color nameColor = Sidebar.PlayerNameColor(me, o, sidebar.IsLocked(o));

                var size = UiText.Measure(o.Name, UiText.NameTag, namePx);
                FrameLog.Site("names:measure");
                float star = Mathf.Max(8f, 0.24f * tile), gap = Mathf.Max(2f, 0.04f * tile), x = sp.x - (star + gap + size.x) / 2f, y = UnityEngine.Screen.height - sp.y;
                float sy = y + (size.y - star) / 2f;
                var old = GUI.color;
                GUI.color = Color.white; GuiBatch.DrawTexture(new Rect(x, sy, star, star), starBackground);
                GUI.color = Sidebar.StarColor(stars, data); GuiBatch.DrawTexture(new Rect(x + 1, sy + 1, star - 2, star - 2), starTexture);
                GUI.color = old;
                FrameLog.Site("names:stars");
                var tag = new NameTag { Box = new Rect(x + star + gap, y - 1, size.x + 4, size.y), Name = o.Name, Color = nameColor };
                tag.Title = Sidebar.ShownTitleOf(data, o);
                if (tag.Title.Length > 0)
                {
                    tag.TitlePx = namePx * 0.8f;
                    var ts = UiText.Measure(tag.Title, UiText.NameTag, tag.TitlePx);
                    tag.TitleBox = new Rect(sp.x - ts.x / 2f, y + size.y - 2f, ts.x + 4, ts.y);
                }
                nameTags.Add(tag);
            }
            for (int i = 0; i < nameTags.Count; i++)
            {
                var tag = nameTags[i];
                UiText.Draw(tag.Box, tag.Name, UiText.NameTag, tag.Color, namePx);
                if (tag.Title.Length > 0) UiText.Draw(tag.TitleBox, tag.Title, UiText.NameTag, new Color32(0xB4, 0xB4, 0xB4, 255), tag.TitlePx);
            }
            nameTags.Clear();
            FrameLog.Site("names:draw");
        }

        private struct NameTag { public Rect Box, TitleBox; public string Name, Title; public Color Color; public float TitlePx; }
        private readonly List<NameTag> nameTags = new List<NameTag>();

        private static void Bar(Rect r, float fraction, Color color, string text)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f); GuiBatch.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color; GuiBatch.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fraction), r.height), Texture2D.whiteTexture);
            GUI.color = old;
            TmpGui.Label(new Rect(r.x + 6, r.y, r.width, r.height), text);
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
