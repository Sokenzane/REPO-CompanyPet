using UnityEngine;

namespace CompanyPet
{
    /// <summary>What everyone must agree on. The host owns it, the others receive it.</summary>
    internal sealed class PetState
    {
        /// <summary>One number per scene, 0 when nothing has been set up.</summary>
        public int Id;
        public bool Owned, Broken, Chip, Shown, HasCage, DoorOpen, InCage, Corner, Shop, Off;
        public int Food = 70, Mode_, Carrier, Health = 1, MaxHealth = 1, Fetched, Dug, Held, Price;
        /// <summary>Levels left to feed a dog that is switched off (0: no limit), and dogs lost to hunger, told in this place.</summary>
        public int Left, Starved;
        /// <summary>Levels that counted since the last birthday, and the player it belongs to for now (whistled or fed last, 0 nobody).</summary>
        public int Growth, Owner;
        public Age Age = Age.Young;
        /// <summary>It starts every level at a player's heels. The whistle changes that.</summary>
        public Order Order = Order.Follow;
        public string Name = "";
        public Vector3 Pos, Cage, Kit;
        /// <summary>KitYaw is negative when there is no kit.</summary>
        public float Yaw, CageYaw, KitYaw = -1;

        internal Mode Mode { get => (Mode)Mode_; set => Mode_ = (int)value; }
        internal Mood Mood => Rules.MoodOf(Percent);
        internal int Percent => Rules.Percent(Food, Age);
        internal int Full => Rules.Full(Age);
        internal Shape Shape => Shape.Of(Age);
        /// <summary>The cage of the shop and of the baby, the kennel of the young dog, the basket of the adult.</summary>
        internal Nest Nest => Nest.Of(Age, Shop);
        internal Quaternion CageTurn => Quaternion.Euler(0, CageYaw, 0);
        /// <summary>Where the dog lies at home, and the floor just in front.</summary>
        internal Vector3 Bed => Cage + CageTurn * Nest.Lie;
        internal Vector3 Doorstep => Cage + CageTurn * Nest.Step;
        internal Vector3 CageMiddle => Cage + CageTurn * Nest.Middle;
        /// <summary>The upgrade kit: it waits in the truck once the dog may grow, until a player uses it.</summary>
        internal bool HasKit => KitYaw >= 0;
        internal Vector3 KitMiddle => Kit + Vector3.up * .16f;
        internal bool NearKit => HasKit && Works && (Pos - Kit).sqrMagnitude < 25;
        internal bool Works => Owned && !Broken && !Off && Shown;
        /// <summary>Nothing left in its stomach: it crawls and will switch off after the level.</summary>
        internal bool Empty => Works && Food == 0;
    }

    /// <summary>The state as plain arrays: Unity's own serializer silently empties classes that are not the game's.</summary>
    internal static class Wire
    {
        internal const int Ints = 16, Floats = 12;

        internal static object[] Pack(PetState s)
        {
            int flags = 0, bit = 1;
            foreach (bool b in new[] { s.Owned, s.Broken, s.Chip, s.Shown, s.HasCage, s.DoorOpen, s.InCage, s.Corner, s.Shop, s.Off })
            {
                if (b) flags |= bit;
                bit <<= 1;
            }
            return new object[]
            {
                new[] { flags, s.Food, s.Mode_, s.Carrier, s.Health, s.MaxHealth, s.Fetched, s.Dug, s.Held, s.Price, s.Left, s.Starved, s.Growth, s.Owner, (int)s.Age, (int)s.Order },
                new[] { s.Pos.x, s.Pos.y, s.Pos.z, s.Yaw, s.Cage.x, s.Cage.y, s.Cage.z, s.CageYaw, s.Kit.x, s.Kit.y, s.Kit.z, s.KitYaw },
                s.Name ?? ""
            };
        }

        /// <summary>Null when it doesn't fit.</summary>
        internal static PetState Unpack(int id, int[] i, float[] f, string name)
        {
            if (i.Length != Ints || f.Length != Floats || i[2] < 0 || i[2] > (int)CompanyPet.Mode.Charge || i[14] < 0 || i[14] > (int)Age.Adult || i[15] < 0 || i[15] > (int)Order.Ship) return null;
            foreach (float x in f) if (float.IsNaN(x) || float.IsInfinity(x)) return null;
            bool Flag(int n) => (i[0] & (1 << n)) != 0;
            return new PetState
            {
                Id = id, Owned = Flag(0), Broken = Flag(1), Chip = Flag(2), Shown = Flag(3), HasCage = Flag(4), DoorOpen = Flag(5),
                InCage = Flag(6), Corner = Flag(7), Shop = Flag(8), Off = Flag(9),
                Food = Rules.Clamp(i[1], (Age)i[14]), Mode_ = i[2], Carrier = i[3], Health = i[4], MaxHealth = Mathf.Max(1, i[5]), Fetched = i[6], Dug = i[7],
                Held = i[8], Price = i[9], Left = i[10], Starved = i[11], Growth = i[12], Owner = i[13], Age = (Age)i[14], Order = (Order)i[15], Name = name.Length > 24 ? name.Substring(0, 24) : name,
                Pos = new Vector3(f[0], f[1], f[2]), Yaw = f[3], Cage = new Vector3(f[4], f[5], f[6]), CageYaw = f[7], Kit = new Vector3(f[8], f[9], f[10]), KitYaw = f[11]
            };
        }
    }

    /// <summary>The dog of the current run, kept in the game's own save next to the money and the level.</summary>
    internal static class Save
    {
        internal const string Owned = "companyPetOwned", Broken = "companyPetBroken", Chip = "companyPetChip", Food = "companyPetFood",
            Name = "companyPetName", Fetched = "companyPetFetched", Dug = "companyPetDug", Hunger = "companyPetHunger",
            Age = "companyPetAge", Growth = "companyPetGrowth", Out = "companyPetOut";

        internal static int Get(string key, int none = 0) =>
            StatsManager.instance && StatsManager.instance.runStats.TryGetValue(key, out int v) ? v : none;

        internal static void Set(string key, int value) { if (StatsManager.instance) StatsManager.instance.runStats[key] = value; }

        /// <summary>A dog of version 1.0 has no age in the save: it is a young one.</summary>
        internal static Age AgeNow => !ModConfig.Ages.Value ? CompanyPet.Age.Young : (Age)Mathf.Clamp(Get(Age, (int)CompanyPet.Age.Young), 0, (int)CompanyPet.Age.Adult);

        /// <summary>
        /// Host, first thing in a new place: did the last level count? Asked twice it answers once, because the shop
        /// fills its shelves before the dog is there.
        /// </summary>
        internal static void Grow()
        {
            if (Get(Out) == 0) return;
            Set(Out, 0);
            if (!ModConfig.Ages.Value || Get(Owned) != 1 || Get(Broken) == 1 || Get(Hunger) != 0) return;
            if (Rules.Percent(Get(Food), AgeNow) >= ModConfig.FedPercent.Value) Set(Growth, Get(Growth) + 1);
        }

        static readonly string[] names =
        {
            "Bolt", "Rusty", "Biscuit", "Sprocket", "Gizmo", "Tinker", "Fuse", "Widget", "Pixel", "Cog",
            "Rivet", "Clank", "Nugget", "Toaster", "Beep", "Scrappy", "Hubcap", "Waffle", "Magnet", "Turbo"
        };

        /// <summary>The save only holds whole numbers: a random name is its place in the list, a chosen one is kept in the host's settings.</summary>
        internal static string NameOf(int index)
        {
            string own = (ModConfig.PetName.Value ?? "").Trim();
            if (own.Length > 0) return own.Length > 16 ? own.Substring(0, 16) : own;
            return names[((index % names.Length) + names.Length) % names.Length];
        }
    }
}
