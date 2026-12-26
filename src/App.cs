using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Desktop Snowman")]
[assembly: AssemblyProduct("Desktop Snowman")]
[assembly: AssemblyDescription("Snow and snowmen along the bottom of the desktop. Unofficial fan-made toy.")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace DesktopSnowman {
static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct SZ { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)] public struct BMI { public int Size, W, H; public short Planes, Bits; public int Comp, ImgSize, XP, YP, Used, Imp; public int Pal; }
    [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public bool Icon; public int HX, HY; public IntPtr Mask, Color; }
    [StructLayout(LayoutKind.Sequential)] public struct MSLL { public PT P; public uint Data, Flags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public PT P; }
    public delegate IntPtr Hook(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out PT p);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT sp, int key, ref BLEND b, int flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint f);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr d);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr d, ref BMI b, uint u, out IntPtr bits, IntPtr s, uint o);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr d, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr d);
    [DllImport("gdi32.dll")] public static extern int GetDeviceCaps(IntPtr d, int i);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr h);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string n);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int s);
    [DllImport("user32.dll")] public static extern IntPtr SetCursor(IntPtr c);
    [DllImport("user32.dll")] public static extern IntPtr SetCapture(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr i, out ICONINFO o);
    [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref ICONINFO i);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr i);
    [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, Hook h, IntPtr m, uint t);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("kernel32.dll")] public static extern IntPtr GetModuleHandle(string n);
    [DllImport("kernel32.dll", EntryPoint = "RtlZeroMemory")] public static extern void Zero(IntPtr p, IntPtr n);
    [DllImport("winmm.dll")] public static extern int timeBeginPeriod(int ms);
}

class Overlay : Form {
    const int EX_TRANSPARENT = 0x20, EX_LAYERED = 0x80000, EX_TOOL = 0x80, EX_NOACT = 0x8000000, EX_TOP = 8;
    World world; Painter painter; int pw, ph, sx, sy; float dpi, scale;
    IntPtr dc, dib, bits, old; Bitmap surface; Graphics gfx;
    IntPtr curOpen, curClosed; bool clickable, quit, down, pressed, hidden; int cx, cy; float vx, vy, idle; bool first = true;
    static int wheel; static Native.Hook hookProc; Thread hookThread;
    NotifyIcon tray; ContextMenuStrip menu; public static bool Bench; public static string BenchMode = "";
    // settings
    float size = 1.4f; int amount = 1; bool watchOnly, hideFull = true, firstRun; volatile bool locked;
    static string Cfg { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopSnowman", "settings.txt"); } }

    public Overlay() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "Desktop Snowman";
        try { string[] s = File.ReadAllText(Cfg).Split('|'); size = float.Parse(s[0], System.Globalization.CultureInfo.InvariantCulture); amount = int.Parse(s[1]); watchOnly = s[2] == "1"; if (s.Length > 3) hideFull = s[3] != "0"; } catch { firstRun = !File.Exists(Cfg); }
        if (!(size >= 0.5f && size <= 4)) size = 1.4f; if (amount < 0 || amount > 2) amount = 1;
    }
    void Save() { try { Directory.CreateDirectory(Path.GetDirectoryName(Cfg)); File.WriteAllText(Cfg, size.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + amount + "|" + (watchOnly ? "1" : "0") + "|" + (hideFull ? "1" : "0")); } catch { } }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= EX_TRANSPARENT | EX_LAYERED | EX_TOOL | EX_NOACT | EX_TOP; p.Style = unchecked((int)0x80000000); return p; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x20) { Native.SetCursor(world != null && world.Dragging ? curClosed : curOpen); m.Result = new IntPtr(1); return; }
        if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }                          // never take focus
        if (m.Msg == 0x201 || m.Msg == 0x203) { pressed = down = true; Native.SetCapture(Handle); Native.SetCursor(curClosed); return; }
        if (m.Msg == 0x202) { down = false; Native.ReleaseCapture(); return; }
        if (m.Msg == 0x7E) { base.WndProc(ref m); first = true; return; }                  // display changed
        if (m.Msg == 0x2E0) { first = true; return; }                                      // scaling changed
        base.WndProc(ref m);
    }

    void Setup() {
        first = false; int w = Native.GetSystemMetrics(0), h = Native.GetSystemMetrics(1);
        IntPtr s = Native.GetDC(IntPtr.Zero); float was = dpi; dpi = Native.GetDeviceCaps(s, 88) / 96f;
        try { int d = Native.GetDpiForWindow(Handle); if (d > 0) dpi = d / 96f; } catch (EntryPointNotFoundException) { }      // older Windows 10
        if (world != null && w == pw && h / 3 == ph && dpi == was && scale == dpi * size) { Native.ReleaseDC(IntPtr.Zero, s); return; }
        if (gfx != null) { gfx.Dispose(); surface.Dispose(); Native.SelectObject(dc, old); Native.DeleteObject(dib); Native.DeleteDC(dc); }
        pw = w; ph = h / 3; sx = 0; sy = h - ph; scale = dpi * size;
        Native.BMI b = new Native.BMI(); b.Size = 40; b.W = pw; b.H = -ph; b.Planes = 1; b.Bits = 32;
        dc = Native.CreateCompatibleDC(s); dib = Native.CreateDIBSection(s, ref b, 0, out bits, IntPtr.Zero, 0); old = Native.SelectObject(dc, dib); Native.ReleaseDC(IntPtr.Zero, s);
        surface = new Bitmap(pw, ph, pw * 4, PixelFormat.Format32bppPArgb, bits); gfx = Graphics.FromImage(surface);
        if (painter != null) painter.Dispose();
        World before = world; world = new World(pw / scale, ph / scale, Environment.TickCount); painter = new Painter(scale); Amount(); if (before != null) world.Inherit(before);
        if (curOpen == IntPtr.Zero) { curOpen = Hands.Make(false, dpi); curClosed = Hands.Make(true, dpi); }
        Native.SetWindowPos(Handle, new IntPtr(-1), sx, sy, pw, ph, 0x10);
    }
    void Amount() { float a = pw / scale * (ph / scale) / 220000f; world.FlakeCount = (int)(Math.Max(0.5f, a) * new int[] { 40, 78, 170 }[amount]); world.Cap = new float[] { 13, 22, 36 }[amount]; }

    public void Run() {
        Show(); Setup(); BuildTray(); Native.timeBeginPeriod(1);
        if (firstRun && !Bench) { Save(); tray.ShowBalloonTip(8000, T("바탕화면 눈사람이 켜졌어요", "Desktop Snowman is running"), T("끄거나 설정하려면 작업표시줄 오른쪽(^ 안)의 눈사람 아이콘을 우클릭하세요.", "To quit or change settings, right-click the snowman icon near the clock (it may be under ^)."), ToolTipIcon.None); }
        FixStartup();
        Microsoft.Win32.SystemEvents.SessionSwitch += delegate(object o, Microsoft.Win32.SessionSwitchEventArgs e) { if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) locked = true; else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) locked = false; };
        hookThread = new Thread(HookLoop); hookThread.IsBackground = true; hookThread.Priority = ThreadPriority.Highest; hookThread.Start();
        Stopwatch sw = Stopwatch.StartNew(); double last = 0, lastTop = -9, cpu0 = 0; Native.PT p; Native.GetCursorPos(out p); cx = p.X; cy = p.Y; int frames = 0; double work = 0;
        IntPtr bar = IntPtr.Zero; float rise = 0, wantRise = 0;
        while (!quit) {
            Application.DoEvents(); if (IsDisposed) break; if (first) Setup();
            double now = sw.Elapsed.TotalSeconds; float dt = (float)(now - last);
            // 60 fps only while something is being played with; 30 when it just snows; 20 when the cursor rests
            bool lively = world.Busy || rise != wantRise || (idle < 0.3f && cy >= sy); float minStep = lively ? 0.0118f : idle < 4 ? 0.031f : 0.047f; if (saver) minStep = Math.Max(minStep, 0.031f);
            if (!hidden && minStep - dt > 0.018f) { Thread.Sleep((int)((minStep - dt - 0.012f) * 1000)); continue; }
            if (hidden) { Thread.Sleep(200); } else if (dt < minStep) { if (Native.DwmFlush() != 0) Thread.Sleep(5); continue; }
            last = now; if (dt > 0.06f) dt = 0.06f;
            if (now - lastTop > (rise > 1 ? 0.15 : 1.0)) {
                lastTop = now; int st; if (Program.QuitAsked.WaitOne(0)) { quit = true; continue; } saver = SystemInformation.PowerStatus.BatteryLifePercent < 0.2f && SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
                hidden = locked || (Native.SHQueryUserNotificationState(out st) == 0 && (st == 3 || st == 4)) || (hideFull && Covers(Native.GetForegroundWindow()));
                if (hidden == Visible) { Visible = !hidden; } if (hidden) continue;
                if (NeedsRaise(bar)) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); if (bar == IntPtr.Zero || !Native.IsWindowVisible(bar)) bar = Native.FindWindow("Shell_TrayWnd", null);
            }
            double t0 = sw.Elapsed.TotalSeconds;
            // when the auto-hidden taskbar slides up the snow rides on top of it
            Native.RECT r; float want = 0; int bottom = sy + ph;
            if (bar != IntPtr.Zero && Native.GetWindowRect(bar, out r) && r.R - r.L > pw / 2 && r.T > sy + ph / 2 && bottom - r.T > 6 * dpi) want = bottom - r.T;
            wantRise = want; rise += (want - rise) * (1 - (float)Math.Exp(-dt * 16)); if (Math.Abs(want - rise) < 0.4f) rise = want; world.MoveFloor((ph - rise) / scale);

            Native.GetCursorPos(out p);
            if (BenchMode == "calm") { p.X = pw / 2; p.Y = 300; } else if (BenchMode == "work") { p.X = (int)(pw * (0.5 + 0.4 * Math.Sin(now * 1.7))); p.Y = 500; } else if (BenchMode == "play") { p.X = (int)(pw * (0.5 + 0.4 * Math.Sin(now * 1.7))); p.Y = sy + ph - 20; }
            float ivx = (p.X - cx) / scale / dt, ivy = (p.Y - cy) / scale / dt, e = 1 - (float)Math.Exp(-dt * 28);
            vx += (ivx - vx) * e; vy += (ivy - vy) * e; idle = p.X != cx || p.Y != cy ? 0 : idle + dt; cx = p.X; cy = p.Y;
            if (down && !pressed && (Native.GetAsyncKeyState(Native.GetSystemMetrics(23) != 0 ? 2 : 1) & 0x8000) == 0) { down = false; Native.ReleaseCapture(); }
            Input n = new Input(); n.X = (cx - sx) / scale; n.Y = (cy - sy) / scale; n.VX = vx; n.VY = vy; n.Idle = idle; n.Pressed = pressed; n.Down = down || pressed; pressed = false;
            int wh = Interlocked.Exchange(ref wheel, 0); n.Wheel = wh / 120f;
            world.Step(dt * 0.5f, n, !watchOnly); n.Pressed = false; n.Wheel = 0; world.Step(dt * 0.5f, n, !watchOnly);

            Stack hs; bool over = !watchOnly && !Bench && (world.Dragging || down || world.Hit(n.X, n.Y, out hs) > 0);
            bool near = !watchOnly && n.Y > world.Floor - 60 && n.Y < world.H + 4 && n.X >= 0 && n.X <= world.W; if (near != listening) { listening = near; Native.PostThreadMessage(hookId, 0x8000, new IntPtr(near ? 1 : 0), IntPtr.Zero); }
            if (over != clickable) { clickable = over; int ex = Native.GetWindowLong(Handle, -20); Native.SetWindowLong(Handle, -20, over ? ex & ~EX_TRANSPARENT : ex | EX_TRANSPARENT); }
            Native.Zero(bits, new IntPtr((long)pw * ph * 4)); painter.Draw(gfx, world); gfx.Flush(FlushIntention.Sync); Present();
            work += sw.Elapsed.TotalSeconds - t0; frames++;
            if (Bench && frames == 1) cpu0 = Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds;
            if (Bench && now > 12) { File.WriteAllText("bench-" + BenchMode + ".txt", string.Format("{0}x{1} scale {2:0.00} fps {3:0.0} work {4:0.00}ms cpu {5:0.0}% of one core mem {6}MB floor {7}", pw, ph, scale, frames / now, work / frames * 1000, (Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds - cpu0) / now * 100, Process.GetCurrentProcess().WorkingSet64 >> 20, rise)); quit = true; }
        }
        tray.Visible = false; tray.Dispose(); Native.PostThreadMessage(hookId, 0x12, IntPtr.Zero, IntPtr.Zero);
    }
    void Present() {
        Native.PT pos = new Native.PT(), zero = new Native.PT(); pos.X = sx; pos.Y = sy; Native.SZ z = new Native.SZ(); z.W = pw; z.H = ph;
        Native.BLEND b = new Native.BLEND(); b.Alpha = 255; b.Format = 1; Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref z, dc, ref zero, 0, ref b, 2);
    }
    // A real full screen game or video: covers the whole monitor and has no title bar. Ordinary maximised windows do not count.
    public static bool Covers(IntPtr h) {
        Native.RECT r; if (h == IntPtr.Zero || !Native.GetWindowRect(h, out r)) return false;
        if (r.L > 0 || r.T > 0 || r.R < Native.GetSystemMetrics(0) || r.B < Native.GetSystemMetrics(1)) return false;
        if ((Native.GetWindowLong(h, -16) & 0xC00000) == 0xC00000 || (Native.GetWindowLong(h, -20) & EX_TOOL) != 0) return false;
        System.Text.StringBuilder s = new System.Text.StringBuilder(64); Native.GetClassName(h, s, 64); string c = s.ToString();
        return c != "Progman" && c != "WorkerW" && c != "Shell_TrayWnd" && c != "XamlExplorerHostIslandWindow" && c != "Windows.UI.Core.CoreWindow" && c != "ForegroundStaging" && c != "MultitaskingViewFrame";
    }
    // Climb back only above the taskbar, never above menus or pop-ups of other programs.
    bool NeedsRaise(IntPtr bar) {
        if ((Native.GetWindowLong(Handle, -20) & EX_TOP) == 0) return true; IntPtr h = Handle;
        for (int i = 0; i < 300 && (h = Native.GetWindow(h, 3)) != IntPtr.Zero; i++) if (h == bar) return true; return false;
    }
    bool saver, listening; static uint hookId; static IntPtr hook;
    // Own thread, only reads the wheel, never delays or swallows input, and only exists while the cursor is down in the snow.
    static void HookLoop() {
        hookProc = delegate(int c, IntPtr w, IntPtr l) {
            if (c >= 0 && w.ToInt64() == 0x20A) { Native.MSLL d = (Native.MSLL)Marshal.PtrToStructure(l, typeof(Native.MSLL)); Interlocked.Add(ref wheel, (short)(d.Data >> 16)); }
            return Native.CallNextHookEx(IntPtr.Zero, c, w, l);
        };
        hookId = Native.GetCurrentThreadId(); Native.MSG m;
        while (Native.GetMessage(out m, IntPtr.Zero, 0, 0) > 0) {
            if (m.M != 0x8000) continue; bool on = m.W != IntPtr.Zero;
            if (on && hook == IntPtr.Zero) hook = Native.SetWindowsHookEx(14, hookProc, Native.GetModuleHandle(null), 0); else if (!on && hook != IntPtr.Zero) { Native.UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
        }
        if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook);
    }

    public static readonly bool Ko = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";
    public static string T(string ko, string en) { return Ko ? ko : en; }
    ToolStripMenuItem Item(string t, EventHandler h) { ToolStripMenuItem i = new ToolStripMenuItem(t); if (h != null) i.Click += h; return i; }
    void BuildTray() {
        menu = new ContextMenuStrip(); menu.Items.Add(Item(T("눈사람 부르기", "Add a snowman"), delegate { world.AddSnowman(); })); menu.Items.Add(Item(T("눈 싹 치우기", "Clear all the snow"), delegate { world.ClearAll(); })); menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem am = Item(T("눈 양", "Snowfall"), null), sz = Item(T("크기", "Size"), null); string[] an = { T("살살", "Light"), T("보통", "Normal"), T("펑펑", "Heavy") }, sn = { T("영상 크기", "Small"), T("보통", "Normal"), T("크게", "Large") }; float[] sv = { 1f, 1.4f, 2f };
        for (int i = 0; i < 3; i++) { int k = i; am.DropDownItems.Add(Item(an[i], delegate { amount = k; Amount(); Save(); })); sz.DropDownItems.Add(Item(sn[i], delegate { size = sv[k]; Save(); first = true; })); }
        ToolStripMenuItem wo = Item(T("구경만 하기 (클릭 모두 통과)", "Just watch (clicks pass through)"), delegate { watchOnly = !watchOnly; Save(); }), au = Item(T("Windows 시작할 때 켜기", "Start with Windows"), delegate { try { Startup(!Startup()); } catch { MessageBox.Show(T("이 컴퓨터에서는 자동 실행을 바꿀 수 없어요.", "Start-up cannot be changed on this computer."), "Desktop Snowman"); } });
        ToolStripMenuItem hf = Item(T("전체화면 게임·영상에서 숨기기", "Hide during full screen games and videos"), delegate { hideFull = !hideFull; Save(); });
        menu.Items.Add(am); menu.Items.Add(sz); menu.Items.Add(wo); menu.Items.Add(hf); menu.Items.Add(au); menu.Items.Add(new ToolStripSeparator()); menu.Items.Add(Item(T("끝내기", "Quit"), delegate { quit = true; }));
        menu.Opening += delegate { for (int i = 0; i < 3; i++) { ((ToolStripMenuItem)am.DropDownItems[i]).Checked = i == amount; ((ToolStripMenuItem)sz.DropDownItems[i]).Checked = Math.Abs(sv[i] - size) < 0.01f; } wo.Checked = watchOnly; hf.Checked = hideFull; au.Checked = Startup(); };
        tray = new NotifyIcon(); tray.Text = T("바탕화면 눈사람", "Desktop Snowman"); tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); tray.ContextMenuStrip = menu; tray.Visible = true;
    }
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static void FixStartup() {                           // the exe was moved: point the start-up entry at the new place
        try { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) { string v = k == null ? null : k.GetValue("DesktopSnowman") as string; if (v == null || v == "\"" + Application.ExecutablePath + "\"") return; if (File.Exists(v.Trim('"'))) return; } Startup(true); } catch { }
    }
    static bool Startup() { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("DesktopSnowman") != null; }
    static void Startup(bool on) { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) { if (on) k.SetValue("DesktopSnowman", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("DesktopSnowman", false); } }
}

static class Hands {
    static readonly string[] Open = { ".......XX.......", "...XX.X..XXX....", "..X..XX..X..X...", "..X..XX..X..X.X.", "...X..X..X..XX.X", "...X..X..X..X..X", ".XX.X.......X..X", "X..XX..........X", "X...X.........X.", ".X............X.", "..X...........X.", "..X..........X..", "...X.........X..", "....X.......X...", ".....X......X...", ".....XXXXXXXX..." };
    static readonly string[] Closed = { "................", "................", "................", "....XX.XX.XX....", "...X..X..X..XX..", "...X........X.X.", "....X.........X.", "...XX.........X.", "..X...........X.", "..X...........X.", "..X..........X..", "...X.........X..", "....X.......X...", ".....X......X...", ".....X......X...", ".....XXXXXXXX..." };
    public static IntPtr Make(bool closed, float dpi) {
        string[] a = closed ? Closed : Open; int c = Math.Max(1, (int)Math.Round(1.5f * dpi)), n = 18; bool[,] outside = new bool[n, n]; System.Collections.Generic.Stack<Point> q = new System.Collections.Generic.Stack<Point>(); q.Push(new Point(0, 0));
        while (q.Count > 0) { Point p = q.Pop(); if (p.X < 0 || p.Y < 0 || p.X >= n || p.Y >= n || outside[p.X, p.Y] || Ink(a, p.X, p.Y)) continue; outside[p.X, p.Y] = true; q.Push(new Point(p.X + 1, p.Y)); q.Push(new Point(p.X - 1, p.Y)); q.Push(new Point(p.X, p.Y + 1)); q.Push(new Point(p.X, p.Y - 1)); }
        using (Bitmap b = new Bitmap(n * c, n * c, PixelFormat.Format32bppArgb)) {
            for (int y = 0; y < n * c; y++) for (int x = 0; x < n * c; x++) if (!outside[x / c, y / c]) b.SetPixel(x, y, Ink(a, x / c, y / c) ? Color.Black : Color.White);
            IntPtr h = b.GetHicon(); Native.ICONINFO i; Native.GetIconInfo(h, out i); i.Icon = false; i.HX = i.HY = 9 * c; IntPtr r = Native.CreateIconIndirect(ref i); Native.DeleteObject(i.Mask); Native.DeleteObject(i.Color); Native.DestroyIcon(h); return r;
        }
    }
    static bool Ink(string[] a, int x, int y) { x--; y--; return x >= 0 && y >= 0 && x < 16 && y < 16 && a[y][x] == 'X'; }
}

static class Program {
    public static EventWaitHandle QuitAsked;
    [STAThread] static int Main(string[] a) {
        if (a.Length > 1 && a[0] == "--demo") { Demo.Run(a[1], a.Length > 2 && a[2] == "light"); return 0; }
        if (a.Length > 4 && a[0] == "--soak") { Demo.Soak(a[1], int.Parse(a[2]), int.Parse(a[3]), a[4] == "idle", a.Length > 6 ? int.Parse(a[5]) : 1029, a.Length > 6 ? int.Parse(a[6]) : 214); return 0; }
        if (a.Length > 1 && a[0] == "--profile") { Demo.Profile(a[1]); return 0; }
        if (a.Length > 2 && a[0] == "--covers") { File.WriteAllText(a[1], Overlay.Covers(new IntPtr(long.Parse(a[2]))).ToString()); return 0; }
        Overlay.Bench = a.Length > 0 && a[0] == "--bench"; if (Overlay.Bench && a.Length > 1) Overlay.BenchMode = a[1];
        QuitAsked = new EventWaitHandle(false, EventResetMode.AutoReset, "DesktopSnowman.quit"); bool mine; using (Mutex m = new Mutex(true, "DesktopSnowman.single", out mine)) {
            if (!mine) {                                 // started twice: the easiest way to turn it off if the tray icon is hard to find
                if (a.Length > 0 && a[0] == "--quit") { QuitAsked.Set(); return 0; }
                if (MessageBox.Show(Overlay.T("눈사람이 이미 켜져 있어요. 끌까요?", "Desktop Snowman is already running. Turn it off?"), "Desktop Snowman", MessageBoxButtons.YesNo) == DialogResult.Yes) QuitAsked.Set(); return 1;
            }
            if (a.Length > 0 && a[0] == "--quit") return 0; QuitAsked.Reset(); Application.EnableVisualStyles();
            try { new Overlay().Run(); }
            catch (Exception e) { try { string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopSnowman"); Directory.CreateDirectory(f); File.WriteAllText(Path.Combine(f, "error.txt"), e.ToString()); } catch { }
                MessageBox.Show(Overlay.T("문제가 생겨 눈사람을 껐어요. 다시 실행해 주세요.\n\n", "Something went wrong and Desktop Snowman was closed. Please start it again.\n\n") + e.Message, "Desktop Snowman"); return 2; } } return 0;
    }
}
}
