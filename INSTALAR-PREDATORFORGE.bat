@echo off
setlocal
net session >nul 2>&1
if %errorlevel% neq 0 (
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)
echo === 1. Encerrando versoes antigas ===
taskkill /F /IM PredatorForge.exe >nul 2>&1
taskkill /F /IM FrameForge.exe >nul 2>&1
timeout /t 1 /nobreak >nul

echo === 2. Desinstalando PredatorForge antigo e instalando v2.2.0 ===
set "PUB=D:\Projetos\PredatorForge\bin\Release\publish-ready"
set "INST=%LOCALAPPDATA%\Programs\PredatorForge"
if not exist "%PUB%\PredatorForge.exe" (
    echo ERRO: Build v2.2.0 nao encontrado em %PUB%
    pause
    exit /b 1
)
if exist "%INST%" rmdir /S /Q "%INST%"
xcopy /E /I /Y /Q "%PUB%" "%INST%" >nul
powershell -NoProfile -Command "$ws=New-Object -ComObject WScript.Shell;$sc=$ws.CreateShortcut('%APPDATA%\Microsoft\Windows\Start Menu\Programs\PredatorForge.lnk');$sc.TargetPath='%INST%\PredatorForge.exe';$sc.WorkingDirectory='%INST%';$sc.IconLocation='%INST%\PredatorForge.exe,0';$sc.Save()"

echo === 3. Atualizando atalho do FrameForge v2.6.0 ===
set "FF_ROOT=%LOCALAPPDATA%\FrameForge"
set "FF_EXE=%FF_ROOT%\app-dist\FrameForge.exe"
if exist "%FF_EXE%" (
    powershell -NoProfile -Command "$ws=New-Object -ComObject WScript.Shell;$sc=$ws.CreateShortcut('%APPDATA%\Microsoft\Windows\Start Menu\Programs\FrameForge.lnk');$sc.TargetPath='%FF_EXE%';$sc.WorkingDirectory='%FF_ROOT%';$sc.IconLocation='%FF_EXE%,0';$sc.Save()"
)

echo === 4. Abrindo PredatorForge v2.2.0 ===
start "" /D "%INST%" "%INST%\PredatorForge.exe"
echo Concluido! PredatorForge v2.2.0 e FrameForge v2.6.0 atualizados.
timeout /t 2 /nobreak >nul
exit /b 0
