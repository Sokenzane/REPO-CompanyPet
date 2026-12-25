using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CompanyPet
{
    /// <summary>
    /// The optional Bouncy Castle mod, version 1.0.1 or later, reached by name: neither mod needs the other.
    /// Its own Hit makes the hole, so its hiss, its grace time and its patches all apply.
    /// </summary>
    internal static class Castle
    {
        static bool looked, broken;
        static IList all;
        static MethodInfo available, hit;
        static FieldInfo pressure, state, patches, budget;

        internal static bool Here
        {
            get
            {
                if (!looked) Look();
                return all != null && !broken;
            }
        }

        static void Look()
        {
            looked = true;
            var item = AccessTools.TypeByName("BouncyCastle.CastleItem");
            if (item == null) return;
            try
            {
                available = AccessTools.PropertyGetter(item, "Available");
                hit = AccessTools.Method(item, "Hit", new[] { typeof(bool), typeof(int), typeof(bool) });
                pressure = AccessTools.Field(item, "Pressure");
                state = AccessTools.Field(pressure.FieldType, "State");
                patches = AccessTools.Field(pressure.FieldType, "Patches");
                budget = AccessTools.Field(item.Assembly.GetType("BouncyCastle.ModConfig"), "Patches");
                if (available == null || hit == null || state == null || patches == null || budget == null) throw new MissingMemberException("CastleItem");
                all = (IList)AccessTools.Field(item, "All").GetValue(null);
                Plugin.Log.LogInfo("Bouncy Castle found: a badly fed dog may bite it.");
            }
            catch (Exception e) { Fail(e); }
        }

        static void Fail(Exception e)
        {
            broken = true;
            Plugin.Log.LogWarning("This version of Bouncy Castle is not supported, the dog leaves it alone: " + e.Message);
        }

        /// <summary>A sound castle that lies about, with a patch left for the hole: the dog never destroys one.</summary>
        internal static bool Tempting(Component castle)
        {
            if (!castle || !Here) return false;
            try
            {
                var p = pressure.GetValue(castle);
                if (!(bool)available.Invoke(castle, null) || Convert.ToInt32(state.GetValue(p)) != 0 ||
                    (int)patches.GetValue(p) >= ((BepInEx.Configuration.ConfigEntry<int>)budget.GetValue(null)).Value) return false;
                var body = castle.GetComponent<PhysGrabObject>();
                return body && body.rb && body.playerGrabbing.Count == 0 && !(body.impactDetector && body.impactDetector.inCart) && !Placement.InTruck(castle.transform.position);
            }
            catch (Exception e) { Fail(e); return false; }
        }

        /// <summary>The nearest one that passes the test.</summary>
        internal static Component Near(Vector3 from, float range, Func<Component, bool> fits)
        {
            Component best = null;
            if (!Here) return null;
            foreach (var o in all)
            {
                if (!(o is Component c) || !c) continue;
                float d = Vector3.Distance(c.transform.position, from);
                if (d >= range || !Tempting(c) || !fits(c)) continue;
                best = c;
                range = d;
            }
            return best;
        }

        /// <summary>One hole. False when the castle was protected.</summary>
        internal static bool Pierce(Component castle)
        {
            if (!Tempting(castle)) return false;
            try
            {
                hit.Invoke(castle, new object[] { false, 0, false });
                return Convert.ToInt32(state.GetValue(pressure.GetValue(castle))) != 0;
            }
            catch (Exception e) { Fail(e); return false; }
        }
    }
}
