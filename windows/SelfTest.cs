using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Threading;

/// The Mac app's checks, plus a few that only make sense on Windows. A scripted mouse is used, so the real pointer never moves.
static partial class SelfTest
{
    public static bool Logic(string path)
    {
        Behaviour();
        var broken = Sounds.Broken(); Check("every sound is there", broken.Length == 0, string.Join(" ", broken));
        var js = new System.Web.Script.Serialization.JavaScriptSerializer(); int lost = 0;
        for (int i = 0; i < 200; i++) { var r = Style.Surprise(); if (Style.FromJson(js.Deserialize<Dictionary<string, object>>(js.Serialize(r.ToJson()))).Key != r.Key) lost++; } Check("styles survive saving", lost == 0, lost);
        var mac = Style.FromJson(js.Deserialize<Dictionary<string, object>>("{\"id\":\"X\",\"name\":\"From a Mac\",\"animal\":\"fox\",\"pattern\":2,\"accessory\":\"bow\",\"fluff\":2.4000000953674316,\"nose\":true,\"emoji\":\"\U0001F438\"}")); Check("opens a style made on a Mac", mac.animal == Animal.fox && mac.pattern == Pattern.tuxedo && mac.accessory == Accessory.bow && mac.nose);
        var a1 = new Model(); a1.set.sounds = false; a1.set.soundVolume = 0.3; a1.Select("marmalade"); a1.Edit(x => x.fur = "3366FF"); a1.Edit(x => x.name = "Blue"); Check("editing a built-in makes one copy", a1.custom.Count == 1 && a1.Current.name == "Blue" && Style.Builtins[1].fur == "F08C2E");
        a1.Save(); var b1 = new Model(); Check("settings and styles survive a restart", b1.custom.Count == 1 && b1.Current.Key == a1.Current.Key && !b1.set.sounds && b1.set.soundVolume == 0.3); b1.Remove(b1.Current); Check("delete falls back to Midnight", b1.custom.Count == 0 && b1.Current.id == "midnight"); b1.Save();
        var en = Lang.English.texts; var ids = Lang.All.Where(l => l.file == null).Select(l => l.id).ToArray(); Check("ships five languages", new[] { "en", "zh-Hans", "fr", "ja", "es" }.All(ids.Contains), string.Join(" ", ids));
        foreach (var l in Lang.All.Where(l => l.file == null && l.id != "en")) { var gone = en.Keys.Where(k => Language.Base(k) == k && !l.texts.ContainsKey(k)).ToArray(); Check(l.code + " is complete", gone.Length == 0, string.Join(" ", gone)); }
        var need = Enum.GetNames(typeof(Act)).Select(x => "move." + x).Concat(Enum.GetNames(typeof(Plaything)).Select(x => "toy." + x)).Concat(Enum.GetNames(typeof(Animal)).Select(x => "animal." + x)).Concat(Enum.GetNames(typeof(Pattern)).Select(x => "pattern." + x)).Concat(Enum.GetNames(typeof(Accessory)).Select(x => "wear." + x)).Concat(Style.Builtins.Select(x => "style." + x.id)).Where(k => !en.ContainsKey(k)).ToArray(); Check("every move and style has a text", need.Length == 0, string.Join(" ", need));
        Lang.Use("en"); Check("English stays as it was", Style.Builtins.All(x => x.Title == x.name && x.Says == x.word) && Lang.L("menu.off") == "Turn off" && Lang.L("cursor.login") == "Open when I sign in");
        string Finds(params string[] w) => Lang.Match(w)?.id;
        Check("follows the computer", Finds("fr-CA") == "fr" && Finds("zh-CN") == "zh-Hans" && Finds("es-MX") == "es" && Finds("ja") == "ja" && Finds("xx", "ja-JP") == "ja" && Finds("en-GB", "fr") == "en" && Finds("") == null); Check("Traditional Chinese readers don't get Simplified", Finds("zh-Hant-TW") == null && Finds("zh-HK") == null);
        Lang.Use("fr"); var own = Style.Builtins[8].Copy(); string was = own.Title; own.id = "X"; own.word = "Hello"; Check("built-in styles are translated, own names and words are not", was == "Ours" && own.Title == "Bear" && own.Says == "Hello" && Style.Builtins[8].Says == "GROAR !");
        Check("a copy of a copy keeps its name", Model.CopyName("Ours") == "Ours à moi" && Model.CopyName("Ours à moi") == "Ours à moi"); Check("fills in words", Lang.L("delete.ask", "name", "{name} $1") == "Supprimer « {name} $1 » ?");
        Language Read(string t) { try { return new Language(t, "t", null, en); } catch (Language.Problem) { return null; } }
        var bits = Read("{\"language\":\"Test\",\"code\":\"xx\",\"texts\":{\"tab.style\":\"Look\",\"delete.ask\":\"Gone?\",\"nonsense\":\"x\",\"tab.cursor\":5,\"edit.nose\":\" \"}}"); Check("keeps only the good lines of a file", bits != null && bits.texts.Count == 1 && bits.texts["tab.style"] == "Look");
        Check("refuses broken files", Read("{") == null && Read("[]") == null && Read("{\"texts\":{\"tab.style\":\"x\"}}") == null && Read("{\"language\":\"A\",\"texts\":{}}") == null); Check("the file to translate opens again", Read(Lang.Template())?.texts.Count == en.Count && Lang.Template().Contains("My language"));
        string mineFile = Path.Combine(Store.Folder, "in.txt"); File.WriteAllText(mineFile, "{\"language\":\"Nederlands\",\"code\":\"nl\",\"author\":\"../../An na\",\"texts\":{\"tab.style\":\"Stijl\"}}"); var nl = Lang.Add(mineFile); int had = Lang.All.Count; Lang.Add(mineFile);
        b1.Speak(nl.id); Check("somebody's own language works", Lang.L("tab.style") == "Stijl" && Lang.L("tab.cursor") == "Cursor" && Finds("nl-BE") == nl.id, nl.id); Check("its file stays in its folder", Path.GetFullPath(Path.GetDirectoryName(nl.file)) == Path.GetFullPath(Lang.Folder)); Check("adding it again replaces it", Lang.All.Count == had);
        b1.Save(); Lang.Use("en"); var again = new Model(); Check("the language is remembered", again.set.language == nl.id && Lang.Now.id == nl.id); Lang.Remove(nl); again.Speak(""); Check("a language can be removed", Lang.All.Count == had - 1 && Lang.Now.file == null); again.Speak("en"); again.Save();
        b1.AtLogin = true; bool on = b1.AtLogin; b1.AtLogin = false; Check("opens at sign-in, and can be turned off", on && !b1.AtLogin);
        File.WriteAllText(path, log.ToString()); return ok;
    }

    static void Shot(string path) { var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds; using (var i = new Bitmap(b.Width, b.Height)) { using (var g = Graphics.FromImage(i)) g.CopyFromScreen(b.X, b.Y, 0, 0, b.Size); i.Save(path, ImageFormat.Png); } }

    /// Puts the real overlay on the real screen, first with a scripted pointer, then with simulated mouse input.
    public static bool Screen(string dir)
    {
        var area = System.Windows.Forms.Screen.PrimaryScreen.Bounds; double cx = area.Width / 2.0, cy = -area.Height / 2.0; var seen = new HashSet<Act>(); int n = 0, frames = 0; double next = 0; var end = new ManualResetEvent(false);
        var model = new Model(); model.set.sounds = false; model.Select("marmalade");
        var o = new Overlay(model) { done = () => end.Set() };
        o.script = t =>
        {
            var m = At(cx, cy);
            if (t < 1.5) m.p = new P2(cx + 300 * Math.Cos(t * 3), cy + 160 * Math.Sin(t * 3));
            else if (t < 3) m.leftClicks = t > 2.2 && !seen.Contains(Act.leftPaw) ? 1 : 0;
            else if (t < 4) m.scroll = 5;
            else if (t < 5.5) m.volume = t > 4.4 && !seen.Contains(Act.meow) ? 0.8f : (float?)null;
            else if (t < 7) m.p = new P2(cx + 160 * Math.Sin(t * 25), cy);
            else if (t > 10) return null;
            return m;
        };
        o.watch = (t, s, f) => { frames++; seen.Add(f.anim.act); if (t > next) { next = t + 0.5; s.bmp.Save(Path.Combine(dir, $"frame{++n:00}.png"), ImageFormat.Png); } };
        var w = System.Diagnostics.Stopwatch.StartNew(); o.Start(); Thread.Sleep(4800); Shot(Path.Combine(dir, "screen.png")); end.WaitOne(20000); double secs = w.Elapsed.TotalSeconds; o.Stop();
        Check("the cat runs on screen", o.failed == null && frames > 50, $"{frames} frames in {secs:0.0} s, software drawing: {Renderer.Shared.Software} {o.failed}");
        foreach (var a in new[] { Act.run, Act.leftPaw, Act.roll, Act.meow, Act.fall }) Check("shows " + a, seen.Contains(a));

        // Real input, sent through Windows itself
        long arrow = SystemPointer.Fingerprint(); seen.Clear(); o = new Overlay(model); o.watch = (t, s, f) => { lock (seen) seen.Add(f.anim.act); };
        o.Start(); Thread.Sleep(1500); long dot = SystemPointer.Fingerprint(); Check("the arrow turns into a dot", dot != arrow);
        void Send(int x, int y, int data, int flags) => Native.SendInput(1, new[] { new Native.MOUSEINPUT { dx = x, dy = y, data = data, flags = flags } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT)));
        void Move(double x, double y) => Send((int)(x * 65535), (int)(y * 65535), 0, 0x8001);
        bool Saw(Act a) { lock (seen) return seen.Contains(a); }
        for (int i = 0; i < 40; i++) { Move(0.3 + i * 0.01, 0.5); Thread.Sleep(15); } Thread.Sleep(900); Native.GetCursorPos(out var at); Check("simulated mouse moves the pointer", Math.Abs(at.x - 0.69 * area.Width) < 5, at.x); Check("follows the real pointer", Saw(Act.run) || Saw(Act.walk)); double S = Native.Scale(at);
        Check("stands at the real pointer", M.hypot(o.follower.pos.x - at.x / S, o.follower.pos.y + at.y / S) < 45, $"{o.follower.pos.x:0},{o.follower.pos.y:0} pointer {at.x},{at.y}"); Shot(Path.Combine(dir, "live.png"));
        Send(0, 0, 0, 0x8); Send(0, 0, 0, 0x10); Thread.Sleep(600); Check("hears a right click", Saw(Act.rightPaw));
        for (int i = 0; i < 6; i++) { Send(0, 0, -120, 0x800); Thread.Sleep(60); } Thread.Sleep(300); Check("hears scrolling", Saw(Act.roll));
        o.ToggleYarn(); Thread.Sleep(500); Check("throws the yarn", o.HasYarn && o.failed == null); Shot(Path.Combine(dir, "yarn.png")); o.ToggleYarn(); Thread.Sleep(300); Check("puts the yarn away", !o.HasYarn);
        model.set.hidePointer = false; Thread.Sleep(500); Check("shows the arrow when asked", SystemPointer.Fingerprint() == arrow); model.set.hidePointer = true; Thread.Sleep(500);
        // Typing hides everything, but clicks in an administrator program must not be mistaken for typing.
        void Key() { foreach (int up in new[] { 0, 2 }) Native.SendInput(1, new[] { new Native.MOUSEINPUT { type = (IntPtr)1, dx = 0x10, dy = up } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT))); }
        bool Soon(Func<bool> f) => SpinWait.SpinUntil(() => { Thread.Sleep(30); return f(); }, 3000);
        Check("asks Windows what it may hear", Reach.Now() == Hearing.all, Reach.Now());
        Key(); Check("typing hides the dot", Soon(() => SystemPointer.Fingerprint() != dot && SystemPointer.Fingerprint() != arrow));
        o.hearing = () => Hearing.administrator; Check("the dot is back in an administrator program", Soon(() => SystemPointer.Fingerprint() == dot));
        Key(); Thread.Sleep(700); Check("and stays there", SystemPointer.Fingerprint() == dot);
        o.hearing = () => Hearing.elsewhere; Check("the permission screen gets the normal arrow", Soon(() => SystemPointer.Fingerprint() == arrow));
        o.hearing = () => Hearing.all; Check("and the dot returns after it", Soon(() => SystemPointer.Fingerprint() == dot));
        o.Stop(); Check("gives the arrow back", SystemPointer.Fingerprint() == arrow); Check("no errors", o.failed == null, o.failed);
        File.WriteAllText(Path.Combine(dir, "screen.txt"), log.ToString()); return ok;
    }

    /// If a test gets stuck, writes down what every step was doing instead of just timing out.
    static string step = "start";
    static void Watch(string file, int seconds)
    {
        var main = Thread.CurrentThread;
        new Thread(() =>
        {
            Thread.Sleep(seconds * 1000);
#pragma warning disable 618
            string where; try { main.Suspend(); where = new System.Diagnostics.StackTrace(main, false).ToString(); } catch (Exception e) { where = e.Message; } finally { try { main.Resume(); } catch (ThreadStateException) { } }
#pragma warning restore 618
            File.WriteAllText(file, log + "FAIL stuck at " + step + "\n" + where); Environment.Exit(4);
        }) { IsBackground = true }.Start();
    }

    public static bool StudioTest(string dir)
    {
        Directory.CreateDirectory(dir); Watch(Path.Combine(dir, "studio.txt"), 240);
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown }; var model = new Model(); model.set.sounds = false; model.Select("tuxedo");
        var s = new Studio(model); s.Show(); Exception bad = null; app.DispatcherUnhandledException += (o, e) => { bad = e.Exception; e.Handled = true; };
        void Wait(double secs) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(secs) }; t.Tick += (o, e) => { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
        Wait(1.5); s.Snap(Path.Combine(dir, "studio-style.png")); Shot(Path.Combine(dir, "studio-screen.png")); int steps = 0;
        foreach (var now in s.ClickEverything()) { step = now; Wait(0.06); steps++; if (now == "cursor tab") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-cursor.png")); } if (now == "style Emoji") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-emoji.png")); } if (bad != null) { Check(now, false, bad); break; } }
        Check("every button works", bad == null, steps + " presses");
        foreach (var l in Lang.All)
        {
            step = "language " + l.id; model.Speak(l.id); var on = new[] { "bear", "fox", "marmalade", "santa", "midnight", "smoke" };
            foreach (var look in new[] { "yarn", "parts" })
            {
                s.Dress(look); for (int i = 0; i < 6; i++) { if (l.id != "en" && i != 5 && (look == "yarn") != (i % 2 == 0)) continue; model.Select(on[i]); s.OpenTab(i); Wait(0.2); s.Snap(Path.Combine(dir, l.id + "-" + look + "-" + i + ".png")); }
                Studio.Snap(s.Languages(), Path.Combine(dir, l.id + "-picker-" + look + ".png"));
            }
            s.Dress("yarn"); model.Select("frog"); s.OpenTab(0); Wait(0.2); s.Snap(Path.Combine(dir, l.id + "-emoji.png"));
            foreach (var id in new[] { "midnight", "bunny" }) using (var i = Still.Image(Style.Builtins.First(x => x.id == id), Act.meow, 0.5f)) i.Save(Path.Combine(dir, l.id + "-says-" + id + ".png"), ImageFormat.Png);
        }
        Check("switches languages while open", bad == null && model.custom.Count == 0, bad); step = "language menu"; var menu = s.Languages(); Check("the picker lists every language", Studio.Count(menu, "language") == Lang.All.Count + 1, Studio.Count(menu, "language")); s.OpenLanguages(true); Wait(0.3); Check("the picker opens", s.LanguagesOpen); Shot(Path.Combine(dir, "picker-screen.png")); s.OpenLanguages(false); Wait(0.3); Check("the picker closes", !s.LanguagesOpen && bad == null, bad); model.Speak("en");
        step = "own styles"; model.Select("fox"); model.Edit(x => x.fur = "3366FF"); model.Add(Style.Surprise()); Wait(0.6); s.Snap(Path.Combine(dir, "studio-own.png"));
        foreach (bool red in new[] { true, false }) { Model.Red = red; Still.AppIcon(Style.Builtins[1], 256).Save(Path.Combine(dir, red ? "icon-yarn.png" : "icon-parts.png")); }
        step = "every setting"; int pressed = 0; foreach (var look in new[] { "parts", "yarn" }) { s.Dress(look); for (int i = 0; i < 6; i++) { pressed += s.ClickForm(i); Wait(0.05); } } Check("every setting moves", pressed > 100 && bad == null, pressed + " " + bad); Check("the design is remembered", model.set.look == "yarn"); s.Snap(Path.Combine(dir, "studio-after.png")); Check("own styles appear", model.custom.Count == 2 && bad == null, bad);
        step = "closing"; s.Close(); Wait(0.2); Check("closes", bad == null, bad); File.WriteAllText(Path.Combine(dir, "studio.txt"), log.ToString()); return ok;
    }
}
