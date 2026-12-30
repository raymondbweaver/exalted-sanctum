using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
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
                catch (Exception ex) { Lost("Disconnected: " + Short(ex)); return; }
            }
            FrameLog.Site("packets:answers");
            if (read) DispatchPackets();
            if (con == null || !step) return;
            try { con.FlushSends(); }
            catch (Exception ex) { Lost("Disconnected: " + Short(ex)); }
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
                    Lost(screen == Screen.Playing ? "Disconnected: " + Short(ex) : "Server closed the connection (is the display name chosen?)"); return;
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
            Hud.JourneySaw(p);
            switch (p)
            {
                case MapInfoPacket m:
                    OnMapInfo(m);
                    break;

                case CreateSuccessPacket cs:
                    myObjectId = cs.ObjectId; pendingCharId = cs.CharacterId;
                    viewRadiusSent = 0;
                    RefreshAccount();
                    break;

                case UpdatePacket u:
                    OnUpdate(u);
                    break;

                case NewTickPacket t:
                    OnNewTick(t);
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

                case PluginEffectPacket pe: PluginEffectsView.On(pe, sheets, me); break;
                case ShotsEndedPacket ended: combat.OnShotsEnded(ended); break;
                case PluginLookPacket look: PluginLooksView.On(look, sheets); break;
                case PluginBeneathPacket beneath: PluginBeneathView.On(beneath, sheets); break;
                case PluginTrailPacket trail: PluginTrailView.On(trail, sheets); break;
                case PluginMusicPacket music: AudioManager.OnPlugin(music); break;
                case PluginPanelPacket pp: sidebar.OnPluginPanel(pp); break;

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
                    OnText(tx);
                    break;

                case FailurePacket f:
                    if (Time.time < switchUntil && SwitchHeld(f.Message))
                    {
                        Debug.Log("Character switcher: the server still holds the last session (" + f.Message + "), trying again");
                        Disconnect();
                        screen = Screen.Connecting; status = "Connecting...";
                        bool carrying = Time.time < carryOnUntil;
                        if (carrying) loadTip = "The server is back. You go in as soon as your last visit there has ended.";
                        switchRetryAt = Time.time + (carrying ? AgainSeconds : SwitchRetrySeconds);
                    }
                    else if (f.ErrorId == 4) { Fail(f.Message); statusTitle = "Update needed"; statusLink = Website; }
                    else if (f.ErrorId == HelloPacket.ContentFailure) ContentRefused(PluginAssets.Problem ?? f.Message);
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
                case MissionListPacket mlp: sidebar.OnMissionList(mlp); break;
                case MissionProgressPacket mpp: sidebar.OnMissionProgress(mpp); break;
                case ClaimMissionResultPacket cmr: sidebar.OnClaimMissionResult(cmr); break;
                case SeasonStatePacket ssp: SeasonView.On(ssp); break;
                case ClaimPassResultPacket cpr: sidebar.OnClaimPassResult(cpr); break;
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

                case QuestObjIdPacket qp:
                    hud.SetQuest(qp.ObjectId, qp.Bars);
                    break;

                case DeathPacket d:
                    OnDeath(d);
                    break;
            }
        }

        private void OnDeath(DeathPacket d)
        {
            dead = new DeathInfo
            {
                Killer = string.IsNullOrEmpty(d.Killer) ? "an unknown enemy" : d.Killer, Name = me != null ? me.Name : "", Level = Stat(StatsType.Level),
                Class = me != null ? me.Info : null, Picture = me != null ? world.PictureOf(me) : null, Fame = Stat(StatsType.Fame), Started = Time.time, When = DateTime.Now,
                Shots = SessionStats.ShotsFired, Hits = SessionStats.Hits, Potions = SessionStats.PotionsDrunk
            };
            int accountLevel;
            if (me != null && me.Stats.TryGetValue(StatsType.AccountLevel, out accountLevel)) dead.AccountLevel = accountLevel;
            int alxpNow;
            if (d.AlxpAfter >= 0 && d.AlxpBefore >= 0 && d.AlxpBefore <= d.AlxpAfter)
            {
                dead.AlxpBefore = d.AlxpBefore; dead.AlxpAfter = d.AlxpAfter;
            }
            else if (me != null && me.Stats.TryGetValue(StatsType.AccountXp, out alxpNow))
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
        }

        private void OnText(TextPacket tx)
        {
            LeaveRefused(tx.Name, tx.Stars, tx.Text);
            FrameLog.Site("packets:text:leave");
            if (tx.ObjectId > 0 && sidebar.IsIgnored(tx.ObjectId)) return;
            if (ChatFromStranger(tx) && (tx.Stars < Options.ChatStars || !Options.Bool("chatAll", true))) return;
            if (tx.ObjectId != myObjectId && !string.IsNullOrEmpty(tx.Name) && "*#@!".IndexOf(tx.Name[0]) < 0 && !string.IsNullOrEmpty(tx.Recipient))
            {
                if (tx.Recipient == "*Guild*" ? !Options.Bool("chatGuild", true) : tx.Recipient != "*Party*" && tx.Recipient != "*All*" && !Options.Bool("chatWhisper", true)) return;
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
        }

        private void OnNewTick(NewTickPacket t)
        {
            tickCount++;
            PosLog.Tick(t);
            lastRttMs = t.ServerLastRttMs;
            mapLoad.Tick();
            foreach (var s in t.Statuses)
            {
                var o = world.Find(s.Id);
                if (o == null) continue;
                TakeStatus(o, s);
                if (o != me) o.OnTick(new Vector2(s.Position.X, s.Position.Y), t.TickTime, t.TickId, lastTickId, prevFrameMs);
            }
            lastTickId = t.TickId;
            tickSeconds = t.TickTime / 1000f;
            WorldObject.LastTickId = lastTickId;
            combat.DamageShown = 0;
            StepSink(t.TickTime);
            SendMove(t.TickId);
        }

        private void SendMove(int tickId)
        {
            int now = NowMs, at = lastFrameMs < 0 ? now : lastFrameMs;
            if (at < lastRecordMs) at = lastRecordMs;
            lastRecordMs = at;
            var recs = moveRecords.Records;
            var walked = MoveArray(recs.Count + 1);
            for (int i = 0; i < recs.Count; i++) walked[i] = new TimedPosition { Time = recs[i].Time, Position = new Position(recs[i].X, recs[i].Y) };
            walked[recs.Count] = new TimedPosition { Time = at, Position = new Position(myPos.x, myPos.y) };
            moveRecords.Clear(now);
            move.TickId = tickId; move.Time = now; move.Position = new Position(myPos.x, myPos.y); move.Records = walked;
            con.Send(move);
            var under = world.GroundAt(myPos.x, myPos.y);
            walkGround.Moved(under != null ? under.Speed : 1f);
        }

        private void TakeStatus(WorldObject o, ObjectStats s)
        {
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
                ShowLevelUp(o, levelAfter, statsBefore);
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
        }

        private void ShowLevelUp(WorldObject o, int levelAfter, int[] statsBefore)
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

        private void OnUpdate(UpdatePacket u)
        {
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
        }

        private void OnMapInfo(MapInfoPacket m)
        {
            switchUntil = -1f;
            EnteredAfterSwap();
            mapName = m.Name; Debug.Log("MapInfo name: \"" + mapName + "\"");
            KeepRealmSheets();
            data.SetWinter(m.Winter);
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
            sidebar.ForgetPluginPanels();
            world.BeginMap(m.Width, m.Height);
            walkGround.Reset();
            dash = null; dashAt = -1f; dashTrailAt = -1f;
            combat.BeginConnection(m.Seed);
            world.SetWeather(m.Weather, m.Background);
            world.PlayerOnTopOff = WorldView.PlayerOnTopSafeMap(m.Name);
            cam.backgroundColor = Weather.ClearColor(m.Background);
            deathTrackHeld = false;
            AudioManager.PlayWorldMusic(m.Music, m.Name);
            foreach (var xml in m.ClientXml) { try { data.AddXml(xml); } catch (Exception) { } }
            foreach (var xml in m.ExtraXml) { try { data.AddXml(xml); } catch (Exception) { } }
            LoadTimes.Mark("MapInfo handled (" + m.ClientXml.Length + " + " + m.ExtraXml.Length + " XML)");
            AnswerMapInfo(m, () =>
            {
                if (pendingCreateType >= 0) { con.Send(new CreatePacket { ObjectType = (ushort)pendingCreateType, SkinType = (ushort)ChosenSkin(pendingCreateType), Upgrades = createUpgrades, Seasonal = createSeasonal && SeasonRuns }); pendingCreateType = -1; }
                else con.Send(new LoadPacket { CharacterId = pendingCharId });
            });
            status = "Loading " + m.Name + "...";
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
