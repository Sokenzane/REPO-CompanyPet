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
        public const string Version = "1.1.1";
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
        internal static ConfigEntry<bool> Enabled, Fear, YelpAttracts, FriendlyFire, StarveForGood, Ages, BiteMonsters, DevMenuEnabled;
        internal static ConfigEntry<int> AdoptK, RepairK, KibbleMinK, KibbleMaxK, KibbleMin, KibbleMax, LevelHunger, FetchHunger, KibbleFood, DigMax, BiteMax, BitePercent, Health, ToYoung, ToAdult, FedPercent, BiteRest, CastleBite;
        internal static ConfigEntry<float> Volume, MaxMass, FetchRange, BabyRange, BiteStun;
        internal static ConfigEntry<string> PetName, WhistleKey, DevMenuKey;

        public static void Bind(ConfigFile f)
        {
            ConfigEntry<int> I(string s, string n, int v, int min, int max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<int>(min, max)));
            ConfigEntry<float> F(string s, string n, float v, float min, float max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<float>(min, max)));

            Enabled = f.Bind("1. General", "Enabled", true, "Turn the dog on. Every player needs the mod; the host's settings count. Takes effect after a game restart.");
            Volume = F("1. General", "Volume", 1f, 0f, 2f, "Volume of the dog's sounds on this computer.");
            WhistleKey = f.Bind("1. General", "WhistleKey", "H", new ConfigDescription("Whistle. The dog follows at the start of each level. Each whistle gives the next order: work, go back to the truck, follow me.", new AcceptableValueList<string>(KeyChoices.Whistle)));
            PetName = f.Bind("1. General", "PetName", "", "Name of the next dog you adopt as host. Empty: a random one.");

            AdoptK = I("2. Shop", "AdoptPriceK", 10, 0, 100, "Price of a new dog, in thousands.");
            RepairK = I("2. Shop", "RepairPriceK", 4, 0, 100, "Price of a repair when the crew brought the memory chip back, in thousands.");
            KibbleMin = I("2. Shop", "KibbleBagsMin", 1, 1, 6, "Fewest bags of kibble in a shop. An adult dog gets one more.");
            KibbleMax = I("2. Shop", "KibbleBagsMax", 2, 1, 6, "Most bags of kibble in a shop. An adult dog gets one more.");
            KibbleMinK = I("2. Shop", "KibblePriceMinK", 2, 1, 20, "Lowest price of a bag, in thousands. Takes effect after a game restart.");
            KibbleMaxK = I("2. Shop", "KibblePriceMaxK", 5, 1, 20, "Highest price of a bag, in thousands. Takes effect after a game restart.");

            LevelHunger = I("3. Hunger", "PerLevel", 15, 0, 100, "Food a young dog burns at the start of each level (its bar holds 100). A baby burns a third less out of 60, an adult two thirds more out of 150.");
            FetchHunger = I("3. Hunger", "PerObject", 5, 0, 50, "Food a young dog burns for each object it brings back. A baby burns less, an adult a little more.");
            KibbleFood = I("3. Hunger", "PerBag", 40, 5, 100, "Food in one bag of kibble.");
            StarveForGood = f.Bind("3. Hunger", "StarveForGood", true, "A dog that ends a level with no food switches off. On: after two levels like that it is gone and the crew needs a new one. Off: it waits until someone feeds or repairs it.");

            FetchRange = F("4. Work", "Range", 45f, 5f, 200f, "How far a young dog walks for an object, in metres. An adult goes a third further.");
            BabyRange = F("4. Work", "BabyRange", 8f, 2f, 30f, "How far from its player a baby looks for objects, in metres.");
            MaxMass = F("4. Work", "MaxWeight", 1.6f, .3f, 5f, "Heaviest object a baby or a young dog can carry, in the game's mass unit. An adult carries two and a half times that.");
            DigMax = I("4. Work", "DigPerLevel", 2, 0, 10, "Objects a happy dog can dig up in one level.");
            BiteMax = I("4. Work", "BitesPerLevel", 2, 0, 10, "Objects a starving dog can bite in one level. It never bites if the goal would get out of reach.");
            BitePercent = I("4. Work", "BiteDamage", 30, 5, 50, "Share of an object's value lost to a bite, in percent.");

            CastleBite = I("4. Work", "CastleBite", 15, 0, 50, "Only with the Bouncy Castle mod. Chance, in percent, that a hungry dog goes for a castle lying nearby, checked every minute or two. Twice that when it starves. One hole per level at most. 0: never.");

            Fear = f.Bind("5. Danger", "Fear", true, "The dog reacts to monsters: a baby hides behind its player, a young dog growls then runs to the truck, an adult may bite.");
            BiteMonsters = f.Bind("5. Danger", "AdultBites", true, "An adult dog in good shape bites a monster once to stun it, then backs off. Never the biggest ones.");
            BiteStun = F("5. Danger", "BiteStun", 3f, .5f, 10f, "Seconds a bitten monster stays stunned.");
            BiteRest = I("5. Danger", "BiteEvery", 60, 5, 600, "Seconds before the dog dares to bite a monster again.");
            YelpAttracts = f.Bind("5. Danger", "YelpAttracts", true, "Monsters nearby can hear the frightened dog.");
            Health = I("5. Danger", "Health", 60, 1, 1000, "Health of a young dog. A baby has two thirds of it, an adult twice as much. It heals slowly by itself.");
            FriendlyFire = f.Bind("5. Danger", "FriendlyFire", false, "Players' weapons can hurt the dog.");

            Ages = f.Bind("7. Growth", "Ages", true, "A new dog is a baby. Once fed well for long enough it can grow up: a kit then waits in the truck and any player may use it. Off: every dog stays the one of version 1.0.");
            FedPercent = I("7. Growth", "WellFed", 40, 0, 100, "A level counts when the dog ends it with at least this share of its food bar, in percent.");
            ToYoung = I("7. Growth", "LevelsToYoung", 2, 1, 20, "Levels that count before a baby can become a young dog.");
            ToAdult = I("7. Growth", "LevelsToAdult", 3, 1, 20, "Levels that count before a young dog can become an adult.");

            DevMenuEnabled = f.Bind("6. Dev", "DevMenuEnabled", false, "Host test menu.");
            DevMenuKey = f.Bind("6. Dev", "DevMenuKey", "ScrollLock", KeyChoices.Describe("Opens the test menu (also reachable from the Sokenzane Dev Hub, F9)."));
        }
    }
}
