using System;
using static M;

/// What the character plays with when it is left alone. The same as Toys.swift on the Mac.
enum Plaything { none, any, yarn, mouse, feather, fish }

struct Spot { public V3 p; public float turn; public bool back; }

static partial class Toys
{
    public static readonly Plaything[] Real = { Plaything.yarn, Plaything.mouse, Plaything.feather, Plaything.fish };
    public static Plaything Read(string s) => Enum.TryParse(s, out Plaything p) && Enum.IsDefined(typeof(Plaything), p) ? p : Plaything.yarn;
    public static Plaything Pick(this Plaything p) => p == Plaything.any ? Real[Math.Min(3, (int)random(0, 4))] : p == Plaything.none ? Plaything.yarn : p;

    /// One tap of the ball: from which side, how far along, and whether it flies up this time.
    static void Bat(float t, out float side, out float q, out bool high) { float c = t / 0.75f; int n = (int)c; side = n % 2 == 0 ? 1 : -1; q = frac(c); high = n % 5 == 4; }

    /// Where the toy is after `t` seconds of play, in cat space. The cat's pose follows the same clock.
    public static Spot At(this Plaything toy, float t)
    {
        var s = new Spot();
        switch (toy)
        {
            case Plaything.mouse:
            {
                float u = t % 5.6f, g = 2 * PI * smooth(u / 2.8f);
                s.p = new V3(48 + 7 * sin(2 * g), 22 * sin(g), 5); s.back = u < 2.8f && cos(g) < 0;
                if (u > 3.1f && u < 4.6f) { s.p.y = sin(t * 42) * 0.7f; s.turn = sin(t * 31) * 0.05f; }
                break;
            }
            case Plaything.feather:
                s.p = new V3(37 + 3 * sin(t * 2.3f), 15 * sin(t * 1.9f), 47 + 9 * sin(t * 3.1f)); s.turn = 0.45f * sin(t * 1.9f + 1.2f) + 0.12f * sin(t * 9); break;
            case Plaything.fish:
            {
                float u = t % 6.4f; V3 floor = new V3(42, 0, 6), held = new V3(-1, 0, 53);
                if (u < 2.1f) { float q = frac(u / 0.7f), hop = 4 * q * (1 - q); s.p = floor + new V3(0, 0, 13 * hop); s.turn = sin(q * 2 * PI) * 0.5f; }
                else if (u < 5.4f) { float k = smooth((u - 2.1f) / 0.4f); s.p = V3.Mix(floor, held, k) + new V3(0, sin(t * 15) * 0.8f * k, sin(t * 15) * 1.2f * k + 10 * sin(k * PI)); s.turn = k * (0.25f + sin(t * 15) * 0.09f); }
                else { float k = smooth((u - 5.4f) / 0.5f); s.p = V3.Mix(held, floor, k) + new V3(0, 0, 10 * sin(k * PI)); s.turn = (1 - k) * 0.25f; }
                break;
            }
            default:
            {
                Bat(t, out float a, out float q, out bool high); float e = 1 - (1 - q) * (1 - q);
                s.p = new V3(42, a * 12 * (1 - 2 * e), 8.5f + (high ? 34 : 4) * 4 * q * (1 - q)); s.turn = -s.p.y / 8.5f; break;
            }
        }
        return s;
    }

    /// The pose that goes with the toy.
    public static void Pose(this Plaything toy, ref Pose p, float t)
    {
        float y = toy.At(t).p.y, z = toy.At(t).p.z;
        p.tailBase = new V3(-13, 0, -4); p.tailUp = 0.35f; p.tailCurl = 0.1f; p.tailSide = sin(t * 5) * 0.6f; p.tailSideCurl = sin(t * 5 - 0.9f) * 0.12f;
        switch (toy)
        {
            case Plaything.mouse:
            {
                float u = t % 5.6f; p.tailBase = new V3(-11, 0, 5); p.tailUp = 1;
                if (u < 2.8f)           // low in front, back end wiggling
                {
                    float w = u > 1.7f ? 1 : 0.3f;
                    p.hip = new V3(-15, sin(t * 17) * 2.6f * w, 33); p.chest = new V3(9, 0, 20); p.head = new V3(20, y * 0.22f, 35); p.headPitch = -0.12f; p.headYaw = y * 0.034f;
                    p.fl = new V3(25, 6, 5); p.fr = new V3(25, -6, 5); p.tailSide = sin(t * 9) * 0.5f;
                }
                else if (u < 3.1f)      // jump
                {
                    p.lift = 15 * sin((u - 2.8f) / 0.3f * PI); p.squash = 0.07f;
                    p.hip = new V3(-10, 0, 35); p.chest = new V3(15, 0, 33); p.head = new V3(28, 0, 49); p.headPitch = -0.25f; p.fl = new V3(36, 6, 20); p.fr = new V3(36, -6, 20);
                }
                else if (u < 4.6f)      // got it
                {
                    float b = sin(t * 12) * 1.3f;
                    p.hip = new V3(-13, 0, 36); p.chest = new V3(15, 0, 21); p.head = new V3(25, 0, 38 + b); p.headPitch = -0.3f + b * 0.04f; p.headRoll = sin(t * 6) * 0.12f;
                    p.fl = new V3(42, 6, 7); p.fr = new V3(42, -6, 7); p.squash = u < 3.25f ? -0.1f : 0; p.tailSide = sin(t * 11) * 0.5f;
                }
                else { p.hip = new V3(-14, 0, 28); p.chest = new V3(6, 0, 29); p.head = new V3(17, 0, 51); p.headRoll = 0.2f; p.headPitch = -0.1f; p.fl = new V3(24, 7, 5); p.fr = new V3(20, -7, 5); }
                break;
            }
            case Plaything.feather:
            {
                float c = t / 0.7f, q = frac(c); bool jump = (int)c % 4 == 3, left = y > 0;
                p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 0, 38); p.head = new V3(9, y * 0.18f, 63); p.hipR = 18; p.chestR = 14;
                p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 11, 5); p.hr = new V3(3, -11, 5); p.headYaw = y * 0.03f; p.headPitch = 0.1f + (z - 47) * 0.02f; p.headRoll = y * 0.01f;
                if (jump && q < 0.6f) { float k = sin(q / 0.6f * PI); p.lift = 9 * k; p.hip.z += 8 * k; p.squash = 0.06f * k; p.fl = new V3(31, y + 5, z - 8); p.fr = new V3(31, y - 5, z - 8); }
                else { var to = q < 0.45f ? new V3(30, y, z - 6 + 6 * cos(q / 0.45f * PI)) : new V3(23, left ? 8 : -8, 27); if (left) p.fl = to; else p.fr = to; }
                break;
            }
            case Plaything.fish:
            {
                float u = t % 6.4f;
                if (u < 2.1f)
                {
                    float q = frac(u / 0.7f); bool left = (int)(u / 0.7f) % 2 == 0;
                    Crouch(ref p); p.head.z += (z - 6) * 0.35f; p.headPitch = -0.3f + (z - 6) * 0.025f;
                    var paw = q < 0.25f ? new V3(38, left ? 3 : -3, 9) : new V3(28, left ? 7 : -7, 5 + 14 * smooth((q - 0.6f) / 0.3f)); if (left) p.fl = paw; else p.fr = paw;
                }
                else if (u < 5.4f)      // on its back, hugging and kicking
                {
                    float k = sin(t * 15) * 6;
                    p.rollX = PI * 0.92f; p.lift = 2; p.hip = new V3(-16, 0, 33); p.chest = new V3(12, 0, 34); p.head = new V3(31, 0, 33); p.headPitch = -0.6f; p.headYaw = 0.3f;
                    p.fl = new V3(13, 9, -4); p.fr = new V3(13, -9, -4); p.hl = new V3(-15 + k, 7, -2); p.hr = new V3(-15 - k, -7, -2); p.tailUp = 0; p.tailCurl = 0.03f; p.tailBase = new V3(-13, 0, 0);
                }
                else Crouch(ref p);
                break;
            }
            default:
            {
                Bat(t, out float a, out float q, out bool high);
                Crouch(ref p); p.head.y = y * 0.3f; p.headYaw = y * 0.035f; p.headRoll = -y * 0.008f;
                if (high) { p.head.z += (z - 8) * 0.3f; p.headPitch += (z - 8) * 0.022f; }
                V3 hit = new V3(36, a * (12 - 10 * min(1, q / 0.25f)), 11), wait = new V3(30, -a * 13, 7 + 11 * smooth((q - 0.45f) / 0.3f));
                if (q < 0.35f) { if (a > 0) p.fl = hit; else p.fr = hit; }
                if (q > 0.45f) { if (a > 0) p.fr = wait; else p.fl = wait; }
                break;
            }
        }
    }
    static void Crouch(ref Pose p)
    {
        p.hip = new V3(-11, 0, 18); p.chest = new V3(6, 0, 30); p.head = new V3(17, 0, 50); p.hipR = 18; p.chestR = 14; p.headPitch = -0.22f;
        p.fl = new V3(19, 7, 5); p.fr = new V3(19, -7, 5); p.hl = new V3(-1, 11, 5); p.hr = new V3(-1, -11, 5);
    }
    public static bool Happy(this Plaything toy, float t) => toy == Plaything.mouse ? t % 5.6f > 3.2f && t % 5.6f < 4.6f : toy == Plaything.fish && t % 6.4f > 2.6f && t % 6.4f < 5.3f;
}
