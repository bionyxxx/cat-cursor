using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

/// Talks to Hyprland over its own socket. It answers one question per connection. No time limit: if Hyprland is stuck for a while, the guard must still get through.
static class Hyprland
{
    public static readonly string Folder = Path.Combine(Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? "/", "hypr", Environment.GetEnvironmentVariable("HYPRLAND_INSTANCE_SIGNATURE") ?? "none");
    public static bool Running => File.Exists(Path.Combine(Folder, ".socket.sock"));

    public static Socket Open(string name)
    {
        var s = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try { s.Connect(new UnixDomainSocketEndPoint(Path.Combine(Folder, name))); return s; } catch { s.Dispose(); throw; }
    }
    public static string Ask(string what)
    {
        using var s = Open(".socket.sock"); s.Send(Encoding.UTF8.GetBytes(what));
        var all = new StringBuilder(); var part = new byte[4096]; int n;
        while ((n = s.Receive(part)) > 0) all.Append(Encoding.UTF8.GetString(part, 0, n));
        return all.ToString().Trim();
    }
}

/// Hides the real pointer. Only the running Hyprland is told, never the user's config files.
static class SystemPointer
{
    static bool changed;
    public static void Hide() { changed = true; Set(true); }
    /// Always back to visible, and not to "what it was": that could be what a killed copy left behind.
    public static void Restore(bool force = false) { if (!changed && !force) return; Set(false); changed = false; }

    static void Set(bool hidden)
    {
        string on = hidden ? "true" : "false", said = Hyprland.Ask("eval hl.config({ cursor = { invisible = " + on + " } })");
        if (said != "ok") said = Hyprland.Ask("keyword cursor:invisible " + on);       // before Hyprland had Lua configs
        if (said != "ok") throw new InvalidOperationException("Hyprland did not change the pointer: " + said);
    }
}

/// A second, sleeping copy of the program that gives the pointer back if the first one is killed.
static class Guard
{
    static Process copy; static int memory = -1;
    static string Lock => Path.Combine(Hyprland.Folder, "cat-cursor.lock");

    /// One cat per session. The system drops the lock when its owner dies, however that happens.
    public static FileStream TakeLock(int patience)
    {
        for (var w = Stopwatch.StartNew(); ; Thread.Sleep(20))
            try { return new FileStream(Lock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (w.ElapsedMilliseconds < patience) { }
            catch (IOException) { return null; }
    }

    /// Returns once the guard has said it is ready, so the pointer is never hidden without one.
    public static void Start()
    {
        if (copy != null && !copy.HasExited) return;
        copy?.Dispose();
        // Started from a copy in memory with another name, so that nothing that ends every "cat-cursor" takes the guard along.
        if (memory < 0 && (memory = memfd_create("pointer-guard", 1)) >= 0) File.Copy("/proc/self/exe", "/proc/self/fd/" + memory, true);
        copy = Process.Start(new ProcessStartInfo("/proc/self/" + (memory < 0 ? "exe" : "fd/" + memory), "--guard") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true });
        if (copy.StandardOutput.ReadLine() != "ready") throw new InvalidOperationException("The guard that gives the pointer back did not start");
    }

    [DllImport("libc")] static extern int memfd_create([MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint flags);
    [DllImport("libc")] static extern int setsid();
    [DllImport("libc")] static extern int prctl(int what, byte[] name, nint a, nint b, nint c);

    public static int Run()
    {
        setsid();       // Ctrl+C and a closing terminal reach the whole group, and the guard must outlive that
        prctl(15, Encoding.ASCII.GetBytes("pointer-guard\0"), 0, 0, 0);
        Console.WriteLine("ready"); Console.Out.Flush();
        using (var alive = Console.OpenStandardInput()) while (alive.ReadByte() >= 0) { }      // ends when the first copy is gone, even after kill -9
        using var mine = TakeLock(500);
        try { if (mine != null) SystemPointer.Restore(true); }      // unless it was started anew
        catch (SocketException) when (!Hyprland.Running) { }        // Hyprland was closed, and the setting with it
        return 0;
    }
}
