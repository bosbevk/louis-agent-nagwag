// Draft 0.6's heat sums (work/budget.py and fins6.py), carried over unchanged to the 112 ball with two discs, and a first sum for the pipe's own air.
namespace PipeCheck;
static class Heat
{
    record Ball(double Rb, double Cm, double Go, double Gc, double Cc, double Mass);
    static Ball Make(double R, double[] zs, double scale, double goCut, double z0 = .0185, double h = 6.0)
    {
        var r = zs.Select(z => Math.Sqrt(R * R - z * z)).ToArray();
        double A = Math.PI * r[0] * r[0] + r.Skip(1).Sum(q => 2 * Math.PI * q * q) - 0.0012 * r.Length * 2;
        double env = 2 * Math.PI * R * (zs.Max() + .004 - z0) + Math.PI * r[^1] * r[^1];
        double G = (A * h + env * 5.5 * .85 * .8) / scale;
        double Go = 2 * Math.PI * R * (R + z0) / (1 / 9.0 + .0034 / .17 + 1 / 7.0) / scale * (1 - goCut);
        double m = r.Sum(q => Math.PI * q * q * .002) * 2700 + .035;
        // ball(): fins from z0 every 9 mm while their radius > 16 mm, for the camera-to-metal link
        var fins = new List<double>(); for (double z = z0; z < R && Math.Sqrt(R * R - z * z) > .016; z += .009) fins.Add(Math.Sqrt(R * R - z * z));
        double Gc = Math.PI * fins[0] * fins[0] * 2.85 + .0025 * 4.4 + .0015 * 3;
        return new Ball(1 / G, m * 900, Go, Gc, 110, m);
    }
    static (double pad, double air) Steady(Ball b, double Q, double Ta, double own, double Rs = 1.3)
    { double a11 = 1 / b.Rb + b.Gc, a22 = b.Go + b.Gc, g = b.Gc, det = a11 * a22 - g * g; return (Ta + (Q * a22 + own * g) / det + Q * Rs, Ta + (a11 * own + g * Q) / det); }
    static (double pad, double air) Sim(Ball b, double Q, double Ta, double t, double own, double idle = .5, double Rs = 1.3)
    {
        double Tc = Ta + idle / b.Go, Tm = Ta, dt = .5;
        for (int i = 0; i < (int)(t / dt); i++) { double dm = (Q - (Tm - Ta) / b.Rb - (Tm - Tc) * b.Gc) / b.Cm, dc = (own + (Tm - Tc) * b.Gc - (Tc - Ta) * b.Go) / b.Cc; Tm += dm * dt; Tc += dc * dt; }
        return (Tm + Q * Rs, Tc);
    }
    public static void Run()
    {
        Console.WriteLine("== The ball with its light on: 3.6 W, the electronics engineer's figures: the LED 2.1 W into its pad; the camera about 1 W, the thermal sensor 0.3 W and the nodding motor 0.2 W, 1.5 W, into the ball's air ==");
        Console.WriteLine("   the turning end's floor sits 1.4 mm over the ball's top, so the ball's skin loses a share of its cooling there: run with 0 and 15 per cent less");
        foreach (var (scale, cut) in new[] { (1.0, 0.0), (1.0, 0.15), (1.3, 0.15) })
        {
            var b = Make(.056, new[] { .0185, .027 }, scale, cut);
            string Mins(double Ta, double own) { if (Steady(b, 2.1, Ta, own).air <= 48) return "all night"; for (int x = 60; x < 40000; x += 60) if (Sim(b, 2.1, Ta, x, own).air > 48) return $"{x / 60} min"; return "all night"; }
            var still = new[] { 25, 30, 35 }.Select(T => Steady(b, 2.1, T, 1.5).air.ToString("0")).ToArray();
            Console.WriteLine($"   cooling x{scale:0.0}, skin {cut * 100:0}% less: camera air at 25/30/35 C nights, light on all the time: 3.6 W: {string.Join("/", still)} C;"
                + $" to the 48 C camera stop at 30 C: {Mins(30, 1.5)}, at 35 C: {Mins(35, 1.5)}; pad under the 60 C switch at 35 C: {Steady(b, 2.1, 35, 1.5).pad:0} C; light off at 35 C: {Steady(b, 0, 35, 1.3).air:0} C");
        }
        Console.WriteLine("== The pipe's own air, shut, with the boards' heat inside (an estimate: the electronics engineer has the real watts) ==");
        double A = Math.PI * 0.124 * (0.304 - 0.076) + Math.PI * 0.062 * 0.062, hin = 3.0, hout = 4.0 + 5.5 * 0.85, U = 1 / (1 / hin + 0.0024 / 0.17 + 1 / hout), G = A * U;
        Console.WriteLine($"   outside {A:0.000} m2, {U:0.00} W/m2K through the wall: {G:0.00} W/K");
        foreach (var Q in new[] { 1.0, 2.0, 3.0, 4.0, 6.0 })
        {
            // a chimney: a meshed slot under the cap's lip and one above the skirt, 300 mm2 each, 0.2 m apart
            double dT = Q / G; double vent(double d) { double flow = 0.6 * 3e-4 * Math.Sqrt(2 * 9.81 * 0.2 * d / 300); return 1.2 * 1005 * flow * d; }
            double lo = 0, hi = dT; for (int i = 0; i < 60; i++) { double mid = (lo + hi) / 2; if (mid * G + vent(mid) > Q) hi = mid; else lo = mid; }
            Console.WriteLine($"   {Q:0} W inside: air {dT:0.0} K over outside shut, {lo:0.0} K with two 300 mm2 meshed vents; at a 35 C night {35 + dT:0} C shut (the SER0047 works to 50 C)");
        }
        Console.WriteLine("   the vent figures above are an upper bound: they leave out the mesh's own resistance and count the two openings as one path (the electronics engineer's note), so the no-vents pick stands; the two outlines are only marked");
        Console.WriteLine($"   the systems architect's rule, the turning motor stops new turns at 48 C in the body's air: reached on a 35 C night at {13 * G:0.0} W inside, on a 30 C night at {18 * G:0.0} W");
        Console.WriteLine("   in sun the pipe gains more: 0.5 of 600 W/m2 on 0.028 m2 seen from the side is about 8 W more; the Eye hangs in shade under the roof (assumed, not measured)");
    }
}
