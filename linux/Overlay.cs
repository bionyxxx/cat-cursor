using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Text;

/// The cat on the screen.
static class Overlay
{
    public static readonly Style Cat = Style.Builtins.First(s => s.id == "marmalade");
    public static volatile bool Stop;

    static P2 Pointer()
    {
        var p = Hyprland.Ask("cursorpos").Split(',');
        return new P2(double.Parse(p[0], CultureInfo.InvariantCulture), -double.Parse(p[1], CultureInfo.InvariantCulture));      // Hyprland counts down the screen, the cat counts up
    }

    public static void Run()
    {
        Screen.Open(); var g = new Renderer();
        using var news = Hyprland.Open(".socket2.sock"); string heard = ""; var part = new byte[4096];
        var follower = new Follower { size = 0.72, toy = Plaything.yarn }; var at = Pointer(); follower.jump(new P2(at.x + 60, at.y + 30));
        var clock = Stopwatch.StartNew(); double before = 0, slow = 0; bool locked = false;
        SystemPointer.Hide();
        while (!Stop)
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Max(0.001, Math.Min(0.05, now - before)); slow += now - before; before = now;
            if (slow > 0.5)
            {
                slow = 0; Guard.Start();        // somebody may have ended it
                bool was = locked; locked = Hyprland.Ask("locked") == "true";
                if (locked != was) { if (locked) SystemPointer.Restore(); else SystemPointer.Hide(); }      // the cat cannot be seen on the lock screen, so the pointer must be
            }
            at = Pointer(); var old = follower.pos; follower.step(dt, new MouseSample { p = at });

            if (!locked) foreach (var s in Screen.All)
                {
                    double z = s.Scale * follower.size * follower.shrink; var o = s.At(follower.pos); double x = o.x - Rig.OriginX * z, y = o.y - Rig.OriginY * z;
                    s.Draw(new Box((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Ceiling(Rig.CanvasW * z) + 1, (int)Math.Ceiling(Rig.CanvasH * z) + 1), () => { g.Place(x, y, z, s.W, s.H); Effects.Live(g, follower.anim, Cat); });
                }

            // Napping costs next to nothing: drop the frame rate when little is happening.
            bool quiet = follower.idle > 1.5 && M.hypot(follower.pos.x - old.x, follower.pos.y - old.y) < 0.05 && follower.anim.act != Act.play;
            double rest = locked ? 200 : follower.anim.act == Act.sleep && follower.idle > 45 ? 55 : quiet ? 26 : 0, from = clock.Elapsed.TotalMilliseconds;
            for (bool first = true; !Stop; first = false)
            {
                // The next frame waits until this one is on a screen. A screen that is off never says so, hence the limit.
                double gone = clock.Elapsed.TotalMilliseconds - from, left = Math.Max(rest, Screen.All.Any(s => s.Shows && !s.Waiting) ? 0 : 50) - gone;
                if (left <= 0 && !first) break;
                if (!Wl.Pump((int)Math.Ceiling(Math.Max(0, left)), (int)news.Handle)) continue;
                int n = news.Receive(part); if (n == 0) return;     // Hyprland is gone, and the pointer setting with it
                heard += Encoding.UTF8.GetString(part, 0, n); int end = heard.LastIndexOf('\n') + 1;
                if (heard.AsSpan(0, end).Contains("configreloaded>>", StringComparison.Ordinal) && !locked) SystemPointer.Hide();       // a reload puts every option back to what the config files say
                heard = heard.Substring(end);
            }
        }
    }
}
