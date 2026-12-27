using System;
using System.Runtime.InteropServices;

/// OpenGL ES 3 through EGL. Hyprland draws with the same two libraries, so they are always there.
static unsafe class Gl
{
    const string E = "libEGL.so.1", G = "libGLESv2.so.2";
    [DllImport(E)] static extern nint eglGetPlatformDisplay(int platform, nint native, nint attribs);
    [DllImport(E)] static extern uint eglInitialize(nint d, int* major, int* minor);
    [DllImport(E)] static extern uint eglBindAPI(int api);
    [DllImport(E)] static extern uint eglChooseConfig(nint d, int* attribs, nint* configs, int size, int* n);
    [DllImport(E)] static extern nint eglCreateContext(nint d, nint config, nint share, int* attribs);
    [DllImport(E)] static extern nint eglCreatePlatformWindowSurface(nint d, nint config, nint window, nint attribs);
    [DllImport(E)] static extern uint eglDestroySurface(nint d, nint s);
    [DllImport(E)] static extern uint eglMakeCurrent(nint d, nint draw, nint read, nint c);
    [DllImport(E)] static extern uint eglSwapInterval(nint d, int n);
    [DllImport(E)] static extern uint eglSwapBuffers(nint d, nint s);
    [DllImport(E)] static extern uint eglQuerySurface(nint d, nint s, int what, int* value);
    [DllImport(E)] static extern nint eglGetProcAddress([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport(E)] static extern nint eglQueryString(nint d, int what);
    [DllImport(E)] static extern int eglGetError();

    [DllImport(G)] public static extern void glViewport(int x, int y, int w, int h);
    [DllImport(G)] public static extern void glScissor(int x, int y, int w, int h);
    [DllImport(G)] public static extern void glEnable(int what);
    [DllImport(G)] public static extern void glBlendFunc(int from, int to);
    [DllImport(G)] public static extern void glClearColor(float r, float g, float b, float a);
    [DllImport(G)] public static extern void glClear(int what);

    [DllImport(G)] static extern uint glCreateShader(int type);
    [DllImport(G)] static extern void glShaderSource(uint s, int n, byte** src, int* sizes);
    [DllImport(G)] static extern void glCompileShader(uint s);
    [DllImport(G)] static extern void glGetShaderInfoLog(uint s, int max, int* n, byte* log);
    [DllImport(G)] static extern uint glCreateProgram();
    [DllImport(G)] static extern void glAttachShader(uint p, uint s);
    [DllImport(G)] static extern void glLinkProgram(uint p);
    [DllImport(G)] static extern void glGetProgramiv(uint p, int what, int* value);
    [DllImport(G)] static extern void glGetProgramInfoLog(uint p, int max, int* n, byte* log);
    [DllImport(G)] public static extern void glUseProgram(uint p);
    [DllImport(G)] public static extern int glGetUniformLocation(uint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport(G)] public static extern uint glGetUniformBlockIndex(uint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport(G)] public static extern void glUniformBlockBinding(uint p, uint block, uint slot);
    [DllImport(G)] public static extern void glUniform1i(int at, int v);
    [DllImport(G)] public static extern void glUniform1f(int at, float v);
    [DllImport(G)] public static extern void glUniform2fv(int at, int n, void* v);
    [DllImport(G)] public static extern void glUniform3fv(int at, int n, void* v);
    [DllImport(G)] public static extern void glUniform4fv(int at, int n, void* v);
    [DllImport(G)] public static extern void glGenBuffers(int n, uint* b);
    [DllImport(G)] public static extern void glBindBufferBase(int target, uint slot, uint b);
    [DllImport(G)] public static extern void glBufferData(int target, nint size, void* data, int usage);
    [DllImport(G)] public static extern void glDrawArrays(int mode, int first, int n);
    [DllImport(G)] static extern void glGenRenderbuffers(int n, uint* b);
    [DllImport(G)] static extern void glBindRenderbuffer(int target, uint b);
    [DllImport(G)] static extern void glRenderbufferStorage(int target, int format, int w, int h);
    [DllImport(G)] static extern void glGenFramebuffers(int n, uint* b);
    [DllImport(G)] static extern void glBindFramebuffer(int target, uint b);
    [DllImport(G)] static extern void glFramebufferRenderbuffer(int target, int at, int kind, uint b);
    [DllImport(G)] static extern int glCheckFramebufferStatus(int target);
    [DllImport(G)] static extern void glReadPixels(int x, int y, int w, int h, int format, int type, void* to);
    [DllImport(G)] public static extern int glGetError();

    public static uint Program(string vertex, string fragment)
    {
        uint p = glCreateProgram(); byte* log = stackalloc byte[2000]; int ok, n;
        foreach (var (type, text) in new[] { (0x8B31, vertex), (0x8B30, fragment) })
        {
            uint s = glCreateShader(type); var src = System.Text.Encoding.ASCII.GetBytes(text + "\0"); fixed (byte* b = src) glShaderSource(s, 1, &b, null);
            glCompileShader(s); glGetShaderInfoLog(s, 2000, &n, log); if (n > 0) Console.Error.WriteLine("Shader: " + Marshal.PtrToStringUTF8((nint)log)); glAttachShader(p, s);
        }
        glLinkProgram(p); glGetProgramiv(p, 0x8B82, &ok); if (ok == 0) { glGetProgramInfoLog(p, 2000, &n, log); throw new InvalidOperationException("Shader: " + Marshal.PtrToStringUTF8((nint)log)); }
        return p;
    }
    /// A picture in memory to draw on instead of the screen, for --sheet.
    public static void Canvas(int w, int h)
    {
        uint r, f; glGenRenderbuffers(1, &r); glBindRenderbuffer(0x8D41, r); glRenderbufferStorage(0x8D41, 0x8058, w, h);
        glGenFramebuffers(1, &f); glBindFramebuffer(0x8D40, f); glFramebufferRenderbuffer(0x8D40, 0x8CE0, 0x8D41, r); if (glCheckFramebufferStatus(0x8D40) != 0x8CD5) throw new InvalidOperationException("Could not make a picture of " + w + " x " + h);
    }
    /// The picture's bottom row comes first.
    public static byte[] Read(int w, int h) { var b = new byte[w * h * 4]; fixed (byte* p = b) glReadPixels(0, 0, w, h, 0x1908, 0x1401, p); return b; }

    static nint display, config, context; static bool ages; static delegate* unmanaged<nint, nint, int*, int, uint> swapPart;
    static void Ok(bool ok, string what) { if (!ok) throw new InvalidOperationException(what + " failed (EGL 0x" + eglGetError().ToString("X") + ")"); }

    /// Without a Wayland display it draws into memory only.
    public static void Start(nint wayland)
    {
        display = eglGetPlatformDisplay(wayland == 0 ? 0x31DD : 0x31D8, wayland, 0); int a, b, n; Ok(display != 0 && eglInitialize(display, &a, &b) != 0, "Starting EGL");
        eglBindAPI(0x30A0);
        int* want = stackalloc int[] { 0x3033, wayland == 0 ? 0 : 4, 0x3040, 0x40, 0x3024, 8, 0x3023, 8, 0x3022, 8, 0x3021, 8, 0x3038 }; nint c;
        Ok(eglChooseConfig(display, want, &c, 1, &n) != 0 && n > 0, "Choosing a see-through format"); config = c;
        int* version = stackalloc int[] { 0x3098, 3, 0x3038 }; context = eglCreateContext(display, config, 0, version); Ok(context != 0, "Starting OpenGL ES 3");
        string has = " " + Marshal.PtrToStringUTF8(eglQueryString(display, 0x3055)) + " "; ages = has.Contains(" EGL_EXT_buffer_age ");
        foreach (var end in new[] { "KHR", "EXT" }) if (swapPart == null && has.Contains(" EGL_" + end + "_swap_buffers_with_damage ")) swapPart = (delegate* unmanaged<nint, nint, int*, int, uint>)eglGetProcAddress("eglSwapBuffersWithDamage" + end);
        Use(0);
    }
    public static nint Window(nint native) { var s = eglCreatePlatformWindowSurface(display, config, native, 0); Ok(s != 0, "Making the drawing surface"); Use(s); eglSwapInterval(display, 0); return s; }     // 0: the frame callbacks set the pace, so a hidden screen can never block us
    public static void Use(nint s) => Ok(eglMakeCurrent(display, s, s, context) != 0, "Switching the drawing surface");
    public static void Free(nint s) { if (s == 0) return; Use(0); eglDestroySurface(display, s); }
    /// How many frames ago this buffer was drawn; 0 = its contents are unknown.
    public static int Age(nint s) { int n = 0; return ages && eglQuerySurface(display, s, 0x313D, &n) != 0 ? n : 0; }
    public static void Swap(nint s, Box b) { int* r = stackalloc int[] { b.x, b.y, b.w, b.h }; Ok((swapPart != null ? swapPart(display, s, r, 1) : eglSwapBuffers(display, s)) != 0, "Showing a frame"); }
}

/// Whole pixels, y up from the bottom left corner, as OpenGL counts them.
readonly record struct Box(int x, int y, int w, int h)
{
    public bool Empty => w <= 0 || h <= 0;
    public Box With(Box b) { if (Empty) return b; if (b.Empty) return this; int l = Math.Min(x, b.x), d = Math.Min(y, b.y); return new Box(l, d, Math.Max(x + w, b.x + b.w) - l, Math.Max(y + h, b.y + b.h) - d); }
    public Box Within(int W, int H) { int l = Math.Max(0, x), d = Math.Max(0, y); return new Box(l, d, Math.Min(W, x + w) - l, Math.Min(H, y + h) - d); }
}
