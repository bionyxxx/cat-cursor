using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

/// One see-through sheet per monitor, above everything. The mouse and the keyboard go straight through it.
sealed unsafe class Screen : IDisposable
{
    [DllImport("libwayland-egl.so.1")] static extern nint wl_egl_window_create(nint surface, int w, int h);
    [DllImport("libwayland-egl.so.1")] static extern void wl_egl_window_resize(nint window, int w, int h, int dx, int dy);
    [DllImport("libwayland-egl.so.1")] static extern void wl_egl_window_destroy(nint window);

    public static readonly List<Screen> All = new List<Screen>();
    static nint compositor, shell, scales, viewporter, outputs; static bool started;

    readonly uint id; readonly nint output, place, surface, layer, scaler, viewport; nint callback, window, egl;
    int x, y, w, h; double scale = 1;       // where it is in Hyprland's layout, in scaled points, y down
    readonly Box[] drawn = new Box[4];      // the latest first
    public int W, H;                        // in pixels
    public bool Waiting => callback != 0;   // the last frame is not on the screen yet
    public bool Shows => !drawn[0].Empty;

    public static void Open()
    {
        var early = new List<uint>();
        Wl.Connect((what, a) =>
        {
            uint name = a[0].u;
            if (what == 1) { All.Find(s => s.id == name)?.Dispose(); return; }
            string face = Marshal.PtrToStringUTF8(a[1].o);
            if (face == "wl_output") { if (started) All.Add(new Screen(name)); else early.Add(name); }
            else if (face == "wl_compositor") compositor = Wl.Bind(name, Wl.Compositor, 4);
            else if (face == Wl.Name(Wl.LayerShell)) shell = Wl.Bind(name, Wl.LayerShell, Math.Min(4, a[2].u));
            else if (face == Wl.Name(Wl.ScaleManager)) scales = Wl.Bind(name, Wl.ScaleManager, 1);
            else if (face == Wl.Name(Wl.Viewporter)) viewporter = Wl.Bind(name, Wl.Viewporter, 1);
            else if (face == Wl.Name(Wl.XdgOutputManager)) outputs = Wl.Bind(name, Wl.XdgOutputManager, Math.Min(3, a[2].u));
        });
        if (compositor == 0 || shell == 0 || scales == 0 || viewporter == 0 || outputs == 0) throw new InvalidOperationException("Hyprland does not offer everything the overlay needs");
        Gl.Start(Wl.Display); started = true; foreach (var n in early) All.Add(new Screen(n));
        Wl.RoundTrip(); Wl.RoundTrip();     // sizes arrive in the first, and the answers to them go out in the second
    }
    public static void Close() { foreach (var s in All.ToArray()) s.Dispose(); started = false; Wl.Disconnect(); }

    Screen(uint name)
    {
        id = name; output = Wl.Bind(name, Wl.Output, 3);
        place = Wl.Call(outputs, 1, Wl.XdgOutput, a: [0, output]); Wl.Listen(place, (what, a) => { if (what == 0) { x = a[0].i; y = a[1].i; } });
        surface = Wl.Call(compositor, 0, Wl.Surface, a: [0]);
        scaler = Wl.Call(scales, 1, Wl.Scale, a: [0, surface]); Wl.Listen(scaler, (what, a) => { scale = a[0].u / 120.0; Fit(); });
        viewport = Wl.Call(viewporter, 1, Wl.Viewport, a: [0, surface]);
        fixed (byte* title = "cat-cursor\0"u8) layer = Wl.Call(shell, 0, Wl.LayerSurface, a: [0, surface, output, 3, (nint)title]);     // 3 = overlay, also above full-screen windows
        Wl.Listen(layer, (what, a) => { if (what == 1) { Dispose(); return; } Wl.Send(layer, 6, a[0].u); w = (int)a[1].u; h = (int)a[2].u; Fit(); });
        Wl.Send(layer, 1, 15); Wl.Send(layer, 2, -1); Wl.Send(layer, 4, 0);        // all four edges, over the bars too, never the keyboard
        var none = Wl.Call(compositor, 1, Wl.Region, a: [0]); Wl.Send(surface, 5, none); Wl.Destroy(none, 0);       // an empty input area: clicks fall through
        Wl.Send(surface, 6);
    }
    void Fit()
    {
        if (w <= 0 || h <= 0) return;
        W = (int)Math.Round(w * scale, MidpointRounding.AwayFromZero); H = (int)Math.Round(h * scale, MidpointRounding.AwayFromZero); Array.Fill(drawn, new Box(0, 0, W, H));       // not known to be empty until the whole sheet has been cleared
        Wl.Send(viewport, 2, w, h);
        if (window == 0) { window = wl_egl_window_create(surface, W, H); egl = Gl.Window(window); } else wl_egl_window_resize(window, W, H, 0, 0);
        Draw(default, null);        // the sheet only appears once it has a first, empty picture
    }

    public double Scale => scale;
    /// A point of the layout (y up) in this screen's pixels (y up).
    public P2 At(P2 p) => new P2((p.x - x) * scale, H + (p.y + y) * scale);

    /// Clears the old picture and lets `paint` make a new one inside `area`. Only what changed is redrawn, here and by Hyprland.
    public void Draw(Box area, Action paint)
    {
        if (egl == 0 || Waiting) return;
        area = area.Within(W, H); if (area.Empty) area = default;
        if (area.Empty && !Shows && paint != null) return;
        Gl.Use(egl); int age = Gl.Age(egl); var old = area;
        if (age == 0 || age > drawn.Length || paint == null) old = new Box(0, 0, W, H); else for (int i = 0; i < age; i++) old = old.With(drawn[i]);
        Gl.glViewport(0, 0, W, H); Gl.glEnable(0xC11); Gl.glScissor(old.x, old.y, old.w, old.h); Gl.glClearColor(0, 0, 0, 0); Gl.glClear(0x4000);
        if (!area.Empty) { Gl.glScissor(area.x, area.y, area.w, area.h); paint(); }
        callback = Wl.Call(surface, 3, Wl.Callback, a: [0]); Wl.Listen(callback, (what, a) => { Wl.Forget(callback); callback = 0; });
        Gl.Swap(egl, paint == null ? old : area.With(drawn[0]));
        Array.Copy(drawn, 0, drawn, 1, drawn.Length - 1); drawn[0] = area;
    }

    public void Dispose()
    {
        if (!All.Remove(this)) return;
        Wl.Forget(callback); Gl.Free(egl); if (window != 0) wl_egl_window_destroy(window);
        Wl.Destroy(scaler, 0); Wl.Destroy(viewport, 0); Wl.Destroy(layer, 7); Wl.Destroy(surface, 0); Wl.Destroy(place, 0); Wl.Destroy(output, 0);
    }
}
