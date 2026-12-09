@echo off
rem Build the shell binaries with the .NET Framework compiler that ships with Windows.
rem Run this from the repo root. ASCII only.

setlocal
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [!] csc.exe not found
  exit /b 1
)

echo [1/7] launcher.exe
"%CSC%" /nologo /target:winexe /out:launcher.exe src\Launcher.cs
if errorlevel 1 exit /b 1

echo [2/7] tray-keeper.exe
"%CSC%" /nologo /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:tray-keeper.exe src\TrayKeeper.cs
if errorlevel 1 exit /b 1

echo [3/7] installer.exe
"%CSC%" /nologo /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll /out:installer.exe src\Installer.cs
if errorlevel 1 exit /b 1

echo [4/7] pet-bubble.exe
"%CSC%" /nologo /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:pet-bubble.exe src\PetBubble.cs
if errorlevel 1 exit /b 1

echo [5/7] fs-watch.exe
"%CSC%" /nologo /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:fs-watch.exe src\FullScreenWatch.cs
if errorlevel 1 exit /b 1

echo [6/7] update-stub.exe
"%CSC%" /nologo /target:winexe /out:update-stub.exe src\UpdateStub.cs
if errorlevel 1 exit /b 1

echo [7/7] uninstall.exe
"%CSC%" /nologo /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:uninstall.exe src\Uninstall.cs
if errorlevel 1 exit /b 1

echo.
echo Done. Binaries are in this folder.
