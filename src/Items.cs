using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Photon.Pun;
using REPOLib.Modules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CompanyPet
{
    /// <summary>
    /// The bag of kibble (a shop item) and the memory chip (falls from a broken dog). No asset bundle: both start as a
    /// copy of a vanilla grenade, which has the right physics, grabbing, toggle and networking, minus its behaviour and looks.
    /// </summary>
    internal static class Items
    {
        internal const string KibbleName = "Item Company Pet Kibble";
        static readonly Vector3 BagSize = new Vector3(.18f, .30f, .12f), ChipSize = new Vector3(.10f, .03f, .08f);
        static readonly string[] templates = { "Item Grenade Stun", "Item Grenade Explosive", "Item Grenade Shockwave", "Item Grenade Duct Taped" };
        internal static Item Kibble { get; private set; }
        static PrefabRef chip;
        static Transform holder;
        static float retryAt;

        // The game fills its item list here, on every peer; REPOLib adds the registered ones right after.
        [HarmonyPatch(typeof(StatsManager), "LoadItemsFromFolder")]
        static class Startup
        {
            [HarmonyPostfix] static void Postfix(StatsManager __instance) => Build(__instance);
        }

        internal static void Build(StatsManager stats)
        {
            if (Kibble && chip != null || !ModConfig.Enabled.Value || !stats || stats.itemDictionary == null || stats.itemDictionary.Count == 0 || Time.unscaledTime < retryAt) return;
            retryAt = Time.unscaledTime + 1;
            try
            {
                var items = stats.itemDictionary.Values.Where(i => i).ToArray();
                var template = templates.Select(n => items.FirstOrDefault(i => i.name == n)).FirstOrDefault(i => i);
                if (!template) template = items.FirstOrDefault(i => i.itemType == SemiFunc.itemType.grenade && i.prefab != null && i.prefab.IsValid());
                if (!template) { Plugin.Log.LogError($"No grenade among the game's {items.Length} items: no kibble."); return; }
                GameObject source = null;
                try { source = template.prefab.Prefab; } catch (Exception e) { Plugin.Log.LogWarning("PrefabRef load failed: " + e.Message); }
                if (!source) source = Resources.Load<GameObject>(template.prefab.ResourcePath);
                if (!source) { Plugin.Log.LogError("Could not load " + template.prefab.ResourcePath); return; }
                if (!holder)
                {
                    holder = new GameObject("CompanyPet.Prefabs") { hideFlags = HideFlags.HideAndDontSave }.transform;
                    holder.gameObject.SetActive(false);
                    Object.DontDestroyOnLoad(holder.gameObject);
                }
                if (!Kibble) MakeKibble(template, source);
                if (chip == null) MakeChip(source);
                Plugin.Log.LogInfo("Kibble and memory chip ready.");
            }
            catch (Exception e) { Plugin.Log.LogError("Could not build the items: " + e); }
        }

        static void MakeKibble(Item template, GameObject source)
        {
            var go = Object.Instantiate(source, holder);
            go.name = KibbleName;
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            {
                if (!c) continue;
                string n = c.GetType().Name;
                if (n.StartsWith("ItemGrenade") || n == "ParticleScriptExplosion" || n == "StunExplosion" || n == "HurtCollider" || n == "ItemBattery") Object.DestroyImmediate(c);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true)) { var e = p.emission; e.enabled = false; p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
            foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) if (!a.clip) a.playOnAwake = false;
            var view = go.GetComponent<PhotonView>();
            view.ObservedComponents?.RemoveAll(c => !c);
            Shape(go, BagSize, "Bag");
            go.AddComponent<KibbleItem>();

            var item = Object.Instantiate(template);
            item.name = KibbleName;
            item.itemName = Lang.T("Kibble", "Croquettes");
            item.itemNameLocalized = null;
            item.description = Lang.T("Nuts, bolts and gravy flavour. For robot dogs only.", "Goût écrous, boulons et sauce. Réservé aux chiens robots.");
            item.disabled = false;
            item.status = Item.Status.Finalized;
            item.itemType = SemiFunc.itemType.grenade;
            item.itemSecretShopType = SemiFunc.itemSecretShopType.none;
            item.maxAmount = 12;
            item.maxAmountInShop = Mathf.Max(ModConfig.KibbleMin.Value, ModConfig.KibbleMax.Value) + Rules.MoreBags(Age.Adult);
            item.maxPurchase = false;
            item.minPlayerCount = 1;
            item.physicalItem = true;
            // The shop asks for value * 4, rounded up to the next thousand.
            int low = Mathf.Min(ModConfig.KibbleMinK.Value, ModConfig.KibbleMaxK.Value), high = Mathf.Max(ModConfig.KibbleMinK.Value, ModConfig.KibbleMaxK.Value);
            item.value = ScriptableObject.CreateInstance<Value>();
            item.value.name = "Value - Kibble";
            item.value.valueMin = (low - 1) * 250 + 4;
            item.value.valueMax = high * 250 - 1;
            item.prefab = new PrefabRef();
            var attributes = go.GetComponent<ItemAttributes>();
            attributes.item = item;
            if (REPOLib.Modules.Items.RegisterItem(attributes) == null) throw new InvalidOperationException("REPOLib refused the kibble");
            Kibble = item;
        }

        /// <summary>One box collider and one of our models instead of the grenade's.</summary>
        static void Shape(GameObject go, Vector3 size, string model)
        {
            var solids = go.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger).ToList();
            var first = solids.First();
            var body = Model.Node("Collider", go.transform, Vector3.zero);
            body.gameObject.layer = first.gameObject.layer;
            body.tag = first.tag;
            var box = body.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            box.sharedMaterial = first.sharedMaterial;
            body.gameObject.AddComponent<PhysGrabObjectCollider>();
            foreach (var c in solids)
            {
                var grab = c.GetComponent<PhysGrabObjectCollider>();
                if (grab) Object.DestroyImmediate(grab);
                Object.DestroyImmediate(c);
            }
            Model.Build("props", Model.Node("Look", go.transform, new Vector3(0, -size.y / 2, 0)), model);
        }

        static void MakeChip(GameObject source)
        {
            var go = Object.Instantiate(source, holder);
            go.name = Plugin.Guid + ".Chip";
            foreach (var c in go.GetComponents<MonoBehaviour>().Reverse())
                if (c.GetType().Name.StartsWith("Item", StringComparison.Ordinal) || c is MapCustom) Object.DestroyImmediate(c);
            var solid = go.GetComponentsInChildren<Collider>(true).First(c => !c.isTrigger);
            int layer = solid.gameObject.layer;
            string tag = solid.tag;
            var surface = solid.sharedMaterial;
            while (go.transform.childCount > 0) Object.DestroyImmediate(go.transform.GetChild(0).gameObject);
            foreach (var c in go.GetComponents<Collider>()) Object.DestroyImmediate(c);
            go.GetComponent<PhotonView>().ObservedComponents?.RemoveAll(c => !c);
            go.transform.localScale = Vector3.one;
            var mass = ScriptableObject.CreateInstance<PhysAttribute>();
            mass.mass = .4f;
            mass.hideFlags = HideFlags.HideAndDontSave;
            var body = go.GetComponent<NotValuableObject>();
            body.physAttributePreset = mass;
            body.hasHealth = false;
            body.durabilityPreset = null;
            var impact = go.GetComponent<PhysGrabObjectImpactDetector>();
            impact.destroyDisable = true;
            impact.indestructibleBreakEffects = false;
            var hold = Model.Node("Collider", go.transform, Vector3.zero);
            hold.gameObject.layer = layer;
            hold.tag = tag;
            var box = hold.gameObject.AddComponent<BoxCollider>();
            box.size = ChipSize * 1.25f;
            box.sharedMaterial = surface;
            hold.gameObject.AddComponent<PhysGrabObjectCollider>();
            var look = Model.Node("Look", go.transform, new Vector3(0, -ChipSize.y * .625f, 0));
            look.localScale = Vector3.one * 1.25f;
            Model.Build("props", look, "Chip");
            var lamp = Model.Node("Lamp", go.transform, Vector3.up * .06f).gameObject.AddComponent<Light>();
            lamp.color = new Color(.3f, 1, .45f);
            lamp.range = 2.2f;
            lamp.intensity = 1.3f;
            lamp.shadows = LightShadows.None;
            go.AddComponent<ChipPart>();
            go.SetActive(true);
            chip = NetworkPrefabs.RegisterNetworkPrefab(go);
        }

        internal static GameObject SpawnChip(Vector3 at)
        {
            try { return chip == null ? null : NetworkPrefabs.SpawnNetworkPrefab(chip, at, Random.rotation); }
            catch (Exception e) { Plugin.Log.LogError(e); return null; }
        }

        internal static GameObject SpawnKibble(Vector3 at) =>
            !Kibble ? null : SemiFunc.IsMultiplayer() ? PhotonNetwork.InstantiateRoomObject(Kibble.prefab.ResourcePath, at, Quaternion.identity) : Object.Instantiate(Kibble.prefab.Prefab, at, Quaternion.identity);

        /// <summary>Kibble in every shop: the list is read from its end, so the last entries are always served first.</summary>
        [HarmonyPatch(typeof(ShopManager), "GetAllItemsFromStatsManager")]
        static class Stock
        {
            [HarmonyPostfix]
            static void Postfix(ShopManager __instance)
            {
                if (!Kibble || !ModConfig.Enabled.Value || SemiFunc.IsNotMasterClient()) return;
                Save.Grow();
                int a = ModConfig.KibbleMin.Value, b = ModConfig.KibbleMax.Value, more = Save.Get(Save.Owned) == 1 ? Rules.MoreBags(Save.AgeNow) : 0;
                int n = Random.Range(Mathf.Min(a, b), Mathf.Max(a, b) + 1) + more;
                __instance.potentialItems.RemoveAll(i => i && i.name == KibbleName);
                for (int k = 0; k < n; k++) __instance.potentialItems.Add(Kibble);
            }
        }
    }

    /// <summary>A bag of kibble: hold it near the dog and press the interact key.</summary>
    internal sealed class KibbleItem : MonoBehaviour
    {
        ItemToggle toggle;
        ItemAttributes attributes;
        PhysGrabObject body;
        bool eaten;

        void Awake()
        {
            toggle = GetComponent<ItemToggle>();
            attributes = GetComponent<ItemAttributes>();
            body = GetComponent<PhysGrabObject>();
        }

        /// <summary>The player holding the bag: a baby follows whoever fed it last.</summary>
        int Feeder => body && body.playerGrabbing.Count > 0 && body.playerGrabbing[0] && body.playerGrabbing[0].playerAvatar
            ? SemiFunc.IsMultiplayer() ? body.playerGrabbing[0].playerAvatar.photonView.Owner.ActorNumber : 1 : 0;

        void Update()
        {
            if (eaten || !toggle || !toggle.toggleState || !Manager.Host) return;
            var m = Manager.Instance;
            var note = m && Manager.InPlace && !Manager.InShop ? m.Meal(transform.position, ModConfig.KibbleFood.Value, Feeder) : Note.Missing;
            if (note != Note.Fed)
            {
                toggle.ToggleItem(false);
                if (m && !Manager.InShop) m.Answer(body, note);
                return;
            }
            eaten = true;
            if (attributes && !string.IsNullOrEmpty(attributes.instanceName) && StatsManager.instance && StatsManager.instance.item.ContainsKey(attributes.instanceName))
                StatsManager.instance.ItemRemove(attributes.instanceName);
            var impact = GetComponent<PhysGrabObjectImpactDetector>();
            if (impact) impact.DestroyObject(false, true);
            else if (SemiFunc.IsMultiplayer()) PhotonNetwork.Destroy(gameObject);
            else Destroy(gameObject);
        }
    }

    /// <summary>Marks the chip, so that the prompt can name it.</summary>
    internal sealed class ChipPart : MonoBehaviour { }
}
