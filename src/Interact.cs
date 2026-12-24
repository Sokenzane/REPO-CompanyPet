using UnityEngine;
using UnityEngine.InputSystem;

namespace CompanyPet
{
    /// <summary>Keys and texts on this player's screen.</summary>
    internal sealed partial class Manager
    {
        readonly Hud hud = new Hud();
        string prompt, about;
        bool warn, pressing, spent;
        float heldFor, ring, noteAt, whistleAt;
        Note note;
        const float HoldTime = .55f;

        internal void Say(Note n) { note = n; noteAt = Time.unscaledTime; }

        /// <summary>Host: tells the players holding this object why nothing happened.</summary>
        internal void Answer(PhysGrabObject body, Note n)
        {
            if (!body || n == Note.None) return;
            foreach (var g in body.playerGrabbing.ToArray())
                if (g && g.playerAvatar) TellOne(SemiFunc.IsMultiplayer() ? g.playerAvatar.photonView.Owner.ActorNumber : 1, Cue.Refuse, n);
        }

        void InputTick()
        {
            prompt = about = null;
            warn = false;
            ring = 0;
            var me = PlayerAvatar.instance;
            var cam = Camera.main ? Camera.main.transform : null;
            if (!me || me.isDisabled || me.deadSet || !cam || Hud.MenuOpen || !SemiFunc.NoTextInputsActive() || (DevMenu.Instance && DevMenu.Instance.IsOpen)) { pressing = false; return; }

            var keys = Keyboard.current;
            if (S.Works && keys != null && Time.time > whistleAt && keys[KeyChoices.Parse(ModConfig.WhistleKey.Value, Key.H)].wasPressedThisFrame)
            {
                whistleAt = Time.time + .8f;
                Request(Ask.Whistle);
            }

            string key = Hud.Interact, name = Hud.Plain(S.Name);
            bool down = SemiFunc.InputDown(InputKey.Interact), hold = SemiFunc.InputHold(InputKey.Interact);
            if (!hold) { spent = false; heldFor = 0; }

            if (S.Carrier == Local && S.Works)
            {
                bool cageAhead = S.HasCage && Vector3.Distance(cam.position, S.CageMiddle) < 3 && Vector3.Angle(cam.forward, S.CageMiddle - cam.position) < 28;
                prompt = cageAhead ? Lang.T($"Press {key} to put {name} in the cage", $"Appuie sur {key} pour mettre {name} dans la cage")
                    : Lang.T($"Press {key} to put {name} down", $"Appuie sur {key} pour poser {name}");
                if (down && !spent) { spent = true; Request(Ask.PutDown); }
                return;
            }

            var grab = me.physGrabber;
            var inHand = grab && grab.grabbed && grab.grabbedPhysGrabObject ? grab.grabbedPhysGrabObject : null;
            if (inHand)
            {
                if ((S.Works || S.Off && S.Shown) && !S.Shop && inHand.GetComponent<KibbleItem>())
                {
                    float d = Vector3.Distance(inHand.transform.position, S.Pos);
                    if (S.Food >= 95) prompt = Lang.T($"{name} is full", $"{name} n'a plus faim");
                    else if (S.Off && d <= 4) { prompt = Lang.T($"Press {key} to wake {name} up", $"Appuie sur {key} pour rallumer {name}"); about = OffLine(); warn = true; }
                    else if (d <= 4) { prompt = Lang.T($"Press {key} to feed {name}", $"Appuie sur {key} pour nourrir {name}"); about = MoodLine(); warn = S.Mood <= Mood.Hungry; }
                    else about = Lang.T($"Bring it closer to {name}", $"Approche-toi de {name} pour le nourrir");
                }
                else if (inHand.GetComponent<ChipPart>())
                {
                    prompt = Lang.T($"Memory chip of {name}", $"Puce mémoire de {name}");
                    about = S.Chip ? Lang.T("Safe in the truck: repair in the shop", "À l'abri dans le camion : réparation au magasin") : Lang.T("Bring it back to the truck", "Rapporte-la au camion");
                }
                return;
            }

            bool dog = S.Shown && view != null && S.Carrier == 0, box = S.HasCage;
            float toDog = dog ? Aim(cam, view.Middle, .3f) : 99, toCage = box ? Aim(cam, S.CageMiddle, .34f) : 99;
            if (S.InCage || S.Corner) toDog = 99;
            if (Mathf.Min(toDog, toCage) > 2.9f) return;
            bool cageFirst = toCage < toDog;

            if (cageFirst && S.Corner)
            {
                int money = SemiFunc.StatGetRunCurrency();
                bool repair = S.Owned && (S.Chip || S.Off);
                prompt = repair ? Lang.T($"Hold {key} to repair {name}, ${S.Price}K", $"Maintiens {key} pour réparer {name}, {S.Price}K $")
                    : S.Owned ? Lang.T($"Hold {key} to adopt a new dog, ${S.Price}K", $"Maintiens {key} pour adopter un nouveau chien, {S.Price}K $")
                    : Lang.T($"Hold {key} to adopt this robot dog, ${S.Price}K", $"Maintiens {key} pour adopter ce chien robot, {S.Price}K $");
                warn = money < S.Price;
                about = warn ? Lang.T($"${S.Price - money}K short", $"Il manque {S.Price - money}K $")
                    : S.Off ? OffLine()
                    : S.Owned && !S.Chip ? Lang.T($"{name}'s memory chip was lost", $"La puce de {name} a été perdue")
                    : Lang.T("It fetches small objects and lives in the truck", "Il rapporte les petits objets et vit dans le camion");
                if (Hold(hold, down, 1)) Request(Ask.Buy);
                return;
            }
            if (cageFirst)
            {
                bool home = S.InCage && S.Works;
                about = home ? MoodLine() : S.Works ? null : S.Owned && S.Broken ? BrokenLine(name) : S.Owned && S.Off ? OffLine() : null;
                warn = S.Owned && S.Off;
                if (home && S.DoorOpen)
                {
                    prompt = Lang.T($"{key} close the cage   hold {key} to carry {name}", $"{key} fermer la cage   maintenir {key} pour porter {name}");
                    TapOrHold(down, hold, Ask.Door, Ask.Carry);
                    return;
                }
                prompt = S.DoorOpen ? Lang.T($"Press {key} to close the cage", $"Appuie sur {key} pour fermer la cage") : Lang.T($"Press {key} to open the cage", $"Appuie sur {key} pour ouvrir la cage");
                if (down) Request(Ask.Door);
                return;
            }
            if (S.Broken)
            {
                prompt = BrokenLine(name);
                return;
            }
            if (S.Off)
            {
                prompt = Lang.T($"{name} has switched off", $"{name} s'est éteint");
                about = OffLine();
                warn = true;
                return;
            }
            prompt = Lang.T($"{key} pet {name}   hold {key} to carry", $"{key} caresser {name}   maintenir {key} pour le porter");
            about = MoodLine();
            warn = S.Mood <= Mood.Hungry;
            TapOrHold(down, hold, Ask.Pet, Ask.Carry);
        }

        void TapOrHold(bool down, bool hold, Ask tap, Ask held)
        {
            if (down) pressing = true;
            if (Hold(hold, down, HoldTime)) { pressing = false; Request(held); }
            else if (!hold && pressing) { pressing = false; Request(tap); }
        }

        bool Hold(bool hold, bool down, float time)
        {
            if (!hold || spent) return false;
            heldFor += Time.unscaledDeltaTime;
            ring = Mathf.Clamp01((heldFor - .12f) / (time - .12f));
            if (heldFor < time) return false;
            spent = true;
            ring = 0;
            return true;
        }

        /// <summary>How far along the look a ball is met, 99 when it is missed or behind a wall.</summary>
        static float Aim(Transform cam, Vector3 at, float radius)
        {
            var d = at - cam.position;
            float along = Vector3.Dot(d, cam.forward);
            if (along < 0 || along > 3 || (d - cam.forward * along).magnitude > radius) return 99;
            if (Physics.Linecast(cam.position, at, out var hit, Placement.Ground, QueryTriggerInteraction.Ignore) && hit.distance < d.magnitude - radius - .15f) return 99;
            return along;
        }

        string MoodLine()
        {
            if (S.Empty && !S.Shop) return Lang.T("Nothing left in its stomach, feed it before the level ends", "Plus rien dans le ventre, nourris-le avant la fin du niveau");
            string mood = S.Mood switch
            {
                Mood.Happy => Lang.T("Very happy", "Très heureux"),
                Mood.Fine => Lang.T("Doing fine", "En forme"),
                Mood.Hungry => Lang.T("Hungry, slow and grumpy", "A faim, lent et grognon"),
                _ => Lang.T("Starving, hide the valuables", "Affamé, attention aux objets")
            };
            if (S.Recalled) mood += Lang.T(", waiting in the truck", ", attend au camion");
            return mood + $"   {Lang.T("food", "satiété")} {S.Food}/{Rules.Full}";
        }

        string BrokenLine(string name) => S.Chip ? Lang.T($"{name} is broken, the chip is safe: repair in the shop", $"{name} est cassé, sa puce est à l'abri : réparation au magasin")
            : S.Mode == Mode.Broken ? Lang.T($"{name} is broken: bring its chip back to the truck", $"{name} est cassé : rapporte sa puce au camion")
            : Lang.T($"{name}'s memory chip was lost: adopt a new dog in the shop", $"La puce de {name} a été perdue : adopte un nouveau chien au magasin");

        /// <summary>How to save a dog that is switched off, and how long that stays possible.</summary>
        string OffLine() => (S.Shop ? Lang.T("Out of food. Repair it here or feed it in the next level", "En panne de faim. Répare-le ici ou nourris-le au prochain niveau")
                : Lang.T("Out of food. A bag of kibble wakes it up", "En panne de faim. Un sac de croquettes le rallume"))
            + (S.Left != 1 ? "" : S.Shop ? Lang.T(", the last one", ", c'est le dernier") : Lang.T(", last level to save it", ", dernier niveau pour le sauver"));

        string NoteText()
        {
            string n = Hud.Plain(S.Name);
            string key = Hud.Key(ModConfig.WhistleKey.Value);
            return note switch
            {
                Note.Recalled => Lang.T($"{n} goes back to the truck", $"{n} rentre au camion"),
                Note.Working => Lang.T($"{n} goes back to work", $"{n} se remet au travail"),
                Note.Fled => Lang.T($"{n} saw a monster and runs away", $"{n} a vu un monstre et s'enfuit"),
                Note.Broken => Lang.T($"{n} is broken. Bring its memory chip back to the truck", $"{n} est cassé. Rapporte sa puce mémoire au camion"),
                Note.Dug => Lang.T($"{n} dug something up", $"{n} a déterré quelque chose"),
                Note.Bit => Lang.T($"{n} is starving and bit an object", $"{n} a trop faim et a mordu un objet"),
                Note.Adopted => Lang.T($"This is {n}. Press {key} to whistle", $"Voici {n}. Appuie sur {key} pour le siffler"),
                Note.Repaired => Lang.T($"{n} is back", $"{n} est de retour"),
                Note.NoMoney => Lang.T("Not enough money", "Pas assez d'argent"),
                Note.ChipSafe => Lang.T($"{n}'s chip is safe. Repair it in the shop", $"La puce de {n} est à l'abri. Réparation au magasin"),
                Note.Full => Lang.T($"{n} is full", $"{n} n'a plus faim"),
                Note.Fed => Lang.T($"{n} is eating", $"{n} se régale"),
                Note.Empty => Lang.T($"{n} has nothing left to eat. Feed it before the level ends", $"{n} n'a plus rien dans le ventre. Nourris-le avant la fin du niveau"),
                Note.Off => S.Left == 1 && !S.Shop ? Lang.T($"{n} is switched off. Last level to feed it", $"{n} est éteint. Dernier niveau pour le nourrir") : Lang.T($"{n} has switched off, out of food", $"{n} s'est éteint, faute de croquettes"),
                Note.Lost => Lang.T($"Nobody fed {n}. It is gone for good", $"Personne n'a nourri {n}. Il est perdu pour de bon"),
                Note.Woken => Lang.T($"{n} wakes up, still hungry", $"{n} se rallume, mais il a encore faim"),
                Note.Missing => Lang.T("The dog is too far away", "Le chien est trop loin"),
                _ => null
            };
        }

        void LateUpdate()
        {
            float age = Time.unscaledTime - noteAt;
            bool telling = note != Note.None && age < 3.4f;
            if (!Playing || Hud.MenuOpen || (prompt == null && about == null && !telling)) { hud.Hide(); return; }
            hud.Begin(transform);
            hud.Prompt(prompt, about, warn);
            if (ring > 0) hud.Ring(ring);
            if (telling)
            {
                var ink = Hud.Ink;
                ink.a = Mathf.Clamp01((3.4f - age) * 2.5f);
                hud.Text(NoteText(), 0, -168, Hud.Note, ink, Hud.Side.Center, 1 + .08f * Hud.Pop(noteAt));
            }
            hud.End();
        }
    }
}
