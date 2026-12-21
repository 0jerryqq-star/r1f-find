@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion
cd /d "%~dp0"
set "PROJ=%~dp0"
set "PROJ=%PROJ:~0,-1%"
set "UNITY="
for /d %%v in ("C:\Program Files\Unity\Hub\Editor\*") do if exist "%%v\Editor\Unity.exe" set "UNITY=%%v\Editor\Unity.exe"
if not defined UNITY (
  for /d %%v in ("D:\Unity\*" "C:\Unity\*" "D:\Program Files\Unity\Hub\Editor\*") do if exist "%%v\Editor\Unity.exe" set "UNITY=%%v\Editor\Unity.exe"
)
if not defined UNITY (
  echo 找不到 Unity.exe > "%PROJ%\build_status.txt"
  echo 找不到 Unity，請用 Unity Hub 確認安裝位置
  if not "%1"=="auto" pause
  exit /b 1
)
echo 使用 !UNITY!
echo 輸出網頁版中，第一次大概 5~15 分鐘，請不要關掉這個視窗...
echo BUILDING > "%PROJ%\build_status.txt"
"!UNITY!" -batchmode -quit -projectPath "%PROJ%" -buildTarget WebGL -executeMethod FindBuilder.BuildFromCommandLine -logFile "%PROJ%\build.log"
set RC=%ERRORLEVEL%
if exist "%PROJ%\web\index.html" if "%RC%"=="0" (
  echo DONE >> "%PROJ%\build_status.txt"
  echo 完成！網頁版在 web 資料夾
  if not "%1"=="auto" timeout /t 5 >nul
  exit /b 0
)
echo FAIL %RC% >> "%PROJ%\build_status.txt"
echo 輸出失敗，錯誤記錄在 build.log
if not "%1"=="auto" pause
exit /b 1
