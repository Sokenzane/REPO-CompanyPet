using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace CompanyPet
{
    /// <summary>Free floor for the cage and for the dog's paws. Host only.</summary>
    internal static class Placement
    {
        const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;
        internal static int Ground => LayerMask.GetMask("Default");
        static int Things => LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject");
        static readonly Collider[] found = new Collider[16];

        /// <summary>Where the crew starts, on the floor: the game's own marker floats 1.6 m above it.</summary>
        internal static Vector3 Start
        {
            get
            {
                if (TruckSafetySpawnPoint.instance)
                {
                    var marker = TruckSafetySpawnPoint.instance.transform.position;
                    return Physics.Raycast(marker, Vector3.down, out var floor, 4, Ground, Ignore) ? floor.point : marker + Vector3.down * 1.58f;
                }
                var truck = LevelGenerator.Instance ? LevelGenerator.Instance.LevelPathTruck : null;
                return truck ? truck.transform.position : PlayerAvatar.instance.transform.position;
            }
        }

        static bool Room(Vector3 at, float radius, bool extraction)
        {
            int n = Physics.OverlapSphereNonAlloc(at, radius, found, LayerMask.GetMask("RoomVolume"), QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var room = found[i].GetComponent<RoomVolume>();
                if (!room) room = found[i].GetComponentInParent<RoomVolume>();
                if (room && (extraction ? room.Extraction : room.Truck)) return true;
            }
            return false;
        }

        internal static bool InTruck(Vector3 at) => Room(at + Vector3.up * .2f, .05f, false);
        /// <summary>Clear of every extraction point, with room for what falls from the mouth.</summary>
        internal static bool Outside(Vector3 at) => !Room(at + Vector3.up * .3f, .85f, true);

        /// <summary>Walkable floor near a point.</summary>
        internal static bool Floor(Vector3 near, float range, out Vector3 at)
        {
            at = near;
            if (!NavMesh.SamplePosition(near, out var hit, range, NavMesh.AllAreas)) return false;
            at = hit.position;
            if (Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out var floor, 1, Ground, Ignore)) at.y = floor.point.y;
            return true;
        }

        /// <summary>The nearest side of something the dog can walk to.</summary>
        internal static bool Beside(Vector3 middle, Vector3 from, float distance, bool extraction, out Vector3 at)
        {
            at = default;
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out var start, 2, NavMesh.AllAreas)) return false;
            foreach (float r in new[] { distance, distance * 1.35f })
                foreach (var p in Enumerable.Range(0, 16).Select(i => middle + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * r).OrderBy(p => (p - from).sqrMagnitude))
                {
                    if (!Floor(p, .8f, out var spot) || Manager.Flat(spot - middle) < distance * .8f || Mathf.Abs(spot.y - middle.y) > 1.6f || !Outside(spot)) continue;
                    if (!NavMesh.CalculatePath(start.position, spot, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    at = spot;
                    return true;
                }
            return false;
        }

        /// <summary>
        /// The place each bed has at the back of the truck, or another one along the back wall when something lies there.
        /// Every start room uses the same truck, with the marker at the same place in it: its right side points to the big door.
        /// </summary>
        static bool Back(Nest nest, out Vector3 pos, out float yaw)
        {
            pos = default;
            yaw = 0;
            if (!TruckSafetySpawnPoint.instance) return false;
            var marker = TruckSafetySpawnPoint.instance.transform;
            var door = Vector3.ProjectOnPlane(marker.right, Vector3.up).normalized;
            foreach (float side in new[] { nest.Side, .95f, -.42f, .3f })
            {
                bool own = side == nest.Side;
                var turn = Quaternion.LookRotation(door) * Quaternion.Euler(0, own ? nest.Turn : 0, 0);
                if (!At(side, own ? nest.Back : Mathf.Min(nest.Back, 5.6f), out var spot) || !Fits(spot, turn, nest)) continue;
                pos = spot;
                yaw = turn.eulerAngles.y;
                return true;
            }
            return false;
        }

        /// <summary>The truck's floor, from its marker: metres to the counter's side and to the back wall. Looks from below the counter.</summary>
        static bool At(float side, float back, out Vector3 at)
        {
            var marker = TruckSafetySpawnPoint.instance.transform;
            at = marker.position - Vector3.ProjectOnPlane(marker.right, Vector3.up).normalized * back + Vector3.ProjectOnPlane(marker.forward, Vector3.up).normalized * side;
            at.y = Start.y + .7f;
            if (!Physics.Raycast(at, Vector3.down, out var floor, 1, Ground, Ignore) || !InTruck(floor.point)) return false;
            at = floor.point;
            return true;
        }

        /// <summary>
        /// The upgrade kit: in the middle of the back wall, seen from the whole truck. Otherwise beside the bed, and at worst at its door.
        /// </summary>
        internal static void Kit(PetState s, out Vector3 pos, out float yaw)
        {
            bool Free(Vector3 at, Quaternion turn) => !Physics.CheckBox(at + Vector3.up * .22f, new Vector3(.19f, .15f, .16f), turn, Things, Ignore);
            if (TruckSafetySpawnPoint.instance)
            {
                var turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(TruckSafetySpawnPoint.instance.transform.right, Vector3.up));
                yaw = turn.eulerAngles.y;
                foreach (float side in new[] { .25f, .05f, -.2f, -.6f, 1.1f })
                    if (At(side, 5.88f, out pos) && Free(pos, turn)) return;
            }
            yaw = s.HasCage ? s.CageYaw : 0;
            var home = s.HasCage ? s.Cage : Start;
            var face = Quaternion.Euler(0, yaw, 0);
            foreach (float x in new[] { -1f, 1f })
            {
                pos = home + face * new Vector3(x * (s.Nest.W + .3f), 0, .1f);
                if (Free(pos, face) && Physics.Raycast(pos + Vector3.up * .3f, Vector3.down, out var floor, .6f, Ground, Ignore)) { pos = floor.point; return; }
            }
            pos = s.HasCage ? s.Doorstep + face * Vector3.right * .4f : Start;
        }

        /// <summary>The dog's bed: in the truck, or on the shop's floor for the pet corner. Against a wall when possible.</summary>
        internal static bool Find(bool corner, bool anywhere, Nest nest, out Vector3 pos, out float yaw)
        {
            Doors.Find();
            if (!corner && Back(nest, out pos, out yaw)) return true;
            pos = default;
            yaw = 0;
            var start = Start;
            var lane = TruckSafetySpawnPoint.instance ? TruckSafetySpawnPoint.instance.transform.forward : Vector3.zero;
            var away = new List<(Vector3 at, float distance)>();
            void Avoid<T>(float distance) where T : Component
            {
                foreach (var c in Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) away.Add((c.transform.position, distance));
            }
            Avoid<SpawnPoint>(.6f);
            Avoid<ChargingStation>(1.1f);
            Avoid<TruckDoor>(corner ? 3.2f : 2.8f);
            if (corner)
            {
                Avoid<ShopKeycardDoor>(1.8f);
                Avoid<ShopKeeper>(2.4f);
                foreach (var e in RoundDirector.instance.extractionPointList) if (e) away.Add((e.transform.position, 2.8f));
                // The other Sokenzane mods' ways in: the casino's hatch and the trophy room's poster.
                foreach (string name in new[] { "HatchFrame", "VeilWood", "VeilStone", "FloorSign" })
                {
                    var other = GameObject.Find(name);
                    if (other) away.Add((other.transform.position, 1.9f));
                }
            }

            var centers = new List<Vector3> { start };
            if (corner)
            {
                var points = SemiFunc.LevelPointsGetAll();
                if (points != null) centers.AddRange(points.Where(p => p && !p.Truck).Select(p => p.transform.position).Where(p => Mathf.Abs(p.y - start.y) < 1.5f && (p - start).magnitude < 24).OrderBy(p => (p - start).sqrMagnitude).Take(4));
            }
            var tried = new HashSet<(int, int)>();
            var path = new NavMeshPath();
            bool ways = NavMesh.SamplePosition(start, out var from, 4, NavMesh.AllAreas);
            const float Grid = .34f;
            int reach = corner ? 23 : 11; // a shop module is 15 m wide
            var options = new List<(float score, Vector3 at, float yaw)>();
            foreach (var c in centers)
                for (int x = -reach; x <= reach; x++)
                    for (int z = -reach; z <= reach; z++)
                    {
                        var p = c + new Vector3(x * Grid, .8f, z * Grid);
                        if (!tried.Add((Mathf.RoundToInt(p.x / Grid), Mathf.RoundToInt(p.z / Grid)))) continue;
                        if (!Physics.Raycast(p, Vector3.down, out var floor, 2, Ground, Ignore) || floor.normal.y < .98f) continue;
                        var at = floor.point;
                        if (InTruck(at) == corner || away.Any(a => Manager.Flat(at - a.at) < a.distance && Mathf.Abs(at.y - a.at.y) < 4)) continue;
                        if (Physics.CheckBox(at + Vector3.up * (.07f + nest.H / 2), new Vector3(nest.W, nest.H / 2, nest.W), Quaternion.identity, Things, Ignore)) continue;
                        if (!corner && Mathf.Abs(Vector3.Dot(at - start, lane)) < 1) continue; // the way through the truck
                        for (int a = 0; a < 8; a++)
                        {
                            var turn = Quaternion.Euler(0, a * 45, 0);
                            // In the shop only a real wall will do: the back of a shelf hides what is for sale.
                            if (corner && !Physics.Raycast(at + Vector3.up * 2.6f, turn * Vector3.back, .9f, Ground, Ignore)) continue;
                            bool wall = Physics.Raycast(at + Vector3.up * .4f, turn * Vector3.back, out var back, nest.D + .45f, Ground, Ignore);
                            if (corner && !wall || !Fits(at, turn, nest)) continue;
                            var put = at;
                            if (wall && back.distance > nest.D + .1f && Fits(at + turn * Vector3.back * (back.distance - nest.D - .07f), turn, nest)) put = at + turn * Vector3.back * (back.distance - nest.D - .07f);
                            float score = (wall ? 3 + (Mathf.Abs(Vector3.Dot(back.normal, turn * Vector3.forward)) > .98f ? 2 : 0) : 0) - Manager.Flat(put - start) * (corner ? .16f : .1f);
                            if (Physics.Raycast(put + Vector3.up * .4f, turn * Vector3.right, .6f, Ground, Ignore) || Physics.Raycast(put + Vector3.up * .4f, turn * Vector3.left, .6f, Ground, Ignore)) score += 1;
                            if (corner && Physics.CheckBox(put + turn * Vector3.forward * 1.3f + Vector3.up * .6f, new Vector3(.5f, .5f, .8f), turn, Things, Ignore)) score -= 1.5f;
                            options.Add((score, put, a * 45));
                        }
                    }
            foreach (var o in options.OrderByDescending(o => o.score).Take(24))
            {
                var front = o.at + Quaternion.Euler(0, o.yaw, 0) * nest.Step;
                if (ways && (!NavMesh.SamplePosition(front, out var to, .5f, NavMesh.AllAreas) || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)) continue;
                pos = o.at;
                yaw = o.yaw;
                return true;
            }
            if (!anywhere || options.Count == 0) return false;
            var best = options.OrderByDescending(o => o.score).First(); // some trucks and shops have gaps in their walkable map
            pos = best.at;
            yaw = best.yaw;
            return true;
        }

        /// <summary>Room for the bed and for the dog in front of it, on level floor.</summary>
        static bool Fits(Vector3 at, Quaternion turn, Nest nest)
        {
            float w = nest.W, d = nest.D, reach = Mathf.Max(.2f, nest.Step.z - d);
            if (Doors.Hit(at, turn, new Vector3(w, nest.H / 2, d))) return false;
            if (Physics.CheckBox(at + Vector3.up * (.07f + nest.H / 2), new Vector3(w + .02f, nest.H / 2, d + .03f), turn, Things, Ignore)) return false;
            if (Physics.CheckBox(at + turn * new Vector3(0, .37f, d + .06f + reach / 2), new Vector3(Mathf.Min(w, .34f), .28f, reach / 2), turn, Things, Ignore)) return false;
            foreach (var c in new[] { new Vector3(-w, 0, -d), new Vector3(w, 0, -d), new Vector3(-w, 0, d), new Vector3(w, 0, d), nest.Step })
                if (!Physics.Raycast(at + turn * c + Vector3.up * .2f, Vector3.down, out var h, .3f, Ground, Ignore) || Mathf.Abs(h.point.y - at.y) > .04f) return false;
            return true;
        }
    }
}
