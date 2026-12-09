// 让桌宠"正常关闭"的小工具（不是强杀）
// 用法：node pet-quit.mjs [超时秒数]
// 原理：给它的主窗口发 WM_CLOSE，让它自己走完退出流程（会顺手把托盘图标收拾干净）
import { execFileSync } from 'node:child_process'
import fs from 'node:fs'

const TIMEOUT = Number(process.argv[2] || 6)

function alive() {
  try {
    const out = execFileSync('tasklist', ['/FI', 'IMAGENAME eq BigBlueFish.exe', '/NH'], { encoding: 'utf8' })
    return /BigBlueFish\.exe/i.test(out)
  } catch {
    return false
  }
}

if (!alive()) {
  console.log('本来就没跑')
  process.exit(0)
}

// 用 PowerShell 里的 user32 调用发 WM_CLOSE（不加 -Force，真正"请它关"）
const ps = `
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
public class Q {
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(E cb, IntPtr l);
  public delegate bool E(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Rt,B; }
  public static int CloseAll(){
    var ps = Process.GetProcessesByName("BigBlueFish");
    if (ps.Length == 0) return 0;
    uint pid = (uint)ps[0].Id;
    int n = 0;
    EnumWindows((h,l)=>{
      uint p; GetWindowThreadProcessId(h, out p);
      if (p != pid) return true;
      if (!IsWindowVisible(h)) return true;
      R r; GetWindowRect(h, out r);
      int w = r.Rt-r.L, hh = r.B-r.T;
      if (w < 200 || hh < 100) return true;
      PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
      n++;
      return true;
    }, IntPtr.Zero);
    return n;
  }
}
'@
[Q]::CloseAll()
`

let sent = 0
try {
  const out = execFileSync('powershell', ['-NoProfile', '-NonInteractive', '-Command', ps], { encoding: 'utf8' })
  sent = parseInt(out.trim(), 10) || 0
} catch (e) {
  console.log('发关闭消息失败: ' + e.message)
}

console.log('已请它关闭（发了 ' + sent + ' 个窗口的关闭消息）')

const t0 = Date.now()
while ((Date.now() - t0) / 1000 < TIMEOUT) {
  if (!alive()) {
    console.log('它自己退出了 ✓')
    process.exit(0)
  }
  const until = Date.now() + 300
  while (Date.now() < until) {}
}

console.log('它没退，交给启动器强杀')
process.exit(2)
