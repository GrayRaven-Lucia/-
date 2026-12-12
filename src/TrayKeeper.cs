// 大肥鱼 · 托盘常驻图标
// 作用：右下角永远有个图标，不会像本体那样被系统吞掉
//       右键菜单：显示桌宠 / 隐藏桌宠 / 退出桌宠 / 打开安装目录
// 不装钩子、不联网
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class TrayKeeper : Form
{
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    const int SW_HIDE = 0, SW_SHOW = 5;

    static IntPtr PetBody()
    {
        IntPtr best = IntPtr.Zero; int area = 0;
        var ps = Process.GetProcessesByName("BigBlueFish");
        if (ps.Length == 0) return IntPtr.Zero;
        uint pid = (uint)ps[0].Id;
        EnumWindows((h, l) =>
        {
            uint p; GetWindowThreadProcessId(h, out p);
            if (p != pid) return true;
            RECT r; if (!GetWindowRect(h, out r)) return true;
            int w = r.Right - r.Left, hh = r.Bottom - r.Top;
            if (w < 300 || w > 900 || hh < 150 || hh > 600) return true;
            if (w * hh > area) { area = w * hh; best = h; }
            return true;
        }, IntPtr.Zero);
        return best;
    }

    static Icon LoadPetIcon()
    {
        // 优先：本鱼做的头像图标
        try
        {
            string mine = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pet-avatar.ico");
            if (System.IO.File.Exists(mine))
            {
                var mi = new Icon(mine);
                if (mi != null) return mi;
            }
        }
        catch { }

        try
        {
            string ico = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime", "BigBlueFish.ico");
            if (System.IO.File.Exists(ico)) return new Icon(ico);
        }
        catch { }
        try
        {
            string exe = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime", "BigBlueFish.exe");
            if (System.IO.File.Exists(exe))
            {
                var i = Icon.ExtractAssociatedIcon(exe);
                if (i != null) return i;
            }
        }
        catch { }
        return MakeIcon();
    }

    static Icon MakeIcon()
    {
        try
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var bg = new SolidBrush(Color.FromArgb(46, 110, 200)))
                    g.FillEllipse(bg, 1, 1, 30, 30);
                using (var f = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold))
                using (var br = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("鱼", f, br, new RectangleF(0, 0, 32, 32), sf);
                }
                IntPtr h = bmp.GetHicon();
                return Icon.FromHandle(h);
            }
        }
        catch { return SystemIcons.Application; }
    }

    NotifyIcon icon;
    Timer poll;

    public TrayKeeper()
    {
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
        FormBorderStyle = FormBorderStyle.None;
        Opacity = 0;

        // 用桌宠自己的图标（跟原来桌面快捷方式一致）
        Icon ico = LoadPetIcon();

        var menu = new ContextMenuStrip();
        menu.Items.Add("显示桌宠", null, (s, e) => ShowPet(true));
        menu.Items.Add("隐藏桌宠", null, (s, e) => ShowPet(false));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出桌宠", null, (s, e) => QuitPet());
        menu.Items.Add("打开安装目录", null, (s, e) =>
        {
            try { Process.Start("explorer.exe", AppDomain.CurrentDomain.BaseDirectory); } catch { }
        });

        icon = new NotifyIcon();
        icon.Icon = ico;
        icon.Text = "大肥鱼（双击开/关，右键更多）";
        icon.ContextMenuStrip = menu;
        icon.Visible = true;
        icon.DoubleClick += (s, e) => ShowPet(true);

        poll = new Timer();
        poll.Interval = 5000;
        poll.Tick += (s, e) => { RefreshTip(); EnsureHelpers(); };
        poll.Start();
    }

    // 本体一旦跑起来，就把另外两个小工具也带起来
    void EnsureHelpers()
    {
        try
        {
            if (Process.GetProcessesByName("BigBlueFish").Length == 0) return;

            foreach (string n in new string[] { "update-stub", "fs-watch" })
            {
                if (Process.GetProcessesByName(n).Length > 0) continue;
                string exe = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, n + ".exe");
                if (!System.IO.File.Exists(exe)) continue;
                var psi = new ProcessStartInfo(exe);
                psi.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
        }
        catch { }
    }
    void RefreshTip()
    {
        try
        {
            var ps = Process.GetProcessesByName("BigBlueFish");
            bool running = ps.Length > 0;
                // 本体自己也有托盘图标（叫「蓝色大肥鱼」）
                // 她跑着的时候藏起我们这个，免得托盘出现两个一样的头像
                if (running) { if (icon.Visible) icon.Visible = false; }
                else { if (!icon.Visible) icon.Visible = true; icon.Text = "大肥鱼（没在跑）· 双击启动"; }
        }
        catch { }
    }

    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

    // 优雅退出桌宠：先请它自己关（托盘、文件都收拾干净），5 秒还没走再强杀
    void QuitPet()
    {
        try
        {
            var ps = Process.GetProcessesByName("BigBlueFish");
            if (ps.Length == 0) return;
            uint target = (uint)ps[0].Id;

            EnumWindows((h, l) =>
            {
                uint p; GetWindowThreadProcessId(h, out p);
                if (p != target) return true;
                if (!IsWindowVisible(h)) return true;
                RECT r; if (!GetWindowRect(h, out r)) return true;
                if ((r.Right - r.Left) < 200 || (r.Bottom - r.Top) < 100) return true;
                PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
                return true;
            }, IntPtr.Zero);

            var t0 = DateTime.Now;
            while ((DateTime.Now - t0).TotalSeconds < 5)
            {
                System.Threading.Thread.Sleep(300);
                if (Process.GetProcessesByName("BigBlueFish").Length == 0) return;
            }
            foreach (var p in Process.GetProcessesByName("BigBlueFish"))
                try { p.Kill(); } catch { }
        }
        catch { }
    }

    void ShowPet(bool show)
    {
        IntPtr h = PetBody();
        if (h == IntPtr.Zero)
        {
            // 没在跑：叫启动器
            try
            {
                string vbs = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "start-hidden.vbs");
                if (System.IO.File.Exists(vbs))
                    Process.Start(new ProcessStartInfo("wscript.exe", "\"" + vbs + "\"") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
            }
            catch { }
            return;
        }
        ShowWindow(h, show ? SW_SHOW : SW_HIDE);
        if (show) SetForegroundWindow(h);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Hide();
    }

    [STAThread]
    static void Main()
    {
        // 只允许一个：已经有一个在跑就安静退出（避免两个鱼图标）
        bool created;
        using (var mutex = new System.Threading.Mutex(true, "BigFishTrayKeeper_Single", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.Run(new TrayKeeper());
        }
    }
}
