using System;
using System.IO;
using System.Text;
using CompanyPet;

static class Program
{
    static int checks, failed;
    static void Is(bool ok, string what) { checks++; if (!ok) { failed++; Console.WriteLine("FAILED " + what); } }

    static int Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "film") { Film(args); return 0; }

        // Moods.
        for (int f = -20; f <= 130; f++)
        {
            int c = Rules.Clamp(f);
            Is(c >= 0 && c <= 100, "clamp " + f);
            var m = Rules.MoodOf(c);
            Is(m == (c >= 80 ? Mood.Happy : c >= 40 ? Mood.Fine : c >= 15 ? Mood.Hungry : Mood.Starving), "mood " + f);
            Is(Rules.Speed(m) > 0, "speed");
        }
        Is(!Rules.Willing(Mood.Starving, 0), "a starving dog does not work");
        Is(Rules.Willing(Mood.Hungry, 10) && !Rules.Willing(Mood.Hungry, 90), "a hungry dog refuses at times");

        // A bite never puts the goal out of reach, never leaves a wreck.
        var rnd = new Random(7);
        int bites = 0;
        for (int i = 0; i < 200000; i++)
        {
            int original = rnd.Next(1, 40000), value = rnd.Next(1, original + 1), percent = rnd.Next(0, 60), margin = rnd.Next(0, 30);
            long loose = value + rnd.Next(0, 60000), need = rnd.Next(0, 60000);
            int lost = Rules.Bite(value, original, percent, loose, need, margin);
            if (lost == 0) continue;
            bites++;
            if (loose - lost < need || value - lost < original * .4 - 1 || lost > value * .6) Is(false, $"bite {value}/{original} {percent}% {loose} {need}");
        }
        Is(bites > 20000, "bites happen");
        Is(Rules.Bite(5000, 5000, 30, 10000, 8600, 0) == 0, "tight goal: no bite");
        Is(Rules.Bite(5000, 5000, 30, 10000, 8500, 0) == 1500, "30 percent");
        Is(Rules.Needed(30000, 3, 3, 0, 0) == 0, "all done");
        Is(Rules.Needed(30000, 3, 1, 10000, 4000) == 16000, "one active, one to come");
        Is(Rules.Bite(5000, 5000, 30, 1 << 30, Rules.Needed(1, 0, 0, 0, 0), 10) == 0, "unknown goal: no bite");

        Is(Rules.Hurt(60, 25, false) == 35 && Rules.Hurt(60, 1, true) == 0 && Rules.Hurt(10, 50, false) == 0, "damage");
        Is(Rules.Price(false, false, false, 10, 4) == 10 && Rules.Price(true, true, true, 10, 4) == 4 && Rules.Price(true, true, false, 10, 4) == 10 && Rules.Price(true, false, false, 10, 4) == 0, "prices");

        // Hunger over the levels: shop, level, shop...
        Is(Rules.Starve(0, true, true) == 0 && Rules.Starve(0, false, true) == 0, "a fed dog is fine");
        int h = Rules.Starve(Rules.Empty, false, true);
        Is(h == Rules.Off && Rules.Left(h, false) == 2, "off in the shop, two levels left");
        h = Rules.Starve(h, true, true);
        Is(h == Rules.Off + 1 && Rules.Left(h, true) == 2, "first level off");
        h = Rules.Starve(h, false, true);
        Is(h == Rules.Off + 1 && Rules.Left(h, false) == 1, "shop between them");
        h = Rules.Starve(h, true, true);
        Is(h == Rules.Off + 2 && Rules.Left(h, true) == 1, "last level");
        Is(Rules.Starve(h, false, true) == Rules.Lost, "gone for good");
        h = Rules.Empty;
        for (int i = 0; i < 3000; i++) { h = Rules.Starve(h, i % 2 == 1, false); Is(h >= Rules.Off && h <= 1000, "it waits when the setting is off"); }
        Is(Rules.MoodOf(Rules.Woken(40)) == Mood.Hungry && Rules.Woken(5) == 5 && Rules.Woken(100) == 25, "woken but hungry");
        Is(Rules.Speed(0) < Rules.Speed(1) && Rules.Speed(90) == Rules.Speed(Mood.Happy), "crawl");

        // Every pose stays finite and the paws neither sink nor float while standing.
        foreach (Mode mode in Enum.GetValues(typeof(Mode)))
            foreach (Mood mood in Enum.GetValues(typeof(Mood)))
            {
                var a = new PetAnimator { Mode = mode, Mood = mood, Speed = 2 };
                for (int i = 0; i < 900; i++)
                {
                    if (i == 450) a.Pet();
                    a.Step(i % 50 == 0 ? .25f : 1 / 60f);
                    if (i > 400 && (mode == Mode.Walk || mode == Mode.Flee || mode == Mode.Dig)) Is(Lowest(a) > -.012, $"sunk paw {mode} {mood} {Lowest(a):0.000}");
                    foreach (var j in a.Joints)
                        if (float.IsNaN(j.X + j.Y + j.Z + j.Py) || Math.Abs(j.X) > 260 || Math.Abs(j.Z) > 120) { Is(false, $"pose {mode} {mood}"); i = 9999; break; }
                }
                Is(true, "pose");
                if (mode != Mode.Idle && mode != Mode.Sit && mode != Mode.Eat && mode != Mode.Hide && mode != Mode.Off) continue;
                for (int leg = 0; leg < 4; leg++)
                {
                    double p = a.Joints[0].X * Math.PI / 180, z = leg % 2 == 0 ? .092 : -.088;
                    int l = (int)Part.LegFL + leg * 2;
                    double thigh = p + a.Joints[l].X * Math.PI / 180, shin = thigh + a.Joints[l + 1].X * Math.PI / 180;
                    double low = .205 + a.Joints[0].Py - .029 * Math.Cos(p) - z * Math.Sin(p) - .076 * Math.Cos(thigh) - .1 * Math.Cos(shin);
                    Is(Math.Abs(low) < .016, $"paw {mode} {mood} {leg}: {low:0.000}");
                    Is(Math.Abs(shin) < .02, $"flat paw {mode} {mood} {leg}");
                }
            }

        Console.WriteLine($"{checks - failed}/{checks} checks passed.");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>Height of the lowest paw over the floor, tilted toes included.</summary>
    static double Lowest(PetAnimator a)
    {
        double p = a.Joints[0].X * Math.PI / 180, low = 9;
        for (int leg = 0; leg < 4; leg++)
        {
            double z = leg % 2 == 0 ? .092 : -.088;
            int l = (int)Part.LegFL + leg * 2;
            double thigh = p + a.Joints[l].X * Math.PI / 180, shin = thigh + a.Joints[l + 1].X * Math.PI / 180;
            low = Math.Min(low, .205 + a.Joints[0].Py - .029 * Math.Cos(p) - z * Math.Sin(p) - .076 * Math.Cos(thigh) - .1 * Math.Cos(shin) - .02 * Math.Abs(Math.Sin(shin)));
        }
        return low;
    }

    // film out.json fps mode:mood:speed:food:seconds:holding ...   Joint values for tools/anim/film.py.
    static void Film(string[] args)
    {
        int fps = int.Parse(args[2]);
        var a = new PetAnimator();
        var s = new StringBuilder("[");
        for (int k = 3; k < args.Length; k++)
        {
            var p = args[k].Split(':');
            a.Mode = Enum.Parse<Mode>(p[0]); a.Mood = Enum.Parse<Mood>(p[1]); a.Speed = float.Parse(p[2]); a.Food = float.Parse(p[3]);
            a.Holding = p.Length > 5 && p[5] == "1";
            if (k == 3) for (int i = 0; i < 90; i++) a.Step(1 / 60f);
            for (int i = 0; i < float.Parse(p[4]) * fps; i++)
            {
                for (int n = 0; n < 4; n++) a.Step(1f / fps / 4);
                if (s.Length > 1) s.Append(',');
                s.Append("{\"tongue\":" + (a.Tongue ? 1 : 0) + ",\"mood\":" + (int)a.Mood + ",\"mode\":\"" + a.Mode + "\",\"glow\":" + a.Glow.ToString("0.00") + ",\"roll\":" + a.RootRoll.ToString("0.0") + ",\"j\":{");
                for (int j = 0; j < PetAnimator.Count; j++)
                {
                    var q = a.Joints[j];
                    s.Append((j > 0 ? "," : "") + $"\"{(Part)j}\":[{q.X:0.00},{q.Y:0.00},{q.Z:0.00},{q.Py:0.0000}]");
                }
                s.Append("}}");
            }
        }
        File.WriteAllText(args[1], s.Append("]").ToString());
    }
}
