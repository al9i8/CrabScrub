@echo off
rem Uses the C# compiler that ships with Windows (.NET Framework 4.x) - nothing to install.
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set ARGS=/nologo /target:winexe /codepage:65001 /out:"%~dp0CrabScrub.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "%~dp0CrabScrub.cs"
rem First build has no icon yet: compile, let the app draw app.ico from its sprite, then compile again with it.
if not exist "%~dp0app.ico" (
  %CSC% %ARGS% || exit /b 1
  start /wait "" "%~dp0CrabScrub.exe" --makeicon "%~dp0app.ico"
)
%CSC% %ARGS% /win32icon:"%~dp0app.ico"
