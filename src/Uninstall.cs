// 卸载程序：装到 BigFishPet 目录里，注册到"应用和功能"
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

class Uninstall : Form
{
    const string AppName = "大肥鱼桌宠";
    static string Dir { get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'); } }

    public Uninstall()
    {
        Text = AppName + " · 卸载";
        Width = 460;
        Height = 190;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lbl = new Label();
        lbl.Text = "要从这台电脑上删掉" + AppName + "吗？\n\n会删除程序目录、开始菜单和开机启动项。";
        lbl.Left = 20; lbl.Top = 16; lbl.Width = 410; lbl.Height = 70;
        Controls.Add(lbl);

        var btnYes = new Button();
        btnYes.Text = "卸载";
        btnYes.Left = 210; btnYes.Top = 100; btnYes.Width = 100;
        btnYes.Click += (s, e) => DoUninstall();
        Controls.Add(btnYes);

        var btnNo = new Button();
        btnNo.Text = "取消";
        btnNo.Left = 320; btnNo.Top = 100; btnNo.Width = 100;
        btnNo.DialogResult = DialogResult.Cancel;
        Controls.Add(btnNo);
    }

    static void Kill(string name)
    {
        try
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                try { p.Kill(); p.WaitForExit(2000); } catch { }
            }
        }
        catch { }
    }

    static void TryDeleteDir(string d)
    {
        try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { }
    }

    void DoUninstall()
    {
        try
        {
            // 1. 先把进程都停掉
            foreach (string n in new string[] { "BigBlueFish", "tray-keeper", "fs-watch", "update-stub", "settings-lock", "pet-bubble" })
                Kill(n);

            // 2. 快捷方式
            string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");
            string group = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            string[] startLinks = { "大肥鱼-托盘图标.lnk", "大肥鱼-全屏监视.lnk", "大肥鱼-更新替身.lnk", "大肥鱼-设置挡板.lnk" };

            try { if (File.Exists(desktop)) File.Delete(desktop); } catch { }
            try { if (Directory.Exists(group)) Directory.Delete(group, true); } catch { }
            foreach (var l in startLinks) { try { File.Delete(Path.Combine(startup, l)); } catch { } }

            // 3. 注册表里的卸载项
            try
            {
                var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BigFishPet", true);
                if (key != null) { key.Close(); Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BigFishPet", false); }
            }
            catch { }

            // 4. 程序目录（自己还在里面，交给 cmd 延时删）
            string cmd = "/c ping 127.0.0.1 -n 3 >nul & rd /s /q \"" + Dir + "\"";
            Process.Start(new ProcessStartInfo("cmd.exe", cmd)
            {
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true,
                UseShellExecute = false
            });

            MessageBox.Show("已卸载。目录会在几秒后消失。", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("卸载出错：" + ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Uninstall());
    }
}
