// 全屏监视器：玩游戏时自动把桌宠藏起来，退出游戏再放出来
// 纯本地 API 调用，不联网、不调模型、不挂钩子
// 编译：csc /nologo /target:winexe /out:fs-watch.exe FullScreenWatch.cs
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

class FullScreenWatch : Form
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);

    const int SW_HIDE = 0, SW_SHOW = 5;
    static readonly string LOG = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fs-watch.log");
    static readonly string CFG = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fs-watch.cfg");   // 存在=只记录不真隐藏（测试用）

    Timer timer;
    bool hidden = false;
    string lastState = "";

    public FullScreenWatch()
    {
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
        Opacity = 0;
        timer = new Timer();
        timer.Interval = 2000;
        timer.Tick += (s, e) => Tick();
        timer.Start();
    }

    static void Log(string s)
    {
        try
        {
            var st = new FileInfo(LOG);
            if (st.Exists && st.Length > 300 * 1024) File.WriteAllText(LOG, "");
            File.AppendAllText(LOG, DateTime.Now.ToString("HH:mm:ss") + " " + s + "\r\n", Encoding.UTF8);
        }
        catch { }
    }

    static bool DryRun() { return File.Exists(CFG); }

    // 桌宠本体窗口：进程 BigBlueFish 里最大的那个
    static IntPtr PetWindow()
    {
        IntPtr best = IntPtr.Zero; int area = 0;
        var ps = Process.GetProcessesByName("BigBlueFish");
        if (ps.Length == 0) return IntPtr.Zero;
        uint target = (uint)ps[0].Id;
        EnumWindows((h, l) =>
        {
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pid != target) return true;
            RECT r; if (!GetWindowRect(h, out r)) return true;
            int w = r.Right - r.Left, hh = r.Bottom - r.Top;
            // 只认本体：宽 300-900、高 150-600（排除那个 1260x737 的隐藏辅助窗口）
            if (w < 300 || w > 900 || hh < 150 || hh > 600) return true;
            if (w * hh > area) { area = w * hh; best = h; }
            return true;
        }, IntPtr.Zero);
        return best;
    }

    static bool IsFullscreenApp(IntPtr fg)
    {
        if (fg == IntPtr.Zero) return false;
        var cls = new StringBuilder(256); GetClassNameW(fg, cls, 256);
        string c = cls.ToString();
        // 桌面 / 任务栏 / 自己的东西不算
        if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow") return false;

        // 点桌面时前台会变成桌面上的控件（SysListView32 等），
        // 它铺满整屏，绝不能当成"全屏游戏"
        IntPtr root = GetAncestor(fg, 2 /*GA_ROOT*/);
        if (root == GetShellWindow() || root == GetDesktopWindow()) return false;
        if (fg == GetShellWindow() || fg == GetDesktopWindow()) return false;
        if (c == "SysListView32" || c == "Internet Explorer_Server" || c == "DirectUIHWND") return false;

        RECT wr; if (!GetWindowRect(fg, out wr)) return false;
        IntPtr mon = MonitorFromWindow(fg, 2 /*NEAREST*/);
        var mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(mi);
        if (!GetMonitorInfo(mon, ref mi)) return false;

        int monW = mi.rcMonitor.Right - mi.rcMonitor.Left;
        int monH = mi.rcMonitor.Bottom - mi.rcMonitor.Top;
        int winW = wr.Right - wr.Left, winH = wr.Bottom - wr.Top;
        if (monW <= 0 || monH <= 0) return false;

        // 覆盖屏幕 ≥ 97% 且贴着左上角 → 当全屏
        double cover = (double)winW * winH / ((double)monW * monH);
        bool atOrigin = Math.Abs(wr.Left - mi.rcMonitor.Left) <= 2 && Math.Abs(wr.Top - mi.rcMonitor.Top) <= 2;
        return cover >= 0.97 && atOrigin;
    }

    void Tick()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            IntPtr pet = PetWindow();
            if (pet == IntPtr.Zero) { if (hidden) hidden = false; return; }

            // 前台就是桌宠自己 → 什么都不做
            uint fpid; GetWindowThreadProcessId(fg, out fpid);
            var petProcs = Process.GetProcessesByName("BigBlueFish");
            bool fgIsPet = petProcs.Length > 0 && fpid == (uint)petProcs[0].Id;

            bool full = !fgIsPet && IsFullscreenApp(fg);

            if (full && !hidden)
            {
                hidden = true;
                if (!DryRun()) ShowWindow(pet, SW_HIDE);
                if (lastState != "hide") { Log("检测到全屏，藏起桌宠" + (DryRun() ? "（演练模式，没真藏）" : "")); lastState = "hide"; }
            }
            else if (!full && hidden)
            {
                hidden = false;
                if (!DryRun()) { ShowWindow(pet, SW_SHOW); }
                if (lastState != "show") { Log("全屏结束，放出桌宠"); lastState = "show"; }
            }
        }
        catch { }
    }

    [STAThread]
    static void Main()
    {
        // 单实例：已经有一只在跑就直接退出，免得开了一堆
        bool created;
        using (var mutex = new System.Threading.Mutex(true, "BigFishFsWatch_Single", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.Run(new FullScreenWatch());
        }
    }
}
