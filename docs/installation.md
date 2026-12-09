# 怎么编译、怎么装

## 一、准备本体

从原项目发布页取 Windows 版，装到比如 `D:\Pet\runtime`。
装完目录里应该有：

```
D:\Pet\runtime\
  BigBlueFish.exe
  BigBlueFish.dll
  BigBlueFish.ico
  assets\fish\            ← 106 个 .webm
  data\                   ← 运行时生成的设置和记录
```

## 二、编译

Windows 自带 `csc.exe`（.NET Framework 4.x），不用装编译器。

```
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe

%CSC% /target:winexe /out:launcher.exe src\Launcher.cs

%CSC% /target:winexe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /out:tray-keeper.exe src\TrayKeeper.cs

%CSC% /target:winexe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  /r:Microsoft.CSharp.dll ^
  /out:installer.exe src\Installer.cs

%CSC% /target:winexe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /out:pet-bubble.exe src\PetBubble.cs

%CSC% /target:winexe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /out:fs-watch.exe src\FullScreenWatch.cs
```

## 三、放好文件

```
D:\Pet\
  launcher.exe
  tray-keeper.exe
  pet-bubble.exe
  fs-watch.exe
  assets\greets\
    tails.txt          上线尾巴（每条 11 字，必须"好"开头）
    byes.txt           下线整句（每条 12 字）
    click-left.txt     左键说的话
    click-right.txt    右键说的话
  runtime\             本体
```

`tails.txt` 是"主人 + 时段词 + 尾巴"拼起来的，所以尾巴必须以"好"开头。
每条补齐到 11 个字（DLL 槽位是 22 字节），短了补空格。

## 四、打包（可选）

```
# 把要打包的东西先塞进 payload\
copy /b installer.exe + marker.bin + payload.zip 安装包.exe
```

`marker.bin` 里只有一行 ASCII：`BFPAYLOAD1`
安装程序会从自己的尾部找这个标记，把后面当 zip 解开。

## 五、开机启动（可选）

托盘图标 `tray-keeper.exe`、全屏监视 `fs-watch.exe`
各建一个快捷方式放进 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`。

桌宠本体**不建议**自启 —— 想让她开机就来，用托盘图标双击即可。

## 六、脚本

`scripts\` 里的几个脚本需要 Node.js：

```
node scripts\rotate-pet.mjs 6      # 换会话（参数是秒数，可不填）
node scripts\pet-quit.mjs 8        # 让她正常退出
node scripts\ensure-pet.mjs        # 不在就拉起来
node scripts\make-ico.mjs 源.png 输出.ico
node scripts\fix-slots.mjs         # 换了版本后重新找 dll 偏移
```

注意：`rotate-pet.mjs` 里的路径是按 `__dirname` 算的，
放到别的目录要跟着改，或者用绝对路径。
