using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static CompanyPet.Lang;

namespace CompanyPet
{
    /// <summary>Host test menu.</summary>
    internal sealed partial class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance;
        internal bool IsOpen;
        int choice;
        string result = "";
        const int Count = 16;
        internal static readonly Color Accent = new Color(1, .72f, .2f);

        void Awake() => Instance = this;

        static string Label(int i) => i switch
        {
            0 => T("Give a new dog", "Donner un nouveau chien"),
            1 => T("Bring the dog here", "Faire venir le chien ici"),
            2 => T("Hunger", "Faim"),
            3 => T("Dig something up now", "Déterrer un objet maintenant"),
            4 => T("Bite an object now", "Mordre un objet maintenant"),
            5 => T("Frighten it", "Lui faire peur"),
            6 => T("Break it", "Le casser"),
            7 => T("Spawn a bag of kibble", "Faire apparaître des croquettes"),
            8 => T("Spawn an object it can carry", "Faire apparaître un objet à sa taille"),
            9 => T("Whistle (next order)", "Siffler (ordre suivant)"),
            10 => T("Starve it, one step (empty, off, lost)", "L'affamer d'un cran (vide, éteint, perdu)"),
            11 => T("Remove the dog from this run", "Retirer le chien de la partie"),
            12 => T("Age", "Âge"),
            13 => T("Bite the bouncy castle now", "Mordre le château gonflable maintenant"),
            14 => T("Ready to grow (upgrade kit)", "Prêt à grandir (caisse d'évolution)"),
            _ => T("Add $50K (shop)", "Ajouter 50K $ (magasin)")
        };

        static string AgeName(Age a) => a == Age.Baby ? T("baby", "bébé") : a == Age.Adult ? T("adult", "adulte") : T("young", "jeune");
        static string OrderName(Order o) => o == Order.Follow ? T("follow", "suivre") : o == Order.Ship ? T("to the truck", "au vaisseau") : T("work", "travailler");

        void Update()
        {
            if (!ModConfig.DevMenuEnabled.Value || !Manager.InPlace || !PlayerAvatar.instance) { IsOpen = false; return; }
            var kb = Keyboard.current;
            if (kb == null || !SemiFunc.NoTextInputsActive()) return;
            if (kb[KeyChoices.Parse(ModConfig.DevMenuKey.Value, Key.ScrollLock)].wasPressedThisFrame) IsOpen = !IsOpen;
            if (!IsOpen) return;
            if (kb.downArrowKey.wasPressedThisFrame) choice = (choice + 1) % Count;
            if (kb.upArrowKey.wasPressedThisFrame) choice = (choice + Count - 1) % Count;
            var m = Manager.Instance;
            if (!Manager.Host || !Manager.Playing || m.S.Id == 0) return;
            if (choice == 2 && m.S.Works)
            {
                if (kb.rightArrowKey.wasPressedThisFrame) m.Feed(20);
                if (kb.leftArrowKey.wasPressedThisFrame) m.Feed(-20);
            }
            if (choice == 12)
            {
                if (kb.rightArrowKey.wasPressedThisFrame) m.Turn(m.S.Age + 1);
                if (kb.leftArrowKey.wasPressedThisFrame) m.Turn(m.S.Age - 1);
            }
            if (!kb.enterKey.wasPressedThisFrame && !kb.numpadEnterKey.wasPressedThisFrame) return;
            DevPanel.Remember("Company Pet", Label(choice));
            result = Run(m) ? Label(choice) : T("Not possible right now", "Impossible pour le moment");
            Plugin.Log.LogInfo("[Dev] " + result);
        }

        bool Run(Manager m)
        {
            var cam = Camera.main ? Camera.main.transform : null;
            if (!cam) return false;
            var ahead = cam.position + cam.forward * 1.1f;
            bool ready = m.S.Works && m.S.Carrier == 0;
            switch (choice)
            {
                case 0: return m.Give();
                case 1: return ready && m.Summon(PlayerAvatar.instance.transform.position + Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * 1.4f);
                case 2: if (m.S.Works) m.Feed(m.S.Food >= m.S.Full ? -m.S.Full : 20); return m.S.Works;
                case 3: return ready && !Manager.InShop && m.GoDig();
                case 4: return ready && !Manager.InShop && m.GoBite();
                case 5: if (ready && !Manager.InShop) m.Frighten(); return ready && !Manager.InShop;
                case 6: if (ready && !Manager.InShop) m.Hurt(0, true); return !Manager.InShop && m.S.Broken;
                case 7: return Items.SpawnKibble(ahead);
                case 8:
                    if (Manager.InShop || !ValuableDirector.instance) return false;
                    var pool = m.S.Age == Age.Baby ? ValuableDirector.instance.tinyValuables : m.S.Age == Age.Adult ? ValuableDirector.instance.mediumValuables : ValuableDirector.instance.smallValuables;
                    if (pool == null || pool.Count == 0) return false;
                    var p = pool[Random.Range(0, pool.Count)];
                    return SemiFunc.IsMultiplayer() ? Photon.Pun.PhotonNetwork.InstantiateRoomObject(p.ResourcePath, ahead, Quaternion.identity) : Instantiate(p.Prefab, ahead, Quaternion.identity);
                case 9: if (m.S.Works) m.Request(Ask.Whistle); return m.S.Works;
                case 10: return !Manager.InShop && m.Starve();
                case 11: return m.Forget();
                case 12: return m.Turn(m.S.Age == Age.Adult ? Age.Baby : m.S.Age + 1);
                case 13: return ready && !Manager.InShop && Castle.Here && m.GoToy();
                case 14: return m.Ripen();
                default:
                    if (!Manager.InShop) return false;
                    SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + 50);
                    if (CurrencyUI.instance) CurrencyUI.instance.FetchCurrency();
                    return true;
            }
        }

        void OnGUI()
        {
            if (!IsOpen || !Manager.InPlace || !PlayerAvatar.instance || Event.current.type != EventType.Repaint) return;
            var m = Manager.Instance;
            var s = m.S;
            var rows = new DevPanel.Row[Count];
            for (int i = 0; i < Count; i++) rows[i] = i == 12 ? DevPanel.Row.Choice(Label(i), s.Owned ? AgeName(s.Age) : "-") : i == 2 ? DevPanel.Row.Choice(Label(i), s.Owned ? $"{s.Food}/{s.Full}" : "-") : Label(i);
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Company Pet", Accent, null, rows, choice, Manager.Host ? null : T("Host only.", "Hôte seulement."), result, Info(),
                T($"Up/Down: choose   Left/Right: change   Enter: run   {key}: close", $"Haut/Bas : choisir   Gauche/Droite : changer   Entrée : lancer   {key} : fermer"));
        }

        internal IEnumerable<string> Info()
        {
            if (!Manager.InPlace || !PlayerAvatar.instance || !Manager.Instance) return null;
            var m = Manager.Instance;
            var s = m.S;
            var info = new List<string>
            {
                s.Owned ? T($"{s.Name}: {(s.Off ? "switched off" : s.Mood.ToString())}, health {s.Health}/{s.MaxHealth}, chip {(s.Chip ? "safe" : "no")}", $"{s.Name} : {(s.Off ? "éteint" : s.Mood.ToString())}, santé {s.Health}/{s.MaxHealth}, puce {(s.Chip ? "à l'abri" : "non")}") : T("No dog in this run", "Pas de chien dans cette partie"),
                T($"Doing: {(Manager.Host ? m.Doing.ToString() : s.Mode.ToString())}   order {OrderName(s.Order)}, fetched {s.Fetched}, dug {s.Dug}, good levels {s.Growth}", $"Action : {(Manager.Host ? m.Doing.ToString() : s.Mode.ToString())}   ordre {OrderName(s.Order)}, rapportés {s.Fetched}, déterrés {s.Dug}, bons niveaux {s.Growth}")
            };
            if (Manager.Host && !Manager.InShop && ValuableDirector.instance)
            {
                var q = Manager.Quota();
                info.Add(T($"Loose ${q.loose}   still needed ${q.need}", $"Au sol {q.loose} $   encore nécessaire {q.need} $"));
            }
            return info;
        }
    }
}
