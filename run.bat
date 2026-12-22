@echo off
chcp 65001 >nul
title HCMUE - He thong Danh gia Diem Ren Luyen
cd /d "%~dp0"

echo ============================================================
echo   CONG DANH GIA KET QUA REN LUYEN SINH VIEN - HCMUE
echo ============================================================

where dotnet >nul 2>nul
if %errorlevel% neq 0 (
  echo [LOI] May chua cai dat .NET SDK!
  echo Vui long xem huong dan trong file REQUIREMENTS.md de cai .NET 11 SDK.
  pause
  exit /b 1
)

echo Dang khoi dong may chu tai http://localhost:5099 ...
echo (Nhan Ctrl+C trong cua so nay de tat server)
echo.

start "" /b powershell -NoProfile -Command "for ($i=0; $i -lt 60; $i++) { try { $c = New-Object System.Net.Sockets.TcpClient('127.0.0.1', 5099); $c.Close(); Start-Process 'http://localhost:5099'; break } catch { Start-Sleep -Milliseconds 500 } }"
dotnet run --urls http://localhost:5099
pause
