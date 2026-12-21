@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo 第一次上傳 r1f-find 到 GitHub ...
echo （請先在 GitHub 建一個空的 repo，名字叫 r1f-find）
git init
git add .
git commit -m "第一版 鋁模找料王"
git branch -M main
git remote remove origin 2>nul
git remote add origin https://github.com/0jerryqq-star/r1f-find.git
git push -u origin main
echo.
echo 完成！如果上面沒有紅字錯誤，就可以去 Vercel 匯入 r1f-find 了。
pause
