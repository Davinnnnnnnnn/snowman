using System;
using System.Collections.Generic;

namespace DesktopSnowman {

// All lengths are "units": 1 unit = 1 dip of the reference recording, times the size setting.
class Input { public float X, Y, VX, VY; public bool Down, Pressed; public float Wheel; public float Idle; }

class Flake { public float X, Y, VX, VY, R, Fall, Phase, Alpha, Rot; public int Shape; public float Lift; }
class Chunk { public float X, Y, VX, VY, R, Rot, VR; public int Seed; }
class Debris { public int Kind; public float X, Y, VX, VY, Rot, VR, R, Fade = 1; }
class Ghost { public float X, Y, VY, R, Rot; public int Seed; }
class Mound { public float X, Area, T; }
class Spark { public float X, Y, VX, VY, T, Rot, R; }
class Ball { public float R, Rot; public int Seed; }

class Stack {
    public List<Ball> Balls = new List<Ball>();
    public float X, Y;              // centre of the lowest ball
    public float VX, VY;
    public bool Air, Held;
    public float TopDX, TopDY;      // offset of a freshly dropped ball easing into place
    public float Face, Scarf, FaceDelay;
    public float LookX, LookY = 0.2f;
    public float Wob, WobV, Sq, SqV, Hop, HopV;
    public float Happy, Wave, Squint, Blink = 2, Collapse = -1, Age, MaxR = 17;
    public int N { get { return Balls.Count; } }
    public float BallY(int i) {
        float y = Y;
        for (int k = 1; k <= i; k++) y -= 0.83f * (Balls[k - 1].R + Balls[k].R);
        return y;
    }
}

class Critter {                      // the little Claude living under the snow
    public int State;                // 0 hidden 1 rumble 2 peek 3 out 4 digging in
    public float X, VX, T, Out, Walk, Hop, HopV, Blink = 1.5f, LookX, LookY, Away, Cap = 1, Happy, Dwell, Cool;
}

class World {
    public const float Cell = 1.5f, Residue = 1.2f, Rmax = 17f;
    public float W, H, Floor;
    public float[] G; float[] capNoise;
    public List<Flake> Flakes = new List<Flake>();
    public List<Chunk> Chunks = new List<Chunk>();
    public List<Debris> Bits = new List<Debris>();
    public List<Ghost> Ghosts = new List<Ghost>();
    public List<Mound> Mounds = new List<Mound>();
    public List<Spark> Sparks = new List<Spark>();
    public List<Stack> Stacks = new List<Stack>();
    public Critter Pal = new Critter();
    public float Wind, Cap = 22; public int FlakeCount = 70;
    public float Time; public bool Asleep;
    public Random Rnd;
    Stack rolling, held, poked; float grabDX, grabDY, pokeX, pokeY;
    float pool, poolX, intro;
    float lastX, lastY; bool hasLast;

    public World(float w, float h, int seed) {
        W = w; H = h; Floor = h; Rnd = new Random(seed);
        int n = (int)(w / Cell) + 3; G = new float[n]; capNoise = new float[n];
        float a = R(0, 6), b = R(0, 6), c = R(0, 6);
        for (int i = 0; i < n; i++) {
            float x = i * Cell;
            capNoise[i] = (float)(0.5 * Math.Sin(x / 61 + a) + 0.3 * Math.Sin(x / 27 + b) + 0.2 * Math.Sin(x / 13.7 + c));
            G[i] = Residue;
        }
        for (int i = 0; i < 200; i++) Flakes.Add(NewFlake(true));
        Stack s = new Stack(); s.X = w * 0.12f;
        s.Balls.Add(NewBall(13.3f)); s.Balls.Add(NewBall(11.2f));
        s.Y = Floor - 13; s.Face = 1; Stacks.Add(s);
    }
    public float R(double a, double b) { return (float)(a + Rnd.NextDouble() * (b - a)); }
    public Ball NewBall(float r) { Ball b = new Ball(); b.R = r; b.Rot = R(-0.5, 0.5); b.Seed = Rnd.Next(1000); return b; }
    static float Cl(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
    static float Ease(float rate, float dt) { return 1 - (float)Math.Exp(-rate * dt); }
    int Idx(float x) { int i = (int)(x / Cell + 0.5f); return i < 0 ? 0 : i >= G.Length ? G.Length - 1 : i; }
    public float Snow(float x) {
        float f = Cl(x / Cell, 0, G.Length - 1.01f); int i = (int)f; f -= i; return G[i] * (1 - f) + G[i + 1] * f;
    }
    public float Surface(float x) { return Floor - Snow(x); }

    Flake NewFlake(bool anywhere) {
        Flake f = new Flake(); float depth = R(0, 1); depth *= depth;
        f.X = R(-0.05 * W, 1.05 * W); f.Y = anywhere ? R(0, H) : R(-6, 4);
        f.R = 0.55f + 1.0f * depth; f.Fall = 16 + 22 * depth + R(0, 6);
        f.Alpha = 0.45f + 0.5f * depth; f.Phase = R(0, 6.28); f.Shape = Rnd.Next(6); f.Rot = R(0, 6.28); f.VY = f.Fall;
        return f;
    }
    void Deposit(float x, float area, float sigma, bool capped) {
        int c = Idx(x), k = (int)(sigma * 3 / Cell) + 1; float norm = area / (sigma * 2.507f);
        for (int i = Math.Max(0, c - k); i <= Math.Min(G.Length - 1, c + k); i++) {
            float d = i * Cell - x, v = norm * (float)Math.Exp(-d * d / (2 * sigma * sigma));
            if (capped) { float cap = Cap * (1 + 0.3f * capNoise[i]); v *= Cl(1.15f - G[i] / cap, 0, 1); }
            G[i] += v;
        }
    }
    float Eat(float x0, float x1, float frac) {
        if (x1 < x0) { float t = x0; x0 = x1; x1 = t; }
        if (x1 < 0 || x0 > W) return 0;
        float got = 0;
        for (int i = Idx(x0); i <= Idx(x1); i++) {
            float t = (G[i] - Residue) * frac; if (t > 0) { G[i] -= t; got += t * Cell; }
        }
        return got;
    }
    public void Puff(float x, float y, float vx, float vy, float spread, float r) {
        if (Chunks.Count > 260) return;
        Chunk c = new Chunk(); c.X = x; c.Y = y; c.VX = vx + R(-spread, spread); c.VY = vy + R(-spread, spread) * 0.6f;
        c.R = r * R(0.45, 1.15); c.Seed = Rnd.Next(6); c.Rot = R(0, 6); c.VR = R(-6, 6); Chunks.Add(c);
    }

    // ---- what is under the cursor?  0 nothing, 1 loose ball, 2 snowman, 3 Claude
    public int Hit(float x, float y, out Stack hit) {
        hit = null;
        if (Pal.State >= 2 && Pal.State <= 3 && Pal.Out > 0.4f) {
            float py = Surface(Pal.X) - 12 + (1 - Pal.Out) * 24 + Pal.Hop;
            if (Math.Abs(x - Pal.X) < 17 && Math.Abs(y - py) < 13 && y < Floor) return 3;
        }
        if (y > Floor + 1) return 0;
        for (int s = Stacks.Count - 1; s >= 0; s--) {
            Stack k = Stacks[s];
            for (int i = 0; i < k.N; i++) {
                float dx = x - k.X, dy = y - k.BallY(i), r = k.Balls[i].R + 1.5f;
                if (dx * dx + dy * dy < r * r) { hit = k; return k.N == 1 ? 1 : 2; }
            }
        }
        return 0;
    }
    public bool Dragging { get { return held != null || poked != null; } }
    public bool Busy { get { return Dragging || Chunks.Count > 0 || Mounds.Count > 0 || Bits.Count > 0 || PalMoving || Sparks.Count > 0 || intro < 2.5f || StacksMoving; } }
    bool PalMoving { get { return Pal.State != 0 && (Pal.State != 3 || Math.Abs(Pal.VX) > 3 || Pal.Hop < -0.1f || Pal.Happy > 0); } }
    bool StacksMoving { get {
        foreach (Stack s in Stacks) if (s.Air || s.Collapse >= 0 || s.Wave > 0 || s.Hop < -0.1f || Math.Abs(s.Wob) > 0.01f || Math.Abs(s.Sq) > 0.01f || (s.N == 1 && Math.Abs(s.VX) > 4) || (s.N > 1 && s.Face < 1)) return true;
        return false; } }

    public void MoveFloor(float f) {
        float d = f - Floor; if (d == 0) return; Floor = f;
        foreach (Stack s in Stacks) if (!s.Held) s.Y += d;
        foreach (Chunk c in Chunks) c.Y += d;
        foreach (Debris b in Bits) b.Y += d;
        foreach (Ghost g in Ghosts) g.Y += d;
    }

    public void Step(float dt, Input n, bool interactive) {
        Time += dt; Asleep = n.Idle > 75;
        if (intro < 2.5f) {                       // the first blanket of snow fades up
            intro += dt; float target = Cl(intro / 2.2f, 0, 1); target = target * target * (3 - 2 * target);
            for (int i = 0; i < G.Length; i++) G[i] = Math.Max(G[i], Residue + target * (11 + 4 * capNoise[i]));
        }
        if (!hasLast) { lastX = n.X; lastY = n.Y; hasLast = true; }
        if (interactive) Hands(dt, n);
        else { if (held != null) { held.Held = false; held = null; } poked = null; }
        Snowfall(dt, n);
        StepStacks(dt, n);
        StepBits(dt);
        if (interactive) StepPal(dt, n); else if (Pal.State > 0 && Pal.State != 4) { Pal.State = 4; Pal.T = 0; } else if (Pal.State == 4) StepPal(dt, n);
        Relax();
        lastX = n.X; lastY = n.Y;
    }

    void Hands(float dt, Input n) {
        if (n.Pressed) {
            Stack s; int h = Hit(n.X, n.Y, out s);
            if (h == 1) {
                held = s; s.Held = true; s.Air = true; rolling = null; grabDX = Cl(s.X - n.X, -8, 8); grabDY = Cl(s.Y - n.Y, -8, 8);
                for (int i = 0; i < 4; i++) Puff(s.X + R(-8, 8), s.Y + s.Balls[0].R * 0.8f, 0, -20, 30, 1.8f);
            } else if (h == 2) { poked = s; pokeX = n.X; pokeY = n.Y; s.SqV += 2.2f; }
            else if (h == 3) {
                Pal.HopV = -150; Pal.Happy = 1.2f; Pal.Cap = 0;
                for (int i = 0; i < 3; i++) { Spark k = new Spark(); k.X = Pal.X + (i - 1) * 11; k.Y = Surface(Pal.X) - 36; k.VX = (i - 1) * 9; k.VY = R(-34, -24); k.R = R(3.4, 5); k.Rot = R(0, 1); k.T = -0.07f * i; Sparks.Add(k); }
            }
        }
        if (poked != null) {
            float dx = n.X - pokeX, dy = n.Y - pokeY;
            poked.Wob += (Cl(dx * 0.012f, -0.3f, 0.3f) - poked.Wob) * Ease(20, dt); poked.WobV = 0;
            if (dx * dx + dy * dy > 34 * 34) { Topple(poked, Cl(n.VX * 0.25f, -160, 160)); poked = null; }
            else if (!n.Down) { poked.HopV = -115; poked.Happy = 1.5f; poked.Wave = 1.5f; poked = null; }
        }
        if (held != null) {
            if (!Stacks.Contains(held)) held = null;
            else {
                Stack s = held; float tx = n.X + grabDX, ty = Cl(n.Y + grabDY, s.Balls[0].R + 2, Floor - s.Balls[0].R * 0.9f);
                s.VX += ((tx - s.X) * 170 - s.VX * 21) * dt; s.VY += ((ty - s.Y) * 170 - s.VY * 21) * dt;
                s.X += s.VX * dt; s.Y += s.VY * dt; s.Balls[0].Rot += s.VX * dt * 0.012f;
                if (!n.Down) { s.Held = false; s.VX = Cl(s.VX, -620, 620); s.VY = Cl(s.VY, -420, 420); held = null; }
            }
        }

        // ---- sweeping the snow with the cursor
        float x0 = lastX, x1 = n.X, mx = x1 - x0; float adx = Math.Abs(mx), ady = Math.Abs(n.Y - lastY);
        float dir = mx > 0 ? 1 : -1;
        bool band = n.Y > Floor - 46 && n.Y < Floor + 8;
        if (held != null || poked != null || !band || n.X < -5 || n.X > W + 5) { Detach(); pool *= (float)Math.Exp(-dt * 2); return; }
        if (rolling != null && (!Stacks.Contains(rolling) || rolling.N != 1 || rolling.Air)) rolling = null;
        if (adx > 0.3f && rolling == null) {
            foreach (Stack s in Stacks) {
                if (s.N != 1 || s.Air) continue; float r = s.Balls[0].R;
                float lo = Math.Min(x0, x1) - r * 0.8f, hi = Math.Max(x0, x1) + r * 0.8f;
                if (s.X > lo && s.X < hi && n.Y > s.Y - r * 0.25f && Math.Abs(n.VX) > 45) { rolling = s; break; }
            }
        }
        if (rolling != null) {
            float r = rolling.Balls[0].R, want = n.X + dir * r * 0.15f;
            if (adx < 0.02f && Math.Abs(n.VX) < 25) Detach();
            else if (Math.Abs(want - rolling.X) > 150) Detach();
            else rolling.VX = Cl((want - rolling.X) * 14 + n.VX * 0.35f, -2600, 2600);
        } else if (adx > 0.4f && adx > ady * 0.4f && n.Y > Math.Min(Surface(x0), Surface(x1)) - 5) {
            float got = Eat(x0 - 2.5f, x1 + 2.5f, 0.93f);
            if (got > 0) {
                pool += got * 0.55f; poolX = x1;
                int c = Math.Min(7, 1 + (int)(got / 22)); if (R(0, 1) < got / 14)
                    for (int i = 0; i < c; i++) Puff(R(Math.Min(x0, x1), Math.Max(x0, x1)), Surface(x1) - R(2, 7), -dir * R(5, 55) + n.VX * 0.12f, -R(45, 120), 25, 2.1f);
            }
            if (pool > 95 && LooseCount() < 9 && Clear(x1, 8)) {
                Stack s = new Stack(); s.MaxR = R(13.5, Rmax); s.Balls.Add(NewBall(6f)); s.X = x1 + dir * 2; s.Y = Surface(s.X) - 3; s.VX = n.VX * 0.6f;
                Stacks.Add(s); rolling = s; pool = 0;
            }
        }
        if (n.Wheel != 0) Wheel(n);
    }
    void Detach() { if (rolling != null) { rolling.VX = Cl(rolling.VX * 0.35f, -190, 190); rolling = null; } }
    int LooseCount() { int c = 0; foreach (Stack s in Stacks) if (s.N == 1) c++; return c; }
    bool Clear(float x, float r) { foreach (Stack s in Stacks) if (Math.Abs(s.X - x) < s.Balls[0].R * 0.8f + r) return false; return true; }

    void Wheel(Input n) {
        float w = Cl(n.Wheel, -3, 3);
        if (w > 0) {                                // scroll up: powder fountain
            float got = Eat(n.X - 16, n.X + 16, 0.22f * w); int c = (int)Math.Min(12, 1 + got / 9);
            for (int i = 0; i < c; i++) Puff(n.X + R(-13, 13), Surface(n.X) - 2, 0, -R(80, 215) * (0.7f + 0.3f * w), 38, 2.0f);
            for (int i = 0; i < c && Flakes.Count < 330; i++) {
                Flake f = NewFlake(true); f.X = n.X + R(-12, 12); f.Y = Surface(n.X) - 3; f.VX = R(-60, 60); f.VY = -R(90, 260); f.Lift = 1.1f; Flakes.Add(f);
            }
        } else {                                    // scroll down: gather it into a little hill
            float got = 0; for (int i = Idx(n.X - 85); i <= Idx(n.X + 85); i++) {
                float d = Math.Abs(i * Cell - n.X); if (d < 17) continue;
                float t = (G[i] - Residue) * 0.13f * -w * (1 - d / 90); if (t > 0) { G[i] -= t; got += t * Cell; }
            }
            if (Snow(n.X) < 62) Deposit(n.X, got, 9, false); else Deposit(n.X, got, 34, false);
            for (int i = 0; i < 3; i++) { float s = i % 2 == 0 ? 1 : -1; Puff(n.X + s * R(25, 60), Surface(n.X + s * 40) - 2, -s * R(50, 110), -R(40, 90), 14, 1.6f); }
        }
        foreach (Stack s in Stacks) { float d = s.X - n.X; if (Math.Abs(d) < 70) { s.WobV += (d > 0 ? 1 : -1) * 1.3f * Math.Abs(w); if (w > 0 && !s.Air) s.HopV = Math.Min(s.HopV, -45 * w); } }
        if (Pal.State == 3 && Math.Abs(Pal.X - n.X) < 80) { Pal.HopV = -110; Pal.Happy = 0.8f; }
    }

    public void Topple(Stack s, float push) {
        if (!Stacks.Remove(s)) return; if (rolling == s) rolling = null; if (held == s) held = null; if (poked == s) poked = null;
        float area = 0;
        for (int i = 0; i < s.N; i++) {
            Ball b = s.Balls[i]; area += 3.1416f * b.R * b.R; Ghost g = new Ghost(); g.X = s.X; g.Y = s.BallY(i); g.R = b.R; g.Rot = b.Rot; g.Seed = b.Seed; g.VY = 30 + 25 * i; Ghosts.Add(g);
            for (int k = 0; k < 6; k++) { float d = k % 2 == 0 ? 1 : -1; Puff(s.X + d * b.R * R(0.6, 1.1), g.Y + R(-6, 6), d * R(30, 125) + push, -R(20, 130), 20, 2.9f); }
        }
        Mound m = new Mound(); m.X = s.X; m.Area = area * 0.72f; Mounds.Add(m);
        if (s.N >= 2 && s.Face > 0.3f) {
            float hy = s.BallY(s.N - 1), hr = s.Balls[s.N - 1].R, by = s.BallY(s.N - 2), br = s.Balls[s.N - 2].R;
            if (s.N >= 4) { hy = s.BallY(2); hr = s.Balls[2].R; by = s.BallY(1); br = s.Balls[1].R; }
            Bit(1, s.X + hr * 0.3f, hy, 26, -60, 4, hr); Bit(2, s.X - br, by, -45, -40, -3, br); Bit(3, s.X + br, by, 45, -40, 3, br);
            if (s.N >= 3) Bit(0, s.X, hy + hr, -8, -45, -3.4f, hr);
        }
    }
    void Bit(int k, float x, float y, float vx, float vy, float vr, float r) { Debris d = new Debris(); d.Kind = k; d.X = x; d.Y = y; d.VX = vx; d.VY = vy; d.VR = vr; d.R = r; Bits.Add(d); }

    void Snowfall(float dt, Input n) {
        float gust = Cl(n.VX * 0.085f, -130, 130);
        Wind += (gust - Wind) * Ease(Math.Abs(gust) > Math.Abs(Wind) ? 5 : 0.9f, dt);
        float breeze = 5 * (float)Math.Sin(Time * 0.23) + 3 * (float)Math.Sin(Time * 0.61 + 1);
        for (int i = Flakes.Count - 1; i >= 0; i--) {
            Flake f = Flakes[i];
            float near = 1.0f; float dx = f.X - n.X, dy = f.Y - n.Y, d2 = dx * dx + dy * dy;
            float tx = (Wind + breeze) * (0.55f + 0.45f * f.R) * near + 6 * (float)Math.Sin(Time * 1.1 + f.Phase), ty = f.Fall;
            if (d2 < 85 * 85) {                      // swirl dragged along by the cursor
                float k = 1 - (float)Math.Sqrt(d2) / 85; k *= k;
                f.VX += Cl(n.VX, -1200, 1200) * k * 3.2f * dt; f.VY += Cl(n.VY, -1200, 1200) * k * 2.4f * dt;
            }
            float drag = f.Lift > 0 ? 2.4f : 1.9f; f.Lift -= dt;
            f.VX += (tx - f.VX) * Ease(drag, dt); f.VY += (ty - f.VY) * Ease(drag, dt);
            f.X += f.VX * dt; f.Y += f.VY * dt; f.Rot += (f.VX * 0.02f + 0.3f) * dt;
            if (f.X < -0.06f * W) f.X += 1.11f * W; else if (f.X > 1.06f * W) f.X -= 1.11f * W;
            if (f.Y > Surface(f.X) + 0.5f || f.Y < -40) {
                if (f.Y > 0 && f.X > 0 && f.X < W) Deposit(f.X, 7 * f.R, 5, true);
                if (Flakes.Count > FlakeCount) Flakes.RemoveAt(i); else Flakes[i] = NewFlake(false);
            }
        }
        if (Flakes.Count < FlakeCount && R(0, 1) < dt * 30) Flakes.Add(NewFlake(false));
        for (int i = Chunks.Count - 1; i >= 0; i--) {
            Chunk c = Chunks[i]; c.VY += 430 * dt; c.X += c.VX * dt; c.Y += c.VY * dt; c.Rot += c.VR * dt;
            if (c.VY > 0 && c.Y > Surface(c.X)) { if (c.X > 0 && c.X < W) Deposit(c.X, 2.6f * c.R * c.R, 3 + c.R, false); Chunks.RemoveAt(i); }
        }
    }

    void StepStacks(float dt, Input n) {
        for (int si = Stacks.Count - 1; si >= 0; si--) {
            if (si >= Stacks.Count) continue;
            Stack s = Stacks[si]; Ball b = s.Balls[0]; s.Age += dt;
            float rest = Floor - b.R * 0.96f - Math.Max(0, Snow(s.X) - Residue) * 0.55f;
            if (s.Held) { s.Sq *= 0.9f; continue; }
            if (s.Air) {
                s.VY += 900 * dt; s.X += s.VX * dt; s.Y += s.VY * dt; b.Rot += s.VX / b.R * dt * 0.6f; s.VX *= (float)Math.Exp(-0.5f * dt);
                if (s.Y < b.R && s.VY < 0) s.VY = 0;
                bool gone = false;
                foreach (Stack t in Stacks) {
                    if (t == s || t.Air || t.Collapse >= 0) continue;
                    for (int i = t.N - 1; i >= 0 && !gone; i--) {
                        float R2 = t.Balls[i].R, ty = t.BallY(i), dx = s.X - t.X, dy = s.Y - ty, d = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (d > (b.R + R2) * 0.88f) continue;
                        float speed = Math.Abs(s.VX);
                        if (i == t.N - 1 && t.N < 4 && dy < -R2 * 0.3f && Math.Abs(dx) < (R2 + b.R) * 0.62f && speed < 330) { Merge(s, t); gone = true; }
                        else if (speed > 240 || dy < 0) {    // snowball fight
                            t.WobV += Cl(s.VX * 0.012f, -7, 7); t.Squint = 0.6f; Splat(s); gone = true;
                            if (speed > 520 && t.N > 1) { Topple(t, Cl(s.VX * 0.2f, -120, 120)); }
                        } else { s.X = t.X + (dx < 0 ? -1 : 1) * (b.R + R2) * 0.8f; s.VX = 0; }
                    }
                    if (gone) break;
                }
                if (gone) continue;
                if (s.Y > rest) {
                    s.Y = rest;
                    if (s.VY > 230) { for (int i = 0; i < 5; i++) Puff(s.X + R(-10, 10), Surface(s.X) - 1, R(-60, 60), -R(30, 90), 15, 1.8f); s.SqV = Math.Min(5, s.VY * 0.011f); s.VY *= -0.24f; }
                    else { s.Air = false; s.SqV += s.VY * 0.008f; s.VY = 0; s.VX *= 0.6f; }
                }
            } else {
                s.Y += (rest - s.Y) * Ease(9, dt);
                if (s.N == 1) {
                    float px = s.X; s.X += s.VX * dt; float moved = s.X - px;
                    foreach (Stack t in Stacks) {
                        if (t == s || t.Air) continue; float gap = (t.Balls[0].R + b.R) * 0.8f, d = s.X - t.X;
                        float dPrev = px - t.X;
                        if (Math.Abs(d) < gap || d * dPrev < 0) {
                            float side = dPrev < 0 ? -1 : 1; if (Math.Abs(s.VX) > 70) t.WobV -= side * Cl(Math.Abs(s.VX) * 0.004f, 0, 2.2f);
                            float to = t.X + side * gap; s.X = Math.Abs(dPrev) < gap ? px + (to - px) * Ease(10, dt) : to; moved = 0; if (rolling == s) rolling = null; s.VX = 0;
                        }
                    }
                    b.Rot += moved / b.R; s.VX *= (float)Math.Exp(-(rolling == s ? 0 : 3.4f) * dt);
                    if (Math.Abs(moved) > 0.05f && b.R < s.MaxR - 0.2f) {
                        float room = 1 - (float)Math.Pow(b.R / s.MaxR, 7);
                        float got = Eat(px - b.R * 0.4f, s.X + b.R * 0.4f, 0.9f * room * Math.Min(1, Math.Abs(moved) / 2.2f));
                        b.R = Math.Min(s.MaxR, (float)Math.Sqrt(b.R * b.R + got * 0.42f / 3.1416f));
                        if (R(0, 1) < got / 60) Puff(px - Math.Sign(moved) * b.R * 0.7f, Surface(px) - 2, -Math.Sign(moved) * R(0, 25), -R(25, 70), 12, 1.9f);
                    }
                    if (s.X < -b.R - 6 || s.X > W + b.R + 6) { Stacks.RemoveAt(si); if (rolling == s) rolling = null; continue; }
                    if (b.R < 7.5f && s.Age > 9 && rolling != s) { Splat(s); continue; }
                }
            }
            s.TopDX *= 1 - Ease(16, dt); s.TopDY *= 1 - Ease(16, dt);
            s.WobV += (-s.Wob * 190 - s.WobV * 7) * dt; s.Wob = Cl(s.Wob + s.WobV * dt, -0.45f, 0.45f);
            s.SqV += (-s.Sq * 330 - s.SqV * 13) * dt; s.Sq = Cl(s.Sq + s.SqV * dt, -0.25f, 0.3f);
            s.HopV += 620 * dt; s.Hop += s.HopV * dt; if (s.Hop > 0) { if (s.HopV > 60) s.SqV += s.HopV * 0.018f; s.Hop = 0; s.HopV = 0; }
            if (s.Happy > 0) s.Happy -= dt; if (s.Wave > 0) s.Wave -= dt;
            s.Blink -= dt; if (s.Blink < -0.13f) s.Blink = R(2, 6); if (s.Squint > 0) s.Squint -= dt;
            if (s.N >= 2 && s.N <= 3) {
                if (s.FaceDelay > 0) s.FaceDelay -= dt; else s.Face = Math.Min(1, s.Face + dt * 4.5f);
                s.Scarf = s.N == 3 && s.FaceDelay <= 0 ? Math.Min(1, s.Scarf + dt * 4.5f) : Math.Max(0, s.Scarf - dt * 6);
                float hx = s.X, hy = s.BallY(s.N - 1), dx = n.X - hx, dy = n.Y - hy, d = (float)Math.Sqrt(dx * dx + dy * dy), m = d / (d + 26);
                if (d < 1) { d = 1; m = 0; }
                float e = Ease(9, dt); s.LookX += (dx / d * m - s.LookX) * e; s.LookY += (dy / d * m - s.LookY) * e;
                if (Math.Abs(dx) < 45 && d > 20 && d < 75 && n.Idle > 0.5f && n.Idle < 3 && s.Wave <= 0) s.Wave = 1.6f;   // hello!
            }
            if (s.Collapse >= 0) { s.Collapse += dt; s.Wob = 0.07f * (float)Math.Sin(s.Collapse * 38); if (s.Collapse > 0.22f) Topple(s, 0); }
        }
    }
    void Merge(Stack s, Stack t) {
        Ball b = s.Balls[0]; Stacks.Remove(s); t.Balls.Add(b); int k = t.N - 1;
        t.TopDX = s.X - t.X; t.TopDY = s.Y - t.BallY(k); t.WobV += Cl(s.VX * 0.006f + t.TopDX * 0.05f, -3, 3); t.SqV += Cl(s.VY * 0.006f, 0.8f, 3.2f);
        t.FaceDelay = 0.28f; if (t.N < 4) { t.Face = 0; } else t.Collapse = 0;
        for (int i = 0; i < 5; i++) Puff(t.X + R(-8, 8), t.BallY(k) + b.R * 0.9f, R(-45, 45), -R(5, 40), 12, 1.4f);
    }
    void Splat(Stack s) {
        Stacks.Remove(s); if (rolling == s) rolling = null; Ball b = s.Balls[0]; int c = (int)(b.R * 1.3f);
        for (int i = 0; i < c; i++) Puff(s.X + R(-b.R, b.R) * 0.7f, s.Y + R(-b.R, b.R) * 0.7f, -s.VX * 0.12f + R(-70, 70), -R(10, 110), 20, 2.7f);
    }

    void StepBits(float dt) {
        for (int i = Mounds.Count - 1; i >= 0; i--) {
            Mound m = Mounds[i]; float dur = 0.4f, step = Math.Min(dt, dur - m.T); m.T += dt; float f = Cl(m.T / dur, 0, 1);
            Deposit(Cl(m.X, 0, W), m.Area * step / dur, 13 + 26 * f, false); if (m.T >= dur) Mounds.RemoveAt(i);
        }
        for (int i = Ghosts.Count - 1; i >= 0; i--) { Ghost g = Ghosts[i]; g.VY += 620 * dt; g.Y += g.VY * dt; if (g.Y - g.R > Surface(g.X)) Ghosts.RemoveAt(i); }
        for (int i = Bits.Count - 1; i >= 0; i--) {
            Debris d = Bits[i]; d.VY += 330 * dt; bool down = d.Y > Surface(d.X) + 1;
            if (down) { d.VY = Math.Min(d.VY, 26); d.VX *= 0.86f; d.VR *= 0.9f; d.Fade -= dt * 3.2f; }
            d.X += d.VX * dt; d.Y += d.VY * dt; d.Rot += d.VR * dt; if (d.Fade <= 0) Bits.RemoveAt(i);
        }
        for (int i = Sparks.Count - 1; i >= 0; i--) { Spark k = Sparks[i]; k.T += dt; if (k.T < 0) continue; k.X += k.VX * dt; k.Y += k.VY * dt; k.VY *= 1 - 0.9f * dt; k.Rot += dt * 1.2f; if (k.T > 1.1f) Sparks.RemoveAt(i); }
    }

    void StepPal(float dt, Input n) {
        Critter p = Pal; float speed = (float)Math.Sqrt(n.VX * n.VX + n.VY * n.VY);
        bool band = n.Y > Floor - 52 && n.X > 0 && n.X < W && held == null && poked == null;
        p.T += dt; p.Cool -= dt; p.Blink -= dt; if (p.Blink < -0.13f) p.Blink = R(1.4, 4.5); if (p.Happy > 0) p.Happy -= dt;
        p.HopV += 640 * dt; p.Hop += p.HopV * dt; if (p.Hop > 0) { p.Hop = 0; p.HopV = 0; }
        float dx = n.X - p.X, dy = n.Y - (Surface(p.X) - 14), d = (float)Math.Sqrt(dx * dx + dy * dy) + 1, m = d / (d + 22);
        p.LookX += (dx / d * m - p.LookX) * Ease(9, dt); p.LookY += (dy / d * m - p.LookY) * Ease(9, dt);
        if (p.State == 0) {
            p.Out = 0; p.Dwell = band && speed < 30 && p.Cool <= 0 ? p.Dwell + dt : 0;
            if (p.Dwell > 0.9f) {
                float side = n.X > W / 2 ? -1 : 1;
                for (int k = 0; k < 12; k++) { float x = n.X + side * (26 + 9 * k); if (x > 20 && x < W - 20 && Clear(x, 17)) { p.X = x; p.State = 1; p.T = 0; p.Cap = 1; p.VX = 0; p.Dwell = 0; break; } side = -side; }
            }
        } else if (p.State == 1) {
            if (R(0, 1) < dt * 26) Puff(p.X + R(-10, 10), Surface(p.X) - 1, 0, -R(25, 70), 16, 1.4f);
            if (p.T > 0.55f) { p.State = 2; p.T = 0; for (int i = 0; i < 7; i++) Puff(p.X + R(-12, 12), Surface(p.X) - 2, R(-50, 50), -R(50, 110), 14, 1.9f); }
        } else if (p.State == 2) {
            p.Out += (0.62f - p.Out) * Ease(11, dt);
            if (speed > 700 && Math.Abs(dx) < 120) { p.State = 4; p.T = 0; p.Cool = 1.5f; }    // eek
            else if (p.T > 1.7f) { p.State = 3; p.T = 0; p.HopV = -165; p.Away = 0; for (int i = 0; i < 8; i++) Puff(p.X + R(-12, 12), Surface(p.X) - 8, R(-60, 60), -R(30, 110), 15, 2f); p.Cap = 0; }
        } else if (p.State == 3) {
            p.Out += (1 - p.Out) * Ease(12, dt); p.Away = band ? 0 : p.Away + dt;
            float want = 0; if (band && Math.Abs(dx) > 34) want = Math.Sign(dx) * Cl((Math.Abs(dx) - 28) * 2.2f, 14, 95);
            p.VX += (want - p.VX) * Ease(7, dt); p.X = Cl(p.X + p.VX * dt, 16, W - 16); p.Walk += Math.Abs(p.VX) * dt * 0.33f;
            foreach (Stack s in Stacks) {                 // helps rolling loose snowballs along
                if (s.N != 1 || s.Air || s == rolling) continue; float sd = s.X - p.X, r = s.Balls[0].R;
                if (Math.Abs(sd) < r + 13 && sd * p.VX > 0 && Math.Abs(p.VX) > 6) s.VX = p.VX * 1.05f;
            }
            if (p.Away > 5) { p.State = 4; p.T = 0; p.Cool = 1; }
        } else if (p.State == 4) {
            p.Out -= dt * 3.2f; if (R(0, 1) < dt * 40) Puff(p.X + R(-12, 12), Surface(p.X) - 1, 0, -R(30, 80), 22, 1.6f);
            if (p.Out <= 0) { p.Out = 0; p.State = 0; p.Dwell = 0; }
        }
    }

    void Relax() {
        float max = 1.2f * Cell;
        for (int pass = 0; pass < 3; pass++) for (int i = 0; i + 1 < G.Length; i++) {
            float d = G[i + 1] - G[i], a = Math.Abs(d); float mv = d * 0.006f; if (a > max) mv += Math.Sign(d) * (a - max) * 0.24f;
            G[i] += mv; G[i + 1] -= mv;
        }
    }
    // keep the snowmen and the snow when the screen size or scaling changes
    public void Inherit(World o) {
        Stacks.Clear(); intro = 9; float k = W / o.W;
        for (int i = 0; i < G.Length; i++) G[i] = o.Snow(i * Cell / k);
        foreach (Stack s in o.Stacks) { s.Held = false; s.X = Cl(s.X * k, 0, W); s.Y += Floor - o.Floor; Stacks.Add(s); }
    }
    public void AddSnowman() {
        for (int t = 0; t < 40; t++) { float x = R(0.08 * W, 0.92 * W); if (!Clear(x, 24)) continue;
            Stack s = new Stack(); s.X = x; s.Balls.Add(NewBall(R(12, 14.5))); s.Balls.Add(NewBall(R(10, 12))); if (R(0, 1) < 0.45) s.Balls.Add(NewBall(R(8.5, 10)));
            s.Y = Surface(x) - 5; s.FaceDelay = 0.2f; s.SqV = 3; Stacks.Add(s); for (int i = 0; i < 12; i++) Puff(x + R(-14, 14), Surface(x) - 4, R(-70, 70), -R(40, 130), 20, 2.2f); return; }
    }
    public void ClearAll() { while (Stacks.Count > 0) Topple(Stacks[0], 0); Mounds.Clear(); for (int i = 0; i < G.Length; i++) G[i] = Residue; }
}
}
