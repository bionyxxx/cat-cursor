using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// The checks of how the cat behaves. The Linux version runs these too.
static partial class SelfTest
{
    static readonly StringBuilder log = new StringBuilder(); static bool ok = true;
    static void Check(string n, bool b, object note = null) { log.AppendLine((b ? "PASS " : "FAIL ") + n + "  " + note); ok &= b; }
    static MouseSample At(double x, double y) => new MouseSample { p = new P2(x, y) };
    static HashSet<Act> Go(double secs, Follower f, Func<double, int, MouseSample> g) { var s = new HashSet<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); s.Add(f.anim.act); } return s; }
    static Follower Fresh() { var f = new Follower { size = 0.72 }; f.jump(new P2(500, 500)); Go(1.5, f, (t, i) => At(500, 500)); return f; }
    static List<Act> Cues(double secs, Func<double, int, MouseSample> g) { var f = Fresh(); var l = new List<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); if (f.cue is Act a) l.Add(a); } return l; }

    static void Behaviour()
    {
        var f = Fresh(); Check("settles to idle", f.anim.act == Act.idle, f.anim.act);
        var paw = Rig.ProjectGround(M.cos(f.anim.heading) * 33, M.sin(f.anim.heading) * 33);
        Check("paws rest on the pointer", M.hypot(f.pos.x + paw.x * 0.72 - 500, f.pos.y + paw.y * 0.72 - 501) < 2);
        foreach (var (n, x, y) in new[] { ("right", 900.0, 500.0), ("left", 100, 500), ("up", 500, 900), ("down", 500, 100) }) { f = Fresh(); var r = Go(0.6, f, (t, i) => At(x, y)); Check("runs " + n, r.Contains(Act.run)); Check("catches up " + n, M.hypot(f.pos.x - x, f.pos.y - y) < 45, f.gap); }
        foreach (var (n, a) in new[] { ("right", 0f), ("left", M.PI), ("up", M.PI / 2), ("down", -M.PI / 2) }) foreach (var v in new[] { 60.0, 150, 400 })
            { f = Fresh(); Go(1, f, (t, i) => At(500 + Math.Cos(a) * v * t, 500 + Math.Sin(a) * v * t)); Check($"faces {n} when going {n} at {v}", M.abs(M.wrapAngle(f.anim.heading - a)) < 0.3f, f.anim.heading); }
        f = Fresh(); float worst = 0; Go(20, f, (t, i) =>
        {
            var m = At(500 + 380 * Math.Sin(t * 3.1) * Math.Cos(t * 1.7), 500 + 300 * Math.Sin(t * 2.3)); m.leftClicks = i % 47 == 0 ? 1 : 0; m.scroll = i % 200 < 30 ? 6 : 0;
            var p = f.anim.pose; worst = new[] { worst, p.head.Length, p.hip.Length, p.chest.Length, p.fl.Length }.Max(); if (float.IsNaN(worst)) worst = 999; return m;
        }); Check("body holds together", worst < 95, worst);
        f = Fresh(); for (int i = 0; i < 40; i++) { var m = At(900, 500); m.leftClicks = 1; f.step(0.5, m); } Check("survives a slow computer", f.anim.pose.head.Length < 95);
        f = Fresh(); Check("slow move walks", Go(1, f, (t, i) => At(500 + 90 * t, 500)).Contains(Act.walk));
        MouseSample Still500(Action<int, Box> c, int i) { var b = new Box { m = At(500, 500) }; c(i, b); return b.m; }
        bool Does(double secs, Act a, Action<int, Box> c) { f = Fresh(); return Go(secs, f, (t, i) => Still500(c, i)).Contains(a); }
        Check("left click", Does(0.1, Act.leftPaw, (i, b) => b.m.leftClicks = i == 2 ? 1 : 0)); Check("right click", Does(0.1, Act.rightPaw, (i, b) => b.m.rightClicks = i == 2 ? 1 : 0)); Check("middle click", Does(0.1, Act.bothPaws, (i, b) => b.m.otherClicks = i == 2 ? 1 : 0));
        f = Fresh(); Check("drag", Go(0.5, f, (t, i) => { var m = At(500 + 100 * t, 500); m.left = true; m.leftClicks = i == 0 ? 1 : 0; return m; }).Contains(Act.drag));
        Go(1, f, (t, i) => At(550, 500)); Check("drag ends", f.anim.act == Act.idle, f.anim.act);
        Check("scroll rolls", Does(0.4, Act.roll, (i, b) => b.m.scroll = 4)); Go(1, f, (t, i) => At(500, 500)); Check("roll ends", f.anim.act == Act.idle, f.anim.act);
        Check("volume talks", Does(0.1, Act.meow, (i, b) => b.m.volume = i == 1 ? 0.5f : (float?)null)); Check("busy waits", Does(0.2, Act.loading, (i, b) => b.m.busy = true));
        f = Fresh(); var s = Go(1.6, f, (t, i) => At(500 + 35 * Math.Sin(t * 2 * Math.PI * 3), 500)); Check("gentle shake purrs", s.Contains(Act.purr) && !s.Contains(Act.fall));
        f = Fresh(); s = Go(1.6, f, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)); Check("hard shake falls", s.Contains(Act.fall) && !s.Contains(Act.purr));
        foreach (var (n, wide, fast, a) in new[] { ("spinning", 150.0, 4.0, Act.fall), ("purring", 35.0, 3.0, Act.purr) })
        {
            f = Fresh(); for (int i = 0; i < 200 && f.anim.act != a; i++) f.step(1 / 60.0, At(500 + wide * Math.Sin(i / 60.0 * 2 * Math.PI * fast), 500));
            int stalls = 0, busy = 0; double far = 0; for (int i = 0; i < 100; i++) { double q = i / 60.0 * 2.2; var p = f.pos; f.step(1 / 60.0, At(500 + 400 * Math.Sin(q), 900 - 400 * Math.Cos(q))); if (f.anim.act == a) busy++; if (i > 30) { far = Math.Max(far, f.gap); if (M.hypot(f.pos.x - p.x, f.pos.y - p.y) < 2) stalls++; } }
            Check("glides along while " + n, stalls == 0 && busy == 100 && far < 260, $"{stalls} stalls, {busy} frames, {far:0} away");
        }
        f = Fresh(); s = Go(60, f, (t, i) => At(500, 500)); Check("sits, then sleeps", s.Contains(Act.sit) && f.anim.act == Act.sleep); Check("wakes", Go(0.3, f, (t, i) => At(530, 500)).Contains(Act.wake));
        f = Fresh(); f.allowSleep = false; Check("no nap when off", !Go(60, f, (t, i) => At(500, 500)).Contains(Act.sleep));
        Follower Left(Plaything toy) { var q = Fresh(); q.toy = toy; return q; }
        f = Left(Plaything.yarn); Check("does not play too soon", !Go(8, f, (t, i) => At(500, 500)).Contains(Act.play)); s = Go(40, f, (t, i) => At(500, 500));
        Check("plays when left alone, with breaks", s.Contains(Act.play) && s.Contains(Act.sit) && !s.Contains(Act.sleep)); Go(40, f, (t, i) => At(500, 500)); Check("sleeps after playing", f.anim.act == Act.sleep);
        f = Left(Plaything.fish); Check("plays nothing while you type", !Go(60, f, (t, i) => { var m = At(500, 500); m.typed = i % 60 == 0; return m; }).Contains(Act.play));
        foreach (var toy in Toys.Real)
        {
            f = Left(toy); Go(18, f, (t, i) => At(500, 500)); Check("plays with " + toy, f.anim.act == Act.play && f.anim.toy == toy && f.anim.toyShow > 0.95f);
            float jump = 0, body = 0; var old = toy.At(0).p; for (int i = 1; i < 3000; i++) { var here = toy.At(i / 120f).p; jump = Math.Max(jump, (here - old).Length); old = here; }
            var a = new Animator { toys = toy }; a.play(Act.play); for (int i = 0; i < 1500; i++) { a.step(1 / 60f); body = new[] { body, a.pose.head.Length, a.pose.fl.Length, a.pose.hl.Length }.Max(); }
            Check(toy + " moves smoothly", jump < 5 && body < 95, jump + " " + body);
            Go(0.1, f, (t, i) => At(560, 500)); Check("drops the " + toy + " when the mouse moves", f.anim.act != Act.play); Go(0.4, f, (t, i) => At(560, 500)); Check("and it is gone", f.anim.toyShow < 0.02f);
        }
        f = Left(Plaything.none); Check("no toy, no play", !Go(39, f, (t, i) => At(500, 500)).Contains(Act.play)); f = Left(Plaything.any); Go(18, f, (t, i) => At(500, 500)); Check("surprise picks a real toy", Toys.Real.Contains(f.anim.toy) && f.anim.act == Act.play);
        Check("one sound per click", Cues(1, (t, i) => Still500((n, b) => b.m.leftClicks = n == 2 ? 1 : 0, i)).SequenceEqual(new[] { Act.leftPaw })); Check("one sound per scroll", Cues(1, (t, i) => Still500((n, b) => b.m.scroll = 4, i)).SequenceEqual(new[] { Act.roll }));
        Check("one sound per volume change", Cues(1, (t, i) => Still500((n, b) => b.m.volume = n == 1 ? 0.5f : (float?)null, i)).SequenceEqual(new[] { Act.meow }));
        Check("hard shake sounds once", Cues(1.6, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)).SequenceEqual(new[] { Act.fall })); Check("moving and resting are silent", Cues(60, (t, i) => At(500 + Math.Min(400, 300 * t), 500)).Count == 0);
        f = Fresh(); Go(0.6, f, (t, i) => At(900, 500)); Go(1.5, f, (t, i) => At(900, 500)); Check("turns back to face you", M.abs(M.wrapAngle(f.anim.heading + 0.8f)) < 0.1f, f.anim.heading);
    }
    sealed class Box { public MouseSample m; }
}
