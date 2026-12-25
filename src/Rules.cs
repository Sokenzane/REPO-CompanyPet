using System;

namespace CompanyPet
{
    internal enum Mood { Starving = 0, Hungry = 1, Fine = 2, Happy = 3 }
    internal enum Age { Baby, Young, Adult }
    /// <summary>What the whistle asks for, in the order it goes round.</summary>
    internal enum Order { Follow, Work, Ship }

    /// <summary>How an age is built, next to the model as it was drawn (the young dog).</summary>
    internal struct Shape
    {
        public float Size, Legs, Head, Ears, Tail;

        internal static Shape Of(Age age) => age == Age.Baby ? new Shape { Size = .6f, Legs = .8f, Head = 1.34f, Ears = 1.2f, Tail = .8f }
            : age == Age.Adult ? new Shape { Size = 1.42f, Legs = 1.13f, Head = .9f, Ears = .92f, Tail = 1 }
            : new Shape { Size = 1, Legs = 1, Head = 1, Ears = 1, Tail = 1 };
    }

    /// <summary>The numbers behind the dog. No Unity in here, so tests can run them.</summary>
    internal static class Rules
    {
        internal const int HappyFrom = 80, FineFrom = 40, HungryFrom = 15;

        /// <summary>The bar of each age, in units of food. A bag of kibble holds as much whoever eats it.</summary>
        internal static int Full(Age age) => age == Age.Baby ? 60 : age == Age.Adult ? 150 : 100;

        /// <summary>0 to 100. Not 0 as long as a crumb is left.</summary>
        internal static int Percent(int food, Age age) => food <= 0 ? 0 : Math.Max(1, Math.Min(100, food * 100 / Full(age)));

        /// <summary>The settings are those of a young dog. These are the shares of the two other ages, in percent.</summary>
        static int Share(int value, int percent) => (value * percent + 50) / 100;
        internal static int PerLevel(Age age, int young) => age == Age.Baby ? Share(young, 67) : age == Age.Adult ? Share(young, 167) : young;
        internal static int PerObject(Age age, int young) => age == Age.Baby ? Share(young, 60) : age == Age.Adult ? Share(young, 120) : young;
        internal static int Health(Age age, int young) => Math.Max(1, age == Age.Baby ? Share(young, 67) : age == Age.Adult ? Share(young, 200) : young);
        internal static float Range(Age age, float young, float baby) => age == Age.Baby ? baby : age == Age.Adult ? young * 4 / 3 : young;
        internal static float Mass(Age age, float young) => age == Age.Adult ? young * 2.5f : young;
        /// <summary>Bags in the shop: an adult finds one more.</summary>
        internal static int MoreBags(Age age) => age == Age.Adult ? 1 : 0;
        internal static float Pace(Age age) => age == Age.Baby ? .9f : age == Age.Adult ? 1.12f : 1;

        /// <summary>Levels that count, before the next age. 0 when there is none.</summary>
        internal static int Needs(Age age, int toYoung, int toAdult) => age == Age.Baby ? Math.Max(1, toYoung) : age == Age.Young ? Math.Max(1, toAdult) : 0;
        internal static bool Ripe(Age age, int growth, int toYoung, int toAdult) => age != Age.Adult && growth >= Needs(age, toYoung, toAdult);
        /// <summary>The same share of a bigger bar.</summary>
        internal static int Refill(int food, Age from, Age to) => food <= 0 ? 0 : Math.Max(1, (food * Full(to) + Full(from) / 2) / Full(from));

        internal static Order Next(Order o) => o == Order.Follow ? Order.Work : o == Order.Work ? Order.Ship : Order.Follow;

        /// <summary>What a dog does about a monster it sees. bite: the monster can be bitten and the dog is ready to.</summary>
        internal enum Nerve { Cower, Growl, Flee, Charge }
        internal static Nerve Meet(Age age, Mood mood, float distance, bool bite)
        {
            if (age == Age.Baby) return Nerve.Cower;
            if (mood == Mood.Starving) return Nerve.Flee;
            if (age == Age.Adult && bite && mood >= Mood.Fine) return Nerve.Charge;
            return distance < 4.5f ? Nerve.Flee : Nerve.Growl;
        }

        /// <summary>From a percentage of the bar.</summary>
        internal static Mood MoodOf(int food) => food >= HappyFrom ? Mood.Happy : food >= FineFrom ? Mood.Fine : food >= HungryFrom ? Mood.Hungry : Mood.Starving;

        internal static int Clamp(int food, Age age) => Math.Max(0, Math.Min(Full(age), food));

        /// <summary>Metres per second at work.</summary>
        internal static float Speed(Mood m) => m == Mood.Happy ? 2.7f : m == Mood.Fine ? 2.2f : 1.15f;

        /// <summary>The same, down to a crawl on an empty stomach.</summary>
        internal static float Speed(int food) => food <= 0 ? .8f : Speed(MoodOf(food));

        /// <summary>Does it get up for this object? roll is 0-99.</summary>
        internal static bool Willing(Mood m, int roll) => m >= Mood.Fine || (m == Mood.Hungry && roll < 45);

        /// <summary>Does a badly fed dog go for the bouncy castle? roll is 0-99, chance the setting. Twice as likely when it starves.</summary>
        internal static bool Chews(Mood m, int chance, int roll) => m <= Mood.Hungry && roll < (m == Mood.Starving ? chance * 2 : chance);

        /// <summary>
        /// The dollars a bite takes, or 0 when it must not bite: the crew could no longer reach the goal,
        /// or the object would be left close to breaking.
        /// </summary>
        internal static int Bite(int value, int original, int percent, long loose, long needed, int margin)
        {
            if (value < 100 || original <= 0 || percent <= 0) return 0;
            int lost = (int)(value * (long)Math.Min(percent, 90) / 100);
            if (lost <= 0 || value - lost < original * .4) return 0;
            return loose - lost >= needed + needed * margin / 100 ? lost : 0;
        }

        /// <summary>What the crew still has to put in the extraction points this level.</summary>
        internal static long Needed(int total, int points, int completed, int activeGoal, int haul)
        {
            if (points <= 0) return long.MaxValue / 1000;
            int left = points - completed;
            if (left <= 0) return 0;
            int share = total / points;
            return (long)share * (left - 1) + Math.Max(0, (activeGoal > 0 ? activeGoal : share) - haul);
        }

        /// <summary>Damage, then what is left. A lethal hit takes everything.</summary>
        internal static int Hurt(int health, int damage, bool lethal) => lethal ? 0 : Math.Max(0, health - Math.Max(0, damage));

        /// <summary>
        /// Hunger over the levels, as one number in the save: 0 fine, 1 the last level ended on an empty stomach,
        /// 2 and up switched off, plus one for each level spent like that.
        /// </summary>
        internal const int Empty = 1, Off = 2, Lost = -1, LevelsOff = 2;

        /// <summary>What that number becomes in the next place. Lost: nobody came, the dog is gone.</summary>
        internal static int Starve(int hunger, bool level, bool forGood)
        {
            if (hunger < Empty) return 0;
            if (hunger == Empty) return Off + (level ? 1 : 0);
            if (forGood && hunger - Off >= LevelsOff) return Lost;
            return level ? Math.Min(hunger + 1, 1000) : hunger;
        }

        /// <summary>Levels in which a switched off dog can still be fed, this one included.</summary>
        internal static int Left(int hunger, bool level) => Math.Max(1, LevelsOff - (hunger - Off) + (level ? 1 : 0));

        /// <summary>Food after the bag that wakes it up: it stays hungry.</summary>
        internal static int Woken(int bag, Age age) => Math.Max(1, Math.Min(bag, Full(age) / 4));

        /// <summary>What the pet corner asks for: 0 nothing, otherwise thousands of dollars.</summary>
        internal static int Price(bool owned, bool broken, bool chip, int adopt, int repair) =>
            !owned ? adopt : !broken ? 0 : chip ? repair : adopt;
    }
}
