using System;
using System.Collections.Generic;
using System.Linq;
using db;
using log4net;
using ExaltedSanctum.Protocol;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class PetYard : World
    {
        public override bool IsPrivate { get { return true; } }
        private static readonly ILog log = LogManager.GetLogger(typeof(PetYard));
        public const string MAP = "wServer.realm.worlds.petyard.jm";
        private const string LevelMap = "wServer.realm.worlds.petyard{0}.jm";
        private const int CaretakerDX = -1, ConsoleDX = 3, StandDY = -3;
        private const int DivineCaretakerDX = 0, DivineConsoleDX = 4, DivineStandDY = -4;
        private int CaretakerX, CaretakerY, ConsoleX, ConsoleY;
        private const string ConsoleObject = "Pet Upgrader", TerminalObject = "Pet Upgrader Terminal";

        public int Type { get; private set; }
        public Entity Caretaker { get; private set; }
        public Entity WardrobeConsole { get; private set; }

        private readonly Client client;
        private readonly Dictionary<int, Pet> wandering = new Dictionary<int, Pet>();
        private readonly List<IntPoint> lawn = new List<IntPoint>();
        private readonly HashSet<IntPoint> lawnTiles = new HashSet<IntPoint>();

        public bool IsLawn(int x, int y) { return lawnTiles.Contains(new IntPoint(x, y)); }
        private readonly Random rand = new Random();
        private IntPoint? caretakerAt;

        public PetYard(bool isLimbo, Client client = null)
        {
            Id = PET_YARD_ID;
            Name = "Pet Yard";
            Background = 0;
            Difficulty = 0;
            IsLimbo = isLimbo;
            SetMusic("Quil_Willows");
            SetRemovalMS(60 * 1000);
            SightRadius = 25;
            this.client = client;
            Type = 1;
        }

        protected override void Init()
        {
            if (IsLimbo) return;
            YardRows rows = null;
            try
            {
                rows = client.InstanceData as YardRows ?? client.ReadNow(db => (YardRows)ReadInstance(db, client));
                client.InstanceData = null;
                Type = Math.Max(1, Math.Min(PetRules.MaxYardType, rows.Type));
            }
            catch (Exception ex) { log.Error("the Pet Yard could not read the account's yard", ex); }
            string level = string.Format(LevelMap, Type);
            LoadMap(typeof(RealmManager).Assembly.GetManifestResourceInfo(level) != null ? level : MAP, MapType.Json);
            FindLawn();
            if (rows == null) return;
            try
            {
                PlaceCaretaker();
                WardrobeConsole = Entity.Resolve(Manager, ConsoleObject);
                var at = Place(ConsoleX, ConsoleY);
                WardrobeConsole.Move(at.X + 0.5f, at.Y + 0.5f);
                EnterWorld(WardrobeConsole);
                var terminal = Entity.Resolve(Manager, TerminalObject);
                terminal.Move(at.X + 0.5f, at.Y + 0.5f);
                EnterWorld(terminal);
                foreach (var p in rows.Pets)
                    AddPet(p);
            }
            catch (Exception ex) { log.Error("the Pet Yard could not load the account's pets", ex); }
        }

        private void FindLawn()
        {
            ushort portal;
            Manager.GameData.IdToObjectType.TryGetValue("Portal to Nexus", out portal);
            var exit = StaticObjects.Values.FirstOrDefault(o => o.ObjectType == portal);
            var from = exit != null ? new IntPoint((int)exit.X, (int)exit.Y) : new IntPoint(Map.Width / 2, Map.Height / 2);
            bool divine = Type == PetRules.MaxYardType;
            CaretakerX = from.X + (divine ? DivineCaretakerDX : CaretakerDX); ConsoleX = from.X + (divine ? DivineConsoleDX : ConsoleDX);
            CaretakerY = ConsoleY = from.Y + (divine ? DivineStandDY : StandDY);
            var seen = new HashSet<IntPoint> { from };
            var open = new Queue<IntPoint>();
            open.Enqueue(from);
            while (open.Count > 0)
            {
                var p = open.Dequeue();
                if (Map[p.X, p.Y].Region == TileRegion.None && Map[p.X, p.Y].ObjType == 0) { lawn.Add(p); lawnTiles.Add(p); }
                foreach (var q in new[] { new IntPoint(p.X + 1, p.Y), new IntPoint(p.X - 1, p.Y), new IntPoint(p.X, p.Y + 1), new IntPoint(p.X, p.Y - 1) })
                {
                    if (q.X < 0 || q.Y < 0 || q.X >= Map.Width || q.Y >= Map.Height || Map[q.X, q.Y].TileId == 0xff || !IsPassable(q.X, q.Y)) continue;
                    if (seen.Add(q)) open.Enqueue(q);
                }
            }
        }

        private void PlaceCaretaker()
        {
            if (Caretaker != null) LeaveWorld(Caretaker);
            Caretaker = Entity.Resolve(Manager, "Yard Upgrader " + Math.Min(Type, PetRules.MaxYardType));
            if (caretakerAt == null) caretakerAt = Place(CaretakerX, CaretakerY);
            var spot = caretakerAt.Value;
            Caretaker.Move(spot.X + 0.5f, spot.Y + 0.5f);
            EnterWorld(Caretaker);
        }

        private IntPoint Place(int x, int y)
        {
            var spot = lawn.Where(p => Math.Abs(p.X - x) <= 2 && Math.Abs(p.Y - y) <= 2)
                .OrderBy(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y)).DefaultIfEmpty(new IntPoint(x, y)).First();
            lawn.Remove(spot);
            return spot;
        }

        public void Upgraded(int type)
        {
            Type = type;
        }

        public void SetTypeByAdmin(int type)
        {
            Type = type;
            PlaceCaretaker();
        }

        public void AddPet(PetRecord record)
        {
            if (wandering.ContainsKey(record.Id) || lawn.Count == 0) return;
            var spot = lawn[rand.Next(lawn.Count)];
            var pet = new Pet(Manager, record, null);
            pet.Move(spot.X + 0.5f, spot.Y + 0.5f);
            pet.SetHome(spot.X + 0.5f, spot.Y + 0.5f);
            EnterWorld(pet);
            wandering[record.Id] = pet;
        }

        public PetRecord TakePet(int petId)
        {
            Pet pet;
            if (!wandering.TryGetValue(petId, out pet)) return null;
            wandering.Remove(petId);
            LeaveWorld(pet);
            return pet.Record;
        }

        public IEnumerable<Pet> WanderingPets { get { return wandering.Values; } }

        public Pet Wandering(int petId)
        {
            Pet pet;
            return wandering.TryGetValue(petId, out pet) ? pet : null;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new PetYard(false, client));
        }

        private sealed class YardRows { public int Type; public List<PetRecord> Pets; }

        public override object ReadInstance(Database db, Client client)
        {
            int accId = client.Account.AccountId;
            return new YardRows { Type = db.GetPetYardType(accId), Pets = db.LoadPets(accId) };
        }
    }
}
// Last modified by raymond at 7:34 PM EST December 15th, 2026
