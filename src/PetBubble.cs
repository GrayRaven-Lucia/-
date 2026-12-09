// 大肥鱼桌宠 · 点击气泡
// 左键/右键点在桌宠身上 → 弹一句对应的话（读本地词库，不联网、不调模型）
// 不装钩子：只用 GetAsyncKeyState 轮询按键 + 光标位置判断，卡不到系统
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

class BubbleForm : Form
{
    public BubbleForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.White;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
            cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
            return cp;
        }
    }

    public string Text2 = "";

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Round(rect, 10))
        using (var fill = new SolidBrush(Color.FromArgb(252, 252, 253)))
        using (var pen = new Pen(Color.FromArgb(196, 206, 220), 1.2f))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        using (var f = new Font("Microsoft YaHei UI", 10.5f))
        using (var br = new SolidBrush(Color.FromArgb(40, 46, 58)))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
            g.DrawString(Text2, f, br, new RectangleF(14, 0, Width - 28, Height), sf);
        }
    }

    static GraphicsPath Round(Rectangle r, int rad)
    {
        var p = new GraphicsPath();
        int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

class PetBubble
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    const int VK_LBUTTON = 0x01, VK_RBUTTON = 0x02;

    static string Dir { get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'); } }

    static List<string> leftLines = new List<string>();
    static List<string> rightLines = new List<string>();
    static Random rnd = new Random();

    static bool wasLeft = false, wasRight = false;
    static BubbleForm bubble;
    static Timer hideTimer;

    static IntPtr PetBody()
    {
        IntPtr best = IntPtr.Zero; int area = 0;
        var ps = Process.GetProcessesByName("BigBlueFish");
        if (ps.Length == 0) return IntPtr.Zero;
        uint target = (uint)ps[0].Id;

        EnumWindows((h, l) =>
        {
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pid != target) return true;
            if (!IsWindowVisible(h)) return true;
            if (IsIconic(h)) return true;
            RECT r; if (!GetWindowRect(h, out r)) return true;
            int w = r.Right - r.Left, hh = r.Bottom - r.Top;
            if (w < 300 || w > 900 || hh < 150 || hh > 600) return true; // 排除 1260x737 辅助窗口
            if (w * hh > area) { area = w * hh; best = h; }
            return true;
        }, IntPtr.Zero);

        return best;
    }

    static List<string> Load(string file)
    {
        var list = new List<string>();
        try
        {
            if (!File.Exists(file)) return list;
            foreach (var l in File.ReadAllLines(file, Encoding.UTF8))
                if (l.Trim().Length > 0) list.Add(l.Trim());
        }
        catch { }
        return list;
    }

    static void Say(string text, Rectangle petRect)
    {
        if (bubble == null)
        {
            bubble = new BubbleForm();
            hideTimer = new Timer();
            hideTimer.Interval = 4200;
            hideTimer.Tick += (s, e) => { hideTimer.Stop(); if (bubble != null) bubble.Hide(); };
        }

        using (var f = new Font("Microsoft YaHei UI", 10.5f))
        using (var g = bubble.CreateGraphics())
        {
            var sz = g.MeasureString(text, f);
            int w = (int)Math.Ceiling(sz.Width) + 34;
            int h = 42;
            if (w > 460) w = 460;
            if (w < 120) w = 120;

            var screen = Screen.FromRectangle(petRect).WorkingArea;
            int x = petRect.Left + (petRect.Width - w) / 2;
            int y = petRect.Top - h - 6;
            if (y < screen.Top + 4) y = petRect.Bottom + 6;
            if (x < screen.Left + 4) x = screen.Left + 4;
            if (x + w > screen.Right - 4) x = screen.Right - 4 - w;

            bubble.Text2 = text;
            bubble.Bounds = new Rectangle(x, y, w, h);
        }

        bubble.Show();
        bubble.Invalidate();
        bubble.TopMost = true;
        hideTimer.Stop();
        hideTimer.Start();
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();

        leftLines = Load(Path.Combine(Dir, "greets", "click-left.txt"));
        rightLines = Load(Path.Combine(Dir, "greets", "click-right.txt"));

        var poll = new Timer();
        poll.Interval = 80;
        poll.Tick += (s, e) =>
        {
            try
            {
                bool left = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
                bool right = (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0;

                bool leftDown = left && !wasLeft;
                bool rightDown = right && !wasRight;
                wasLeft = left;
                wasRight = right;

                if (!leftDown && !rightDown) return;

                IntPtr pet = PetBody();
                if (pet == IntPtr.Zero) return;

                RECT pr; if (!GetWindowRect(pet, out pr)) return;
                var rect = Rectangle.FromLTRB(pr.Left, pr.Top, pr.Right, pr.Bottom);

                POINT cur;
                if (!GetCursorPos(out cur)) return;
                if (!rect.Contains(cur.X, cur.Y)) return;

                List<string> pool = leftDown ? leftLines : rightLines;
                if (pool.Count == 0) return;
                Say(pool[rnd.Next(pool.Count)], rect);
            }
            catch { }
        };
        poll.Start();

        Application.Run(new ApplicationContext());
    }
}
