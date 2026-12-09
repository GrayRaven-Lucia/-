// 大肥鱼桌宠 · 启动器（装在用户电脑上，双击桌面图标就是跑它）
// 每次启动：从词库随机挑一句上下线提示写进 DLL，再启动桌宠
// 不联网、不读用户数据
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

class Launcher
{
    // 槽位坐标（默认对应 1.1.5）。目录里若有 slot-offsets.json，会用它覆盖
    static int OFF_GREET = 372033;
    static int OFF_BYE1 = 372341;
    static int OFF_BYE2 = 418505;

    static int ReadInt(string json, string key, int fallback)
    {
        int i = json.IndexOf("\"" + key + "\"");
        if (i < 0) return fallback;
        int c = json.IndexOf(':', i);
        if (c < 0) return fallback;
        int end = c + 1;
        while (end < json.Length && (json[end] == ' ' || json[end] == '\t')) end++;
        int start = end;
        while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '-')) end++;
        if (end <= start) return fallback;
        int v;
        return int.TryParse(json.Substring(start, end - start), out v) ? v : fallback;
    }

    static void LoadOffsets()
    {
        try
        {
            string p = Path.Combine(Dir, "slot-offsets.json");
            if (!File.Exists(p)) return;
            string json = File.ReadAllText(p);
            OFF_GREET = ReadInt(json, "greet", OFF_GREET);
            OFF_BYE1 = ReadInt(json, "bye1", OFF_BYE1);
            OFF_BYE2 = ReadInt(json, "bye2", OFF_BYE2);
        }
        catch { }
    }

    static string Dir { get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'); } }

        static void EnsureHelper(string name, string procName)
    {
        try
        {
            if (Process.GetProcessesByName(procName).Length > 0) return;
            string p = Path.Combine(Dir, name);
            if (!File.Exists(p)) return;
            Process.Start(new ProcessStartInfo(p)
            {
                WorkingDirectory = Dir,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }
        catch { }
    }

    static void Main()
    {
        LoadOffsets();
        string exe = Path.Combine(Dir, "runtime", "BigBlueFish.exe");
        string dll = Path.Combine(Dir, "runtime", "BigBlueFish.dll");
        if (!File.Exists(exe)) return;

        try
        {
            var buf = File.ReadAllBytes(dll);
            int changed = 0;

            string tail = Pick(Path.Combine(Dir, "greets", "tails.txt"));
            if (tail != null && WriteSlot(buf, OFF_GREET, 22, tail)) changed++;

            string bye = Pick(Path.Combine(Dir, "greets", "byes.txt"));
            if (bye != null)
            {
                if (WriteSlot(buf, OFF_BYE1, 24, bye)) changed++;
                if (WriteSlot(buf, OFF_BYE2, 24, bye)) changed++;
            }

            if (changed > 0) File.WriteAllBytes(dll, buf);
        }
        catch { /* DLL 被占用就跳过，照常启动 */ }

        // 先把几个后台小工具带起来（隐藏运行、单实例，重复调用没副作用）
        // 顺序很重要：这一步必须在"本体已在跑就退出"之前，
        // 否则本体开着、某个小工具被杀了，再点托盘也补不回来
        EnsureHelper("update-stub.exe", "update-stub");
        EnsureHelper("tray-keeper.exe", "tray-keeper");
        EnsureHelper("fs-watch.exe", "fs-watch");

        // 已经有一只了就别再开第二只
        if (Process.GetProcessesByName("BigBlueFish").Length > 0) return;
try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe) }); }
        catch { }

        // 点击气泡（左键/右键点它说一句）：不在跑就拉起来
        try
        {
            bool running = Process.GetProcessesByName("pet-bubble").Length > 0;
            if (!running)
            {
                string helper = Path.Combine(Dir, "pet-bubble.exe");
                if (File.Exists(helper))
                    Process.Start(new ProcessStartInfo(helper) { WorkingDirectory = Dir });
            }
        }
        catch { }
    }

    static bool WriteSlot(byte[] buf, int off, int bytes, string text)
    {
        if (off <= 0 || off + bytes > buf.Length) return false;

        string probe = Encoding.Unicode.GetString(buf, off, bytes);
        bool cjk = false;
        foreach (char c in probe) if (c >= 0x4e00 && c <= 0x9fa5) { cjk = true; break; }
        if (!cjk) return false;

        int maxChars = bytes / 2;
        if (text.Length > maxChars) text = text.Substring(0, maxChars);
        while (text.Length < maxChars) text += ' ';

        var nb = Encoding.Unicode.GetBytes(text);
        Array.Copy(nb, 0, buf, off, bytes);
        return true;
    }

    static string Pick(string file)
    {
        try
        {
            if (!File.Exists(file)) return null;
            var ok = new List<string>();
            foreach (var l in File.ReadAllLines(file, Encoding.UTF8))
                if (l.Trim().Length > 0) ok.Add(l);
            if (ok.Count == 0) return null;
            return ok[new Random().Next(ok.Count)];
        }
        catch { return null; }
    }
}
