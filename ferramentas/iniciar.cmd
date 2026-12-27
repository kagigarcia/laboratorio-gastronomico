@echo off
chcp 65001 >nul
cd /d "%~dp0.."
title Rede Solidaria
where dotnet >nul 2>nul || (echo. & echo  Falta instalar o .NET 10 SDK, gratuito: https://dotnet.microsoft.com/download/dotnet/10.0 & echo. & pause & exit /b 1)
if not exist "api\wwwroot\index.html" (
  where npm >nul 2>nul || (echo. & echo  Falta instalar o Node.js, gratuito: https://nodejs.org & echo. & pause & exit /b 1)
  echo  Preparando as telas. So acontece na primeira vez...
  pushd web
  call npm ci --no-fund --no-audit && call npm run build
  popd
)
if not exist "api\wwwroot\index.html" (echo. & echo  Nao foi possivel preparar as telas. Veja a mensagem acima. & pause & exit /b 1)
if "%1"=="link" (powershell -NoProfile -ExecutionPolicy Bypass -File "ferramentas\compartilhar.ps1" -Porta %2 & echo. & pause & exit /b)
echo  Abrindo... O navegador abre sozinho. Deixe esta janela aberta enquanto usa.
start "" /b powershell -NoProfile -WindowStyle Hidden -Command "for($i=0;$i -lt 90;$i++){try{Invoke-WebRequest -UseBasicParsing 'http://localhost:%2/api/site' | Out-Null; Start-Process 'http://localhost:%2'; break}catch{Start-Sleep 1}}"
if "%1"=="demo" (dotnet run --project api --no-launch-profile -- demo) else (dotnet run --project api --no-launch-profile)
pause
