@echo off
chcp 65001 >nul
rem Compila o suplemento VZ Executivo e instala no Revit 2025 deste computador.
rem Feche o Revit antes de rodar (a DLL fica travada enquanto o Revit está aberto).
cd /d "%~dp0"
echo Compilando...
dotnet build VZExecutivo.csproj -c Release -o "%~dp0bin\Release"
if errorlevel 1 (
  echo.
  echo ERRO na compilacao. Veja as mensagens acima.
  pause
  exit /b 1
)
set DEST=%APPDATA%\Autodesk\Revit\Addins\2025
if not exist "%DEST%\VZExecutivo" mkdir "%DEST%\VZExecutivo"
xcopy /y /e /i /q "%~dp0bin\Release\*" "%DEST%\VZExecutivo\" >nul
if errorlevel 1 (
  echo ERRO ao copiar: o Revit esta aberto? Feche e rode de novo.
  pause
  exit /b 1
)
copy /y "%~dp0VZExecutivo.addin" "%DEST%\" >nul
echo.
echo Instalado em %DEST%. Abra o Revit: aba "VZ Executivo" ^> "Rotinas do executivo".
pause
