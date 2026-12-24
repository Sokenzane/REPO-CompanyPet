using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CompanyPet
{
    [BepInPlugin(Guid, "CompanyPet", Version)]
    [BepInDependency("REPOLib", BepInDependency.DependencyFlags.HardDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "Sokenzane.CompanyPet";
        public const string Version = "1.0.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);
            var go = new GameObject("CompanyPet.Runtime") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Manager>();
            go.AddComponent<DevMenu>();
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo("Company Pet " + Version + " loaded.");
        }
    }

    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled, Fear, YelpAttracts, FriendlyFire, StarveForGood, DevMenuEnabled;
        internal static ConfigEntry<int> AdoptK, RepairK, KibbleMinK, KibbleMaxK, KibbleMin, KibbleMax, LevelHunger, FetchHunger, KibbleFood, DigMax, BiteMax, BitePercent, Health;
        internal static ConfigEntry<float> Volume, MaxMass, FetchRange;
        internal static ConfigEntry<string> PetName, WhistleKey, DevMenuKey;

        public static void Bind(ConfigFile f)
        {
            ConfigEntry<int> I(string s, string n, int v, int min, int max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<int>(min, max)));
            ConfigEntry<float> F(string s, string n, float v, float min, float max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<float>(min, max)));

            Enabled = f.Bind("1. General", "Enabled", true, "Turn the dog on. Every player needs the mod; the host's settings count. Takes effect after a game restart.");
            Volume = F("1. General", "Volume", 1f, 0f, 2f, "Volume of the dog's sounds on this computer.");
            WhistleKey = f.Bind("1. General", "WhistleKey", "H", new ConfigDescription("Whistle: the dog goes back to the truck and waits. Whistle again to send it back to work.", new AcceptableValueList<string>(KeyChoices.Whistle)));
            PetName = f.Bind("1. General", "PetName", "", "Name of the next dog you adopt as host. Empty: a random one.");

            AdoptK = I("2. Shop", "AdoptPriceK", 10, 0, 100, "Price of a new dog, in thousands.");
            RepairK = I("2. Shop", "RepairPriceK", 4, 0, 100, "Price of a repair when the crew brought the memory chip back, in thousands.");
            KibbleMin = I("2. Shop", "KibbleBagsMin", 1, 1, 6, "Fewest bags of kibble in a shop.");
            KibbleMax = I("2. Shop", "KibbleBagsMax", 2, 1, 6, "Most bags of kibble in a shop.");
            KibbleMinK = I("2. Shop", "KibblePriceMinK", 2, 1, 20, "Lowest price of a bag, in thousands. Takes effect after a game restart.");
            KibbleMaxK = I("2. Shop", "KibblePriceMaxK", 5, 1, 20, "Highest price of a bag, in thousands. Takes effect after a game restart.");

            LevelHunger = I("3. Hunger", "PerLevel", 15, 0, 100, "Food the dog burns at the start of each level (full is 100).");
            FetchHunger = I("3. Hunger", "PerObject", 5, 0, 50, "Food the dog burns for each object it brings back.");
            KibbleFood = I("3. Hunger", "PerBag", 40, 5, 100, "Food in one bag of kibble.");
            StarveForGood = f.Bind("3. Hunger", "StarveForGood", true, "A dog that ends a level with no food switches off. On: after two levels like that it is gone and the crew needs a new one. Off: it waits until someone feeds or repairs it.");

            FetchRange = F("4. Work", "Range", 45f, 5f, 200f, "How far the dog walks for an object, in metres.");
            MaxMass = F("4. Work", "MaxWeight", 1.6f, .3f, 5f, "Heaviest object the dog can carry, in the game's mass unit.");
            DigMax = I("4. Work", "DigPerLevel", 2, 0, 10, "Objects a happy dog can dig up in one level.");
            BiteMax = I("4. Work", "BitesPerLevel", 2, 0, 10, "Objects a starving dog can bite in one level. It never bites if the goal would get out of reach.");
            BitePercent = I("4. Work", "BiteDamage", 30, 5, 50, "Share of an object's value lost to a bite, in percent.");

            Fear = f.Bind("5. Danger", "Fear", true, "The dog drops everything and runs to the truck when it sees a monster.");
            YelpAttracts = f.Bind("5. Danger", "YelpAttracts", true, "Monsters nearby can hear the frightened dog.");
            Health = I("5. Danger", "Health", 60, 1, 1000, "The dog's health. It heals slowly by itself.");
            FriendlyFire = f.Bind("5. Danger", "FriendlyFire", false, "Players' weapons can hurt the dog.");

            DevMenuEnabled = f.Bind("6. Dev", "DevMenuEnabled", false, "Host test menu.");
            DevMenuKey = f.Bind("6. Dev", "DevMenuKey", "ScrollLock", KeyChoices.Describe("Opens the test menu (also reachable from the Sokenzane Dev Hub, F9)."));
        }
    }
}
