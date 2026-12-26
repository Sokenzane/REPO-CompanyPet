using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CompanyPet
{
    internal enum Ask { Pet, Carry, PutDown, Door, Whistle, Buy, Grow }
    internal enum Note { None, Recalled, Working, Fled, Broken, Dug, Bit, Adopted, Repaired, NoMoney, ChipSafe, Full, Fed, Refused, Missing, Empty, Off, Lost, Woken, Following, Cowers, Growls, Nipped, Grown, Popped, Ready, Heel }

    /// <summary>Runs on every computer. The host's copy thinks for the dog (Brain.cs), the others draw what they receive.</summary>
    internal sealed partial class Manager : MonoBehaviour, IOnEventCallback
    {
        internal static Manager Instance;
        internal static bool Host => GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();

        /// <summary>A level or a shop that is ready to be played.</summary>
        internal static bool InPlace => GameManager.instance && RunManager.instance && (SemiFunc.RunIsLevel() || SemiFunc.RunIsShop()) &&
            !SemiFunc.RunIsTutorial() && LevelGenerator.Instance && LevelGenerator.Instance.Generated && RoundDirector.instance && GameDirector.instance;
        internal static bool Playing => InPlace && PlayerAvatar.instance && GameDirector.instance.currentState == GameDirector.gameState.Main;
        internal static bool InShop => SemiFunc.RunIsShop();

        internal PetState S = new PetState();
        PetView view;
        CageView cage;
        KitView kit;
        RoundDirector session;
        bool listening, dirty, enabledHere;
        float setAt, syncAt, moveAt, logAt, tellAt, kitAt;
        int hunger;
        bool reminded;
        /// <summary>Once per game session: how to send the dog to work.</summary>
        bool told;
        int attempts;
        Vector3 target;
        float targetYaw;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (listening) PhotonNetwork.RemoveCallbackTarget(this);
            Clear();
            Instance = null;
        }

        void Clear()
        {
            view?.Destroy();
            view = null;
            TakeCage();
            TakeKit();
            S = new PetState();
            attempts = 0;
            tellAt = kitAt = 0;
            hunger = 0;
            reminded = false;
            dirty = false;
            answered.Clear();
            rollAt = 0;
            rolled = false;
            note = Note.None;
            ResetBrain();
        }

        void Update()
        {
            try { Tick(); }
            catch (Exception ex) { Complain(ex); }
        }

        void FixedUpdate()
        {
            try { if (Host && S.Id != 0) { Carry(); Settle(); } }
            catch (Exception ex) { Complain(ex); }
        }

        void Complain(Exception ex)
        {
            if (Time.unscaledTime < logAt) return;
            logAt = Time.unscaledTime + 4;
            Plugin.Log.LogError(ex);
        }

        void Tick()
        {
            if (!listening && GameManager.instance)
            {
                PhotonNetwork.AddCallbackTarget(this);
                listening = true;
            }
            var current = InPlace ? RoundDirector.instance : null;
            if (!ReferenceEquals(current, session))
            {
                Clear();
                session = current;
                enabledHere = ModConfig.Enabled.Value;
                setAt = Time.time + (InPlace && InShop ? 3.2f : 1.2f); // the shop's other counters go first
            }
            if (!Playing) { prompt = null; return; }
            float dt = Time.deltaTime;
            if (Host && S.Id == 0 && enabledHere && Time.time >= setAt) SetUp();
            if (S.Id == 0) { prompt = null; return; }

            if (Host)
            {
                Think(dt);
                Warn();
                Offer();
                target = S.Pos;
                targetYaw = S.Yaw;
                if (SemiFunc.IsMultiplayer() && Time.time >= moveAt && S.Shown)
                {
                    moveAt = Time.time + .1f;
                    Send(ReceiverGroup.Others, false, 1, S.Pos, S.Yaw, S.Mode_);
                }
                if (dirty || Time.time >= syncAt) Publish();
            }
            Show(dt);
            InputTick();
        }

        void Show(float dt)
        {
            if (S.HasCage)
            {
                bool fresh = cage != null && (cage.Nest != S.Nest || cage.Hidden);
                if (fresh) TakeCage();
                cage ??= new CageView(S.Nest, fresh);
                cage.Draw(S, dt);
            }
            else TakeCage();
            if (S.HasKit) (kit ??= new KitView(S)).Draw();
            else TakeKit();

            if (!S.Shown)
            {
                view?.Destroy();
                view = null;
                return;
            }
            if (view != null && view.Age != S.Age)
            {
                var from = Shape.Of(view.Age);
                view.Destroy();
                view = new PetView(S.Age, from.Size / S.Shape.Size);
            }
            view ??= new PetView(S.Age);
            var at = target;
            float yaw = targetYaw;
            if (S.Carrier != 0 && CarryPlace(Avatar(S.Carrier), S.Shape.Size, out var arms, out float turn)) { at = arms; yaw = turn; }
            view.Draw(S, at, yaw, dt, S.Held != 0);
        }

        void TakeCage()
        {
            cage?.Destroy();
            cage = null;
        }

        void TakeKit()
        {
            kit?.Destroy();
            kit = null;
        }

        /// <summary>In front of the player who carries it, face to face.</summary>
        static bool CarryPlace(PlayerAvatar player, float size, out Vector3 at, out float yaw)
        {
            at = default;
            yaw = 0;
            var eye = Eye(player);
            if (!eye) return false;
            var flat = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            if (flat.sqrMagnitude < .01f) flat = Vector3.ProjectOnPlane(eye.up, Vector3.up);
            flat.Normalize();
            at = eye.position + flat * (.44f + .38f * size) + Vector3.down * (.3f + .32f * size);
            yaw = Quaternion.LookRotation(-flat).eulerAngles.y + 24;
            return true;
        }

        internal static Transform Eye(PlayerAvatar player)
        {
            if (!player) return null;
            if (player.isLocal && Camera.main) return Camera.main.transform;
            return player.localCamera ? player.localCamera.GetOverrideTransform() : null;
        }

        // ---- Network ----

        const byte Code = 180;
        const string Tag = "CompanyPet/2";
        readonly HashSet<int> answered = new HashSet<int>();
        float rollAt;
        bool rolled;

        internal static int Local => SemiFunc.IsMultiplayer() && PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : 1;

        internal static PlayerAvatar Avatar(int actor)
        {
            if (!SemiFunc.IsMultiplayer()) return actor == 1 ? PlayerAvatar.instance : null;
            foreach (var p in SemiFunc.PlayerGetAll())
                if (p && p.photonView && p.photonView.Owner?.ActorNumber == actor) return p;
            return null;
        }

        void Send(ReceiverGroup to, bool reliable, int op, params object[] data)
        {
            if (!SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom) return;
            var all = new object[data.Length + 3];
            all[0] = Tag;
            all[1] = S.Id;
            all[2] = op;
            data.CopyTo(all, 3);
            PhotonNetwork.RaiseEvent(Code, all, new RaiseEventOptions { Receivers = to }, reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable);
        }

        void Publish()
        {
            dirty = false;
            syncAt = Time.time + 2;
            var p = Wire.Pack(S);
            Send(ReceiverGroup.Others, true, 0, p[0], p[1], p[2]);
            if (!SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom || rolled) return;
            // Host log: someone without the mod, or with another version, sees no dog.
            if (rollAt == 0) { rollAt = Time.time + 25; return; }
            if (Time.time < rollAt) return;
            rolled = true;
            foreach (var other in PhotonNetwork.PlayerListOthers)
                if (!answered.Contains(other.ActorNumber))
                    Plugin.Log.LogWarning($"{other.NickName} has not answered: Company Pet is missing or has another version there, so they don't see the dog.");
        }

        /// <summary>Host: a sound and maybe a line of text for everybody.</summary>
        void Tell(Cue cue, Note text = Note.None, float gain = 1)
        {
            Send(ReceiverGroup.Others, true, 3, (int)cue, (int)text, gain);
            Hear(cue, text, gain);
        }

        void TellOne(int actor, Cue cue, Note text)
        {
            if (actor == Local) { Hear(cue, text, 1); return; }
            if (SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom)
                PhotonNetwork.RaiseEvent(Code, new object[] { Tag, S.Id, 3, (int)cue, (int)text, 1f }, new RaiseEventOptions { TargetActors = new[] { actor } }, SendOptions.SendReliable);
        }

        /// <summary>The player of the next whistle. Sent on its own, so that players on an older version still hear one.</summary>
        int whistler;

        void FromPlayer(int actor)
        {
            whistler = actor;
            Send(ReceiverGroup.Others, true, 5, actor);
        }

        void Hear(Cue cue, Note text, float gain)
        {
            var at = S.Shown && view != null ? view.Middle : S.HasCage ? S.CageMiddle : target;
            if (cue == Cue.Whistle)
            {
                var mouth = Eye(Avatar(whistler));
                if (mouth) at = mouth.position;
                whistler = 0;
            }
            Sfx.Play(cue, at, gain, Sfx.Pitch(cue, S.Age));
            if (cue == Cue.Happy) view?.Pet();
            if (cue == Cue.Cash && CurrencyUI.instance) CurrencyUI.instance.FetchCurrency();
            if (text != Note.None) Say(text);
        }

        internal void Request(Ask ask)
        {
            if (Host) Act(Local, ask);
            else Send(ReceiverGroup.MasterClient, true, 2, (int)ask);
        }

        public void OnEvent(EventData ev)
        {
            if (ev.Code != Code || !(ev.CustomData is object[] d) || d.Length < 4 || !(d[0] is string tag) || tag != Tag ||
                !(d[1] is int id) || !(d[2] is int op) || !InPlace || session != RoundDirector.instance || !PhotonNetwork.InRoom || id == 0) return;
            try
            {
                if (Host)
                {
                    if (id != S.Id) return;
                    if (op == 2 && d[3] is int ask && ask >= 0 && ask <= (int)Ask.Grow) Act(ev.Sender, (Ask)ask);
                    if (op == 4 && d[3] is string version && answered.Add(ev.Sender))
                        Plugin.Log.LogInfo($"{PhotonNetwork.CurrentRoom.GetPlayer(ev.Sender)?.NickName} sees the dog (Company Pet {version}).");
                    return;
                }
                if (ev.Sender != PhotonNetwork.MasterClient?.ActorNumber) return;
                if (op == 0 && d.Length == 6 && d[3] is int[] ints && d[4] is float[] floats && d[5] is string name)
                {
                    var state = Wire.Unpack(id, ints, floats, name);
                    if (state == null || state.Shop != InShop) return;
                    bool first = S.Id != id;
                    S = state;
                    target = S.Pos;
                    targetYaw = S.Yaw;
                    if (first) Send(ReceiverGroup.MasterClient, true, 4, Plugin.Version);
                }
                else if (id != S.Id) return;
                else if (op == 1 && d.Length == 6 && d[3] is Vector3 pos && d[4] is float yaw && d[5] is int mode && mode >= 0 && mode <= (int)Mode.Charge)
                {
                    target = S.Pos = pos;
                    targetYaw = S.Yaw = yaw;
                    S.Mode_ = mode;
                }
                else if (op == 5 && d[3] is int actor) whistler = actor;
                else if (op == 3 && d.Length == 6 && d[3] is int cue && d[4] is int text && d[5] is float gain && cue >= 0 && cue < Sfx.Count)
                    Hear((Cue)cue, (Note)text, gain);
            }
            catch (Exception ex) { Plugin.Log.LogWarning(ex.Message); }
        }

        // ---- What a player asks for (host) ----

        void Act(int actor, Ask ask)
        {
            if (!Host || !Playing || S.Id == 0) return;
            var player = Avatar(actor);
            var eye = Eye(player);
            if (!eye || player.deadSet || player.isDisabled) return;
            float pet = Vector3.Distance(eye.position, S.Pos + Vector3.up * .25f), box = S.HasCage ? Vector3.Distance(eye.position, S.CageMiddle) : 99;
            const float Reach = 3.4f;
            switch (ask)
            {
                case Ask.Pet:
                    if (S.Works && pet < Reach && S.Carrier == 0) Tell(Cue.Happy);
                    break;
                case Ask.Carry:
                    if (S.Works && pet < Reach && S.Carrier == 0 && (!S.InCage || S.DoorOpen)) PickUp(actor);
                    break;
                case Ask.PutDown:
                    if (S.Carrier == actor) PutDown(player, eye);
                    break;
                case Ask.Door:
                    if (S.HasCage && S.Nest.Door && !S.Corner && box < Reach)
                    {
                        S.DoorOpen = !S.DoorOpen;
                        dirty = true;
                        Tell(Cue.Latch);
                    }
                    break;
                case Ask.Whistle:
                    if (S.Works && S.Carrier == 0) Whistle(actor);
                    break;
                case Ask.Buy:
                    if (S.Corner && box < Reach) Buy(actor);
                    break;
                case Ask.Grow:
                    if (S.NearKit && Ripe && Vector3.Distance(eye.position, S.KitMiddle) < Reach) { Tell(Cue.Latch); Turn(S.Age + 1); }
                    break;
            }
        }

        void Buy(int actor)
        {
            int money = SemiFunc.StatGetRunCurrency(), price = S.Price;
            if (money < price) { TellOne(actor, Cue.Refuse, Note.NoMoney); return; }
            bool repair = S.Owned && (S.Off || S.Broken && S.Chip);
            SemiFunc.StatSetRunCurrency(money - price);
            if (ShopManager.instance) ShopManager.instance.totalCurrency = money - price;
            if (!repair)
            {
                Save.Set(Save.Name, Random.Range(0, 1000));
                Save.Set(Save.Fetched, 0);
                Save.Set(Save.Dug, 0);
            }
            S.Owned = true;
            S.Broken = S.Chip = S.Off = false;
            hunger = S.Left = 0;
            if (!repair) { S.Age = FirstAge; S.Growth = 0; }
            S.Owner = actor;
            S.Food = repair ? Math.Max(S.Full / 2, S.Food) : S.Full;
            S.Name = Save.NameOf(Save.Get(Save.Name));
            S.Health = S.MaxHealth = Rules.Health(S.Age, ModConfig.Health.Value);
            S.Corner = false;
            S.DoorOpen = true;
            S.Mode = Mode.Idle;
            S.Price = 0;
            Keep();
            Begin(Job.Rest);
            Tell(Cue.Cash);
            Tell(Cue.Happy, repair ? Note.Repaired : Note.Adopted);
            dirty = true;
        }

        /// <summary>A new dog is a baby, unless ages are turned off.</summary>
        static Age FirstAge => ModConfig.Ages.Value ? Age.Baby : Age.Young;

        /// <summary>Writes the dog into the run's save.</summary>
        void Keep()
        {
            Save.Set(Save.Owned, S.Owned ? 1 : 0);
            Save.Set(Save.Broken, S.Broken ? 1 : 0);
            Save.Set(Save.Chip, S.Chip ? 1 : 0);
            Save.Set(Save.Food, S.Food);
            if (ModConfig.Ages.Value) { Save.Set(Save.Age, (int)S.Age); Save.Set(Save.Growth, S.Growth); }
            Save.Set(Save.Hunger, !S.Owned || S.Broken ? 0 : S.Off ? hunger : S.Food == 0 && !InShop ? Rules.Empty : 0);
        }

        /// <summary>Host: a new level or shop.</summary>
        void SetUp()
        {
            Items.Build(StatsManager.instance);
            bool owned = Save.Get(Save.Owned) == 1, broken = Save.Get(Save.Broken) == 1;
            int starved = owned && !broken ? Rules.Starve(Save.Get(Save.Hunger), !InShop, ModConfig.StarveForGood.Value) : 0;
            bool lost = starved == Rules.Lost, off = starved >= Rules.Off;
            if (lost) owned = false;
            Save.Grow();
            var age = !owned || broken && Save.Get(Save.Chip) != 1 ? FirstAge : Save.AgeNow;
            bool corner = InShop && (!owned || broken || off);
            if (corner || (owned && !InShop))
            {
                bool found = Placement.Find(corner, attempts >= 3, Nest.Of(age, InShop), out var at, out float yaw);
                if (!found && ++attempts < 4) { setAt = Time.time + 1.5f; return; }
                if (found) { S.HasCage = true; S.Cage = at; S.CageYaw = yaw; }
                if (!found) Plugin.Log.LogWarning(corner ? "No room for the pet corner in this shop." : "No room for the cage in the truck.");
                corner &= found;
            }
            S.Id = Random.Range(1, int.MaxValue);
            S.Shop = InShop;
            S.Owned = owned;
            S.Broken = broken;
            S.Chip = Save.Get(Save.Chip) == 1;
            S.Off = off;
            hunger = off ? starved : 0;
            S.Left = off && ModConfig.StarveForGood.Value ? Rules.Left(starved, !InShop) : 0;
            S.Starved = lost ? 1 : 0;
            S.Name = owned || lost ? Save.NameOf(Save.Get(Save.Name)) : "";
            S.Fetched = S.Dug = 0;
            S.Age = age;
            S.Growth = owned ? Save.Get(Save.Growth) : 0;
            S.MaxHealth = S.Health = Rules.Health(age, ModConfig.Health.Value);
            S.Food = owned ? Rules.Clamp(Save.Get(Save.Food, S.Full), age) : S.Full;
            S.Corner = corner;
            S.DoorOpen = !corner;
            if (owned && !broken && !off && !InShop) S.Food = Rules.Clamp(S.Food - Rules.PerLevel(age, ModConfig.LevelHunger.Value), age);
            S.Shown = corner || (owned && !broken);
            if (corner) S.Price = Rules.Price(owned, broken || off, S.Chip || off, ModConfig.AdoptK.Value, ModConfig.RepairK.Value);
            Arrive();
            if (corner && broken) S.Mode = Mode.Broken;
            if (off) S.Mode = Mode.Off;
            if (off || lost || Ripe || S.Empty && !InShop || !told && !InShop && S.Works) tellAt = Time.time + 6;
            Keep();
            Save.Set(Save.Out, !InShop && S.Works ? 1 : 0);
            dirty = true;
            Plugin.Log.LogInfo(corner ? $"Pet corner open, ${S.Price}K." : S.Shown ? $"{S.Name} is here, {S.Age}, food {S.Food}/{S.Full}, {S.Growth} good levels." : "No dog this time.");
            if (off || lost) Plugin.Log.LogInfo(lost ? $"{S.Name} starved for good." : $"{S.Name} is switched off, levels left: {(S.Left > 0 ? S.Left.ToString() : "no limit")}.");
        }

        /// <summary>Puts the dog in its cage, or on the floor near the players.</summary>
        void Arrive()
        {
            if (S.HasCage)
            {
                S.Pos = S.Bed;
                S.Yaw = S.CageYaw;
                S.InCage = true;
            }
            else
            {
                S.Pos = Placement.Floor(Placement.Start, 4, out var p) ? p : Placement.Start;
                S.InCage = false;
            }
            S.Mode = Mode.Sit;
            target = S.Pos;
            targetYaw = S.Yaw;
            ResetBrain();
            decideAt = Time.time + (InShop ? 1 : 12); // let the crew step out first
        }

        /// <summary>Test menu: a brand new dog here and now.</summary>
        internal bool Give()
        {
            if (!Host || !Playing || S.Id == 0) return false;
            if (!S.Owned) Save.Set(Save.Name, Random.Range(0, 1000));
            bool cageHere = S.HasCage;
            if (!cageHere && !InShop && Placement.Find(false, true, Nest.Of(FirstAge, false), out var at, out float yaw)) { S.HasCage = true; S.Cage = at; S.CageYaw = yaw; }
            S.Owned = S.Shown = S.DoorOpen = true;
            S.Broken = S.Chip = S.Corner = S.Off = false;
            hunger = S.Left = S.Growth = 0;
            S.Order = Order.Follow;
            S.Owner = Local;
            S.Age = FirstAge;
            S.Food = S.Full;
            S.Carrier = 0;
            S.Name = Save.NameOf(Save.Get(Save.Name));
            S.Health = S.MaxHealth = Rules.Health(S.Age, ModConfig.Health.Value);
            Arrive();
            Keep();
            Save.Set(Save.Out, InShop ? 0 : 1);
            dirty = true;
            return true;
        }

        /// <summary>Test menu: the dog, right here.</summary>
        internal bool Summon(Vector3 near)
        {
            if (!Placement.Floor(near, 2, out var at)) return false;
            Release(false);
            prey = null;
            S.InCage = false;
            if (S.Order == Order.Ship) S.Order = Order.Follow;
            S.Pos = at;
            S.Mode = Mode.Idle;
            Begin(Job.Rest);
            dirty = true;
            return true;
        }

        /// <summary>Test menu: as if it had never been bought.</summary>
        internal bool Forget()
        {
            if (!S.Owned) return false;
            Release(false);
            S.Owned = S.Broken = S.Chip = S.Shown = S.HasCage = S.Corner = S.Off = false;
            hunger = S.Left = 0;
            S.Carrier = 0;
            Keep();
            dirty = true;
            return true;
        }

        /// <summary>Another age, here and now. It keeps its stomach as full as it was.</summary>
        internal bool Turn(Age to)
        {
            if (!Host || S.Id == 0 || !S.Works || to == S.Age || to < Age.Baby || to > Age.Adult) return false;
            Release(false);
            prey = null;
            delivered.Clear();
            S.Food = Rules.Refill(S.Food, S.Age, to);
            S.Age = to;
            S.Growth = 0;
            S.Health = S.MaxHealth = Rules.Health(to, ModConfig.Health.Value);
            S.KitYaw = -1;
            if (S.HasCage && !InShop)
            {
                cage?.Hide(); // the old bed and the kit are in the way of the new one
                TakeKit();
                Physics.SyncTransforms();
                if (Placement.Find(false, true, S.Nest, out var at, out float yaw)) { S.Cage = at; S.CageYaw = yaw; }
                S.DoorOpen = true;
                if (S.InCage) Into();
            }
            if (S.Carrier == 0) { SetMode(Mode.Idle); Begin(Job.Rest); }
            Keep();
            dirty = true;
            Tell(Cue.Happy, Note.Grown);
            Plugin.Log.LogInfo($"{S.Name} is now {to}, food {S.Food}/{S.Full}.");
            return true;
        }

        internal void Feed(int amount)
        {
            bool had = S.Food > 0;
            S.Food = Rules.Clamp(S.Food + amount, S.Age);
            Keep();
            dirty = true;
            if (had && S.Empty && !InShop) Tell(Cue.Whine, Note.Empty);
        }

        /// <summary>It never grows by itself: once it may, the kit waits in the truck for as long as the crew likes.</summary>
        bool Ripe => S.Works && ModConfig.Ages.Value && Rules.Ripe(S.Age, S.Growth, ModConfig.ToYoung.Value, ModConfig.ToAdult.Value);

        void Offer()
        {
            if (Time.time < kitAt) return;
            kitAt = Time.time + .5f;
            bool want = Ripe && !InShop;
            if (want == S.HasKit) return;
            if (want) { Placement.Kit(S, out S.Kit, out float yaw); S.KitYaw = Mathf.Repeat(yaw, 360); }
            else S.KitYaw = -1;
            dirty = true;
        }

        /// <summary>Test menu: as if it had been fed well for long enough.</summary>
        internal bool Ripen()
        {
            if (!S.Works || S.Age == Age.Adult || InShop || !ModConfig.Ages.Value) return false;
            S.Growth = Rules.Needs(S.Age, ModConfig.ToYoung.Value, ModConfig.ToAdult.Value);
            tellAt = Time.time + 1;
            Keep();
            return true;
        }

        /// <summary>Hunger the crew has to know about: on arrival, and once more when the level is about to end.</summary>
        void Warn()
        {
            if (tellAt > 0 && Time.time >= tellAt)
            {
                tellAt = 0;
                if (S.Starved > 0 && !S.Owned) Tell(Cue.Whine, Note.Lost);
                else if (S.Off) Tell(Cue.Whine, Note.Off);
                else if (S.Empty) Tell(Cue.Whine, Note.Empty);
                else if (S.HasKit) Tell(Cue.Happy, Note.Ready);
                else if (S.Works && S.Order == Order.Follow && !InShop) { told = true; Tell(Cue.Pant, Note.Heel); }
            }
            if (reminded || InShop || !S.Empty && !S.Off || !RoundDirector.instance.allExtractionPointsCompleted) return;
            reminded = true;
            Tell(Cue.Whine, S.Off ? Note.Off : Note.Empty);
        }

        /// <summary>Test menu: one step closer to the end. Empty, then switched off, then lost.</summary>
        internal bool Starve()
        {
            if (!S.Owned || S.Broken || S.Carrier != 0) return false;
            if (!S.Off && S.Food > 0) { Feed(-S.Full); return true; }
            Release(false);
            prey = null;
            if (!S.Off)
            {
                if (S.HasCage) Into();
                S.Off = true;
                S.Mode = Mode.Off;
                hunger = Rules.Off + 1;
                S.Left = ModConfig.StarveForGood.Value ? Rules.Left(hunger, true) : 0;
                Begin(Job.Rest);
                Tell(Cue.Down, Note.Off);
            }
            else
            {
                S.Owned = S.Off = S.Shown = S.InCage = false;
                S.Starved++;
                hunger = S.Left = 0;
                Tell(Cue.Whine, Note.Lost);
            }
            Keep();
            dirty = true;
            return true;
        }
    }
}
