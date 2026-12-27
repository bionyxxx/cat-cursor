using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

/// Every move of this version in one picture, drawn without a screen, to look at after a change.
static class Sheet
{
    public static void Make(string path)
    {
        var acts = new (Act a, float[] t)[] { (Act.idle, new[] { 0, 0.6f, 1.2f, 1.7f }), (Act.walk, new[] { 0, 0.15f, 0.3f, 0.45f }), (Act.run, new[] { 0, 0.1f, 0.2f, 0.3f }), (Act.sit, new[] { 0, 0.8f, 1.6f, 2.4f }), (Act.stretch, new[] { 0.1f, 0.3f, 0.6f, 1.0f }),
            (Act.sleep, new[] { 0.6f, 1.5f, 2.4f, 3.3f }), (Act.wake, new[] { 0.05f, 0.3f, 0.5f, 0.8f }), (Act.purr, new[] { 0.2f, 0.7f, 1.0f, 1.5f }), (Act.fall, new[] { 0.2f, 0.5f, 1.4f, 2.4f }), (Act.play, new[] { 0.1f, 0.5f, 1.0f, 3.4f }) };
        const int cw = 240, ch = 220; int W = cw * 8, H = ch * 7;
        Gl.Start(0); Gl.Canvas(W, H); var g = new Renderer(); Gl.glViewport(0, 0, W, H); Gl.glClearColor(0.91f, 0.91f, 0.91f, 1); Gl.glClear(0x4000); Gl.glEnable(0xC11);
        void Put(int col, int row, Act act, float t, float heading)
        {
            var a = new Animator { heading = heading, gait = act == Act.walk ? 1.6f : act == Act.run ? 2.6f : 1.3f }; a.play(act); a.seek(t);
            int x = col * cw, y = H - (row + 1) * ch; Gl.glScissor(x, y, cw, ch); g.Place(x, y, 1, W, H); Effects.Live(g, a, Overlay.Cat);
        }
        for (int n = 0; n < acts.Length; n++) for (int k = 0; k < 4; k++) Put(n % 2 * 4 + k, n / 2, acts[n].a, acts[n].t[k], -2.3f);
        for (int k = 0; k < 8; k++) { Put(k, 5, Act.walk, 0.2f, k * M.PI / 4); Put(k, 6, Act.run, 0.1f, k * M.PI / 4); }
        int e = Gl.glGetError(); if (e != 0) throw new InvalidOperationException("OpenGL error 0x" + e.ToString("X"));
        Png(path, Gl.Read(W, H), W, H);
    }

    static void Png(string path, byte[] rgba, int w, int h)
    {
        var all = new MemoryStream(); using (var z = new ZLibStream(all, CompressionLevel.Optimal, true)) for (int y = h - 1; y >= 0; y--) { z.WriteByte(0); z.Write(rgba, y * w * 4, w * 4); }
        using var f = File.Create(path); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Part(string name, byte[] data)
        {
            var b = new byte[data.Length + 12]; BinaryPrimitives.WriteInt32BigEndian(b, data.Length); Encoding.ASCII.GetBytes(name, 0, 4, b, 4); data.CopyTo(b, 8);
            uint c = ~0u; for (int i = 4; i < b.Length - 4; i++) { c ^= b[i]; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; }
            BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(b.Length - 4), ~c); f.Write(b);
        }
        var head = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(head, w); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), h); head[8] = 8; head[9] = 6;
        Part("IHDR", head); Part("IDAT", all.ToArray()); Part("IEND", Array.Empty<byte>());
    }
}
