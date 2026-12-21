@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo 1/2 用 Unity 輸出網頁版...
call "%~dp0build.bat" auto
if errorlevel 1 (
  echo Unity 輸出失敗，沒有上傳。錯誤在 build.log
  pause
  exit /b 1
)
echo 2/2 上傳到 GitHub（Vercel 會自動更新）...
git remote set-url origin https://github.com/0jerryqq-star/r1f-find.git
git add .
git commit -m "更新 %date% %time%"
git push
pause
