using System;

namespace CompanyPet
{
    internal enum Mode { Idle, Sit, Walk, Flee, Grab, Dig, Eat, Bite, Hide, Broken, Carried, Off, Growl, Charge }

    internal enum Part
    {
        Body, Head, Skull, LidL, LidR, PupilL, PupilR, EarL, EarR, Tongue, Tail, Bulb, Needle,
        LegFL, ShinFL, LegBL, ShinBL, LegFR, ShinFR, LegBR, ShinBR
    }

    /// <summary>Rotation in degrees (Unity order: Y, then X, then Z) and a height in metres over the part's own place.</summary>
    internal struct Joint { public float X, Y, Z, Py; }

    /// <summary>
    /// Every movement of the dog, computed from what it does. No Unity in here: tools/anim renders the same
    /// numbers in Blender, so the poses can be checked without the game.
    /// Positive X tips the front down, positive Y turns right, positive Z leans left.
    /// </summary>
    internal sealed class PetAnimator
    {
        internal const int Count = 21;
        internal readonly Joint[] Joints = new Joint[Count];

        // What the dog is doing, set before each Step.
        internal Mode Mode;
        internal Mood Mood = Mood.Fine;
        internal float Speed, Food = 70 /* percent */, LookYaw, LookPitch;
        internal bool Holding;
        /// <summary>Length of the legs next to the young dog's.</summary>
        internal float Legs = 1;

        // Results that are not joints.
        internal bool Tongue;
        internal float Glow;

        const float Hip = .176f, Shin = .1f, Thigh = .076f;
        static readonly float[] LegZ = { .092f, -.088f, .092f, -.088f };

        float time, phase, modeTime, petted, blinkAt = 2, blink, ear, earSpeed, tailLag;
        Mode last;

        // Smoothed pose values.
        float bodyY, bodyPitch, bodyRoll, headPitch, headYaw, headRoll, jaw, lid, lidTilt, earDrop, tailPitch, wag, gait, rootRoll, tremble, needle = -40;

        internal void Pet() => petted = 1.6f;
        internal float RootRoll => rootRoll;

        static float Sin(float x) => (float)Math.Sin(x);
        static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;
        const float Turn = (float)(Math.PI * 2), Deg = (float)(180 / Math.PI);

        static void Ease(ref float value, float target, float rate, float dt) => value += (target - value) * (1 - (float)Math.Exp(-rate * dt));

        internal void Step(float dt)
        {
            time += dt;
            if (Mode != last) { last = Mode; modeTime = 0; }
            modeTime += dt;
            petted = Math.Max(0, petted - dt);
            bool happy = Mood == Mood.Happy || petted > 0, starving = Mood == Mood.Starving && petted <= 0, hungry = Mood == Mood.Hungry && petted <= 0;

            // Targets for a dog standing still.
            float by = -.006f + .003f * Sin(time * 2.4f), bp = 0, br = 0;
            float hp = LookPitch, hy = LookYaw, hr = 0, open = 4 + 1.5f * Sin(time * 2.4f);
            float eyes = happy ? 48 : hungry ? 6 : starving ? -14 : 22, tilt = hungry || starving ? 6 : 0;
            float drop = happy ? -14 : hungry ? 8 : starving ? 22 : 0;
            float tp = happy ? -14 : hungry ? 22 : starving ? 46 : 0, wagSize = happy ? 34 : hungry ? 4 : starving ? 0 : 12, wagRate = happy ? 17 : 8;
            float moving = 0, roll = 0, shake = 0;
            bool out_ = happy;
            if (starving) hp += 14;
            if (hungry) hp += 6;

            switch (Mode)
            {
                case Mode.Walk:
                    moving = Clamp(Speed / 1.2f, 0, 1);
                    if (!starving && !hungry) hp -= 3;
                    break;
                case Mode.Flee:
                    moving = 1.25f;
                    hp = -4; hy = 0; open = 20 + 6 * Sin(time * 22); eyes = 62; tilt = -10; drop = -30; tp = 58; wagSize = 0;
                    out_ = false;
                    break;
                case Mode.Sit:
                    bp = -31; by = -.048f; hp += 9;
                    hr = happy ? 12 * Sin(time * .9f) : 0;
                    break;
                case Mode.Grab:
                    bp = 13; by = -.028f; hp = 20; hy = 0;
                    open = modeTime < .3f ? 34 : 14;
                    wagSize = 26; wagRate = 18;
                    out_ = false;
                    break;
                case Mode.Dig:
                    bp = 17 + 4 * Sin(time * 15); by = -.034f; hp = 16; hy = 10 * Sin(time * 5); open = 7;
                    wagSize = 38; wagRate = 20; tp = -22;
                    out_ = false;
                    break;
                case Mode.Eat:
                    bp = 11; by = -.024f; hp = 25; hy = 4 * Sin(time * 7); hr = 5 * Sin(time * 6);
                    open = 12 + 12 * Sin(time * 19);
                    eyes = 30; wagSize = 30; wagRate = 19;
                    out_ = false;
                    break;
                case Mode.Bite:
                    bp = 9; by = -.02f; hp = 16; hy = 16 * Sin(time * 21); hr = 9 * Sin(time * 21 + 1);
                    open = 15 + 4 * Sin(time * 30); eyes = 2; tilt = 14; drop = 24; tp = 5; wagSize = 0;
                    out_ = false;
                    break;
                case Mode.Hide:
                    bp = 3; by = -.052f; hp = 17; hy = 14 * Sin(time * 1.7f); open = 2; eyes = 58; tilt = -8; drop = 30; tp = 60; wagSize = 0;
                    shake = 1;
                    out_ = false;
                    break;
                case Mode.Growl:
                    bp = 6; by = -.022f; hp = 5 + 1.5f * Sin(time * 3); hy = LookYaw * .5f; open = 11 + 3 * Sin(time * 38); eyes = 6; tilt = 17; drop = 18; tp = -20; wagSize = 0;
                    shake = .55f;
                    out_ = false;
                    break;
                case Mode.Charge:
                    moving = 1.25f;
                    hp = 2; hy = 0; open = 30; eyes = 14; tilt = 17; drop = 24; tp = -8; wagSize = 0;
                    out_ = false;
                    break;
                case Mode.Off:
                    bp = 2; by = -.054f; hp = 36; hy = 12; hr = 9; open = 1; eyes = -62; tilt = 0; drop = 26; tp = 62; wagSize = 0;
                    out_ = false;
                    break;
                case Mode.Carried:
                    by = 0; bp = -5; wagSize = Math.Max(wagSize, 20); hp += 4;
                    break;
                case Mode.Broken:
                    roll = 94; by = 0; bp = 0; hp = 10; hy = 6; hr = 0; open = 24; eyes = -30; tilt = 0; drop = 10; tp = 30; wagSize = 0;
                    out_ = true;
                    break;
            }
            if (Holding) { open = 19; out_ = false; hp -= 7; }
            Tongue = out_;

            Ease(ref gait, moving, 10, dt);
            bool gallop = Mode == Mode.Flee || Mode == Mode.Charge;
            float rate = gallop ? 3.3f : Clamp(1.1f + Speed * .85f, 1.1f, 3.4f);
            if (gait > .02f) phase = (phase + dt * rate) % 1;
            float a = phase * Turn;
            float bob = gait * (gallop ? .022f * Sin(a) : .008f * Sin(2 * a)), pitchBob = gait * (gallop ? 8 * Sin(a + 1.2f) : 1.6f * Sin(2 * a + .8f));
            // Legs swing at full length: the body rises a little so that the paws clear the floor.
            float rise = gait * (gallop ? .038f : .013f);
            if (starving || hungry) { bob *= .5f; if (Mode != Mode.Sit) by -= (starving ? .022f : .010f) * (1 - .85f * Math.Min(gait, 1)); }

            // Short legs have less room to fold and to stretch.
            float small = Math.Min(1, Legs);
            bob *= small; pitchBob *= small; rise *= Legs;
            Ease(ref bodyY, by * small, 9, dt);
            Ease(ref bodyPitch, bp * small, 9, dt);
            Ease(ref bodyRoll, br, 9, dt);
            Ease(ref headPitch, hp, 11, dt);
            Ease(ref headYaw, hy, 8, dt);
            Ease(ref headRoll, hr, 7, dt);
            Ease(ref jaw, open, 24, dt);
            Ease(ref lid, eyes, 10, dt);
            Ease(ref lidTilt, tilt, 8, dt);
            Ease(ref earDrop, drop, 8, dt);
            Ease(ref tailPitch, tp, 7, dt);
            Ease(ref wag, wagSize, 6, dt);
            Ease(ref rootRoll, roll, 6, dt);
            Ease(ref tremble, shake, 5, dt);
            // Dial: -108 is a full stomach on the right, +112 an empty one.
            Ease(ref needle, 112 - 220 * Clamp(Food / 100f, 0, 1), 3, dt);

            // Ears lag behind the body like loose sheet metal.
            float push = gait * (gallop ? 26 : 11) * Sin(a * (gallop ? 1 : 2) + 2.2f);
            earSpeed += ((push - ear) * 160 - earSpeed * 9) * Math.Min(dt, .03f);
            ear = Clamp(ear + earSpeed * Math.Min(dt, .03f), -45, 45);

            blinkAt -= dt;
            if (blinkAt < 0) { blinkAt = 2.2f + 2.3f * (1 + Sin(time * 7.3f)); blink = 1; }
            blink = Math.Max(0, blink - dt * 6.5f);
            float shut = Sin(Clamp(blink, 0, 1) * Turn / 2);

            float quiver = tremble * 1.6f * Sin(time * 47);
            for (int i = 0; i < Count; i++) Joints[i] = default;
            float pitch = bodyPitch + pitchBob, y = bodyY + bob + rise;
            Set(Part.Body, pitch, 0, bodyRoll + quiver + gait * (gallop ? 0 : 2.5f * Sin(a)));
            Joints[(int)Part.Body].Py = y;
            Set(Part.Head, headPitch - pitch * .75f, headYaw, headRoll + quiver);
            Set(Part.Skull, -jaw, 0, 0);
            float open_ = lid * (1 - shut) - 64 * shut;
            Set(Part.LidL, -open_, 0, -lidTilt);
            Set(Part.LidR, -open_ + (Mood == Mood.Fine ? 5 : 0), 0, lidTilt);
            float px = Clamp(LookPitch * .5f, -14, 14), py = Clamp(LookYaw * .45f, -18, 18) + (Mode == Mode.Hide ? 14 * Sin(time * 3.1f) : 0);
            if (Mode == Mode.Broken) { Set(Part.PupilL, -18, -14, 0); Set(Part.PupilR, 16, 15, 0); }
            else { Set(Part.PupilL, px, py, 0); Set(Part.PupilR, px, py, 0); }
            Set(Part.EarL, ear * .35f, 0, earDrop + ear * .5f);
            Set(Part.EarR, 0, 0, Clamp(-earDrop * .35f + 5 + Math.Abs(ear), -8, 60));
            Set(Part.Tongue, 6 * Sin(time * 8), 0, 0);
            Ease(ref tailLag, wag * Sin(time * wagRate), 30, dt);
            Set(Part.Tail, -tailPitch, 0, tailLag);
            Set(Part.Needle, 0, needle, 0);
            Glow = Mode == Mode.Broken || Mode == Mode.Off ? 0 : starving ? .55f + .45f * Sin(time * 5) : happy ? .85f + .15f * Sin(time * 3) : .8f;

            for (int i = 0; i < 4; i++) Leg(i, i % 2 == 0, i < 2, pitch, y, a, gallop);
        }

        void Leg(int i, bool front, bool left, float pitch, float y, float a, bool gallop)
        {
            int leg = (int)Part.LegFL + i * 2, shin = leg + 1;
            if (Mode == Mode.Broken || Mode == Mode.Carried)
            {
                // Dangling, or up in the air.
                float loose = Mode == Mode.Broken ? (front ? -20 : 24) + (left ? 7 : -5) : (front ? 14 : -16) + 5 * Sin(time * 2.6f + i);
                Joints[leg].X = loose - pitch;
                Joints[shin].X = Mode == Mode.Broken ? (front ? 38 : -30) : 12;
                return;
            }
            // Height of the hip once the body has moved, then the thigh folds so that the paw stays flat on the floor.
            double tip = pitch / Deg;
            float hip = Hip + (y + (float)(LegZ[i] * -Math.Sin(tip) - .029 * (1 - Math.Cos(tip)) * -1)) / Legs;
            float bend = (float)Math.Acos(Clamp((hip - Shin) / Thigh, -.2f, 1)) * Deg;
            float world = front ? bend : -bend, foot = 0;
            if (Mode == Mode.Dig && front)
            {
                // Both paws scrape in turn. The thigh gives way so that they stay above the floor.
                foot = -48 - 26 * Sin(time * 15 + (left ? 0 : 3.14f));
                world = (float)Math.Acos(Clamp((hip - Shin * (float)Math.Cos(foot / Deg) - .022f) / Thigh, -.4f, 1)) * Deg;
            }
            if (gait > .01f)
            {
                float offset = gallop ? (front ? 0 : 2.4f) + (left ? .35f : 0) : front == left ? 0 : 3.14159f;
                float s = Sin(a + offset), lift = Math.Max(0, (float)Math.Cos(a + offset));
                float swing = (gallop ? 44 : 27) * gait;
                world = world * (1 - .5f * gait) - swing * s;
                foot += gait * ((gallop ? 52 : 40) * lift - .35f * swing * s);
            }
            Joints[leg].X = world - pitch;
            Joints[shin].X = foot - world;
        }

        void Set(Part p, float x, float y, float z)
        {
            Joints[(int)p].X = x;
            Joints[(int)p].Y = y;
            Joints[(int)p].Z = z;
        }
    }
}
