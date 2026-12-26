using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DesktopSnowman {
class Painter {
    static readonly Color Snow = Color.FromArgb(0xE9, 0xE9, 0xE8), Coal = Color.FromArgb(0x3D, 0x3D, 0x3A),
        Orange = Color.FromArgb(0xD9, 0x77, 0x57), Deep = Color.FromArgb(0xBF, 0x5F, 0x45), Side = Color.FromArgb(0xBF, 0x69, 0x4D);
    SolidBrush snow = new SolidBrush(Snow), coal = new SolidBrush(Coal), orange = new SolidBrush(Orange), soft = new SolidBrush(Color.FromArgb(26, 0, 0, 0));
    Bitmap ballTex, neckTex, groundTex, slopeTex, palTex; TextureBrush ball, neck, ground, slope, palShade;
    PointF[][] blobs = new PointF[6][]; float scale;

    public Painter(float s) {
        scale = s; float[] n = Noise(128, 11, new int[] { 16, 6, 3 }, new float[] { 0.4f, 0.32f, 0.28f }), fine = Noise(256, 5, new int[] { 32, 4, 2 }, new float[] { 0.22f, 0.33f, 0.45f });
        ballTex = Make(128, delegate(int x, int y) {
            float u = x / 63.5f - 1, v = y / 63.5f - 1, t = u * 0.80f + v * 0.62f + (n[y * 128 + x] - 0.5f) * 0.55f;
            return Color.FromArgb((int)(150 * Smooth(0.38f, 1.0f, t)), 200, 200, 204); });
        neckTex = Make(128, delegate(int x, int y) {
            float u = x / 63.5f - 1, v = y / 63.5f - 1, r = (float)Math.Sqrt(u * u + v * v);
            return Color.FromArgb((int)(125 * Smooth(0.98f, 0.74f, r + (n[y * 128 + x] - 0.5f) * 0.22f)), 198, 198, 202); });
        palTex = Make(128, delegate(int x, int y) {
            float u = x / 63.5f - 1, v = y / 63.5f - 1, t = u * 0.9f + v * 0.35f + (n[y * 128 + x] - 0.5f) * 0.3f;
            return Color.FromArgb((int)(170 * Smooth(0.55f, 0.95f, t)), Side); });
        groundTex = Make(256, delegate(int x, int y) { float t = fine[y * 256 + x]; return Color.FromArgb((int)(80 * Smooth(0.54f, 0.70f, t)), 200, 200, 204); });
        slopeTex = Make(256, delegate(int x, int y) { float t = fine[y * 256 + x]; return Color.FromArgb((int)(40 + 70 * Smooth(0.36f, 0.62f, t)), 200, 200, 204); });
        ball = new TextureBrush(ballTex, WrapMode.Clamp); neck = new TextureBrush(neckTex, WrapMode.Clamp); palShade = new TextureBrush(palTex, WrapMode.Clamp);
        ground = new TextureBrush(groundTex, WrapMode.Tile); slope = new TextureBrush(slopeTex, WrapMode.Tile);
        ground.ScaleTransform(0.42f, 0.42f); slope.ScaleTransform(0.42f, 0.42f);
        Random r0 = new Random(3);
        for (int i = 0; i < 6; i++) {
            blobs[i] = new PointF[7];
            for (int k = 0; k < 7; k++) { double a = k * Math.PI * 2 / 7, q = 0.72 + r0.NextDouble() * 0.5; blobs[i][k] = new PointF((float)(Math.Cos(a) * q * 1.15), (float)(Math.Sin(a) * q * 0.9)); }
        }
    }
    delegate Color Px(int x, int y);
    static Bitmap Make(int n, Px f) {
        Bitmap b = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
        BitmapData d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); int[] row = new int[n];
        for (int y = 0; y < n; y++) {
            for (int x = 0; x < n; x++) { Color c = f(x, y); int a = c.A; row[x] = a << 24 | (c.R * a / 255) << 16 | (c.G * a / 255) << 8 | (c.B * a / 255); }
            Marshal.Copy(row, 0, new IntPtr(d.Scan0.ToInt64() + y * d.Stride), n);
        }
        b.UnlockBits(d); return b;
    }
    static float Smooth(float a, float b, float t) { t = (t - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
    static float[] Noise(int n, int seed, int[] step, float[] amp) {              // tileable, chalky
        Random r = new Random(seed); float[] o = new float[n * n];
        for (int k = 0; k < 3; k++) {
            int m = n / step[k]; float[] g = new float[m * m]; for (int i = 0; i < g.Length; i++) g[i] = (float)r.NextDouble();
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
                float fx = x * m / (float)n, fy = y * m / (float)n; int ix = (int)fx, iy = (int)fy; fx -= ix; fy -= iy; int jx = (ix + 1) % m, jy = (iy + 1) % m;
                o[y * n + x] += amp[k] * ((g[iy * m + ix] * (1 - fx) + g[iy * m + jx] * fx) * (1 - fy) + (g[jy * m + ix] * (1 - fx) + g[jy * m + jx] * fx) * fy);
            }
        }
        return o;
    }

    double tFlakes, tGround, tAll; System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
    public string Report(int n) { return string.Format("flakes {0:0.00} ground {1:0.00} all {2:0.00}", tFlakes / n, tGround / n, tAll / n); }
    public void Draw(Graphics g, World w) { sw.Restart();
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.Bilinear;
        Matrix baseM = new Matrix(); baseM.Scale(scale, scale); g.Transform = baseM;
        foreach (Flake f in w.Flakes) {
            float a = f.Alpha * Smooth(0, w.H * 0.34f, f.Y); if (f.Lift > 0) a = f.Alpha; if (a < 0.02f) continue;
            Blob(g, f.Shape, f.X, f.Y, f.R * 1.35f, f.Rot, Color.FromArgb((int)(a * 45), 0, 0, 0)); Blob(g, f.Shape, f.X, f.Y, f.R, f.Rot, Color.FromArgb((int)(a * 255), 214, 214, 214));
        }
        tFlakes += sw.Elapsed.TotalMilliseconds;
        g.SetClip(new RectangleF(-50, -200, w.W + 100, w.Floor + 201));
        foreach (Ghost q in w.Ghosts) BallShape(g, q.X, q.Y, q.R, q.Rot, q.Seed, null, 0, 0);
        foreach (Stack s in w.Stacks) if (!s.Held) DrawStack(g, w, s, baseM);
        if (w.Pal.State >= 2) DrawPal(g, w, baseM);
        g.ResetClip(); double t0 = sw.Elapsed.TotalMilliseconds; Ground(g, w, baseM); tGround += sw.Elapsed.TotalMilliseconds - t0;
        foreach (Debris d in w.Bits) DrawBit(g, d, baseM);
        foreach (Chunk c in w.Chunks) { Blob(g, c.Seed, c.X, c.Y, c.R * 1.18f, c.Rot, soft.Color); Blob(g, c.Seed, c.X, c.Y, c.R, c.Rot, Snow); }
        foreach (Stack s in w.Stacks) if (s.Held) DrawStack(g, w, s, baseM);
        foreach (Spark k in w.Sparks) if (k.T > 0) DrawSpark(g, k);
        g.ResetTransform(); baseM.Dispose(); tAll += sw.Elapsed.TotalMilliseconds;
    }
    void Blob(Graphics g, int shape, float x, float y, float r, float rot, Color c) {
        PointF[] src = blobs[shape], p = new PointF[7]; float co = (float)Math.Cos(rot) * r, si = (float)Math.Sin(rot) * r;
        for (int i = 0; i < 7; i++) p[i] = new PointF(x + src[i].X * co - src[i].Y * si, y + src[i].X * si + src[i].Y * co);
        using (SolidBrush b = new SolidBrush(c)) { if (r * scale > 5) g.FillClosedCurve(b, p, FillMode.Winding, 0.6f); else g.FillPolygon(b, p); }
    }

    // The ground barely changes between frames, so it is kept as a picture and only redrawn when the snow has moved.
    Bitmap strip; Graphics stripG; float[] seen; int stripTop, stripH; float drawnAt = -9;
    void Ground(Graphics g, World w, Matrix baseM) {
        int full = (int)Math.Ceiling(w.H * scale), wide = (int)Math.Ceiling(w.W * scale), sag = (int)(8 * scale);
        if (strip == null) { strip = new Bitmap(wide, full + sag, PixelFormat.Format32bppPArgb); stripG = Graphics.FromImage(strip); stripG.SmoothingMode = SmoothingMode.AntiAlias; stripG.PixelOffsetMode = PixelOffsetMode.HighQuality; stripG.InterpolationMode = InterpolationMode.Bilinear; }
        float diff = seen == null ? 9 : 0, top = 0;
        for (int i = 0; i < w.G.Length; i++) { if (w.G[i] > top) top = w.G[i]; if (seen != null) { float d = Math.Abs(w.G[i] - seen[i]); if (d > diff) diff = d; } }
        if (diff > 0.12f && (w.Busy || diff > 1.5f || w.Time - drawnAt > 0.25f)) {
            seen = (float[])w.G.Clone(); drawnAt = w.Time;
            stripTop = Math.Max(0, full - (int)((top + 3) * scale)); stripH = full + sag - stripTop;
            stripG.ResetTransform(); stripG.SetClip(new Rectangle(0, stripTop, wide, stripH)); stripG.Clear(Color.Transparent); stripG.Transform = baseM;
            float keep = w.Floor; w.Floor = w.H; DrawGround(stripG, w); w.Floor = keep; stripG.Flush(FlushIntention.Sync);
        }
        int y = stripTop + (int)Math.Round((w.Floor - w.H) * scale);
        g.ResetTransform(); InterpolationMode im = g.InterpolationMode; PixelOffsetMode pm = g.PixelOffsetMode; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.None;
        g.DrawImage(strip, new Rectangle(0, y, wide, stripH), 0, stripTop, wide, stripH, GraphicsUnit.Pixel);
        g.InterpolationMode = im; g.PixelOffsetMode = pm; g.Transform = baseM;
    }
    public void Dispose() { if (strip != null) { stripG.Dispose(); strip.Dispose(); strip = null; } }

    void DrawGround(Graphics g, World w) {
        int n = w.G.Length; List<PointF> top = new List<PointF>(n + 40);
        for (int i = 0; i < n; i++) top.Add(new PointF(i * World.Cell, w.Floor - w.G[i]));
        List<PointF> under = new List<PointF>();       // snow sags a little over the taskbar edge, as it does on the prompt box
        for (int i = n - 1; i >= 0; i -= 6) {
            float x = i * World.Cell, h = Math.Min(1, (w.G[i] - World.Residue) / 9);
            under.Add(new PointF(x, w.Floor + 0.2f + h * (3.2f + 1.7f * (float)Math.Sin(x / 47) + 1.1f * (float)Math.Sin(x / 21 + 2))));
        }
        under.Add(new PointF(0, under[under.Count - 1].Y));
        PointF[] t = top.ToArray(), all = new PointF[t.Length + under.Count]; t.CopyTo(all, 0); under.CopyTo(all, t.Length);
        PointF[] halo = (PointF[])all.Clone(); for (int i = 0; i < t.Length; i++) halo[i].Y -= 0.9f;
        g.FillPolygon(soft, halo); g.FillPolygon(snow, all); g.FillPolygon(ground, all);
        // grainy shade on slopes facing right
        PointF[] sh = new PointF[n * 2]; float acc = 0; bool any = false;
        for (int i = 0; i < n; i++) {
            float sl = (w.G[Math.Max(0, i - 5)] - w.G[Math.Min(n - 1, i + 5)]) / (10 * World.Cell);
            acc += (Smooth(0.10f, 0.42f, sl) - acc) * 0.16f; float th = acc * w.G[i]; if (th > 0.6f) any = true;
            sh[i] = t[i]; sh[2 * n - 1 - i] = new PointF(t[i].X, t[i].Y + th);
        }
        if (any) g.FillPolygon(slope, sh);
    }

    static GraphicsPath BallPath(float x, float y, float r, float rot, int seed) {
        PointF[] p = new PointF[14]; double a1 = seed * 1.7, a2 = seed * 2.9, a3 = seed * 0.7;
        for (int i = 0; i < 14; i++) {
            double a = i * Math.PI / 7; float q = r * (float)(1 + 0.022 * Math.Cos(2 * a + a1) + 0.03 * Math.Cos(3 * a + a2) + 0.012 * Math.Cos(5 * a + a3));
            p[i] = new PointF(x + q * (float)Math.Cos(a + rot), y + q * (float)Math.Sin(a + rot));
        }
        GraphicsPath g = new GraphicsPath(); g.AddClosedCurve(p, 0.55f); return g;
    }
    void BallShape(Graphics g, float x, float y, float r, float rot, int seed, Ball upper, float ux, float uy) {
        using (GraphicsPath h = BallPath(x, y, r + 0.9f, rot, seed)) g.FillPath(soft, h);
        using (GraphicsPath p = BallPath(x, y, r, rot, seed)) {
            g.FillPath(snow, p); Fit(ball, x, y, r * 1.07f, 128); g.FillPath(ball, p);
            if (upper != null) { Fit(neck, ux, uy + upper.R * 0.12f, upper.R * 1.3f, 128); g.FillPath(neck, p); }
        }
    }
    static void Fit(TextureBrush b, float x, float y, float r, int px) { b.ResetTransform(); b.TranslateTransform(x - r, y - r); b.ScaleTransform(2 * r / px, 2 * r / px); }

    void DrawStack(Graphics g, World w, Stack s, Matrix baseM) {
        int n = s.N; float foot = s.Y + s.Balls[0].R;
        Matrix m = baseM.Clone(); m.Translate(s.X, foot + s.Hop); using (Matrix q = new Matrix(1 + s.Sq * 0.8f, 0, -s.Wob, 1 - s.Sq, 0, 0)) m.Multiply(q); m.Translate(-s.X, -foot); g.Transform = m;
        float[] X = new float[n], Y = new float[n];
        for (int i = 0; i < n; i++) { X[i] = s.X; Y[i] = s.BallY(i); if (i == n - 1 && n > 1) { X[i] += s.TopDX; Y[i] += s.TopDY; } }
        int head = n >= 4 ? 2 : n - 1;
        for (int i = 0; i < n; i++) {
            Ball b = s.Balls[i];
            if (n >= 2 && i == head) { DrawArms(g, w, s, X[i - 1], Y[i - 1], s.Balls[i - 1].R); }
            BallShape(g, X[i], Y[i], b.R, b.Rot, b.Seed, i + 1 < n ? s.Balls[i + 1] : null, i + 1 < n ? X[i + 1] : 0, i + 1 < n ? Y[i + 1] : 0);
            if (n >= 2 && i == head) { if (s.Scarf > 0.02f || n >= 4) Scarf(g, X[i], Y[i], b.R, s.Scarf); if (s.Face > 0.02f) Face(g, w, s, X[i], Y[i], b.R); }
        }
        g.Transform = baseM; m.Dispose();
    }
    static Color Fade(Color c, float a) { return Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, a))), c); }

    void Face(Graphics g, World w, Stack s, float x, float y, float r) {
        float lx = s.LookX, ly = s.LookY, m = (float)Math.Sqrt(lx * lx + ly * ly); bool asleep = w.Asleep;
        float ex = x + lx * 0.24f * r, ey = y + (-0.32f + 0.10f * ly) * r, gap = 0.317f * r, er = 0.105f * r * (0.6f + 0.4f * s.Face);
        using (SolidBrush b = new SolidBrush(Fade(Coal, s.Face))) using (Pen p = new Pen(b, 0.075f * r)) {
            p.StartCap = p.EndCap = LineCap.Round;
            for (int k = -1; k <= 1; k += 2) {
                float cx = ex + k * gap * (1 - 0.08f * Math.Abs(lx));
                if (s.Happy > 0) g.DrawArc(p, cx - er * 1.25f, ey - er * 0.9f, er * 2.5f, er * 2.6f, 200, 140);
                else if (asleep) g.DrawArc(p, cx - er * 1.25f, ey - er * 1.7f, er * 2.5f, er * 2.6f, 20, 140);
                else if (s.Squint > 0) g.DrawLines(p, new PointF[] { new PointF(cx + k * er * 1.1f, ey - er * 0.9f), new PointF(cx - k * er * 0.8f, ey), new PointF(cx + k * er * 1.1f, ey + er * 0.9f) });
                else { float open = s.Blink < 0 ? 0.18f : 1; g.FillEllipse(b, cx - er, ey - er * open, er * 2, er * 2 * open); }
            }
        }
        // the carrot always points at the cursor
        float bx = x + lx * 0.20f * r, by = y + (-0.04f + 0.10f * ly) * r, tx = x + lx * 0.93f * r, ty = y + (0.06f * (1 - m) + 0.55f * ly) * r;
        if (asleep) { tx = bx + 0.15f * r; ty = by + 0.12f * r; }
        Carrot(g, bx, by, tx, ty, r, s.Face);
    }
    void Carrot(Graphics g, float bx, float by, float tx, float ty, float r, float a) {
        float dx = tx - bx, dy = ty - by, d = (float)Math.Sqrt(dx * dx + dy * dy); if (d < 0.01f) { dx = 0; dy = 1; d = 1; } dx /= d; dy /= d;
        float len = Math.Max(0.17f * r, Math.Min(d, 0.78f * r)), R = 0.115f * r, q = 0.042f * r; float nx = -dy, ny = dx;
        PointF[] p = {
            P(bx - dx * R * 0.9f, by - dy * R * 0.9f), P(bx - dx * R * 0.3f + nx * R * 0.95f, by - dy * R * 0.3f + ny * R * 0.95f), P(bx + dx * len * 0.3f + nx * R * 0.86f, by + dy * len * 0.3f + ny * R * 0.86f),
            P(bx + dx * len * 0.9f + nx * q * 1.3f, by + dy * len * 0.9f + ny * q * 1.3f), P(bx + dx * (len + q), by + dy * (len + q)), P(bx + dx * len * 0.9f - nx * q * 1.3f, by + dy * len * 0.9f - ny * q * 1.3f),
            P(bx + dx * len * 0.3f - nx * R * 0.86f, by + dy * len * 0.3f - ny * R * 0.86f), P(bx - dx * R * 0.3f - nx * R * 0.95f, by - dy * R * 0.3f - ny * R * 0.95f) };
        using (SolidBrush b = new SolidBrush(Fade(Orange, a))) g.FillClosedCurve(b, p, FillMode.Winding, 0.4f);
    }
    static PointF P(float x, float y) { return new PointF(x, y); }

    void DrawArms(Graphics g, World w, Stack s, float x, float y, float r) {
        if (s.Face < 0.02f) return; float lift = s.Happy > 0 ? 34 : 0;
        for (int k = -1; k <= 1; k += 2) {
            float ang = lift; if (s.Wave > 0 && k == (s.LookX < 0 ? -1 : 1)) ang += 22 + 22 * (float)Math.Sin(w.Time * 15);
            Arm(g, x + k * 0.86f * r, y - 0.23f * r, k, r * (0.5f + 0.5f * s.Face), ang, Fade(Coal, s.Face));
        }
    }
    void Arm(Graphics g, float x, float y, int k, float r, float deg, Color c) {
        double a = -deg * Math.PI / 180; float co = (float)Math.Cos(a), si = (float)Math.Sin(a);
        PointF[] q = { P(-0.06f, 0.03f), P(0.12f, -0.05f), P(0.30f, -0.18f), P(0.47f, -0.34f), P(0.31f, -0.40f) };
        for (int i = 0; i < 5; i++) { float u = q[i].X, v = q[i].Y; q[i] = P(x + k * (u * co - v * si) * r, y + (u * si + v * co) * r); }
        using (Pen p = new Pen(c, 0.092f * r)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawCurve(p, new PointF[] { q[0], q[1], q[2], q[3] }, 0.4f); g.DrawLine(p, q[2], q[4]); }
    }
    void Scarf(Graphics g, float x, float y, float r, float a) {
        float c = y + 1.03f * r;
        using (SolidBrush d = new SolidBrush(Fade(Deep, a))) using (GraphicsPath p = Round(new PointF[] { P(x + 0.15f * r, c + 0.2f * r), P(x + 0.66f * r, c + 0.1f * r), P(x + 0.87f * r, c + 1.13f * r), P(x + 0.31f * r, c + 1.29f * r) }, 0.09f * r)) g.FillPath(d, p);
        using (SolidBrush o = new SolidBrush(Fade(Orange, a))) using (GraphicsPath p = new GraphicsPath()) {
            p.AddCurve(new PointF[] { P(x - 0.86f * r, c - 0.27f * r), P(x - 0.45f * r, c - 0.22f * r), P(x - 0.02f * r, c - 0.17f * r), P(x + 0.42f * r, c - 0.23f * r), P(x + 0.80f * r, c - 0.30f * r) });
            p.AddLine(x + 0.84f * r, c - 0.24f * r, x + 0.88f * r, c + 0.06f * r);
            p.AddCurve(new PointF[] { P(x + 0.84f * r, c + 0.11f * r), P(x + 0.48f * r, c + 0.24f * r), P(x + 0.08f * r, c + 0.30f * r), P(x - 0.42f * r, c + 0.22f * r), P(x - 0.86f * r, c + 0.14f * r) });
            p.AddLine(x - 0.90f * r, c + 0.08f * r, x - 0.89f * r, c - 0.24f * r); p.CloseFigure(); g.FillPath(o, p);
        }
        using (Pen l = new Pen(Color.FromArgb((int)(80 * a), 255, 225, 210), 0.03f * r)) g.DrawLine(l, x - 0.82f * r, c + 0.03f * r, x + 0.80f * r, c + 0.02f * r);
    }
    static GraphicsPath Round(PointF[] q, float r) {
        GraphicsPath g = new GraphicsPath(); int n = q.Length;
        for (int i = 0; i < n; i++) {
            PointF a = q[(i + n - 1) % n], b = q[i], c = q[(i + 1) % n]; float la = Len(a, b), lc = Len(b, c), t = Math.Min(r, Math.Min(la, lc) * 0.45f);
            PointF s = P(b.X + (a.X - b.X) * t / la, b.Y + (a.Y - b.Y) * t / la), e = P(b.X + (c.X - b.X) * t / lc, b.Y + (c.Y - b.Y) * t / lc);
            g.AddBezier(s, P((s.X + 2 * b.X) / 3, (s.Y + 2 * b.Y) / 3), P((e.X + 2 * b.X) / 3, (e.Y + 2 * b.Y) / 3), e);
        }
        g.CloseFigure(); return g;
    }
    static float Len(PointF a, PointF b) { return Math.Max(0.001f, (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y))); }

    void DrawBit(Graphics g, Debris d, Matrix baseM) {
        Matrix m = baseM.Clone(); m.Translate(d.X, d.Y); m.Rotate(d.Rot * 57.3f); g.Transform = m;
        if (d.Kind == 0) Scarf(g, 0, -1.2f * d.R, d.R, d.Fade); else if (d.Kind == 1) Carrot(g, -3, 0, 6, 0, d.R, d.Fade); else Arm(g, 0, 0, d.Kind == 2 ? -1 : 1, d.R * 1.1f, 0, Fade(Coal, d.Fade));
        g.Transform = baseM; m.Dispose();
    }
    void DrawSpark(Graphics g, Spark k) {
        float a = Math.Min(1, k.T * 8) * Smooth(1.1f, 0.7f, k.T), r = k.R * Math.Min(1, 0.4f + k.T * 5);
        using (Pen p = new Pen(Fade(Orange, a), r * 0.21f)) { p.StartCap = p.EndCap = LineCap.Round;
            for (int i = 0; i < 11; i++) { double q = k.Rot + i * Math.PI * 2 / 11; float l = r * (i % 3 == 0 ? 1.05f : i % 3 == 1 ? 0.86f : 0.96f); g.DrawLine(p, k.X, k.Y, k.X + l * (float)Math.Cos(q), k.Y + l * (float)Math.Sin(q)); } }
    }

    // Claude, redrawn from the pixel mascot in the same cut-paper style as the snowman
    void DrawPal(Graphics g, World w, Matrix baseM) {
        Critter p = w.Pal; float foot = w.Surface(p.X) + 1.2f + (1 - p.Out) * 30; bool walk = Math.Abs(p.VX) > 5;
        Matrix m = baseM.Clone(); m.Translate(p.X, foot + p.Hop + (walk ? -Math.Abs((float)Math.Sin(p.Walk)) * 1.3f : 0)); m.Rotate(p.VX * 0.05f + (walk ? 2 * (float)Math.Sin(p.Walk) : 0)); g.Transform = m;
        using (SolidBrush legb = new SolidBrush(Side)) for (int i = 0; i < 4; i++) {
            float x = -9.6f + i * 5.6f + (i > 1 ? 0.8f : 0) - 0.2f, l = p.Hop < -1 ? 6.6f : 6 - (walk ? Math.Max(0, 2.4f * (float)Math.Sin(p.Walk + (i % 2) * 3.14159f)) : 0);
            using (GraphicsPath q = Round(new PointF[] { P(x, -7.5f), P(x + 3.5f, -7.5f), P(x + 3.4f, -6 + l), P(x + 0.1f, -6 + l) }, 0.8f)) g.FillPath(i == 3 ? legb : orange, q);
        }
        float arm = p.Happy > 0 ? -4 - 1.5f * (float)Math.Sin(w.Time * 18) : walk ? (float)Math.Sin(p.Walk) : 0;
        for (int k = -1; k <= 1; k += 2) using (GraphicsPath q = Round(new PointF[] { P(k * 11, -16.5f + arm * 0.4f), P(k * 18, -16.3f + arm), P(k * 17.8f, -10.8f + arm), P(k * 11, -10.6f + arm * 0.4f) }, 1.2f)) g.FillPath(orange, q);
        PointF[] body = { P(-13, -23.2f), P(12.8f, -23.8f), P(13.3f, -5.9f), P(-12.7f, -5.4f) };
        using (GraphicsPath q = Round(body, 1.9f)) { g.FillPath(orange, q); Fit(palShade, 0, -14.6f, 14, 128); g.FillPath(palShade, q); }
        float ex = p.LookX * 2.6f, ey = -16.6f + p.LookY * 1.5f, open = p.Blink < 0 && p.Happy <= 0 ? 0.15f : 1;
        using (Pen pe = new Pen(Coal, 1.3f)) { pe.StartCap = pe.EndCap = LineCap.Round; pe.LineJoin = LineJoin.Round;
            for (int k = -1; k <= 1; k += 2) {
                float x = k * 6.6f + ex;
                if (p.Happy > 0) g.DrawLines(pe, new PointF[] { P(x - 1.7f, ey + 1.1f), P(x, ey - 0.9f), P(x + 1.7f, ey + 1.1f) });
                else using (GraphicsPath q = Round(new PointF[] { P(x - 1.35f, ey - 2.2f * open), P(x + 1.35f, ey - 2.2f * open), P(x + 1.35f, ey + 2.2f * open), P(x - 1.35f, ey + 2.2f * open) }, 0.6f)) g.FillPath(coal, q);
            } }
        if (p.Cap > 0) using (GraphicsPath q = new GraphicsPath()) { q.AddClosedCurve(new PointF[] { P(-11.5f, -22.4f), P(-9.5f, -25.6f), P(-3, -28), P(5, -27.2f), P(10.5f, -25), P(11.6f, -22.6f), P(5, -21.6f), P(-2, -22.3f), P(-7, -21.5f) }, 0.5f); g.FillPath(snow, q); }
        g.Transform = baseM; m.Dispose();
    }
}
}
