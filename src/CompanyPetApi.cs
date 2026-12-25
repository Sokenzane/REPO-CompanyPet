using System;
using UnityEngine;

namespace CompanyPet
{
    /// <summary>For other mods. Plain types only, so it can be used through reflection.</summary>
    public static class CompanyPetApi
    {
        static PetState State => Manager.Instance && Manager.InPlace ? Manager.Instance.S : null;

        public static bool IsEnabled => ModConfig.Enabled != null && ModConfig.Enabled.Value && Manager.Instance;
        /// <summary>A dog in working order is in this level or shop.</summary>
        public static bool HasPet => State != null && State.Works;
        /// <summary>The crew owns a dog, broken or not.</summary>
        public static bool IsOwned => State != null && State.Id != 0 && State.Owned;
        public static bool IsBroken => State != null && State.Owned && State.Broken;
        /// <summary>It ran out of food and switched off. A bag of kibble wakes it up.</summary>
        public static bool IsOff => State != null && State.Owned && State.Off;
        /// <summary>There is a dog here that kibble is good for, switched off or not.</summary>
        public static bool CanEat => HasPet || (IsOff && State.Shown);
        /// <summary>0 to 100, -1 without a dog.</summary>
        public static int Food => HasPet ? State.Percent : -1;
        /// <summary>0 starving, 1 hungry, 2 fine, 3 very happy, -1 without a dog.</summary>
        public static int Mood => HasPet ? (int)State.Mood : -1;
        /// <summary>0 baby, 1 young, 2 adult, -1 without a dog.</summary>
        public static int Age => IsOwned ? (int)State.Age : -1;
        /// <summary>Objects brought back and dug up in this level.</summary>
        public static int Fetched => State?.Fetched ?? 0;
        public static int Dug => State?.Dug ?? 0;
        /// <summary>Objects it bit in this level because nobody fed it (host only).</summary>
        public static int Bites => Manager.Instance ? Manager.Instance.Bites : 0;
        /// <summary>1 in the place where the crew learns that its dog starved for good, 0 everywhere else.</summary>
        public static int Starved => State?.Starved ?? 0;
        /// <summary>Objects brought back and dug up since the dog was adopted (host only).</summary>
        public static int FetchedTotal => Save.Get(Save.Fetched);
        public static int DugTotal => Save.Get(Save.Dug);
        public static string Name => IsOwned ? State.Name : "";
        /// <summary>Food in one bag of kibble.</summary>
        public static int BagFood => ModConfig.KibbleFood.Value;

        /// <summary>Host: feeds the dog when it is within 4 metres. False when it isn't, or when it is full.</summary>
        public static bool FeedAt(Vector3 position, int amount) => Manager.Instance && Manager.Instance.Meal(position, amount) == Note.Fed;

        /// <summary>Puts the kibble bag's model under a transform, its foot at the origin (18 x 30 x 12 cm).</summary>
        public static void BuildBag(Transform parent) => Model.Build("props", parent, "Bag");

        /// <summary>Puts the dog's model under a transform, its feet at the origin, front along +Z.</summary>
        public static void BuildDog(Transform parent) => Model.Build("pet", parent);
    }
}
