using System;
using System.Collections.Generic;
using System.Linq;

/// The extras this version needs: Zzz, hearts, stars and the ball of yarn. The numbers are those of windows/Effects.cs and windows/ToyArt.cs. Canvas units, y up.
static class Effects
{
    static readonly V4 White = Style.Vec("FAFAF7");
    static float Sin(double x) => (float)Math.Sin(x);
    static float Cos(double x) => (float)Math.Cos(x);
    static V4 Fade(V4 c, double k) => new V4(c.x, c.y, c.z, c.w * (float)Math.Max(0, Math.Min(1, k)));
    static V4 Grey(float w, double k) => Fade(new V4(w, w, w, 1), k);
    static V2 P(float x, float y) => new V2(x, y);

    /// The character as it is right now.
    public static void Live(Renderer g, Animator a, Style s)
    {
        var f = Rig.Build(a.pose, s, a.heading + a.spin, a.eyes, -1, a.time);
        g.Cat(f); Draw(g, a, f, s);
    }

    static void Draw(Renderer g, Animator a, RigFrame f, Style s)
    {
        float t = a.t, hx = f.head.x, hy = f.head.y, top = f.earTop.y; var accent = Style.Vec(s.accent);
        if (a.toyShow > 0.02f) Yarn(g, a);
        switch (a.act)
        {
            case Act.sleep when t > 1.2f:
                for (int i = 0; i < 3; i++)
                {
                    float k = ((t - 1.2f) / 2.7f + i / 3f) % 1, n = 9 + 9 * k, x = hx + 12 + 17 * k + Sin(k * 7) * 2, y = top + 2 + 36 * k; double al = Math.Min(1, k * 6) * (1 - k);
                    var z = new[] { P(-0.25f, 0.31f), P(0.25f, 0.31f), P(-0.25f, -0.31f), P(0.25f, -0.31f) }.Select(q => Turn(q, 0.15f, n, x, y)).ToArray();
                    g.Draw(z, Fade(White, al * 0.9), n * 0.33f); g.Draw(z, Grey(0.15f, al), n * 0.13f);
                }
                break;
            case Act.purr:
            {
                for (int i = 0; i < 4; i++)
                {
                    float k = t / 1.5f - i * 0.16f; if (k <= 0 || k >= 1) continue;
                    float r = 5.5f + i % 3 * 1.6f, x = hx + (i % 2 == 0 ? 1 : -1) * (17 + i * 4) + Sin(k * 8) * 2, y = top - 8 + 34 * k; V2 Q(float u, float v) => P(x + u * r, y + v * r);
                    Shape(g, Join(Bend(Q(0, -0.9f), Q(-1.5f, 0.1f), Q(-0.8f, 1.25f), Q(0, 0.5f)), Bend(Q(0, 0.5f), Q(0.8f, 1.25f), Q(1.5f, 0.1f), Q(0, -0.9f))), Fade(accent, 1 - k * k), Fade(White, 1 - k * k));
                }
                float shake = Sin(t * 45);
                foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 2; i++)
                    {
                        float x = 120 + side * ((i == 0 ? 46 : 51) + shake), c = x + side * 10 / 3f;
                        g.Draw(Bend(P(x, 82), P(c, 89.3f), P(c, 96.7f), P(x, 104)), Grey(0.45f, i == 0 ? 0.75 : 0.35), 1.6f);
                    }
                break;
            }
            case Act.fall when t > 0.8f:
            {
                double fade = Math.Min(1, (t - 0.8) * 5) * Math.Min(1, Math.Max(0, (2.6 - t) * 4));
                for (int i = 0; i < 5; i++)
                {
                    double q = i / 5.0 * 2 * Math.PI + t * 4; float x = hx + Cos(q) * 23, y = hy + 27 + Sin(q) * 7, r = 4.2f - Sin(q);
                    Shape(g, Enumerable.Range(0, 11).Select(n => { double w = n / 10.0 * 2 * Math.PI + Math.PI / 2; float k = n % 2 == 0 ? r : r * 0.48f; return P(x + Cos(w) * k, y + Sin(w) * k); }).ToArray(), Fade(accent, fade), Fade(White, fade));
                }
                break;
            }
        }
    }

    static void Yarn(Renderer g, Animator a)
    {
        var s = Plaything.yarn.At(a.toyTime); float h = a.heading, k = a.toyShow, turn = s.turn * (Cos(h) <= 0 ? -1 : 1);
        V2 On(V3 v) => P(120 + v.x * Cos(h) - v.y * Sin(h), 58 + (v.x * Sin(h) + v.y * Cos(h)) * 0.42f + v.z * 0.9075f);
        V2 p = On(s.p), low = On(new V3(s.p.x, s.p.y, 0)); float far = M.max(0.4f, 1 - s.p.z / 90);
        g.Draw(Oval(low.x + 2, low.y - 4 + 3.25f * far, 9.5f * far, 3.25f * far), new V4(0, 0, 0, M.clamp01(0.15f * k * far)));
        void Line(V2[] l, V4 c, float w, bool inside = false) => g.Draw(l.Select(q => Turn(q, turn, k, p.x, p.y)).ToArray(), c, w * k, inside ? new V3(p.x, p.y, 8.5f * k) : default);
        V4 red = Style.Vec("C23A54"), black = new V4(0, 0, 0, 1); var ball = Oval(0, 0, 8.5f, 8.5f); var end = Bend(P(6, -6), P(10, -11), P(12, -1), P(17, -5));
        Line(ball, White, 3.6f); Line(end, White, 3.6f); Line(end, red, 1.5f); Line(ball, red, 0); Line(ball, Fade(black, 0.22), 0.7f);
        foreach (var q in new[] { Arc(P(-2, -8), P(-6, -1), P(-1, 8)), Arc(P(2, -8), P(-1, -1), P(4, 7)) }) Line(q, Fade(black, 0.25), 1, true);
        foreach (var q in new[] { Arc(P(-8, 3), P(1, 8), P(8, 1)), Arc(P(-8, -1), P(1, 4), P(8, -2)), Arc(P(-7, -5), P(1, 0), P(7, -5)) }) Line(q, new V4(1, 1, 1, 0.6f), 1, true);
    }

    static V2 Turn(V2 q, float a, float k, float x, float y) => P(x + (q.x * Cos(a) - q.y * Sin(a)) * k, y + (q.x * Sin(a) + q.y * Cos(a)) * k);
    static V2[] Bend(V2 a, V2 b, V2 c, V2 d) => Enumerable.Range(0, 13).Select(i => { float t = i / 12f, u = 1 - t, p = u * u * u, q = 3 * u * u * t, r = 3 * u * t * t, s = t * t * t; return P(a.x * p + b.x * q + c.x * r + d.x * s, a.y * p + b.y * q + c.y * r + d.y * s); }).ToArray();
    static V2[] Arc(V2 a, V2 b, V2 c) => Bend(a, P(a.x + (b.x - a.x) * 2 / 3, a.y + (b.y - a.y) * 2 / 3), P(c.x + (b.x - c.x) * 2 / 3, c.y + (b.y - c.y) * 2 / 3), c);
    static V2[] Oval(float x, float y, float rx, float ry) => Enumerable.Range(0, 33).Select(i => P(x + rx * Cos(i / 16.0 * Math.PI), y + ry * Sin(i / 16.0 * Math.PI))).ToArray();
    static V2[] Join(V2[] a, V2[] b) => a.Concat(b.Skip(1)).ToArray();
    static void Shape(Renderer g, V2[] p, V4 c, V4 halo) { g.Draw(p, halo, 2.4f); g.Draw(p, c); }
}
