@echo off
cd /d "%~dp0"
py -3 Assets\StreamingAssets\server.py --host 0.0.0.0
pause
