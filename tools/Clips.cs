using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace DesktopSnowman {
// Records one short clip per trick for the README, using the real simulation and painter.
static class Clips {
    delegate PointF Pos(World w);
    class Key { public float T; public Pos At; public bool Down; public float Wheel; }
    const float W = 320, H = 132, S = 2;
    static List<Key> keys;
    static void K(double t, Pos p, bool down = false, float wheel = 0) { Key k = new Key(); k.T = (float)t; k.At = p; k.Down = down; k.Wheel = wheel; keys.Add(k); }
    static Pos P(float x, float y) { return delegate { return new PointF(x, y); }; }
    static Pos Top(int s, float up) { return delegate(World w) { if (s >= w.Stacks.Count) return new PointF(150, 60); Stack k = w.Stacks[s]; return new PointF(k.X, k.BallY(k.N - 1) - up); }; }
    static Stack Put(World w, float x, params float[] r) { Stack s = new Stack(); s.X = x; foreach (float q in r) s.Balls.Add(w.NewBall(q)); s.Y = w.Floor - r[0] - 6; s.Face = r.Length > 1 ? 1 : 0; s.Scarf = r.Length > 2 ? 1 : 0; w.Stacks.Add(s); return s; }

    static void Main(string[] a) {
        for (int c = 1; c <= 7; c++) {
            keys = new List<Key>(); World w = new World(W, H, 20 + c); w.FlakeCount = c == 1 ? 70 : 34; w.Stacks.Clear(); if (c != 7) w.Pal.Cool = 999; float end = 5; float f = H;
            if (c == 1) { Put(w, 160, 15, 12.5f); K(0, P(40, 40)); K(1, P(280, 40)); K(1.5, P(280, 50)); K(2.4, P(50, 60)); K(2.9, P(50, 60)); K(3.7, P(160, 18)); K(4.2, P(160, 18)); K(5, P(40, 40)); }
            if (c == 2) { Put(w, 45, 13.3f, 11.2f); K(0, P(300, 60)); K(0.6, P(300, 60)); K(1, P(312, f - 5)); K(2.9, P(120, f - 6)); K(3.4, P(120, f - 6)); K(4, P(170, 60)); K(4.6, P(170, 60)); end = 4.6f; }
            if (c == 3) {
                Put(w, 90, 16); Put(w, 165, 13.5f); Put(w, 215, 11.3f); Put(w, 262, 9.5f); double t = 0.4; K(0, P(165, 60));
                for (int i = 1; i < 4; i++) { K(t, Top(1, 0)); K(t + 0.1, Top(1, 0), true); K(t + 0.5, P(140, 22), true); K(t + 1.05, Top(0, i == 1 ? 25 : i == 2 ? 21 : 18), true); K(t + 1.25, Top(0, i == 1 ? 25 : i == 2 ? 21 : 18)); K(t + 1.5, P(190, 45)); K(t + 1.85, P(190, 45)); t += 1.9; }
                K(t + 0.6, P(200, 45)); end = (float)t + 0.25f;
            }
            if (c == 4) { Put(w, 245, 15, 12.5f, 10); Put(w, 55, 11); Put(w, 95, 11); double t = 0.4; K(0, P(80, 60));
                for (int i = 0; i < 2; i++) { K(t, Top(1, 0)); K(t + 0.1, Top(1, 0), true); K(t + 0.6, P(40, 62), true); K(t + 0.75, P(40, 62), true); K(t + (i == 0 ? 1.18 : 0.93), P(i == 0 ? 190 : 215, i == 0 ? 48 : 70), i == 0); K(t + 1.2, P(i == 0 ? 195 : 225, 40)); K(t + 2.1, P(120, 60)); t += 2.3; } end = 5.4f; K(6, P(120, 60)); }
            if (c == 5) { Put(w, 150, 15, 12.5f, 10); K(0, P(230, 50)); K(0.7, Top(0, -14)); K(0.9, Top(0, -14), true); K(1, Top(0, -14)); K(1.8, Top(0, -14)); K(1.9, P(150, 82), true); K(2.0, P(150, 82), true); K(2.4, P(235, 60), true); K(2.5, P(235, 60)); K(5, P(235, 60)); }
            if (c == 6) { Put(w, 45, 13.3f, 11.2f); K(0, P(180, f - 40)); K(0.5, P(180, f - 12)); K(0.7, P(180, f - 12), false, 1); K(1.3, P(180, f - 12)); K(1.7, P(180, f - 12), false, -1); K(2.8, P(180, f - 12)); K(5.2, P(180, f - 12)); end = 3.2f; }
            if (c == 7) { Put(w, 45, 13.3f, 11.2f); K(0, P(190, 50)); K(0.5, P(190, f - 8)); K(3.9, P(190, f - 8)); K(4.1, P(190, f - 32)); K(5.1, P(262, f - 32)); K(5.3, P(262, f - 32)); K(5.5, delegate(World q) { return new PointF(q.Pal.X, f - 26); }); K(5.65, delegate(World q) { return new PointF(q.Pal.X, f - 26); }, true); K(5.75, delegate(World q) { return new PointF(q.Pal.X + 2, f - 26); }); K(9, delegate(World q) { return new PointF(q.Pal.X + 2, f - 26); }); end = 6.5f; }
            float[] from = { 0, 1, 0.4f, 2.9f, 0.6f, 0.5f, 2.0f }; if (c == 1) end = 2.6f; if (c == 2) end = 3.1f; if (c == 4) end = 4.5f; if (c == 5) end = 3.1f;
            Record(w, from[c - 1], end, Path.Combine(a[0], "c" + c));
        }
    }
    static void Record(World w, float start, float end, string dir) {
        Directory.CreateDirectory(dir); Painter p = new Painter(S); PointF last = keys[0].At(w); float vx = 0, vy = 0; bool was = false; int shot = 0;
        Input n = new Input(); n.X = last.X; n.Y = last.Y; for (int i = 0; i < 1500; i++) w.Step(1 / 60f, n, false);
        if (keys.Count > 0) using (Bitmap b = new Bitmap((int)(W * S), (int)(H * S), System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(b))
        for (int f = 0; f / 60f < end; f++) {
            float t = f / 60f; int i = 0; while (i + 2 < keys.Count && keys[i + 1].T <= t) i++;
            PointF A = keys[i].At(w), B = keys[i + 1].At(w); float u = Math.Max(0, Math.Min(1, (t - keys[i].T) / (keys[i + 1].T - keys[i].T))); u = u * u * (3 - 2 * u);
            if (keys[i].Down != keys[i + 1].Down && keys[i + 1].T - keys[i].T < 0.21f) { }
            PointF c = new PointF(A.X + (B.X - A.X) * u, A.Y + (B.Y - A.Y) * u);
            vx += ((c.X - last.X) * 60 - vx) * 0.37f; vy += ((c.Y - last.Y) * 60 - vy) * 0.37f; last = c;
            n = new Input(); n.X = c.X; n.Y = c.Y; n.VX = vx; n.VY = vy; n.Down = keys[i].Down; n.Pressed = n.Down && !was; was = n.Down; if (keys[i].Wheel != 0 && f % 9 == 0) n.Wheel = keys[i].Wheel;
            w.Step(1 / 120f, n, true); n.Pressed = false; n.Wheel = 0; w.Step(1 / 120f, n, true);
            if (f % 3 != 0 || t < start - 0.001f) continue;
            g.Clear(Color.FromArgb(0x1a, 0x1a, 0x1a)); p.Draw(g, w); Stack s;
            if (w.Dragging || w.Hit(c.X, c.Y, out s) > 0) Hand(g, w.Dragging || n.Down, c.X * S, c.Y * S); else Arrow(g, c.X * S, c.Y * S);
            b.Save(Path.Combine(dir, (shot++).ToString("000") + ".png"));
        }
    }
    static void Arrow(Graphics g, float x, float y) {
        PointF[] q = { new PointF(0, 0), new PointF(0, 16), new PointF(3.7f, 12.6f), new PointF(6.2f, 18.4f), new PointF(8.6f, 17.4f), new PointF(6.1f, 11.7f), new PointF(11.2f, 11.4f) };
        for (int i = 0; i < 7; i++) q[i] = new PointF(x + q[i].X * 1.15f, y + q[i].Y * 1.15f); g.FillPolygon(Brushes.White, q); g.DrawPolygon(Pens.Black, q);
    }
    static void Hand(Graphics g, bool closed, float x, float y) {
        string[] a = (string[])typeof(Hands).GetField(closed ? "Closed" : "Open", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        bool[,] o = new bool[18, 18]; Stack<Point> q = new Stack<Point>(); q.Push(new Point(0, 0));
        while (q.Count > 0) { Point p = q.Pop(); if (p.X < 0 || p.Y < 0 || p.X > 17 || p.Y > 17 || o[p.X, p.Y] || Ink(a, p.X, p.Y)) continue; o[p.X, p.Y] = true; q.Push(new Point(p.X + 1, p.Y)); q.Push(new Point(p.X - 1, p.Y)); q.Push(new Point(p.X, p.Y + 1)); q.Push(new Point(p.X, p.Y - 1)); }
        System.Drawing.Drawing2D.SmoothingMode m = g.SmoothingMode; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None; int X = (int)x - 13, Y = (int)y - 13;
        for (int j = 0; j < 18; j++) for (int i = 0; i < 18; i++) if (!o[i, j]) g.FillRectangle(Ink(a, i, j) ? Brushes.Black : Brushes.White, X + i * 1.5f, Y + j * 1.5f, 1.5f, 1.5f);
        g.SmoothingMode = m;
    }
    static bool Ink(string[] a, int x, int y) { x--; y--; return x >= 0 && y >= 0 && x < 16 && y < 16 && a[y][x] == 'X'; }
}
}
