using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace CompanyPet
{
    internal enum Job { Rest, Home, Follow, Fetch, Take, Bring, Drop, DigGo, Dig, BiteGo, Bite, Flee, Hide, Eat, Held }

    /// <summary>The dog's mind and legs. Host only.</summary>
    internal sealed partial class Manager
    {
        Job job;
        float jobAt, decideAt, threatAt, brave, digAt, biteAt, rollWillAt, healAt, hurtAt, chipAt, cartsAt, destinationAt, fraction;
        int bites, will;
        ValuableObject prey;
        PhysGrabObject held;
        float heldStuck;
        Vector3 goal, dropAt;
        int dropKind;
        NavMeshPath path;
        Vector3[] corners;
        int corner;
        Vector3 pathGoal;
        float pathAt;
        bool atDoor;
        Transform chip;
        readonly Dictionary<int, int> delivered = new Dictionary<int, int>();
        readonly Dictionary<int, float> skip = new Dictionary<int, float>();
        PhysGrabCart[] carts = new PhysGrabCart[0];

        internal Job Doing => job;
        internal int Bites => bites;

        void ResetBrain()
        {
            Release(false);
            doors.Clear();
            fresh = null;
            job = Job.Rest;
            jobAt = decideAt = Time.time;
            threatAt = brave = hurtAt = destinationAt = 0;
            digAt = Time.time + Random.Range(35f, 80f);
            biteAt = Time.time + Random.Range(25f, 60f);
            bites = 0;
            prey = null;
            corners = null;
            atDoor = false;
            chip = null;
            delivered.Clear();
            skip.Clear();
            cartsAt = 0;
            fraction = 0;
        }

        float Since => Time.time - jobAt;

        void Begin(Job next)
        {
            job = next;
            jobAt = Time.time;
            corners = null;
            if (next == Job.Rest) decideAt = Time.time + .4f;
        }

        void SetMode(Mode m)
        {
            if (S.Mode == m) return;
            S.Mode = m;
            dirty = true;
        }

        void Think(float dt)
        {
            if (S.Broken) { WatchChip(); return; }
            if (!S.Works) return;
            if (S.Carrier != 0)
            {
                var by = Avatar(S.Carrier);
                if (!by || by.isDisabled || by.deadSet || !CarryPlace(by, out var at, out float yaw)) { PutDown(null, null); return; }
                S.Pos = at;
                S.Yaw = yaw;
                SetMode(Mode.Carried);
                return;
            }
            Heal(dt);
            bool shut = S.InCage && !S.DoorOpen;
            if (shut)
            {
                if (held) Release(false);
                if (job != Job.Rest && job != Job.Eat) Begin(Job.Rest);
            }
            else if (!InShop)
            {
                Danger();
                if (S.Broken) return;
                Threat();
            }
            switch (job)
            {
                case Job.Rest: Rest(shut); break;
                case Job.Home: GoHome(dt, S.Food == 0 ? Rules.Speed(0) : S.Mood <= Mood.Hungry ? 1.6f : 2.9f); break;
                case Job.Follow: Follow(dt); break;
                case Job.Fetch: Fetch(dt); break;
                case Job.Take: Take(); break;
                case Job.Bring: Bring(dt); break;
                case Job.Drop: Drop(); break;
                case Job.DigGo: if (Step(goal, .15f, dt, Job.Dig)) { SetMode(Mode.Dig); Tell(Cue.Dig); } break;
                case Job.Dig: Dig(); break;
                case Job.BiteGo: BiteGo(dt); break;
                case Job.Bite: Bite(); break;
                case Job.Flee: GoHome(dt, S.Food == 0 ? 2.4f : 4.7f); break;
                case Job.Hide: Hide(); break;
                case Job.Eat: if (Since > 2.7f) { SetMode(Mode.Idle); Begin(Job.Rest); } break;
            }
        }

        // ---- Deciding ----

        void Rest(bool shut)
        {
            SetMode(Since > 3 || shut || S.Recalled ? Mode.Sit : Mode.Idle);
            if (shut || Time.time < decideAt) return;
            decideAt = Time.time + .6f;
            if (S.Recalled)
            {
                if (!AtHome) Begin(Job.Home);
                return;
            }
            if (!InShop && !S.Empty && (TryDig() || TryBite() || TryFetch())) return;
            var near = Nearest(out float d);
            if (near && d > 5.5f && d < 40) Begin(Job.Follow);
        }

        bool AtHome => S.HasCage ? S.InCage || (S.DoorOpen ? false : Flat(S.Pos - S.Doorstep) < .5f) : Flat(S.Pos - Placement.Start) < 2.5f;

        PlayerAvatar Nearest(out float distance)
        {
            PlayerAvatar best = null;
            distance = float.MaxValue;
            foreach (var p in SemiFunc.PlayerGetAll())
            {
                if (!p || p.isDisabled || p.deadSet) continue;
                float d = Vector3.Distance(p.transform.position, S.Pos);
                if (d < distance) { distance = d; best = p; }
            }
            return best;
        }

        void Follow(float dt)
        {
            var near = Nearest(out float d);
            if (!near || d < 2.1f || Since > 12) { Begin(Job.Rest); return; }
            if (Walk(near.transform.position, Mathf.Max(Rules.Speed(S.Food), InShop ? 2.4f : 0), 1.9f, dt) != 0) Begin(Job.Rest);
        }

        bool TryFetch()
        {
            if (Time.time >= rollWillAt) { rollWillAt = Time.time + 12; will = Random.Range(0, 100); }
            if (!Rules.Willing(S.Mood, will)) return false;
            if (!Destination(out _)) return false;
            prey = Pick(ModConfig.FetchRange.Value, Fetchable);
            if (!prey) return false;
            Begin(Job.Fetch);
            return true;
        }

        /// <summary>The nearest few that fit, then the first one it can walk to.</summary>
        ValuableObject Pick(float range, Func<ValuableObject, bool> fits)
        {
            var near = ValuableDirector.instance.valuableList
                .Where(v => v && (v.transform.position - S.Pos).sqrMagnitude < range * range && !(skip.TryGetValue(v.GetInstanceID(), out float until) && Time.time < until) && fits(v))
                .OrderBy(v => (v.transform.position - S.Pos).sqrMagnitude).Take(4).ToList();
            foreach (var v in near)
            {
                if (Reach(v, out var c) && Length(c) < range * 1.6f) return v;
                skip[v.GetInstanceID()] = Time.time + 25;
            }
            return null;
        }

        static bool Loose(ValuableObject v)
        {
            if (!v || !v.isActiveAndEnabled || !v.dollarValueSet || v.committedToExtraction || !(v.dollarValueCurrent >= 1) || v.dollarValueCurrent > 1e8f) return false;
            var body = v.physGrabObject;
            return body && body.rb && !body.dead && !body.isEnemy && !body.isPlayer && !body.isCart && !v.GetComponent<PlayerDeathHead>() &&
                !v.GetComponent<ItemAttributes>() && !v.GetComponentInParent<Enemy>() && (!SemiFunc.IsMultiplayer() || (body.photonView && body.photonView.IsMine));
        }

        /// <summary>On the floor or low enough, and nobody's business.</summary>
        static bool Free(ValuableObject v)
        {
            if (!Loose(v) || v.physGrabObject.playerGrabbing.Count > 0 || v.physGrabObject.rb.isKinematic || RoundDirector.instance.dollarHaulList.Contains(v.gameObject)) return false;
            var impact = v.physGrabObject.impactDetector;
            var room = v.roomVolumeCheck;
            return !(impact && impact.inCart) && !(room && room.inExtractionPoint);
        }

        static bool Aboard(ValuableObject v) => v.roomVolumeCheck && v.roomVolumeCheck.inTruck;

        bool Fetchable(ValuableObject v)
        {
            if (dropKind < 2 && Aboard(v)) return false; // the truck is a fine place until an extraction point opens
            if (v.volumeType > ValuableVolume.Type.Small || !Free(v) || v.physGrabObject.rb.mass > ModConfig.MaxMass.Value) return false;
            if (delivered.TryGetValue(v.GetInstanceID(), out int kind) && kind >= dropKind) return false;
            return Flat(v.transform.position - dropAt) > 3.5f || Mathf.Abs(v.transform.position.y - dropAt.y) > 2;
        }

        // ---- Bringing things back ----

        void Fetch(float dt)
        {
            if (!prey || !Free(prey) || Since > 45) { GiveUp(); return; }
            int r = Walk(Center(prey), Rules.Speed(S.Mood), .5f, dt);
            if (r < 0) { GiveUp(); return; }
            if (r > 0) { Begin(Job.Take); SetMode(Mode.Grab); }
        }

        void GiveUp()
        {
            if (prey) skip[prey.GetInstanceID()] = Time.time + 25;
            prey = null;
            SetMode(Mode.Idle);
            Begin(Job.Rest);
        }

        static Vector3 Center(ValuableObject v) => v.physGrabObject.rb.worldCenterOfMass;

        void Take()
        {
            if (!prey || !Free(prey)) { GiveUp(); return; }
            Face(Center(prey));
            if (Since < .5f) return;
            if (!Destination(out _)) { GiveUp(); return; }
            held = prey.physGrabObject;
            heldStuck = Time.time;
            Pass(held);
            Plugin.Log.LogInfo($"{S.Name} takes {held.name}, ${prey.dollarValueCurrent:0}.");
            S.Held = SemiFunc.IsMultiplayer() ? held.photonView.ViewID : 1;
            dirty = true;
            Tell(Cue.Snap, Note.None, .5f);
            Begin(Job.Bring);
        }

        void Bring(float dt)
        {
            if (!held || held.dead) { Release(false); GiveUp(); return; }
            if (held.playerGrabbing.Count > 0) { Release(false); prey = null; Begin(Job.Rest); Tell(Cue.Happy); return; } // handed over
            if (Time.time > destinationAt && !Destination(out _)) { Release(true); GiveUp(); return; }
            int r = Walk(dropAt, Rules.Speed(S.Mood), .15f, dt);
            if (r < 0 || Since > 90) { Release(true); GiveUp(); return; }
            if (r > 0) { Begin(Job.Drop); SetMode(Mode.Grab); }
        }

        void Drop()
        {
            if (Since < .45f) return;
            if (held && prey)
            {
                delivered[prey.GetInstanceID()] = dropKind;
                S.Fetched++;
                Save.Set(Save.Fetched, Save.Get(Save.Fetched) + 1);
                Feed(-ModConfig.FetchHunger.Value);
                Tell(Cue.Bark, Note.None, .6f);
            }
            Release(true);
            prey = null;
            SetMode(Mode.Idle);
            Begin(Job.Rest);
        }

        /// <summary>Lets go of what is in the mouth. Gently: it must not break from a dog's height.</summary>
        void Release(bool gently)
        {
            if (held && !held.dead)
            {
                held.OverrideIndestructible(gently ? 1.2f : .3f);
                if (held.impactDetector) held.impactDetector.ImpactDisable(gently ? 1 : .2f);
                if (held.rb && !held.rb.isKinematic) { held.rb.linearVelocity = Vector3.zero; held.rb.angularVelocity *= .2f; }
            }
            if (held) letGo.Add((held, Time.time + 2));
            held = null;
            if (S.Held != 0) { S.Held = 0; dirty = true; }
        }

        /// <summary>Objects that still slip through doors and other loose things: the one in the mouth, and those just let go inside something.</summary>
        readonly List<(PhysGrabObject body, float until)> letGo = new List<(PhysGrabObject, float)>();
        PhysGrabObject fresh;
        float freshUntil;

        /// <summary>
        /// The mouth pulls with all its strength. What it holds would tear doors off their hinges and sweep up
        /// everything on the way, so it touches none of them until it is let go.
        /// </summary>
        void Pass(PhysGrabObject body)
        {
            letGo.RemoveAll(l => l.body == body);
            if (body.rb) body.rb.excludeLayers |= SemiFunc.LayerMaskGetPhysGrabObject();
        }

        void Settle()
        {
            if (fresh && Time.time < freshUntil)
            {
                fresh.OverrideIndestructible(.3f);
                if (fresh.impactDetector) fresh.impactDetector.ImpactDisable(.25f);
            }
            for (int i = letGo.Count - 1; i >= 0; i--)
            {
                var (body, until) = letGo[i];
                if (body && body.rb && Time.time < until && Inside(body)) continue;
                if (body && body.rb) body.rb.excludeLayers = (int)body.rb.excludeLayers & ~(int)SemiFunc.LayerMaskGetPhysGrabObject();
                letGo.RemoveAt(i);
            }
        }

        static bool Inside(PhysGrabObject body)
        {
            int n = Physics.OverlapSphereNonAlloc(body.rb.worldCenterOfMass, Mathf.Clamp(body.boundingBox.magnitude * .5f, .08f, .6f), touched, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (touched[i].attachedRigidbody && touched[i].attachedRigidbody != body.rb) return true;
            return false;
        }

        /// <summary>Physics step: the object follows the mouth, so every player sees it through the game's own sync.</summary>
        void Carry()
        {
            if (!held || held.dead || !held.rb || view == null || held.playerGrabbing.Count > 0) return;
            var rb = held.rb;
            held.OverrideZeroGravity(.2f);
            held.OverrideIndestructible(.3f);
            if (held.impactDetector) held.impactDetector.ImpactDisable(.25f);
            if (rb.isKinematic) return;
            float half = Mathf.Clamp(Mathf.Min(held.boundingBox.x, held.boundingBox.z) * .5f, .03f, .3f);
            var mouth = view.Mouth + Quaternion.Euler(0, S.Yaw, 0) * Vector3.forward * (half * .7f);
            var way = mouth - rb.worldCenterOfMass;
            if (way.magnitude < .45f) heldStuck = Time.time;
            else if (Time.time - heldStuck > 1.6f)
            {
                heldStuck = Time.time;
                held.Teleport(rb.position + way, rb.rotation);
                return;
            }
            rb.linearVelocity = Vector3.ClampMagnitude(way * 14, 8);
            rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, .3f);
        }

        /// <summary>
        /// Where to drop: beside the open extraction point, else beside a cart, else at the truck.
        /// Kind goes up with the interest: an object left beside the cart can still go to the extraction point.
        /// </summary>
        bool Destination(out int kind)
        {
            destinationAt = Time.time + 1.5f;
            var round = RoundDirector.instance;
            var point = round.extractionPointActive ? round.extractionPointCurrent : null;
            if (point)
            {
                kind = dropKind = 2;
                if (goalPoint == point && Placement.Outside(dropAt)) return true;
                if (Placement.Beside(point.transform.position, S.Pos, 3.1f, true, out dropAt)) { goalPoint = point; return true; }
            }
            goalPoint = null;
            if (Time.time >= cartsAt)
            {
                cartsAt = Time.time + 4;
                carts = FindObjectsByType<PhysGrabCart>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            }
            foreach (var cart in carts.Where(c => c && c.isActiveAndEnabled).OrderBy(c => (c.transform.position - S.Pos).sqrMagnitude).Take(3))
                if (Placement.Beside(cart.transform.position, S.Pos, 1.25f, false, out dropAt)) { kind = dropKind = 1; return true; }
            kind = dropKind = 0;
            return Placement.Floor(S.HasCage ? S.Doorstep : Placement.Start, 2.5f, out dropAt);
        }
        ExtractionPoint goalPoint;

        // ---- Digging, biting ----

        bool TryDig()
        {
            if (S.Mood != Mood.Happy || S.Dug >= ModConfig.DigMax.Value || Time.time < digAt) return false;
            digAt = Time.time + Random.Range(25f, 60f);
            return GoDig();
        }

        internal bool GoDig()
        {
            var points = SemiFunc.LevelPointsGetAll();
            if (points == null) return false;
            foreach (var p in points.Where(p => p && !p.Truck && !(p.Room && (p.Room.Truck || p.Room.Extraction)) && Vector3.Distance(p.transform.position, S.Pos) > 4 && Vector3.Distance(p.transform.position, S.Pos) < 26).OrderBy(_ => Random.value).Take(4))
                if (Placement.Floor(p.transform.position + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)), 1.5f, out goal) && Route(S.Pos, goal, out var c) && Length(c) < 40)
                {
                    Begin(Job.DigGo);
                    return true;
                }
            return false;
        }

        void Dig()
        {
            if (Since < 3.4f) return;
            SetMode(Mode.Idle);
            Begin(Job.Rest);
            var pool = new List<PrefabRef>();
            foreach (var preset in LevelGenerator.Instance.Level.ValuablePresets)
            {
                if (!preset) continue;
                if (preset.tiny != null) pool.AddRange(preset.tiny);
                if (preset.small != null && pool.Count == 0) pool.AddRange(preset.small);
            }
            pool.RemoveAll(p => p == null || !p.IsValid());
            if (pool.Count == 0) return;
            var pick = pool[Random.Range(0, pool.Count)];
            var at = S.Pos + Quaternion.Euler(0, S.Yaw, 0) * Vector3.forward * .42f + Vector3.up * .28f;
            var go = SemiFunc.IsMultiplayer() ? PhotonNetwork.InstantiateRoomObject(pick.ResourcePath, at, Quaternion.identity) : Instantiate(pick.Prefab, at, Quaternion.identity);
            if (!go) return;
            var v = go.GetComponent<ValuableObject>();
            if (v) v.dollarValueOverride = Random.Range(4, 16) * 100;
            fresh = go.GetComponent<PhysGrabObject>(); // it pops out of the ground without a scratch
            freshUntil = Time.time + 2.5f;
            Plugin.Log.LogInfo($"{S.Name} digs up {pick.PrefabName}.");
            S.Dug++;
            Save.Set(Save.Dug, Save.Get(Save.Dug) + 1);
            Tell(Cue.Bark, Note.Dug);
            dirty = true;
        }

        bool TryBite()
        {
            if (S.Mood != Mood.Starving || bites >= ModConfig.BiteMax.Value || Time.time < biteAt) return false;
            biteAt = Time.time + Random.Range(30f, 70f);
            return GoBite();
        }

        internal bool GoBite()
        {
            prey = Pick(22, v => Free(v) && !Aboard(v) && Damage(v) > 0);
            if (!prey) return false;
            Begin(Job.BiteGo);
            return true;
        }

        /// <summary>What a bite would take, 0 when the crew needs that money to finish.</summary>
        static int Damage(ValuableObject v)
        {
            var q = Quota();
            return Rules.Bite((int)v.dollarValueCurrent, (int)v.dollarValueOriginal, ModConfig.BitePercent.Value, q.loose, q.need, 20);
        }

        static float quotaAt;
        static (long loose, long need) quota;

        internal static (long loose, long need) Quota()
        {
            if (Time.time < quotaAt && Time.time > quotaAt - 1) return quota;
            quotaAt = Time.time + .5f;
            var round = RoundDirector.instance;
            long loose = 0;
            int haul = 0;
            var counted = new HashSet<GameObject>();
            foreach (var o in round.dollarHaulList)
                if (o && counted.Add(o) && o.TryGetComponent<ValuableObject>(out var v)) haul += (int)v.dollarValueCurrent;
            foreach (var v in ValuableDirector.instance.valuableList)
                if (Loose(v) && counted.Add(v.gameObject)) loose += (int)v.dollarValueCurrent;
            int active = round.extractionPointActive && round.extractionPointCurrent ? round.extractionPointCurrent.haulGoal : 0;
            long need = round.extractionPointsFetched ? Rules.Needed(round.haulGoal, round.extractionPoints, round.extractionPointsCompleted, active, haul) : long.MaxValue / 1000;
            return quota = (loose, need);
        }

        void BiteGo(float dt)
        {
            if (!prey || !Free(prey) || Since > 30) { GiveUp(); return; }
            int r = Walk(Center(prey), 1.5f, .48f, dt);
            if (r < 0) { GiveUp(); return; }
            if (r > 0) { Begin(Job.Bite); SetMode(Mode.Bite); }
        }

        void Bite()
        {
            if (!prey || !Free(prey)) { GiveUp(); return; }
            Face(Center(prey));
            if (Since < 1.3f) return;
            quotaAt = 0;
            int lost = Damage(prey);
            if (lost > 0)
            {
                prey.physGrabObject.impactDetector.Break(lost, Center(prey), 1, true);
                bites++;
                Tell(Cue.Snap, Note.Bit);
            }
            GiveUp();
        }

        // ---- Fear and damage ----

        void Threat()
        {
            if (!ModConfig.Fear.Value || Time.time < threatAt || job == Job.Flee || job == Job.Eat || !EnemyDirector.instance) return;
            threatAt = Time.time + .25f;
            if (Time.time < brave && job != Job.Hide) return;
            bool safe = Placement.InTruck(S.Pos);
            var from = S.Pos + Vector3.up * .35f;
            bool seen = false;
            foreach (var e in EnemyDirector.instance.enemiesSpawned)
            {
                if (!e || !e.Spawned || !e.Enemy || !e.Enemy.CenterTransform || !e.Enemy.CenterTransform.gameObject.activeInHierarchy) continue;
                var at = e.Enemy.CenterTransform.position;
                float d = Vector3.Distance(at, from);
                if (d > (safe ? 5 : 9)) continue;
                if (d < 3.2f || !Physics.Linecast(from, at, out var wall, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore) || wall.distance > d - 1.2f) { seen = true; break; }
            }
            if (!seen) return;
            if (job == Job.Hide) { jobAt = Mathf.Max(jobAt, Time.time - 4); return; }
            Frighten();
        }

        internal void Frighten()
        {
            Release(true);
            prey = null;
            Tell(Cue.Yelp, Note.Fled);
            if (ModConfig.YelpAttracts.Value && EnemyDirector.instance) EnemyDirector.instance.SetInvestigate(S.Pos, 10);
            Begin(Job.Flee);
        }

        void Hide()
        {
            SetMode(Mode.Hide);
            if (Since < 11) return;
            brave = Time.time + 9;
            SetMode(Mode.Idle);
            Begin(Job.Rest);
        }

        void Heal(float dt)
        {
            if (S.Health >= S.MaxHealth || Time.time < healAt) return;
            fraction += dt * 2.5f;
            if (fraction < 1) return;
            fraction = 0;
            S.Health++;
        }

        void Danger()
        {
            if (Time.time < hurtAt) return;
            var body = S.Pos + Vector3.up * .24f;
            foreach (var h in Hurts.Live)
            {
                if (!h || !h.isActiveAndEnabled || !h.playerLogic || h.detectionOnly || (h.playerDamage <= 0 && !h.playerKill)) continue;
                if (h.playerCausingHurt && !ModConfig.FriendlyFire.Value) continue;
                var c = h.Collider;
                if (!c || !c.enabled || (c.ClosestPoint(body) - body).sqrMagnitude > .05f) continue;
                Hurt(h.playerDamage, h.playerKill);
                return;
            }
        }

        internal void Hurt(int damage, bool lethal)
        {
            hurtAt = Time.time + .7f;
            healAt = Time.time + 10;
            S.Health = Rules.Hurt(S.Health, damage, lethal);
            dirty = true;
            if (S.Health > 0)
            {
                if (job != Job.Flee) Frighten();
                return;
            }
            Release(false);
            S.Broken = true;
            S.Chip = false;
            S.InCage = false;
            S.Mode = Mode.Broken;
            Begin(Job.Rest);
            Tell(Cue.Down, Note.Broken);
            var go = Items.SpawnChip(S.Pos + Vector3.up * .45f);
            chip = go ? go.transform : null;
            if (!chip) S.Chip = true; // no part to carry: the crew is not punished for it
            Keep();
        }

        /// <summary>The chip counts as rescued while it lies in the truck.</summary>
        void WatchChip()
        {
            if (!chip || Time.time < chipAt) return;
            chipAt = Time.time + .4f;
            bool safe = Placement.InTruck(chip.position);
            if (safe == S.Chip) return;
            S.Chip = safe;
            Keep();
            dirty = true;
            if (safe) Tell(Cue.Latch, Note.ChipSafe, .5f);
        }

        // ---- Being handled ----

        void PickUp(int actor)
        {
            Release(true);
            prey = null;
            S.Carrier = actor;
            S.InCage = false;
            atDoor = false;
            SetMode(Mode.Carried);
            Begin(Job.Held);
            dirty = true;
            Tell(Cue.Pant);
        }

        void PutDown(PlayerAvatar player, Transform eye)
        {
            S.Carrier = 0;
            bool aimed = eye && S.HasCage && Vector3.Distance(eye.position, S.CageMiddle) < 3 &&
                Vector3.Angle(eye.forward, S.CageMiddle - eye.position) < 28;
            var from = player ? player.transform.position : S.Pos;
            var ahead = eye ? from + Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized * .7f : from;
            if (aimed)
            {
                S.DoorOpen = true;
                Into();
            }
            else if (Placement.Floor(ahead, 1.2f, out var at) || Placement.Floor(from, 3, out at)) S.Pos = at;
            else if (S.HasCage) Into();
            else S.Pos = Placement.Start;
            SetMode(Mode.Idle);
            Begin(Job.Rest);
            decideAt = Time.time + 2.5f;
            dirty = true;
        }

        void Into()
        {
            S.Pos = S.Bed;
            S.Yaw = S.CageYaw;
            S.InCage = true;
            atDoor = false;
            dirty = true;
        }

        void Whistle(Vector3 from)
        {
            S.Recalled = !S.Recalled;
            dirty = true;
            Tell(Cue.Whistle, S.Recalled ? Note.Recalled : Note.Working);
            if (S.InCage && !S.DoorOpen) return;
            if (job == Job.Flee || job == Job.Hide || job == Job.Eat) return;
            Release(true);
            prey = null;
            SetMode(Mode.Idle);
            Begin(S.Recalled && !AtHome ? Job.Home : Job.Rest);
        }

        /// <summary>A meal. False when there is no dog near enough or it is full.</summary>
        internal Note Meal(Vector3 from, int amount)
        {
            if (!Host || !Playing || !S.Works && !S.Off || !S.Shown || S.Corner || S.Carrier != 0 || Vector3.Distance(from, S.Pos) > 4) return Note.Missing;
            if (S.Food >= 95) return Note.Full;
            Release(true);
            prey = null;
            Face(from);
            SetMode(Mode.Eat);
            Begin(Job.Eat);
            bool woken = S.Off;
            S.Off = false;
            hunger = S.Left = 0;
            Feed(woken ? Rules.Woken(amount) - S.Food : amount);
            Tell(Cue.Crunch, woken ? Note.Woken : Note.Fed);
            return Note.Fed;
        }

        // ---- Walking ----

        void GoHome(float dt, float speed)
        {
            bool scared = job == Job.Flee;
            if (scared) SetMode(Mode.Flee);
            if (S.HasCage)
            {
                if (S.InCage || atDoor && !S.DoorOpen) { Home(scared); return; }
                if (atDoor)
                {
                    if (Glide(S.Bed, S.CageYaw + 180, speed, dt)) { S.InCage = true; atDoor = false; Home(scared); }
                    return;
                }
                int r = Walk(S.Doorstep, speed, .12f, dt);
                if (r > 0) { atDoor = true; if (!S.DoorOpen) { atDoor = false; Home(scared); } }
                if (r < 0) Home(scared);
                return;
            }
            if (Walk(Placement.Start, speed, 1, dt) != 0) Home(scared);
        }

        void Home(bool scared)
        {
            atDoor = false;
            if (S.InCage) S.Yaw = S.CageYaw;
            if (!scared) SetMode(Mode.Sit);
            Begin(scared ? Job.Hide : Job.Rest);
            dirty = true;
        }

        /// <summary>Straight line, for the way in and out of the cage.</summary>
        bool Glide(Vector3 to, float yaw, float speed, float dt)
        {
            if (S.Mode != Mode.Flee) SetMode(Mode.Walk);
            S.Yaw = Mathf.MoveTowardsAngle(S.Yaw, yaw, 420 * dt);
            if (Mathf.Abs(Mathf.DeltaAngle(S.Yaw, yaw)) > 60) return false;
            S.Pos = Vector3.MoveTowards(S.Pos, to, speed * dt);
            return (S.Pos - to).sqrMagnitude < .0004f;
        }

        bool Step(Vector3 to, float stop, float dt, Job then)
        {
            int r = Walk(to, Rules.Speed(S.Mood), stop, dt);
            if (r == 0 && Since < 40) return false;
            if (r <= 0) { SetMode(Mode.Idle); Begin(Job.Rest); return false; }
            Begin(then);
            return true;
        }

        /// <summary>1 arrived, 0 on its way, -1 no way there.</summary>
        int Walk(Vector3 to, float speed, float stop, float dt)
        {
            if (S.InCage)
            {
                if (!Glide(S.Doorstep, S.CageYaw, Mathf.Max(speed, 1.4f), dt)) return 0;
                S.InCage = false;
                dirty = true;
            }
            if (corners == null || (to - pathGoal).sqrMagnitude > .3f || Time.time > pathAt)
            {
                if (!Route(S.Pos, to, out corners)) { corners = null; return -1; }
                corner = 1;
                pathGoal = to;
                pathAt = Time.time + 2.5f;
            }
            if (Flat(to - S.Pos) <= stop) return 1;
            while (corner < corners.Length && Flat(corners[corner] - S.Pos) < .09f) corner++;
            if (corner >= corners.Length) return 1;
            SetMode(job == Job.Flee ? Mode.Flee : Mode.Walk);
            var way = Vector3.ProjectOnPlane(corners[corner] - S.Pos, Vector3.up);
            float want = Quaternion.LookRotation(way).eulerAngles.y, off = Mathf.Abs(Mathf.DeltaAngle(S.Yaw, want));
            S.Yaw = Mathf.MoveTowardsAngle(S.Yaw, want, (speed > 3 ? 620 : 380) * dt);
            float pace = speed * Mathf.Clamp01(1.25f - off / 75);
            var next = S.Pos + Vector3.ClampMagnitude(way, pace * dt);
            float height = Mathf.Lerp(S.Pos.y, corners[corner].y, way.magnitude < .01f ? 1 : Mathf.Clamp01(pace * dt / way.magnitude));
            if (Physics.Raycast(new Vector3(next.x, Mathf.Max(S.Pos.y, height) + .5f, next.z), Vector3.down, out var floor, 1.3f, Placement.Ground, QueryTriggerInteraction.Ignore)) height = floor.point.y;
            next.y = Mathf.Lerp(S.Pos.y, height, 1 - Mathf.Exp(-18 * dt));
            S.Pos = next;
            Doors(way.normalized);
            return 0;
        }

        /// <summary>
        /// It has no body to push with, so a door in its way is set swinging around its hinge, gently and once per
        /// passage. A door that has come off is left where it lies.
        /// </summary>
        float doorsAt;
        static readonly Collider[] touched = new Collider[24];
        readonly Dictionary<PhysGrabHinge, float> doors = new Dictionary<PhysGrabHinge, float>();
        void Doors(Vector3 way)
        {
            if (Time.time < doorsAt) return;
            doorsAt = Time.time + .12f;
            int n = Physics.OverlapSphereNonAlloc(S.Pos + way * .35f + Vector3.up * .4f, .4f, touched, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var hinge = touched[i].GetComponentInParent<PhysGrabHinge>();
                if (!hinge || hinge.dead || hinge.broken || !hinge.joint || doors.TryGetValue(hinge, out float again) && Time.time < again) continue;
                doors[hinge] = Time.time + 1.2f;
                var rb = hinge.GetComponent<Rigidbody>();
                if (!rb || rb.isKinematic || Mathf.Abs(hinge.joint.angle) > 55) continue;
                var axis = hinge.transform.TransformDirection(hinge.joint.axis).normalized;
                var pin = hinge.transform.TransformPoint(hinge.joint.anchor);
                float side = Vector3.Dot(Vector3.Cross(S.Pos + way * .4f + Vector3.up * .5f - pin, way), axis);
                if (Mathf.Abs(side) < .1f) continue;
                // Turning and moving together around the pin puts no strain on the hinge.
                var spin = axis * (Mathf.Sign(side) * 1.6f);
                rb.angularVelocity = spin;
                rb.linearVelocity = Vector3.Cross(spin, rb.worldCenterOfMass - pin);
            }
        }

        void Face(Vector3 at)
        {
            var d = Vector3.ProjectOnPlane(at - S.Pos, Vector3.up);
            if (d.sqrMagnitude > .001f) S.Yaw = Mathf.MoveTowardsAngle(S.Yaw, Quaternion.LookRotation(d).eulerAngles.y, 400 * Time.deltaTime);
        }

        internal static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        static float Length(Vector3[] c)
        {
            float sum = 0;
            for (int i = 1; i < c.Length; i++) sum += Vector3.Distance(c[i - 1], c[i]);
            return sum;
        }

        /// <summary>Low enough for the dog, not behind a wall, and a complete way to it.</summary>
        bool Reach(ValuableObject v, out Vector3[] c)
        {
            c = null;
            var at = Center(v);
            if (!Physics.Raycast(at + Vector3.up * .05f, Vector3.down, out var floor, 1.6f, Placement.Ground, QueryTriggerInteraction.Ignore) || floor.distance > 1.25f) return false;
            if (!NavMesh.SamplePosition(floor.point, out var spot, 1.1f, NavMesh.AllAreas) || at.y - spot.position.y > 1.2f || at.y - spot.position.y < -.3f) return false;
            if (Flat(spot.position - at) > .95f || Physics.Linecast(spot.position + Vector3.up * .5f, at, out var wall, Placement.Ground, QueryTriggerInteraction.Ignore) && wall.distance < Vector3.Distance(spot.position + Vector3.up * .5f, at) - .25f) return false;
            return Route(S.Pos, spot.position, out c);
        }

        bool Route(Vector3 from, Vector3 to, out Vector3[] c)
        {
            c = null;
            path ??= new NavMeshPath();
            if (S.InCage) from = S.Doorstep;
            if (!NavMesh.SamplePosition(from, out var a, 2, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, 1.6f, NavMesh.AllAreas)) return false;
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            c = path.corners;
            return c.Length >= 2 || (c = new[] { a.position, b.position }).Length == 2;
        }
    }
}
