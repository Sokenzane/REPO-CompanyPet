using System.Collections.Generic;
using UnityEngine;

namespace CompanyPet
{
    /// <summary>
    /// Keeps fixed objects out of the way of the game's hinged doors. Doors swing both ways, so the whole circle
    /// around the hinge counts. The same file is in every Sokenzane mod that puts something in a level or a shop.
    /// </summary>
    internal static class Doors
    {
        const float Margin = .08f, Longest = 4;
        struct Door { internal Vector3 Pin; internal float Reach, Low, High; }
        static readonly List<Door> doors = new List<Door>();
        /// <summary>Spots given up since the last Find.</summary>
        internal static int Refused;

        /// <summary>Lists the doors still on their hinges. Host only: the other players' copies have no joint.</summary>
        internal static void Find()
        {
            doors.Clear();
            Refused = 0;
            foreach (var h in Object.FindObjectsByType<PhysGrabHinge>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!h || h.dead || h.broken || !h.joint) continue;
                if (Mathf.Abs(h.transform.TransformDirection(h.joint.axis).normalized.y) < .7f) continue; // lids and hatches
                var d = new Door { Pin = h.transform.TransformPoint(h.joint.anchor), Low = float.MaxValue, High = float.MinValue };
                foreach (var c in h.GetComponentsInChildren<Collider>())
                {
                    if (c.isTrigger || !c.enabled) continue;
                    d.Low = Mathf.Min(d.Low, c.bounds.min.y);
                    d.High = Mathf.Max(d.High, c.bounds.max.y);
                    // Corners in the collider's own space: world bounds are too wide for a door at an angle.
                    bool local = true;
                    Bounds box;
                    if (c is BoxCollider b) box = new Bounds(b.center, b.size);
                    else if (c is MeshCollider m && m.sharedMesh) box = m.sharedMesh.bounds;
                    else { box = c.bounds; local = false; }
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = box.center + new Vector3((i & 1) == 0 ? -box.extents.x : box.extents.x,
                            (i & 2) == 0 ? -box.extents.y : box.extents.y, (i & 4) == 0 ? -box.extents.z : box.extents.z);
                        if (local) corner = c.transform.TransformPoint(corner);
                        d.Reach = Mathf.Max(d.Reach, new Vector2(corner.x - d.Pin.x, corner.z - d.Pin.z).magnitude);
                    }
                }
                d.Reach = Mathf.Min(d.Reach, Longest);
                if (d.Reach > 0) doors.Add(d);
            }
        }

        /// <summary>Would a door hit a box standing on the floor at this spot? Half is half its size.</summary>
        internal static bool Hit(Vector3 floor, Quaternion turn, Vector3 half)
        {
            foreach (var d in doors)
            {
                if (d.High < floor.y + .02f || d.Low > floor.y + half.y * 2) continue;
                var pin = Quaternion.Inverse(turn) * (d.Pin - floor);
                if (!Swept(pin.x, pin.z, half.x, half.z, d.Reach + Margin)) continue;
                Refused++;
                return true;
            }
            return false;
        }

        /// <summary>Does a circle around (x, z) touch the rectangle centred on zero?</summary>
        internal static bool Swept(float x, float z, float halfX, float halfZ, float radius)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x) - halfX), dz = Mathf.Max(0, Mathf.Abs(z) - halfZ);
            return dx * dx + dz * dz < radius * radius;
        }
    }
}
