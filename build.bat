@echo off
cd /d "%~dp0"
rem resources go in a file: the cmd command line cannot hold every sprite
del resources.rsp 2>nul
for %%f in (res\*.png) do echo /resource:%%f,%%~nxf>>resources.rsp
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:DesktopAnimal.exe @resources.rsp *.cs
del resources.rsp
pause
