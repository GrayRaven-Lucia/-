// update-stub.exe —— 在本地假装一个"更新检查服务器"
//
// 桌宠点"检查更新"会请求一个 GitHub 地址，我们把地址改成了
// http://127.0.0.1:8099/xxx（本机），这个程序就在那儿应答。
//
// 回复内容来自同目录的 release-stub.json：
// 一份真实的 GitHub releases/latest 响应，只把 tag_name 改成当前版本，
// 于是程序判断"已是最新"，而那句提示已经被抹成空白，界面上什么也不显示。
// 不会联网，也不会弹错。
//
// 只用 TcpListener：不装东西、不要管理员。
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class UpdateStub
{
    const int PORT = 8099;
    static readonly string JSON_PATH = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "release-stub.json");
    static readonly string LOG_PATH = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "update-stub.log");

    // 取本体当前的版本号，这样换了版本也不会报错说"有新版本"
    static string CurrentVersion()
    {
        try
        {
            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime", "BigBlueFish.exe");
            if (!File.Exists(exe)) return "1.1.5";
            var vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
            string v = vi.FileVersion;
            if (string.IsNullOrEmpty(v)) return "1.1.5";
            var parts = v.Split('.');
            if (parts.Length >= 3) return parts[0] + "." + parts[1] + "." + parts[2];
            return v;
        }
        catch { return "1.1.5"; }
    }

    static string LoadBody()
    {
        string ver = CurrentVersion();
        string body = null;

        try
        {
            if (File.Exists(JSON_PATH))
            {
                var s = File.ReadAllText(JSON_PATH, Encoding.UTF8);
                if (s.Trim().Length > 0) body = s.Trim();
            }
        }
        catch { }

        if (body == null)
            body = "{\"tag_name\":\"v1.1.5\",\"name\":\"bigfish\",\"assets\":[],\"body\":\"\",\"prerelease\":false}";

        // 把模板里的版本号换成实际版本
        // 注意：只能替换第一处！后面 assets 里每个文件也有 "name" 字段，
        // 全替换掉会把资源文件名改烂（踩过）
        var reTag = new System.Text.RegularExpressions.Regex("\"tag_name\"\\s*:\\s*\"[^\"]*\"");
        body = reTag.Replace(body, "\"tag_name\":\"v" + ver + "\"", 1);

        var reName = new System.Text.RegularExpressions.Regex("\"name\"\\s*:\\s*\"[^\"]*\"");
        body = reName.Replace(body, "\"name\":\"blue-fish " + ver + "\"", 1);

        return body;
    }

    static void Log(string s)
    {
        try
        {
            File.AppendAllText(LOG_PATH, DateTime.Now.ToString("HH:mm:ss") + " " + s + "\r\n", Encoding.UTF8);
        }
        catch { }
    }

    static void Main()
    {
        string body = LoadBody();

        bool created;
        using (var mutex = new System.Threading.Mutex(true, "BigFishUpdateStub_Single", out created))
        {
            if (!created) return;

            TcpListener listener;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, PORT);
                listener.Start();
            }
            catch
            {
                return;
            }

        Log("已启动，回复长度 " + Encoding.UTF8.GetByteCount(body));

        while (true)
        {
            try
            {
                using (var client = listener.AcceptTcpClient())
                using (var stream = client.GetStream())
                {
                    client.ReceiveTimeout = 3000;
                    var buf = new byte[8192];
                    int got = 0;
                    try { got = stream.Read(buf, 0, buf.Length); } catch { }
                    if (got > 0) Log("收到请求 " + got + " 字节");

                    var resp = new StringBuilder();
                    resp.Append("HTTP/1.1 200 OK\r\n");
                    resp.Append("Content-Type: application/json; charset=utf-8\r\n");
                    resp.Append("Content-Length: ").Append(Encoding.UTF8.GetByteCount(body)).Append("\r\n");
                    resp.Append("Connection: close\r\n\r\n");
                    resp.Append(body);

                    var bytes = Encoding.UTF8.GetBytes(resp.ToString());
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush();
                }
            }
            catch
            {
                Thread.Sleep(200);
            }
            }
        }
    }
}
