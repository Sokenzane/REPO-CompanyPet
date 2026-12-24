using System.Collections.Generic;
using UnityEngine;

namespace CompanyPet
{
    /// <summary>The dog on this computer: follows the state, plays the animation, lights its tail.</summary>
    internal sealed class PetView
    {
        internal readonly Transform Root;
        readonly Transform tilt;
        readonly Transform[] parts = new Transform[PetAnimator.Count];
        readonly Vector3[] places = new Vector3[PetAnimator.Count];
        readonly PetAnimator anim = new PetAnimator();
        readonly Material bulb, eyes;
        readonly Light lamp;
        readonly GameObject tongue;
        GameObject meal;
        static readonly Color[] moods = { new Color(1, .08f, .05f), new Color(1, .42f, .05f), new Color(1, .82f, .2f), new Color(.2f, 1, .32f) };

        Vector3 shown, moved;
        float yaw, speed, stepAt, talkAt;
        bool placed;

        internal Vector3 Mouth => parts[(int)Part.Head].TransformPoint(new Vector3(0, .02f, .235f));
        internal Vector3 Middle => tilt.TransformPoint(new Vector3(0, .24f, .04f));
        internal Vector3 Shown => shown;

        internal PetView()
        {
            Root = new GameObject("Company Pet") { hideFlags = HideFlags.DontSave }.transform;
            tilt = Model.Node("Tilt", Root, Vector3.zero);
            var made = Model.Build("pet", tilt);
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = made[((Part)i).ToString()];
                places[i] = parts[i].localPosition;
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

        internal void Destroy()
        {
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
            anim.Mood = Rules.MoodOf(s.Food);
            anim.Food = s.Food;
            anim.Speed = speed;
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
            Root.SetPositionAndRotation(shown, Quaternion.Euler(0, yaw, 0));
            tilt.localPosition = new Vector3(0, .125f * anim.RootRoll / 94, 0);
            tilt.localRotation = Quaternion.AngleAxis(anim.RootRoll, Vector3.forward);

            var color = moods[(int)anim.Mood];
            bulb.color = Color.Lerp(new Color(.25f, .25f, .27f), color, .35f + .65f * anim.Glow);
            bulb.SetColor("_EmissionColor", color * (.95f * anim.Glow));
            lamp.color = color;
            lamp.intensity = 1.1f * anim.Glow;

            Meal(s.Mode == Mode.Eat);
            Steps(s, dt);
        }

        /// <summary>The bag it is eating from, lying open under its nose.</summary>
        void Meal(bool eating)
        {
            if (eating == (meal != null)) return;
            if (!eating) { Object.Destroy(meal); meal = null; return; }
            var t = Model.Node("Meal", Root, new Vector3(.02f, .062f, .56f));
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
            anim.LookYaw = Mathf.Lerp(anim.LookYaw, turn, 1 - Mathf.Exp(-6 * dt));
            anim.LookPitch = Mathf.Lerp(anim.LookPitch, nod, 1 - Mathf.Exp(-6 * dt));
        }

        /// <summary>Paws on the floor, and what it says to itself.</summary>
        void Steps(PetState s, float dt)
        {
            if ((s.Mode == Mode.Walk || s.Mode == Mode.Flee) && speed > .4f)
            {
                stepAt -= dt * Mathf.Clamp(speed, 1, 4);
                if (stepAt <= 0) { stepAt = .42f; Sfx.Play(Cue.Step, shown, .5f); }
            }
            if (Time.time < talkAt) return;
            bool first = talkAt == 0;
            talkAt = Time.time + (s.Food == 0 ? Random.Range(6f, 11f) : Random.Range(14f, 30f));
            if (first || s.Broken || s.Off) return;
            if (s.Mode == Mode.Idle || s.Mode == Mode.Sit || s.Mode == Mode.Walk)
                Sfx.Play(anim.Mood >= Mood.Fine ? Cue.Pant : Cue.Whine, shown, .6f);
        }
    }
}
