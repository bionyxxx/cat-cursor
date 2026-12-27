using System;
using System.IO;
using System.Reflection;
using static Gl;

/// Draws the cat, and simple lines and shapes around it, on whatever is being drawn on now.
sealed unsafe class Renderer
{
    const string Whole = "#version 300 es\nvoid main() { vec2 p = vec2(gl_VertexID & 2, (gl_VertexID << 1) & 2); gl_Position = vec4(p * 2. - 1., 0., 1.); }";
    const string Around = @"#version 300 es
precision highp float; uniform vec4 box, view; uniform vec2 size; out vec2 at;
void main() { at = vec2((gl_VertexID & 1) == 0 ? box.x : box.z, (gl_VertexID & 2) == 0 ? box.y : box.w); gl_Position = vec4((at * view.x + view.yz) / size * 2. - 1., 0., 1.); }";
    // One path at a time: the distance to its nearest piece gives a smooth edge at any size.
    const string Path = @"#version 300 es
precision highp float; precision highp int; in vec2 at; uniform vec2 pts[40]; uniform int n; uniform float wide; uniform vec4 colour, view; uniform vec3 clip; out vec4 result;
void main() {
    float d = 1e3, side = 1.;
    for (int i = 0; i + 1 < n; i++) {
        vec2 a = pts[i], b = pts[i + 1], e = b - a, w = at - a; d = min(d, length(w - e * clamp(dot(w, e) / max(dot(e, e), 1e-6), 0., 1.)));
        bvec3 c = bvec3(at.y >= a.y, at.y < b.y, e.x * w.y > e.y * w.x); if (all(c) || !any(c)) side = -side;
    }
    d = wide > 0. ? d - wide * .5 : d * side; if (clip.z > 0.) d = max(d, length(at - clip.xy) - clip.z);
    float k = clamp(.5 - d * view.x, 0., 1.) * colour.a; result = vec4(colour.rgb * k, k);
}";
    readonly uint cat, path, cbU, cbP; readonly int box, view, size, pts, count, wide, colour, clip;
    float scale, x, y; int W, H;

    public Renderer()
    {
        string src; using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("cat.glsl"))) src = r.ReadToEnd();
        cat = Program(Whole, src); path = Program(Around, Path);
        glUniformBlockBinding(cat, glGetUniformBlockIndex(cat, "C0"), 0); glUniformBlockBinding(cat, glGetUniformBlockIndex(cat, "C1"), 1);
        uint* b = stackalloc uint[2]; glGenBuffers(2, b); cbU = b[0]; cbP = b[1];
        int At(string n) => glGetUniformLocation(path, n);
        box = At("box"); view = At("view"); size = At("size"); pts = At("pts"); count = At("n"); wide = At("wide"); colour = At("colour"); clip = At("clip");
    }

    /// Where the next drawings go: the canvas' corner in pixels, on a picture of W x H pixels.
    public void Place(double x, double y, double scale, int W, int H) { this.x = (float)x; this.y = (float)y; this.scale = (float)scale; this.W = W; this.H = H; glEnable(0xBE2); glBlendFunc(1, 0x303); }

    public void Cat(RigFrame f)
    {
        var u = f.u; int n = Math.Min(100, f.prims.Count); float ox = -x / scale, oy = -y / scale;
        u.view.x = scale; u.view.y = H; u.view.z = n; u.headC.x -= ox; u.headC.y -= oy;
        Prim* pr = stackalloc Prim[100];
        for (int i = 0; i < n; i++)
        {
            var q = f.prims[i];
            q.a.x -= ox; q.a.y -= oy; q.b.x -= ox; q.b.y -= oy; q.sh.x -= ox; q.sh.y -= oy; q.sh.z -= ox; q.sh.w -= oy; pr[i] = q;
        }
        glBindBufferBase(0x8A11, 0, cbU); glBufferData(0x8A11, sizeof(Uniforms), &u, 0x88E0);
        glBindBufferBase(0x8A11, 1, cbP); glBufferData(0x8A11, sizeof(Prim) * 100, pr, 0x88E0);
        glUseProgram(cat); glDrawArrays(4, 0, 3);
    }

    /// A line `w` units wide with round ends, or with w = 0 the area inside. Canvas units, y up. `inside`: only what falls in this circle (x, y, radius).
    public void Draw(V2[] p, V4 c, float w = 0, V3 inside = default)
    {
        if (c.w <= 0) return;
        if (p.Length > 40) throw new ArgumentException("A path has at most 40 points");
        float m = w / 2 + 2 / scale; var b = new V4(1e9f, 1e9f, -1e9f, -1e9f); foreach (var q in p) b = new V4(M.min(b.x, q.x - m), M.min(b.y, q.y - m), M.max(b.z, q.x + m), M.max(b.w, q.y + m));
        var v = new V4(scale, x, y, 0); var s = new V2(W, H);
        glUseProgram(path); glUniform4fv(box, 1, &b); glUniform4fv(view, 1, &v); glUniform2fv(size, 1, &s); fixed (V2* a = p) glUniform2fv(pts, p.Length, a);
        glUniform1i(count, p.Length); glUniform1f(wide, w); glUniform4fv(colour, 1, &c); glUniform3fv(clip, 1, &inside); glDrawArrays(5, 0, 4);
    }
}
