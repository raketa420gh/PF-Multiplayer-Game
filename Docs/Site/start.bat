@echo off
rem Marrowdeep dev wiki: starts the save server and opens the site.
cd /d "%~dp0"
start "" cmd /c "timeout /t 2 >nul & start http://127.0.0.1:8765/Site/"
py server.py || python server.py
pause
