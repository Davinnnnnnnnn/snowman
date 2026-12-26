using System;
using System.Drawing;
using System.IO;

namespace DesktopSnowman {
// Plays a scripted cursor through the real simulation and writes frames, for checking against the recording.
static class Demo {
    public static void Run(string dir, bool light) {
        Directory.CreateDirectory(dir); float W = 640, H = 214, s = 2; World w = new World(W, H, 7); Painter p = new Painter(s);
        // t, x, y, button, wheel
        float[][] k = {
            K(0,500,60,0), K(3,500,60,0), K(3.3f,630,150,0), K(3.5f,632,209,0), K(4.9f,250,207,0), K(5.0f,250,207,0), K(5.4f,300,120,0), K(6,634,150,0), K(6.2f,634,209,0), K(7.3f,360,208,0), K(7.6f,-1,0,0),
            K(7.9f,-1,0,1), K(8.3f,-2,80,1), K(8.9f,-3,-24,1), K(9.1f,-3,-24,0), K(9.6f,360,90,0), K(10.6f,360,90,0), K(10.8f,634,150,0), K(11,634,212,0), K(11.8f,400,211,0), K(12.0f,-1,0,0),
            K(12.2f,-1,0,1), K(12.6f,-2,40,1), K(13.2f,-3,-24,1), K(13.4f,-3,-24,0), K(13.8f,400,80,0), K(15,400,80,0), K(15.2f,450,206,0), K(18.6f,450,206,0), K(18.7f,450,206,0), K(20.4f,560,206,0), K(21.5f,560,206,0),
            K(21.7f,-4,0,0), K(21.8f,-4,0,1), K(21.9f,-4,0,0), K(22.6f,-4,0,0), K(22.8f,300,200,0), K(23.8f,300,200,0), K(24.2f,-3,20,0), K(24.4f,-3,20,1), K(24.7f,460,120,1), K(25,460,120,0), K(27,460,120,0) };
        float lx = 0, ly = 0, vx = 0, vy = 0; bool was = false; int f = 0; Stack loose = null, tall = null;
        using (Bitmap b = new Bitmap((int)(W * s), (int)(H * s), System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(b))
        for (float t = 0; t < 27; t += 1 / 60f, f++) {
            int i = 0; while (i + 2 < k.Length && k[i + 1][0] <= t) i++;
            foreach (Stack q in w.Stacks) { if (q.N == 1 && (loose == null || !w.Stacks.Contains(loose) || loose.N > 1 || q.Age < loose.Age)) loose = q; if (q.X > W * 0.2f && (tall == null || !w.Stacks.Contains(tall))) tall = q; }
            PointF A = At(k[i], w, loose, tall, lx, ly), B = At(k[i + 1], w, loose, tall, lx, ly); float u = (t - k[i][0]) / (k[i + 1][0] - k[i][0]); u = Math.Max(0, Math.Min(1, u)); u = u * u * (3 - 2 * u);
            float x = A.X + (B.X - A.X) * u, y = A.Y + (B.Y - A.Y) * u; if (f == 0) { lx = x; ly = y; }
            vx += ((x - lx) * 60 - vx) * 0.37f; vy += ((y - ly) * 60 - vy) * 0.37f; lx = x; ly = y;
            Input n = new Input(); n.X = x; n.Y = y; n.VX = vx; n.VY = vy; n.Down = k[i][3] > 0; n.Pressed = n.Down && !was; was = n.Down;
            if (t > 22.85f && t < 23.8f && f % 6 == 0) n.Wheel = t < 23.2f ? -1 : 1;
            w.Step(1 / 120f, n, true); n.Pressed = false; n.Wheel = 0; w.Step(1 / 120f, n, true);
            if (f % 6 != 0) continue;
            g.Clear(light ? Color.White : Color.FromArgb(0x1a, 0x1a, 0x1a)); p.Draw(g, w);
            PointF[] arrow = { new PointF(x * s, y * s), new PointF(x * s + 14, y * s + 14), new PointF(x * s, y * s + 20) }; g.FillPolygon(Brushes.White, arrow); g.DrawPolygon(Pens.Black, arrow); b.Save(Path.Combine(dir, "f" + (f / 6).ToString("000") + ".png"));
        }
    }
    // Random cursor abuse for simulated minutes; reports how deep the snow gets and that nothing blows up.
    public static void Soak(string file, int seed, int minutes, bool idle, int W, int H) {
        World w = new World(W, H, seed); Painter p = new Painter(1); Random r = new Random(seed); float x = 500, y = 100, tx = 500, ty = 100, vx = 0, vy = 0; bool down = false, was = false; int most = 0; string log = "";
        using (Bitmap b = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(b))
        for (int f = 0; f < minutes * 3600; f++) {
            if (!idle && f % 40 == 0) { tx = r.Next(-60, W + 60); ty = r.Next(3) == 0 ? r.Next(-300, H) : r.Next(H - 49, H); down = r.Next(3) == 0; if (r.Next(4) == 0 && w.Stacks.Count > 0) { Stack s = w.Stacks[r.Next(w.Stacks.Count)]; tx = s.X; ty = s.BallY(s.N - 1) - r.Next(0, 30); } if (r.Next(300) == 0) w.AddSnowman(); w.MoveFloor(r.Next(5) == 0 ? H - 34 : H); }
            float px = x, py = y; x += (tx - x) * 0.15f; y += (ty - y) * 0.15f; vx = (x - px) * 60; vy = (y - py) * 60;
            Input n = new Input(); n.X = x; n.Y = y; n.VX = vx; n.VY = vy; n.Down = down; n.Pressed = down && !was; was = down; n.Wheel = !idle && r.Next(30) == 0 ? r.Next(-2, 3) : 0; n.Idle = idle ? f / 60f : 0;
            w.Step(1 / 60f, n, true); if (f % 15 == 0) { g.Clear(Color.Black); p.Draw(g, w); } most = Math.Max(most, w.Stacks.Count);
            float hi = 0, sum = 0; foreach (float h in w.G) { if (float.IsNaN(h) || h < 0) throw new Exception("bad snow " + h); hi = Math.Max(hi, h); sum += h; }
            if (f % (minutes * 600) == 0) log += string.Format("min {0} avg {1:0.0} max {2:0.0} stacks {3} flakes {4}\r\n", f / 3600, sum / w.G.Length, hi, w.Stacks.Count, w.Flakes.Count);
        }
        if (seed % 2 == 0) { World q = new World(W * 1.5f, H * 0.7f, 1); q.Inherit(w); for (int i = 0; i < 600; i++) { Input n = new Input(); n.X = i; n.Y = H * 0.7f - 8; n.VX = 60; q.Step(1 / 60f, n, true); } log += "resize ok " + q.Stacks.Count + "\r\n"; }
        File.WriteAllText(file, log + "OK most stacks " + most);
    }
    // Cost of each part of a frame at real screen size, no window needed.
    public static void Profile(string file) {
        World w = new World(1029, 214, 1); w.FlakeCount = 78; Painter p = new Painter(2.8f); Input n = new Input(); n.X = 500; n.Y = 100; double[] c = new double[3]; int N = 300; System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        using (Bitmap b = new Bitmap(2880, 600, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(b)) {
            for (int i = 0; i < 900; i++) w.Step(1 / 60f, n, true);
            for (int i = 0; i < N; i++) {
                sw.Restart(); w.Step(1 / 120f, n, true); w.Step(1 / 120f, n, true); c[0] += sw.Elapsed.TotalMilliseconds;
                sw.Restart(); g.Clear(Color.Transparent); c[1] += sw.Elapsed.TotalMilliseconds; sw.Restart(); p.Draw(g, w); g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); c[2] += sw.Elapsed.TotalMilliseconds;
            }
        }
        File.WriteAllText(file, string.Format("step {0:0.00} clear {1:0.00} draw {2:0.00} | {3}", c[0] / N, c[1] / N, c[2] / N, p.Report(N)));
    }
    static float[] K(float t, float x, float y, float d) { return new float[] { t, x, y, d }; }
    static PointF At(float[] k, World w, Stack loose, Stack tall, float x, float y) {
        if (k[1] == -1 && loose != null) return new PointF(loose.X, loose.Y); if (k[1] == -2) return new PointF(tall.X + 60, k[2]);
        if (k[1] == -3 && tall != null) return new PointF(tall.X, tall.BallY(tall.N - 1) + k[2]); if (k[1] == -4) return new PointF(w.Pal.X, w.Surface(w.Pal.X) - 12); return k[1] < 0 ? new PointF(x, y) : new PointF(k[1], k[2]);
    }
}
}
