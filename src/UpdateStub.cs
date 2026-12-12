// update-stub.exe —— 在本地假装一个"更新检查服务器"
//
// 桌宠点"检查更新"会去请求一个 GitHub 地址，我们把地址改成
// http://127.0.0.1:8099/xxx（本机），这个程序就在那儿应答。
//
// 回复是一份 GitHub releases 格式的 JSON，tag_name 取本体当前的版本号，
// 于是程序判断"已是最新"，界面显示「当前已是最新版本」。
// 不联网、不弹错。
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class UpdateStub
{
    const int PORT = 8099;
    static readonly string LOG_PATH = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "update-stub.log");

    static string Ver()
    {
        try
        {
            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime", "BigBlueFish.exe");
            if (!File.Exists(exe)) return "1.1.5";
            var vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
            string v = vi.FileVersion;
            if (string.IsNullOrEmpty(v)) return "1.1.5";
            var p = v.Split('.');
            return p.Length >= 3 ? p[0] + "." + p[1] + "." + p[2] : v;
        }
        catch { return "1.1.5"; }
    }

    static string Body()
    {
        string v = Ver();
        var sb = new StringBuilder();
        sb.Append("{");
        sb.Append("\"url\":\"http://127.0.0.1/\",");
        sb.Append("\"assets_url\":\"http://127.0.0.1/\",");
        sb.Append("\"upload_url\":\"http://127.0.0.1/\",");
        sb.Append("\"html_url\":\"\",");
        sb.Append("\"id\":1,\"node_id\":\"x\",");
        sb.Append("\"tag_name\":\"v").Append(v).Append("\",");
        sb.Append("\"target_commitish\":\"main\",");
        sb.Append("\"name\":\"blue-fish ").Append(v).Append("\",");
        sb.Append("\"draft\":false,\"prerelease\":false,");
        sb.Append("\"created_at\":\"2026-01-01T00:00:00Z\",");
        sb.Append("\"published_at\":\"2026-01-01T00:00:00Z\",");
        sb.Append("\"tarball_url\":\"\",\"zipball_url\":\"\",");
        sb.Append("\"author\":{\"login\":\"x\",\"id\":1,\"type\":\"User\"},");
        sb.Append("\"body\":\"\",");
        sb.Append("\"assets\":[]");
        sb.Append("}");
        return sb.ToString();
    }

    static void Log(string s)
    {
        try { File.AppendAllText(LOG_PATH, DateTime.Now.ToString("HH:mm:ss") + " " + s + "\r\n", Encoding.UTF8); } catch { }
    }

    static void Main()
    {
        bool created;
        using (var mutex = new System.Threading.Mutex(true, "BigFishUpdateStub_Single", out created))
        {
            if (!created) return;

            string body = Body();
            TcpListener listener;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, PORT);
                listener.Start();
            }
            catch { return; }

            Log("已启动，版本 " + Ver());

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

                        string resp =
                            "HTTP/1.1 200 OK\r\n" +
                            "Content-Type: application/json; charset=utf-8\r\n" +
                            "Content-Length: " + Encoding.UTF8.GetByteCount(body) + "\r\n" +
                            "Connection: close\r\n\r\n" + body;

                        var bytes = Encoding.UTF8.GetBytes(resp);
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush();
                    }
                }
                catch { Thread.Sleep(200); }
            }
        }
    }
}
