@echo off
chcp 65001 >nul
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo [오류] .NET Framework C# 컴파일러를 찾을 수 없습니다: %CSC%
    pause
    exit /b 1
)

echo MonitorSwitch.exe 빌드 중...
"%CSC%" /nologo /utf8output /target:winexe /out:"MonitorSwitch.exe" ^
    /reference:System.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    MonitorSwitch.cs

if %ERRORLEVEL% equ 0 (
    echo 빌드 완료: MonitorSwitch.exe
) else (
    echo 빌드 실패 (오류 코드: %ERRORLEVEL%)
    pause
    exit /b %ERRORLEVEL%
)
