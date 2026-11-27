@echo off
setlocal
net session >nul 2>&1
if %errorlevel% neq 0 (
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)
echo Encerrando PredatorForge em execucao...
taskkill /F /IM PredatorForge.exe >nul 2>&1
timeout /t 1 /nobreak >nul
set "PUB=%~dp0bin\Release\publish-ready"
set "INST=%LOCALAPPDATA%\Programs\PredatorForge"
if not exist "%PUB%\PredatorForge.exe" (
    echo ERRO: Build nao encontrado em %PUB%
    pause
    exit /b 1
)
echo Instalando PredatorForge v2.0.0 em %INST%...
if exist "%INST%" rmdir /S /Q "%INST%"
xcopy /E /I /Y /Q "%PUB%" "%INST%" >nul
powershell -NoProfile -Command "$ws=New-Object -ComObject WScript.Shell;$sc=$ws.CreateShortcut('%APPDATA%\Microsoft\Windows\Start Menu\Programs\PredatorForge.lnk');$sc.TargetPath='%INST%\PredatorForge.exe';$sc.WorkingDirectory='%INST%';$sc.IconLocation='%INST%\PredatorForge.exe,0';$sc.Save()"
echo Abrindo PredatorForge v2.0.0...
start "" /D "%INST%" "%INST%\PredatorForge.exe"
exit /b 0
