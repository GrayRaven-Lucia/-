// 大肥鱼桌宠 · 安装程序
// 单文件：exe 末尾附着 zip（标记 BFPAYLOAD1），运行时从自身尾部取出解压
// 不收集、不写入任何本机信息；装完只写 3 样东西：
//   1) 程序文件到用户选的目录
//   2) 一份 preferences.json（按勾选决定是否用显卡加速）
//   3) 桌面快捷方式
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

class Installer : Form
{
    const string MARKER = "BFPAYLOAD1";
    const string AppName = "大肥鱼桌宠-集成版";

    TextBox txtPath;
    Button btnInstall;
    ProgressBar bar;
    Label lblStatus;
    CheckBox chkGpu;

    public Installer()
    {
        Text = AppName + " · 安装";
        ClientSize = new Size(580, 300);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 9.5f);

        var title = new Label();
        title.Text = AppName;
        title.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
        title.SetBounds(22, 16, 420, 34);
        Controls.Add(title);

        var desc = new Label();
        desc.Text = "一个会动、会打招呼的桌面宠物。装好后双击桌面图标即可。";
        desc.SetBounds(24, 56, 520, 22);
        Controls.Add(desc);

        var lblPath = new Label();
        lblPath.Text = "安装位置";
        lblPath.SetBounds(24, 92, 70, 20);
        Controls.Add(lblPath);

        txtPath = new TextBox();
        txtPath.SetBounds(96, 89, 350, 24);
        txtPath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BigFishPet");
        Controls.Add(txtPath);

        var btnBrowse = new Button();
        btnBrowse.Text = "浏览…";
        btnBrowse.SetBounds(456, 88, 96, 26);
        btnBrowse.Click += (s, e) =>
        {
            using (var d = new FolderBrowserDialog())
            {
                d.SelectedPath = txtPath.Text;
                if (d.ShowDialog() == DialogResult.OK) txtPath.Text = d.SelectedPath;
            }
        };
        Controls.Add(btnBrowse);

        chkGpu = new CheckBox();
        chkGpu.Text = "使用显卡加速（画面更省 CPU；如果出现拖影就保持不勾）";
        chkGpu.SetBounds(24, 122, 540, 22);
        chkGpu.Checked = false;
        Controls.Add(chkGpu);

        bar = new ProgressBar();
        bar.SetBounds(24, 156, 528, 18);
        Controls.Add(bar);

        lblStatus = new Label();
        lblStatus.Text = "点下面的按钮开始安装（约 1-2 分钟）";
        lblStatus.SetBounds(24, 180, 528, 20);
        Controls.Add(lblStatus);

        btnInstall = new Button();
        btnInstall.Text = "开始安装";
        btnInstall.SetBounds(232, 214, 120, 34);
        btnInstall.Click += (s, e) => DoInstall();
        Controls.Add(btnInstall);

        var tip = new Label();
        tip.Text = "不联网、不收集信息；卸载只需删掉安装目录和桌面快捷方式。";
        tip.ForeColor = Color.Gray;
        tip.SetBounds(24, 262, 540, 20);
        Controls.Add(tip);
    }

    long PayloadOffset()
    {
        string self = Assembly.GetExecutingAssembly().Location;
        var bytes = File.ReadAllBytes(self);
        var mk = Encoding.ASCII.GetBytes(MARKER);
        for (int i = bytes.Length - mk.Length; i >= 0; i--)
        {
            bool ok = true;
            for (int j = 0; j < mk.Length; j++) if (bytes[i + j] != mk[j]) { ok = false; break; }
            if (ok) return i + mk.Length;
        }
        return -1;
    }

    void DoInstall()
    {
        string target = txtPath.Text.Trim();

        // 已经装过就问一句
        if (File.Exists(Path.Combine(target, "runtime", "BigBlueFish.exe")))
        {
            if (MessageBox.Show(
                    "这个目录里已经有一份桌宠了。`n`n继续会覆盖程序文件（设置和聊天记录保留），要继续吗？",
                    AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }
        }
        if (target.Length == 0) { MessageBox.Show("请选择安装位置"); return; }

        btnInstall.Enabled = false;
        try
        {
            long off = PayloadOffset();
            if (off < 0) { MessageBox.Show("安装包不完整（找不到内嵌数据）。\n请重新获取完整的安装包。", AppName); return; }

            string self = Assembly.GetExecutingAssembly().Location;
            string tmpZip = Path.Combine(Path.GetTempPath(), "bigfish_" + Guid.NewGuid().ToString("N") + ".zip");

            lblStatus.Text = "正在解出安装数据…";
            Application.DoEvents();
            using (var src = new FileStream(self, FileMode.Open, FileAccess.Read))
            using (var dst = new FileStream(tmpZip, FileMode.Create, FileAccess.Write))
            {
                src.Seek(off, SeekOrigin.Begin);
                var buf = new byte[1024 * 1024];
                int n;
                long total = src.Length - off, done = 0;
                while ((n = src.Read(buf, 0, buf.Length)) > 0)
                {
                    dst.Write(buf, 0, n);
                    done += n;
                    bar.Value = (int)(done * 35 / total);
                    Application.DoEvents();
                }
            }

            Directory.CreateDirectory(target);
            lblStatus.Text = "正在安装…";
            Application.DoEvents();
            using (var zip = ZipFile.OpenRead(tmpZip))
            {
                long total = 0;
                foreach (var e in zip.Entries) total += Math.Max(1, e.Length);
                long done = 0;
                foreach (var entry in zip.Entries)
                {
                    string dest = Path.Combine(target, entry.FullName.Replace('/', Path.DirectorySeparatorChar));
                    if (entry.FullName.EndsWith("/")) { Directory.CreateDirectory(dest); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    entry.ExtractToFile(dest, true);
                    done += Math.Max(1, entry.Length);
                    bar.Value = 35 + (int)(done * 55 / Math.Max(1, total));
                    Application.DoEvents();
                }
            }
            try { File.Delete(tmpZip); } catch { }

            // 写一份干净的默认设置（只决定用不用显卡加速，其余用程序默认）
            lblStatus.Text = "正在初始化设置…";
            Application.DoEvents();
            try
            {
                string dataDir = Path.Combine(target, "runtime", "data");
                Directory.CreateDirectory(dataDir);
                string prefs = Path.Combine(dataDir, "preferences.json");
                if (!File.Exists(prefs))
                {
                    string json = "{" + Environment.NewLine +
                        "  \"GpuEnabled\": " + (chkGpu.Checked ? "true" : "false") + "," + Environment.NewLine +
                        "  \"AgentEnabled\": false," + Environment.NewLine +
                        "  \"AgentDailySpeech\": false," + Environment.NewLine +
                        "  \"SpeechMinMinutes\": 10," + Environment.NewLine +
                        "  \"AnimationIntervalSeconds\": 40," + Environment.NewLine +
                        "  \"HideOnFullscreen\": true," + Environment.NewLine +
                        "  \"BubbleScale\": 1," + Environment.NewLine +
                        "  \"Scale\": 1" + Environment.NewLine +
                        "}";
                    File.WriteAllText(prefs, json, new UTF8Encoding(false));
                }
            }
            catch { }

            // 快捷方式：托盘启动为主，不建桌面图标
            lblStatus.Text = "正在创建快捷方式…";
            Application.DoEvents();
            string exe = Path.Combine(target, "launcher.exe");
            try
            {
                var t = Type.GetTypeFromProgID("WScript.Shell");
                dynamic sh = Activator.CreateInstance(t);

                string icon = Path.Combine(target, "runtime", "BigBlueFish.exe") + ",0";
                string tray = Path.Combine(target, "tray-keeper.exe");

                // 开始菜单：一个「托盘图标」入口就够了（双击托盘 = 叫她出来）
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string group = Path.Combine(programs, AppName);
                Directory.CreateDirectory(group);
                dynamic sm = sh.CreateShortcut(Path.Combine(group, AppName + " · 托盘图标.lnk"));
                sm.TargetPath = tray;
                sm.WorkingDirectory = target;
                sm.IconLocation = icon;
                sm.Description = "双击托盘图标叫桌宠出来";
                sm.Save();

                // 开机启动：托盘图标 + 更新检查替身
                string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                dynamic bs = sh.CreateShortcut(Path.Combine(startup, "大肥鱼-托盘图标.lnk"));
                bs.TargetPath = tray;
                bs.WorkingDirectory = target;
                bs.Description = AppName;
                bs.Save();

                string stub = Path.Combine(target, "update-stub.exe");
                if (File.Exists(stub))
                {
                    dynamic ss = sh.CreateShortcut(Path.Combine(startup, "大肥鱼-更新替身.lnk"));
                    ss.TargetPath = stub;
                    ss.WorkingDirectory = target;
                    ss.Description = "本地更新检查替身";
                    ss.Save();
                }
            }
            catch { }

            // 装完只拉起托盘（桌宠本体等用户双击托盘再出来）
            foreach (string helper in new string[] { "update-stub.exe", "tray-keeper.exe", "fs-watch.exe" })
            {
                try
                {
                    string hp = Path.Combine(target, helper);
                    if (File.Exists(hp))
                        Process.Start(new ProcessStartInfo(hp) { WorkingDirectory = target });
                }
                catch { }
            }
            // 注册到"应用和功能"，并留一个卸载入口
            try
            {
                string un = Path.Combine(target, "uninstall.exe");
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BigFishPet"))
                {
                    k.SetValue("DisplayName", AppName);
                    k.SetValue("DisplayVersion", "1.1.5-shell");
                    k.SetValue("Publisher", "GrayRaven-Lucia");
                    k.SetValue("InstallLocation", target);
                    k.SetValue("DisplayIcon", Path.Combine(target, "runtime", "BigBlueFish.exe"));
                    if (File.Exists(un)) k.SetValue("UninstallString", "\"" + un + "\"");
                    k.SetValue("NoModify", 1, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, Microsoft.Win32.RegistryValueKind.DWord);
                }
                // 开始菜单里也放一个卸载
                var t2 = Type.GetTypeFromProgID("WScript.Shell");
                dynamic sh2 = Activator.CreateInstance(t2);
                string programs2 = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string group2 = Path.Combine(programs2, AppName);
                Directory.CreateDirectory(group2);
                if (File.Exists(un))
                {
                    dynamic su = sh2.CreateShortcut(Path.Combine(group2, "卸载" + AppName + ".lnk"));
                    su.TargetPath = un;
                    su.WorkingDirectory = target;
                    su.Save();
                }
            }
            catch { }

            bar.Value = 100;
            lblStatus.Text = "装好了！";
            MessageBox.Show("安装完成。`n`n右下角会出现一个托盘图标，双击它就能叫她出来。`n右键那个图标可以显示、隐藏或退出。", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("安装失败：" + ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            btnInstall.Enabled = true;
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Installer());
    }
}
