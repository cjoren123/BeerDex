@echo off
rem Haalt de sfeerfoto's uit het Figma-ontwerp (stijl B) naar flutter\assets\photos.
rem De Figma-links werken tot 27 december 2026.
cd /d "%~dp0flutter\assets\photos"
set A=https://www.figma.com/api/mcp/asset
if not exist cafe.png   curl.exe -sfL -o cafe.png   %A%/783d4c67-d1a1-4b06-a8ab-9d58bb20ff3c.png
if not exist blond.png  curl.exe -sfL -o blond.png  %A%/7b6e6793-78d2-46a4-b965-c53d12d8d54e.png
if not exist caps.png   curl.exe -sfL -o caps.png   %A%/4f2c96c9-b38d-45b6-865c-27a233aa72c3.png
if not exist donker.png curl.exe -sfL -o donker.png %A%/4d97bc06-85a7-48a5-8fa8-ca8c643a7957.png
if not exist glazen.png curl.exe -sfL -o glazen.png %A%/d1fa9efe-c36f-462d-8ae9-7dd65828e072.png
if not exist hand.png   curl.exe -sfL -o hand.png   %A%/6d981209-4166-48f6-bb40-90df5809bbba.png
dir /b *.png
