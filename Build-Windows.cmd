@echo off
setlocal
cd /d "%~dp0"
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe"
if not "%~1"=="" set "EDITOR=%~1"
if not exist "%EDITOR%" (
 echo Unity Editor not found. Pass the full path to Unity.exe as the first argument.
 pause
 exit /b 1
)
"%EDITOR%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod WindowsBuild.Build -logFile "%CD%\Build-Windows.log"
if errorlevel 1 (echo Build failed. See Build-Windows.log.) else (echo Build ready in Build\Windows.)
pause
