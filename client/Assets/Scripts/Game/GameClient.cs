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
        private Func<int, WorldObject> findObject;
        private int tickCount;
        private float tickSeconds;
        private int lastTickId = -1;
        private readonly MoveRecords moveRecords = new MoveRecords();
        private readonly WalkGround walkGround = new WalkGround();
        private int lastFrameMs = -1;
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
        void ICombatHost.Send(ClientPacket packet) { if (con != null && !WaitsForContent(packet)) { LogLeaving(packet, "the sidebar"); con.Send(packet); LeaveOnSend(packet); } }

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

        private void Start()
        {
            if (VideoSettings.CheckRun) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = VideoSettings.CheckFrameRate; UnityEngine.Screen.SetResolution(2560, 1600, FullScreenMode.FullScreenWindow); }
            BeginSplash();
            StartCoroutine(BootAfterFirstFrame());
            Notices.DeathIcon = DeathNoticeIcon;
        }

        private void Boot()
        {
            HelloPacket.DefaultRelease = Application.version;
            HelloPacket.DefaultContent = PluginAssets.Revision;
            double bootAt = LoadTimes.Now, t = bootAt;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[load] boot starts {0:0} ms after the process", Time.realtimeSinceStartup * 1000f));
            sheets = new SheetLibrary();
            LoadTimes.Phase("sheets", t); t = LoadTimes.Now;
            sheets.PrefetchFiles();
            Application.quitting += KeepRealmSheets;
            data = bootData ?? GameData.LoadFromStreamingAssets(); bootData = null;
            LoadTimes.Phase("data (left to load at boot)", t); t = LoadTimes.Now;

            MakeCamera();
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
            hud.OpenBattlePass = sidebar.OpenBattlePass;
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
            menu = new GameMenu { Notify = text => AddChat(text), CanGiveItems = () => CanGiveItems, OpenAccount = OpenAccount, OpenLegends = OpenLegends, LeaveWorld = () => Fail(""), Tutorial = sidebar.TutorialPromptsForCheck };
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
            ReadLogin(a);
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
            StartCoroutine(FetchPluginSounds());
            BootDone();
        }

        private void ReadLogin(string[] a)
        {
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
        }

        private void MakeCamera()
        {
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
        }

        private string levelUpText = "";
        private float levelUpUntil;
        private static readonly StatsType[] LevelStats = { StatsType.MaximumHP, StatsType.MaximumMP, StatsType.Attack, StatsType.Defense, StatsType.Speed, StatsType.Dexterity, StatsType.Vitality, StatsType.Wisdom };
        private static readonly string[] LevelStatNames = { "HP", "MP", "ATT", "DEF", "SPD", "DEX", "VIT", "WIS" };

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
            StepPortalWait();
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
            if (dash != null) FollowDash(dtMs);
            if (dashTrailAt >= 0f && Time.time >= dashTrailAt) { dashTrailAt = -1f; world.Fx.DashTrail(dashColor, dashFrom, dashTo); }
            if (dashAt >= 0f) DashStep();
            else if (dash == null && (dir.sqrMagnitude > 0.0001f || push.sqrMagnitude > 0f || SlidesOn(tile, frozen))) Walk(dir, push, tile, dt);
            else slip.Stop();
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
            if (!KeyboardMouseInput.Typing) PlayKeys();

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

        private void PlayKeys()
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
            if (Options.Down(Act.PeekMissions)) sidebar.ToggleMissions();
            if (Options.Down(Act.PartyFinder)) sidebar.TogglePartyFinder();
            if (!emoteWheelOpen) for (int i = 0; i < 8; i++) if (Options.Down(Act.Slot1 + i)) sidebar.ActivateTabSlot(i, myPos);
            if (!emoteWheelOpen) for (int i = 0; i < 8; i++) if (Options.Down(Act.BackpackSlot1 + i)) sidebar.ActivateBackpackSlot(i, myPos);
        }

        private readonly GroundSlip slip = new GroundSlip();
        private Vector2 slidAt;

        private bool SlidesOn(GroundInfo tile, bool frozen)
        {
            return !frozen && tile != null && tile.Slip > 0f && slip.Moving && (myPos - slidAt).sqrMagnitude < 0.0001f;
        }

        private void Walk(Vector2 dir, Vector2 push, GroundInfo tile, float dt)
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
            slip.Step(dir.x * tilesPerSecond, dir.y * tilesPerSecond, tilesPerSecond, tile != null ? tile.Slip : 0f, dt * 1000f);
            var step = new Vector2(slip.X, slip.Y) * dt + push;
            var from = myPos;
            myPos = world.MovePlayer(myPos, myPos + step);
            slip.Moved(step.x, step.y, myPos.x - from.x, myPos.y - from.y);
            slidAt = myPos;
        }

        private void FollowDash(int dtMs)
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
