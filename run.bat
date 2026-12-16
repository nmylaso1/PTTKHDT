@echo off
chcp 65001 >nul
title HCMUE - He thong Danh gia Diem Ren Luyen
cd /d "%~dp0"

echo ============================================================
echo   CONG DANH GIA KET QUA REN LUYEN SINH VIEN - HCMUE
echo ============================================================
echo Dang khoi dong may chu tai http://localhost:5099 ...
echo (Nhan Ctrl+C trong cua so nay de tat server)
echo.

start "" cmd /c "timeout /t 2 /nobreak >nul & start http://localhost:5099"
dotnet run --urls http://localhost:5099
pause
