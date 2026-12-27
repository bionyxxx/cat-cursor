using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

/// This version has no languages yet. The shared files only ask for texts it never shows.
static class Lang { public static string L(string key) => key; }

static partial class SelfTest { public static bool Run() { Behaviour(); Console.Write(log); return ok; } }

static class Program
{
    static int Main(string[] args)
    {
        string flag = args.FirstOrDefault();
        try
        {
            if (flag == "--guard") return Guard.Run();
            if (flag == "--logictest") return SelfTest.Run() ? 0 : 1;
            if (flag == "--sheet" && args.Length == 2) { Sheet.Make(args[1]); return 0; }
            if (flag != null && flag != "--show-pointer") { Console.Error.WriteLine("cat-cursor                  start the cat (Ctrl+C stops it)\ncat-cursor --show-pointer   bring the normal pointer back\ncat-cursor --logictest      check how the cat behaves\ncat-cursor --sheet a.png    draw every move into a picture"); return 2; }
            if (!Hyprland.Running) { Console.Error.WriteLine("Cat Cursor needs Hyprland, and it is not running here."); return 2; }
            if (flag != null) { SystemPointer.Restore(true); return 0; }
            return Run();
        }
        catch (Exception) when (flag == null && !Hyprland.Running) { Console.Error.WriteLine("Hyprland was closed."); return 0; }
        catch (Exception e) { Console.Error.WriteLine("Cat Cursor stopped: " + e); return 3; }
    }

    static int Run()
    {
        using var one = Guard.TakeLock(1000); if (one == null) { Console.Error.WriteLine("Cat Cursor is already running."); return 0; }
        using var a = On(PosixSignal.SIGINT); using var b = On(PosixSignal.SIGTERM); using var c = On(PosixSignal.SIGHUP); using var d = On(PosixSignal.SIGQUIT);
        using var z = On(PosixSignal.SIGTSTP);      // Ctrl+Z would leave a frozen cat and no pointer, so it ends the program too
        Guard.Start();
        try { Overlay.Run(); return 0; }
        finally { try { SystemPointer.Restore(); } catch (Exception e) when (e is System.Net.Sockets.SocketException || e is IOException) { } }      // Hyprland itself was closed
    }
    static PosixSignalRegistration On(PosixSignal s) => PosixSignalRegistration.Create(s, x => { x.Cancel = true; Overlay.Stop = true; });
}
