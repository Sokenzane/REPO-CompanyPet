using UnityEngine;

namespace CompanyPet
{
    internal enum Bed { Cage, Kennel, Basket }

    /// <summary>
    /// Where a dog of some age sleeps, and its place at the back of the truck. Nobody has to walk there: the screen,
    /// the charger, the shelves and the way out are all nearer to the big door. In metres, front +Z.
    /// </summary>
    internal sealed class Nest
    {
        internal Bed Bed;
        /// <summary>Size of the model, half its width, half its depth, its height, and how high it stops things.</summary>
        internal float Scale = 1, W, D, H, Solid;
        /// <summary>Where the dog lies, the floor it steps out on, and the point players look at.</summary>
        internal Vector3 Lie, Step, Middle;
        /// <summary>How near to that point a look has to pass.</summary>
        internal float Aim = .34f;
        /// <summary>From the truck's marker: metres to the counter's side, metres to the back wall, and the turn away from the big door.</summary>
        internal float Side, Back, Turn;
        internal bool Door => Bed == Bed.Cage;

        static Nest Cage(float scale, float step) => new Nest
        {
            Bed = Bed.Cage, Scale = scale, W = .24f * scale, D = .3f * scale, H = .58f * scale, Solid = .58f * scale,
            Lie = new Vector3(0, .066f, -.01f) * scale, Step = new Vector3(0, 0, step), Middle = new Vector3(0, .32f * scale, 0),
            Side = .95f, Back = 5.83f - .4f * (scale - 1)
        };

        static readonly Nest cage = Cage(1, .72f), cageAdult = Cage(1.4f, 1), baby = Cage(.7f, .6f),
            kennel = new Nest
            {
                Bed = Bed.Kennel, W = .33f, D = .35f, H = .78f, Solid = .72f, Aim = .4f,
                Lie = new Vector3(0, .078f, .14f), Step = new Vector3(0, 0, .9f), Middle = new Vector3(0, .38f, .1f),
                Side = .9f, Back = 5.75f
            },
            basket = new Nest
            {
                Bed = Bed.Basket, W = .42f, D = .48f, H = .3f, Solid = .13f, Aim = .46f,
                Lie = new Vector3(0, .1f, 0), Step = new Vector3(0, 0, 1.05f), Middle = new Vector3(0, .32f, 0),
                Side = -.42f, Back = 5.53f
            };

        static Nest()
        {
            // The corner under the counter, turned to the room so that the crew sees the baby.
            baby.Side = 1.5f;
            baby.Back = 5.75f;
            baby.Turn = 40;
        }

        /// <summary>The shop always shows a cage: it has a door and a price.</summary>
        internal static Nest Of(Age age, bool shop) => shop ? age == Age.Adult ? cageAdult : cage
            : age == Age.Baby ? baby : age == Age.Adult ? basket : kennel;
    }
}
