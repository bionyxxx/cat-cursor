using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// One value in a Wayland message.
[StructLayout(LayoutKind.Explicit, Size = 8)]
struct Arg
{
    [FieldOffset(0)] public int i; [FieldOffset(0)] public uint u; [FieldOffset(0)] public nint o;
    public static implicit operator Arg(int v) => new Arg { i = v };
    public static implicit operator Arg(uint v) => new Arg { u = v };
    public static implicit operator Arg(nint v) => new Arg { o = v };
}

/// The few parts of libwayland-client that are needed, without a toolkit. Requests and events go by their number in the protocol files.
static unsafe class Wl
{
    const string Lib = "libwayland-client.so.0";
    [DllImport(Lib)] static extern nint wl_display_connect(nint name);
    [DllImport(Lib)] static extern void wl_display_disconnect(nint d);
    [DllImport(Lib)] static extern int wl_display_get_fd(nint d);
    [DllImport(Lib)] static extern int wl_display_prepare_read(nint d);
    [DllImport(Lib)] static extern int wl_display_read_events(nint d);
    [DllImport(Lib)] static extern void wl_display_cancel_read(nint d);
    [DllImport(Lib)] static extern int wl_display_dispatch_pending(nint d);
    [DllImport(Lib)] static extern int wl_display_flush(nint d);
    [DllImport(Lib)] static extern int wl_display_roundtrip(nint d);
    [DllImport(Lib)] static extern int wl_display_get_error(nint d);
    [DllImport(Lib)] static extern nint wl_proxy_marshal_array_flags(nint proxy, uint opcode, nint face, uint version, uint flags, Arg* args);
    [DllImport(Lib)] static extern uint wl_proxy_get_version(nint proxy);
    [DllImport(Lib)] static extern void wl_proxy_destroy(nint proxy);
    [DllImport(Lib)] static extern int wl_proxy_add_dispatcher(nint proxy, delegate* unmanaged[Cdecl]<nint, nint, uint, nint, Arg*, int> f, nint a, nint b);
    [DllImport("libc")] static extern int poll(Pollfd* f, nuint n, int ms);
    struct Pollfd { public int fd; public short events, got; public Pollfd(int fd) { this.fd = fd; events = 1; got = 0; } }

    struct Message { public nint name, signature, types; }
    struct Interface { public nint name; public int version, requests; public nint requestList; public int events; public nint eventList; }

    static readonly nint lib = NativeLibrary.Load(Lib);
    static nint Core(string name) => NativeLibrary.GetExport(lib, name + "_interface");
    public static readonly nint Registry = Core("wl_registry"), Compositor = Core("wl_compositor"), Surface = Core("wl_surface"), Region = Core("wl_region"), Output = Core("wl_output"), Callback = Core("wl_callback");

    // The rest is not in the library. These tables say the same as the files wayland-scanner makes from the protocols.
    public static readonly nint LayerSurface = Make("zwlr_layer_surface_v1", 4,
        new[] { M("set_size", "uu"), M("set_anchor", "u"), M("set_exclusive_zone", "i"), M("set_margin", "iiii"), M("set_keyboard_interactivity", "u"), M("get_popup", "o"), M("ack_configure", "u"), M("destroy", ""), M("set_layer", "2u") },
        new[] { M("configure", "uuu"), M("closed", "") });
    public static readonly nint LayerShell = Make("zwlr_layer_shell_v1", 4, new[] { M("get_layer_surface", "no?ous", LayerSurface, Surface, Output), M("destroy", "3") });
    public static readonly nint Scale = Make("wp_fractional_scale_v1", 1, new[] { M("destroy", "") }, new[] { M("preferred_scale", "u") });
    public static readonly nint ScaleManager = Make("wp_fractional_scale_manager_v1", 1, new[] { M("destroy", ""), M("get_fractional_scale", "no", Scale, Surface) });
    public static readonly nint Viewport = Make("wp_viewport", 1, new[] { M("destroy", ""), M("set_source", "ffff"), M("set_destination", "ii") });
    public static readonly nint Viewporter = Make("wp_viewporter", 1, new[] { M("destroy", ""), M("get_viewport", "no", Viewport, Surface) });
    public static readonly nint XdgOutput = Make("zxdg_output_v1", 3, new[] { M("destroy", "") }, new[] { M("logical_position", "ii"), M("logical_size", "ii"), M("done", ""), M("name", "2s"), M("description", "2s") });
    public static readonly nint XdgOutputManager = Make("zxdg_output_manager_v1", 3, new[] { M("destroy", ""), M("get_xdg_output", "no", XdgOutput, Output) });

    static Message M(string name, string signature, params nint[] types)
    {
        int n = signature.Count(char.IsLetter); var t = (nint*)NativeMemory.AllocZeroed((nuint)Math.Max(1, n), 8);
        for (int i = 0; i < types.Length; i++) t[i] = types[i];
        return new Message { name = Marshal.StringToCoTaskMemUTF8(name), signature = Marshal.StringToCoTaskMemUTF8(signature), types = (nint)t };
    }
    static nint List(Message[] l) { var p = (Message*)NativeMemory.Alloc((nuint)(Math.Max(1, l.Length) * sizeof(Message))); for (int i = 0; i < l.Length; i++) p[i] = l[i]; return (nint)p; }
    static nint Make(string name, int version, Message[] requests, Message[] events = null)
    {
        events ??= Array.Empty<Message>(); var p = (Interface*)NativeMemory.Alloc((nuint)sizeof(Interface));
        *p = new Interface { name = Marshal.StringToCoTaskMemUTF8(name), version = version, requests = requests.Length, requestList = List(requests), events = events.Length, eventList = List(events) };
        return (nint)p;
    }
    public static string Name(nint face) => Marshal.PtrToStringUTF8(((Interface*)face)->name);

    public static nint Display { get; private set; }
    static nint registry;
    public delegate void Heard(uint what, Arg* a);
    static readonly Dictionary<nint, Heard> listeners = new Dictionary<nint, Heard>();

    /// `face` makes a new object, and its place among the arguments is left at 0.
    public static nint Call(nint o, uint what, nint face = 0, uint version = 0, bool destroys = false, params ReadOnlySpan<Arg> a)
    {
        fixed (Arg* p = a) { var r = wl_proxy_marshal_array_flags(o, what, face, version == 0 ? wl_proxy_get_version(o) : version, destroys ? 1u : 0, p); if (destroys) listeners.Remove(o); return r; }
    }
    public static void Send(nint o, uint what, params ReadOnlySpan<Arg> a) => Call(o, what, a: a);
    public static void Destroy(nint o, uint what) { if (o != 0) Call(o, what, destroys: true); }
    public static void Forget(nint o) { if (o != 0) { listeners.Remove(o); wl_proxy_destroy(o); } }      // for objects with no request to destroy them

    public static void Listen(nint o, Heard h) { listeners[o] = h; wl_proxy_add_dispatcher(o, &Dispatch, 0, 0); }
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int Dispatch(nint a, nint o, uint what, nint m, Arg* args) { if (listeners.TryGetValue(o, out var h)) h(what, args); return 0; }

    public static void Connect(Heard heard)
    {
        Display = wl_display_connect(0); if (Display == 0) throw new InvalidOperationException("Could not reach the Wayland display");
        registry = Call(Display, 1, Registry, a: [0]); Listen(registry, heard); RoundTrip();
    }
    public static nint Bind(uint name, nint face, uint version) => Call(registry, 0, face, version, false, name, ((Interface*)face)->name, version, 0);
    public static void RoundTrip() { if (wl_display_roundtrip(Display) < 0) Fail(); }
    public static void Disconnect() { if (Display != 0) wl_display_disconnect(Display); Display = 0; }
    static void Fail() => throw new InvalidOperationException("Hyprland closed the connection (" + wl_display_get_error(Display) + ")");

    /// Handles what came in, waiting up to `ms` for it. True when `other` has something to read too.
    public static bool Pump(int ms, int other = -1)
    {
        while (wl_display_prepare_read(Display) != 0) if (wl_display_dispatch_pending(Display) < 0) Fail();
        wl_display_flush(Display);
        var f = stackalloc Pollfd[2]; f[0] = new Pollfd(wl_display_get_fd(Display)); f[1] = new Pollfd(other);
        int n = poll(f, 2, ms);
        if (n > 0 && f[0].got != 0) { if (wl_display_read_events(Display) < 0) Fail(); } else wl_display_cancel_read(Display);
        if (wl_display_dispatch_pending(Display) < 0) Fail();
        return n > 0 && f[1].got != 0;
    }
}
