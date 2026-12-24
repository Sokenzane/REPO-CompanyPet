using System.Collections.Generic;
using HarmonyLib;

namespace CompanyPet
{
    /// <summary>The game's harmful zones, as they switch on. The dog has no body, so it checks them itself.</summary>
    internal static class Hurts
    {
        internal static readonly HashSet<HurtCollider> Live = new HashSet<HurtCollider>();

        [HarmonyPatch(typeof(HurtCollider), "OnEnable")]
        static class On
        {
            [HarmonyPostfix] static void Postfix(HurtCollider __instance) => Live.Add(__instance);
        }

        [HarmonyPatch(typeof(HurtCollider), "OnDisable")]
        static class Off
        {
            [HarmonyPostfix] static void Postfix(HurtCollider __instance) => Live.Remove(__instance);
        }
    }
}
