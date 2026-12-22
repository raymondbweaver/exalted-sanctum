using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    public class CursedLibrary : World
    {
        private readonly int mapSeed;

        public CursedLibrary() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal CursedLibrary(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Cursed Library";
            SetMusic("Evert Evert Evert");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal CursedLibraryMapGenerator.Summary Layout { get; private set; }

        private sealed class Plate
        {
            public Entity Switch, Trigger, Revealer;
            public bool Pressed;
            public long PressedAt;
        }

        private readonly List<Plate> plates = new List<Plate>();
        private Entity secretWall, corruptEye, eye, tome, cowardice;
        internal bool AvalonDead { get; private set; }
        internal bool Opened { get; private set; }
        internal bool PhantomDead { get; private set; }
        internal int Pressed { get { return plates.FindAll(p => p.Pressed).Count; } }
        internal int Plates { get { return plates.Count; } }
        internal int Revealers { get { return plates.FindAll(p => p.Revealer != null && p.Revealer.Owner == this).Count; } }
        internal bool SecretShut { get { return secretWall != null && secretWall.Owner == this; } }
        internal string EyeState { get { return eyeState.ToString(); } }

        protected override void Init()
        {
            CursedLibraryMapGenerator.Summary summary;
            var map = CursedLibraryMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));

            foreach (var e in Enemies.Values)
            {
                if (e.ObjectDesc == null || e.ObjectDesc.ObjectId != CursedLibraryMapGenerator.Switch) continue;
                var trigger = Add("Library Corruption Trigger", e.X, e.Y);
                trigger.SetPresentationStyle("SetAlt1", default(RealmTime));
                plates.Add(new Plate { Switch = e, Trigger = trigger });
            }
            secretWall = Add(CursedLibraryMapGenerator.SecretWall, summary.SecretX + 0.5f, summary.SecretY + 0.5f);
            corruptEye = Add("Library RealmEye Corrupt", summary.EyeX + 0.5f, summary.EyeY + 0.5f);
            foreach (var s in StaticObjects.Values)
                if ((s as Portal)?.Descriptor.ObjectId == "Portal of Cowardice") cowardice = s;
        }

        private Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new CursedLibrary());
        }

        public override void Tick(RealmTime time)
        {
            StepPlates(time);
            base.Tick(time);
            if (tomeMs >= 0) StepTome(time);
        }

        private void StepPlates(RealmTime time)
        {
            if (Players == null || plates.Count == 0) return;
            long t = time.tickTimes % 1200;
            string loop = t < 200 ? "SetAlt2" : t < 600 ? "SetAlt4" : t < 800 ? "SetAlt2" : "SetAlt3";
            foreach (Plate p in plates)
            {
                if (p.Pressed) StepPress(p, time);
                if (p.Pressed || p.Switch.Owner != this) continue;
                p.Switch.SetPresentationStyle(loop, time);
                foreach (var pl in Players.Values)
                    if (!pl.HasConditionEffect(ConditionEffects.Invisible) && pl.Dist(p.Switch) <= 1.0)
                    {
                        Press(p, time);
                        break;
                    }
            }
        }

        private void Press(Plate p, RealmTime time)
        {
            p.Pressed = true;
            p.PressedAt = time.tickTimes;
            BroadcastPacket(new PlaySoundPacket { OwnerId = p.Switch.Id, SoundId = 0 }, null);
            BroadcastPacket(new PlaySoundPacket { OwnerId = p.Switch.Id, SoundId = 1 }, null);
            if (p.Revealer != null && p.Revealer.Owner == this) LeaveWorld(p.Revealer);
            TryOpen();
        }

        private void StepPress(Plate p, RealmTime time)
        {
            long since = time.tickTimes - p.PressedAt;
            if (since >= 1600) p.Switch.SetPresentationStyle("SetAlt1", time);
            else if (since >= 200) p.Switch.SetPresentationStyle("SetAlt5", time);
            if (since >= 400 && p.Trigger.Owner == this) LeaveWorld(p.Trigger);
        }

        internal void AvalonDied()
        {
            if (AvalonDead) return;
            AvalonDead = true;
            Add("Realm Portal", Layout.BossX + 0.5f, Layout.BossY + 0.5f);
            foreach (Plate p in plates)
            {
                if (p.Pressed) continue;
                p.Revealer = Add("Library Switch Revealer", p.Switch.X, p.Switch.Y);
                SeenEverywhere.Add(p.Revealer);
            }
            TryOpen();
        }

        private void TryOpen()
        {
            if (Opened || !AvalonDead || plates.Exists(p => !p.Pressed)) return;
            Opened = true;
            Timers.Add(new WorldTimer(1000, (w, t) =>
                Say(corruptEye, "Heroes... I implore you, make your way back to the entrance. The root of this curse has me captive...", true)));
            Timers.Add(new WorldTimer(9700, (w, t) =>
            {
                Add("Library Corruption Phantom", Layout.EyeX + 0.5f, Layout.EyeY + 0.5f);
                if (secretWall != null && secretWall.Owner == this) LeaveWorld(secretWall);
            }));
        }

        internal void Plead()
        {
            if (corruptEye != null && corruptEye.Owner == this) Say(corruptEye, "Please, put an end to this blight...", false);
        }

        internal void PhantomDied(float x, float y)
        {
            if (PhantomDead) return;
            PhantomDead = true;
            float ex = Layout.EyeX + 0.5f, ey = Layout.EyeY + 0.5f;
            BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = corruptEye.Id, PosA = new Position { X = 0.2f, Y = 10 }, Color = new ARGB(0)
            }, null);
            Timers.Add(new WorldTimer(1400, (w, t) =>
            {
                tome = Add("Library Tome of Knowledge", x, y);
                for (int i = 1; i <= 8; i++)
                {
                    string style = "SetAlt" + i;
                    Timers.Add(new WorldTimer(6900 + 200 * (i - 1), (w2, t2) => tome.SetPresentationStyle(style, t2)));
                }
                Timers.Add(new WorldTimer(8700, (w2, t2) => tome.SetPresentationStyle("SetAlt7", t2)));
                Timers.Add(new WorldTimer(8900, (w2, t2) => { tomeX = ex; tomeY = ey; tomeMs = 0; }));
            }));
            Timers.Add(new WorldTimer(1800, (w, t) =>
            {
                var circle = Add("Library Purification Circle", ex, ey);
                BroadcastPacket(new AOEPacket
                {
                    Position = new Position { X = ex, Y = ey }, Radius = 3, Damage = 0, OriginType = corruptEye.ObjectType
                }, null);
                Timers.Add(new WorldTimer(3200, (w2, t2) => { if (circle.Owner == this) LeaveWorld(circle); }));
            }));
            Timers.Add(new WorldTimer(2000, (w, t) => eye = Add("Library RealmEye", ex, ey)));
            Timers.Add(new WorldTimer(2200, (w, t) => { if (corruptEye.Owner == this) LeaveWorld(corruptEye); }));
            Timers.Add(new WorldTimer(2800, (w, t) =>
            {
                Say(eye, RealmEyeLore.Greeting, false);
                eyeState = Talk.Greeting;
                Timers.Add(new WorldTimer(RealmEyeLore.AskDelayMs, (w2, t2) => Ask()));
            }));
            Timers.Add(new WorldTimer(30000, (w, t) =>
            {
                if (cowardice != null && cowardice.Owner == this)
                {
                    float px = cowardice.X, py = cowardice.Y;
                    LeaveWorld(cowardice);
                    Add("Realm Portal", px, py);
                }
            }));
        }

        private float tomeX, tomeY;
        private int tomeMs = -1;
        internal const double TomeRadius = 2.5, TomeStep = 0.81, TomeInward = 0.72;

        private void StepTome(RealmTime time)
        {
            if (tome == null || tome.Owner != this) { tomeMs = -1; return; }
            double k = time.thisTickTimes / 200.0;
            double dx = tome.X - tomeX, dy = tome.Y - tomeY, r = Math.Sqrt(dx * dx + dy * dy), a = Math.Atan2(dy, dx);
            double dr = Math.Max(-TomeInward * k, Math.Min(TomeInward * k, r - TomeRadius));
            double along = Math.Sqrt(Math.Max(0, TomeStep * k * TomeStep * k - dr * dr));
            r -= dr;
            a += along / Math.Max(r, 0.5);
            tome.Move(tomeX + (float)(Math.Cos(a) * r), tomeY + (float)(Math.Sin(a) * r));
            tome.UpdateCount++;
            int phase = tomeMs % 1200;
            tome.SetPresentationStyle(phase < 400 ? "SetAlt6" : phase < 600 ? "SetAlt7" : phase < 1000 ? "SetAlt8" : "SetAlt7", time);
            tomeMs += time.thisTickTimes;
        }

        internal double TomeDistance
        {
            get
            {
                if (tome == null || tome.Owner != this || tomeMs < 0) return -1;
                return Math.Sqrt((tome.X - tomeX) * (tome.X - tomeX) + (tome.Y - tomeY) * (tome.Y - tomeY));
            }
        }

        private enum Talk { None, Greeting, Listening, Confirming, Telling, Done }

        private Talk eyeState = Talk.None;
        private RealmEyeLore.Topic topic;
        private int hintsSaid;
        internal string LastTopic { get { return topic == null ? null : topic.Name; } }

        private void Ask()
        {
            if (eye == null || eye.Owner != this) return;
            Say(eye, RealmEyeLore.Ask, false);
            eyeState = Talk.Listening;
            ScheduleHint();
        }

        private void ScheduleHint()
        {
            int said = hintsSaid;
            Timers.Add(new WorldTimer(RealmEyeLore.HintDelayMs, (w, t) =>
            {
                if (eyeState != Talk.Listening || hintsSaid != said || RealmEyeLore.Hints.Length == 0) return;
                Say(eye, RealmEyeLore.Hints[hintsSaid % RealmEyeLore.Hints.Length], false);
                hintsSaid++;
                ScheduleHint();
            }));
        }

        internal void Hear(Player player, string text)
        {
            if (eye == null || eye.Owner != this) return;
            if (eyeState == Talk.Confirming)
            {
                if (RealmEyeLore.Normalize(text) == RealmEyeLore.Yes) Tell(topic, 0, true);
                return;
            }
            if (eyeState != Talk.Listening) return;
            var found = RealmEyeLore.Find(text);
            if (found == null) return;
            topic = found;
            if (found.Confirm != null)
            {
                Say(eye, found.Confirm, false);
                eyeState = Talk.Confirming;
                return;
            }
            Tell(found, 0, false);
        }

        private void Tell(RealmEyeLore.Topic t, int i, bool confirmed)
        {
            eyeState = Talk.Telling;
            string[] lines = t.Lines;
            if (i < lines.Length)
            {
                Say(eye, lines[i], false);
                Timers.Add(new WorldTimer(RealmEyeLore.LineSpacingMs, (w, tt) => Tell(t, i + 1, confirmed)));
                return;
            }
            if (i == lines.Length && t.OneOf != null && t.OneOf.Length > 0)
            {
                Say(eye, t.OneOf[wServer.logic.Behavior.Random.Next(t.OneOf.Length)], false);
                Timers.Add(new WorldTimer(RealmEyeLore.LineSpacingMs, (w, tt) => Leave(t)));
                return;
            }
            Leave(t);
        }

        private void Leave(RealmEyeLore.Topic t)
        {
            eyeState = Talk.Done;
            if (!t.NoFarewell) Say(eye, RealmEyeLore.Farewell, false);
            float ex = eye.X, ey = eye.Y;
            var beam = Add("Library Sky Beam", ex, ey);
            for (int k = 0; k < 13; k++)
            {
                int size = 100 - 7 * (k + 1);
                Timers.Add(new WorldTimer(2430 + 200 * k, (w, tt) => { eye.Size = size; eye.UpdateCount++; }));
            }
            Timers.Add(new WorldTimer(4850, (w, tt) => Add("Realm Portal", ex, ey)));
            Timers.Add(new WorldTimer(5050, (w, tt) => BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.NovaNoAoe, TargetId = eye.Id, PosA = new Position { X = 1 }, Color = new ARGB(0xFFFFFFFF)
            }, null)));
            Timers.Add(new WorldTimer(5250, (w, tt) => { if (eye.Owner == this) LeaveWorld(eye); }));
            Timers.Add(new WorldTimer(5450, (w, tt) => { if (beam.Owner == this) LeaveWorld(beam); }));
        }

        private void Say(Entity speaker, string text, bool everyone)
        {
            if (speaker == null) return;
            var packet = new TextPacket
            {
                Name = "#" + (speaker.ObjectDesc.DisplayId ?? speaker.ObjectDesc.ObjectId),
                ObjectId = speaker.Id,
                Stars = -1,
                BubbleTime = 5,
                Recipient = "",
                Text = text,
                CleanText = ""
            };
            foreach (var p in Players.Values)
                if (everyone || p.Dist(speaker) < 20)
                    p.Client.SendPacket(packet);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
