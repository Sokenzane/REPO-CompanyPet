using System;

namespace CompanyPet
{
    internal enum Mood { Starving = 0, Hungry = 1, Fine = 2, Happy = 3 }

    /// <summary>The numbers behind the dog. No Unity in here, so tests can run them.</summary>
    internal static class Rules
    {
        internal const int Full = 100, HappyFrom = 80, FineFrom = 40, HungryFrom = 15;

        internal static Mood MoodOf(int food) => food >= HappyFrom ? Mood.Happy : food >= FineFrom ? Mood.Fine : food >= HungryFrom ? Mood.Hungry : Mood.Starving;

        internal static int Clamp(int food) => Math.Max(0, Math.Min(Full, food));

        /// <summary>Metres per second at work.</summary>
        internal static float Speed(Mood m) => m == Mood.Happy ? 2.7f : m == Mood.Fine ? 2.2f : 1.15f;

        /// <summary>The same, down to a crawl on an empty stomach.</summary>
        internal static float Speed(int food) => food <= 0 ? .8f : Speed(MoodOf(food));

        /// <summary>Does it get up for this object? roll is 0-99.</summary>
        internal static bool Willing(Mood m, int roll) => m >= Mood.Fine || (m == Mood.Hungry && roll < 45);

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
        internal static int Woken(int bag) => Clamp(Math.Min(bag, 25));

        /// <summary>What the pet corner asks for: 0 nothing, otherwise thousands of dollars.</summary>
        internal static int Price(bool owned, bool broken, bool chip, int adopt, int repair) =>
            !owned ? adopt : !broken ? 0 : chip ? repair : adopt;
    }
}
