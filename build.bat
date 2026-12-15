@echo off
cd /d "%~dp0"
rem resources go in a file: the cmd command line cannot hold every sprite
del resources.rsp 2>nul
for /d %%d in (res\dog\*) do for %%f in (%%d\*.png) do echo /resource:%%f,%%~nxd_%%~nxf>>resources.rsp
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /win32icon:app\DesktopAnimal.ico /out:DesktopAnimal.exe @resources.rsp app\windows\*.cs app\shared\*.cs
del resources.rsp
rem installer: the uninstaller is the same program without the embedded files
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
%CSC% /nologo /target:winexe /win32icon:app\DesktopAnimal.ico /out:Uninstall.exe app\setup\Setup.cs app\shared\*.cs
%CSC% /nologo /target:winexe /win32icon:app\DesktopAnimal.ico /out:DesktopAnimalSetup.exe /resource:DesktopAnimal.exe,app.exe /resource:Uninstall.exe,uninstall.exe app\setup\Setup.cs app\shared\*.cs
del Uninstall.exe
pause
