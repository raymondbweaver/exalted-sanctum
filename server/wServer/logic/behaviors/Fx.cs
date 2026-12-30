using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal static class Fx
    {
        internal static Position Spot(double x, double y) { return new Position { X = (float) x, Y = (float) y }; }

        internal static void Throw(Entity thrower, Position to, float seconds, uint argb, Position? from = null)
        {
            Throw(thrower.Owner, thrower, to, seconds, argb, from);
        }

        internal static void Throw(World world, Entity thrower, Position to, float seconds, uint argb, Position? from = null)
        {
            Arc(world, thrower, EffectType.Throw, to, seconds, argb, from);
        }

        internal static int Lob(Entity thrower, Position to, int ms, float seconds, uint argb)
        {
            int id = PluginIds.IsObject(thrower.ObjectType) && thrower.Owner != null ? thrower.Owner.PluginEffects.Throw(Spot(thrower.X, thrower.Y), to, ms, argb) : 0;
            if (id == 0) Throw(thrower, to, seconds, argb);
            return id;
        }

        internal static void ThrowObject(Entity thrower, Position to, float seconds, uint objectType, Position? from = null)
        {
            ThrowObject(thrower.Owner, thrower, to, seconds, objectType, from);
        }

        internal static void ThrowObject(World world, Entity thrower, Position to, float seconds, uint objectType, Position? from = null)
        {
            Arc(world, thrower, EffectType.BeachBall, to, seconds, objectType, from);
        }

        private static void Arc(World world, Entity thrower, EffectType kind, Position to, float seconds, uint colour, Position? from)
        {
            world?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = kind, TargetId = thrower.Id, PosA = to, PosB = from ?? new Position { X = thrower.X, Y = thrower.Y },
                Color = new ARGB(colour), Duration = seconds
            }, null);
        }

        internal static void Blast(World world, Position at, float radius, int damage, Entity source, ushort origin,
            ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0, int colour = 0xFF0000, bool pierce = false, bool hurts = true, bool drawn = true)
        {
            if (world?.Players == null) return;
            if (drawn) world.BroadcastPacket(new AOEPacket
            {
                Position = at, Radius = radius, Damage = (ushort) damage, Effects = effect, EffectDuration = effectMs / 1000f,
                OriginType = origin, Color = colour, ArmorPierce = pierce
            }, null);
            world.FoesAOE(at, radius, p =>
            {
                if (hurts) p.Damage(damage, source as Character, pierce);
                if (effect != ConditionEffectIndex.Nothing && effectMs > 0)
                    (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
            });
        }

        internal static void Blast(Entity source, Position at, float radius, int damage,
            ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0, int colour = 0xFF0000, bool pierce = false, bool hurts = true)
        {
            Blast(source.Owner, at, radius, damage, source, source.ObjectType, effect, effectMs, colour, pierce, hurts);
        }

        internal static void Bomb(Entity thrower, Position to, int flightMs, uint arc, float radius, int damage,
            ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0, int colour = 0xFF0000, bool pierce = false,
            uint? picture = null)
        {
            var world = thrower.Owner;
            if (world == null) return;
            if (picture != null) ThrowObject(thrower, to, flightMs / 1000f, picture.Value);
            else Throw(thrower, to, flightMs / 1000f, arc);
            ushort origin = thrower.ObjectType;
            world.Timers.Add(new WorldTimer(flightMs, (w, t) => Blast(w, to, radius, damage, thrower, origin, effect, effectMs, colour, pierce)));
        }

        internal static void Flash(Entity on, double period, double cycles, uint argb)
        {
            on.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = on.Id, PosA = Spot(period, cycles), Color = new ARGB(argb)
            }, null);
        }

        internal static void Sound(Entity from, int id)
        {
            from.Owner?.BroadcastPacket(new PlaySoundPacket { OwnerId = from.Id, SoundId = (byte) id }, null);
        }

        internal static void Say(Entity speaker, string text, int bubble = 5, string name = null)
        {
            speaker.Owner?.BroadcastPacket(Line(speaker, text, bubble, name), null);
        }

        internal static TextPacket Line(Entity speaker, string text, int bubble = 5, string name = null)
        {
            return new TextPacket
            {
                Name = "#" + (name ?? speaker.ObjectDesc.DisplayId ?? speaker.ObjectDesc.ObjectId), ObjectId = speaker.Id, Stars = -1,
                BubbleTime = (byte) bubble, Recipient = "", Text = text, CleanText = ""
            };
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
