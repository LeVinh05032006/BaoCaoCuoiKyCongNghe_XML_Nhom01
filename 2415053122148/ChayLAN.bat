@echo off
chcp 65001 >nul
title Song Xanh Ferry - chay trong mang LAN
rem === Chay website cho cac may khac trong mang LAN dung chung ===
rem Doi cong tai day neu can:
set PORT=5084

echo.
echo [1/2] Mo cong %PORT% tren Windows Firewall (can chay bang quyen Administrator, neu khong bo qua buoc nay)
netsh advfirewall firewall show rule name="SongXanhFerry LAN" >nul 2>&1
if errorlevel 1 (
  netsh advfirewall firewall add rule name="SongXanhFerry LAN" dir=in action=allow protocol=TCP localport=%PORT% profile=private,domain >nul 2>&1
  if errorlevel 1 (echo      Chua mo duoc cong. Hay chuot phai file nay - Run as administrator, hoac bam Allow khi Windows hoi.) else (echo      Da mo cong %PORT%.)
) else (echo      Cong %PORT% da duoc mo tu truoc.)

echo.
echo [2/2] Khoi dong website. Dia chi cho may khac se hien ben duoi.
set ASPNETCORE_ENVIRONMENT=Development
cd /d "%~dp0SongXanhFerry"
dotnet run --no-launch-profile --urls "http://0.0.0.0:%PORT%"
pause
