using System.Collections.Generic;
using UnityEngine;

namespace CompanyPet
{
    /// <summary>The dog on this computer: follows the state, plays the animation, lights its tail.</summary>
    internal sealed class PetView
    {
        internal readonly Transform Root;
        internal readonly Age Age;
        readonly Shape shape;
        readonly Transform tilt;
        readonly Transform[] parts = new Transform[PetAnimator.Count];
        readonly Vector3[] places = new Vector3[PetAnimator.Count];
        readonly PetAnimator anim = new PetAnimator();
        readonly Material bulb, eyes;
        readonly Light lamp;
        readonly Transform[] wheels = new Transform[2];
        readonly Material lens;
        readonly Light beam;
        float swell = 1, swellSpeed;
        readonly GameObject tongue;
        GameObject meal;
        static readonly Color[] moods = { new Color(1, .08f, .05f), new Color(1, .42f, .05f), new Color(1, .82f, .2f), new Color(.2f, 1, .32f) };

        Vector3 shown, moved;
        float yaw, speed, stepAt, talkAt;
        bool placed;

        internal Vector3 Mouth => parts[(int)Part.Head].TransformPoint(new Vector3(0, .02f, .235f));
        internal Vector3 Middle => tilt.TransformPoint(new Vector3(0, .24f, .04f));
        internal Vector3 Shown => shown;

        /// <summary>from: the size it had just before, next to its new one. It grows into it.</summary>
        internal PetView(Age age, float from = 1)
        {
            Age = age;
            shape = Shape.Of(age);
            anim.Legs = shape.Legs;
            swell = from;
            Root = new GameObject("Company Pet") { hideFlags = HideFlags.DontSave }.transform;
            tilt = Model.Node("Tilt", Root, Vector3.zero);
            var made = Model.Build("pet", tilt);
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = made[((Part)i).ToString()];
                places[i] = parts[i].localPosition;
            }
            places[(int)Part.Body] += Vector3.up * .176f * (shape.Legs - 1);
            parts[(int)Part.Head].localScale = Vector3.one * shape.Head;
            parts[(int)Part.EarL].localScale = parts[(int)Part.EarR].localScale = Vector3.one * shape.Ears;
            parts[(int)Part.Tail].localScale = Vector3.one * shape.Tail;
            for (int i = (int)Part.LegFL; i < parts.Length; i += 2) parts[i].localScale = Vector3.one * shape.Legs;
            if (age == Age.Baby)
            {
                var cart = Wear("BabyWheels", tilt);
                wheels[0] = cart["WheelL"];
                wheels[1] = cart["WheelR"];
                Wear("BabyPatch", parts[(int)Part.Skull]);
            }
            if (age == Age.Adult)
            {
                Wear("AdultBody", parts[(int)Part.Body]);
                Wear("AdultHead", parts[(int)Part.Head]);
                var glass = Wear("AdultSkull", parts[(int)Part.Skull])["AdultLens"];
                lens = Model.Copy("ages", .8f);
                lens.EnableKeyword("_EMISSION");
                glass.GetComponent<Renderer>().sharedMaterial = lens;
                beam = Model.Node("Beam", glass, new Vector3(0, 0, .03f)).gameObject.AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.transform.localRotation = Quaternion.Euler(12, 0, 0);
                beam.color = new Color(1, .86f, .6f);
                beam.range = 8;
                beam.spotAngle = 62;
                beam.innerSpotAngle = 20;
                beam.shadows = LightShadows.None;
            }
            tongue = parts[(int)Part.Tongue].gameObject;
            eyes = Model.Copy("pet", .85f);
            foreach (var p in new[] { Part.PupilL, Part.PupilR }) parts[(int)p].GetComponent<Renderer>().sharedMaterial = eyes;
            bulb = Model.Copy("pet", .8f);
            bulb.mainTexture = null;
            bulb.EnableKeyword("_EMISSION");
            parts[(int)Part.Bulb].GetComponent<Renderer>().sharedMaterial = bulb;
            lamp = Model.Node("Lamp", parts[(int)Part.Bulb], new Vector3(0, .03f, 0)).gameObject.AddComponent<Light>();
            lamp.range = 1.5f;
            lamp.shadows = LightShadows.None;
        }

        /// <summary>A piece of tools/blender/ages.py on the part it was modelled for.</summary>
        static Dictionary<string, Transform> Wear(string piece, Transform on)
        {
            var made = Model.Build("ages", on, piece);
            made[piece].localPosition = Vector3.zero;
            return made;
        }

        internal void Destroy()
        {
            if (lens) Object.Destroy(lens);
            Object.Destroy(bulb);
            Object.Destroy(eyes);
            if (Root) Object.Destroy(Root.gameObject);
        }

        internal void Pet() => anim.Pet();

        internal void Draw(PetState s, Vector3 target, float targetYaw, float dt, bool holding)
        {
            if (!placed || (target - shown).sqrMagnitude > 9) { placed = true; shown = moved = target; yaw = targetYaw; }
            bool carried = s.Mode == Mode.Carried;
            float follow = carried ? 30 : Manager.Host ? 40 : 11;
            shown = Vector3.Lerp(shown, target, 1 - Mathf.Exp(-follow * dt));
            yaw = Mathf.LerpAngle(yaw, targetYaw, 1 - Mathf.Exp(-(carried ? 18 : 12) * dt));
            float now = dt > 0 ? Vector3.ProjectOnPlane(shown - moved, Vector3.up).magnitude / dt : 0;
            moved = shown;
            speed = Mathf.Lerp(speed, now, 1 - Mathf.Exp(-9 * dt));

            anim.Mode = s.Mode == Mode.Walk && speed < .12f ? Mode.Idle : s.Mode;
            anim.Mood = s.Mood;
            anim.Food = s.Percent;
            anim.Speed = speed / shape.Size; // small legs run
            anim.Holding = holding;
            Look(s, dt);
            anim.Step(Mathf.Min(dt, .1f));

            for (int i = 0; i < parts.Length; i++)
            {
                var j = anim.Joints[i];
                parts[i].localPosition = places[i] + Vector3.up * j.Py;
                parts[i].localRotation = Quaternion.AngleAxis(j.Y, Vector3.up) * Quaternion.AngleAxis(j.X, Vector3.right) * Quaternion.AngleAxis(j.Z, Vector3.forward);
            }
            if (tongue.activeSelf != anim.Tongue) tongue.SetActive(anim.Tongue);
            // A birthday: it springs to its new size.
            swellSpeed += ((1 - swell) * 90 - swellSpeed * 7) * Mathf.Min(dt, .03f);
            swell = Mathf.Clamp(swell + swellSpeed * Mathf.Min(dt, .03f), .3f, 2);
            Root.localScale = Vector3.one * (shape.Size * swell);
            Root.SetPositionAndRotation(shown, Quaternion.Euler(0, yaw, 0));
            if (wheels[0])
            {
                float roll = now * dt / (.047f * shape.Size) * Mathf.Rad2Deg;
                foreach (var w in wheels) w.Rotate(Mathf.Min(roll, 60), 0, 0, Space.Self);
            }
            tilt.localPosition = new Vector3(0, .125f * anim.RootRoll / 94, 0);
            tilt.localRotation = Quaternion.AngleAxis(anim.RootRoll, Vector3.forward);

            var color = moods[(int)anim.Mood];
            bulb.color = Color.Lerp(new Color(.25f, .25f, .27f), color, .35f + .65f * anim.Glow);
            bulb.SetColor("_EmissionColor", color * (.95f * anim.Glow));
            lamp.color = color;
            lamp.intensity = 1.1f * anim.Glow;
            if (beam)
            {
                float lit = anim.Glow > 0 && !s.Corner ? 1 : 0;
                beam.intensity = 1.5f * lit;
                lens.SetColor("_EmissionColor", new Color(1, .8f, .45f) * (.9f * lit));
            }

            Meal(s.Mode == Mode.Eat);
            Steps(s, dt);
        }

        /// <summary>The bag it is eating from, lying open under its nose.</summary>
        void Meal(bool eating)
        {
            if (eating == (meal != null)) return;
            if (!eating) { Object.Destroy(meal); meal = null; return; }
            var t = Model.Node("Meal", Root, new Vector3(.02f, .062f / shape.Size, .5f + .06f / shape.Size));
            t.localScale = Vector3.one / shape.Size;
            t.localRotation = Quaternion.Euler(-90, 0, 0);
            meal = t.gameObject;
            Model.Build("props", t, "Bag");
        }

        /// <summary>It looks at the nearest player, unless it is busy.</summary>
        void Look(PetState s, float dt)
        {
            float turn = 0, nod = 0;
            if (s.Mode == Mode.Idle || s.Mode == Mode.Sit)
            {
                var best = 6.5f;
                Vector3 at = default;
                foreach (var p in SemiFunc.PlayerGetAll())
                {
                    if (!p || p.isDisabled || p.deadSet) continue;
                    var eye = p.PlayerVisionTarget ? p.PlayerVisionTarget.VisionTransform.position : p.transform.position + Vector3.up;
                    float d = Vector3.Distance(eye, shown);
                    if (d < best) { best = d; at = eye; }
                }
                if (best < 6.5f)
                {
                    var d = Quaternion.Euler(0, -yaw, 0) * (at - shown - Vector3.up * .35f);
                    float angle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    if (Mathf.Abs(angle) < 115)
                    {
                        turn = Mathf.Clamp(angle, -58, 58);
                        nod = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -30, 18);
                    }
                }
            }
            if (s.InCage && s.Nest.Bed == Bed.Kennel) // its head stays clear of the doorway
            {
                turn = Mathf.Clamp(turn, -35, 35);
                nod = Mathf.Clamp(nod, -22, 15);
            }
            anim.LookYaw = Mathf.Lerp(anim.LookYaw, turn, 1 - Mathf.Exp(-6 * dt));
            anim.LookPitch = Mathf.Lerp(anim.LookPitch, nod, 1 - Mathf.Exp(-6 * dt));
        }

        /// <summary>Paws on the floor, and what it says to itself.</summary>
        void Steps(PetState s, float dt)
        {
            if ((s.Mode == Mode.Walk || s.Mode == Mode.Flee || s.Mode == Mode.Charge) && speed > .4f)
            {
                stepAt -= dt * Mathf.Clamp(speed, 1, 4);
                if (stepAt <= 0) { stepAt = .42f; Sfx.Play(Cue.Step, shown, .5f, Sfx.Pitch(Cue.Step, Age)); }
            }
            if (Time.time < talkAt) return;
            bool first = talkAt == 0;
            talkAt = Time.time + (s.Food == 0 ? Random.Range(6f, 11f) : Random.Range(14f, 30f));
            if (first || s.Broken || s.Off) return;
            if (s.Mode == Mode.Idle || s.Mode == Mode.Sit || s.Mode == Mode.Walk)
            {
                var cue = anim.Mood >= Mood.Fine ? Cue.Pant : Cue.Whine;
                Sfx.Play(cue, shown, .6f, Sfx.Pitch(cue, Age));
            }
        }
    }
}
