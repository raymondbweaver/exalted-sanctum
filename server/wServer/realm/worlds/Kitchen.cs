﻿using System.Linq;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class Kitchen : World
    {
        internal const float ChestX = 12.0f, ChestY = 84.0f;
        internal const int GreetMs = 3200;
        internal const string Greeting = "Guards! Bring in another prisoner!";

        private int greetMs = -1;

        public Kitchen()
        {
            Name = "Kitchen";
            Background = 0;
            Difficulty = 1;
            SetMusic("Undead Lair");
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap("wServer.realm.worlds.kitchen.jm", MapType.Json);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Kitchen());
        }

        public override int EnterWorld(Entity entity)
        {
            int id = base.EnterWorld(entity);
            var player = entity as Player;
            if (player != null)
            {
                ushort? chest = KitchenClassLoot.Pick(Manager, player, KitchenClassLoot.Chests, 3, 0);
                if (chest != null) KitchenClassLoot.Place(this, player, chest.Value, ChestX, ChestY, null);
                if (greetMs < 0) greetMs = GreetMs;
            }
            return id;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (greetMs <= 0 || (greetMs -= time.thisTickTimes) > 0) return;
            greetMs = 0;
            Enemy boss = Enemies.Values.FirstOrDefault(e => e.ObjectDesc.ObjectId == "Bonegrind the Butcher");
            if (boss == null) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + boss.ObjectDesc.ObjectId, ObjectId = boss.Id, Stars = -1, BubbleTime = 10, Recipient = "",
                Text = Greeting, CleanText = ""
            }, null);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
