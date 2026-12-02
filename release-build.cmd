@echo off
title SkillHub Release Build
rem ============================================================
rem  Release build script:
rem    1) NuGet restore
rem    2) Backend Release full rebuild (output bin\Release)
rem    3) Frontend npm install (if missing) + vite build (output dist)
rem  NOTE: keep this file ASCII-only. cmd.exe parses it with the
rem        ANSI codepage; non-ASCII comments break line parsing.
rem  Artifacts: SkillHub.Api\bin\Release\*.exe/.dll + SkillHub.Web\dist
rem ============================================================
setlocal
cd /d "%~dp0"
set "MSBUILD=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if not exist "%MSBUILD%" (
  echo [ERROR] MSBuild not found. Install VS 2022 Build Tools.
  exit /b 1
)

echo [1/3] NuGet restore...
"%MSBUILD%" "%~dp0SkillHub.sln" -t:Restore -v:m -nologo
if errorlevel 1 goto :fail

echo [2/3] Backend Release build...
rem OutDir redirect: bin\ may be locked by a running instance; always emit to a clean dir
set "OUTDIR=%~dp0build\release\"
"%MSBUILD%" "%~dp0SkillHub.sln" -t:Rebuild -p:Configuration=Release -p:OutputPath="%OUTDIR%" -v:m -nologo
if errorlevel 1 goto :fail

echo [3/3] Frontend build...
rem ---- node/npm probe: system PATH first, fallback to bundled node ----
set "NODE_DIR="
where npm >nul 2>nul
if %errorlevel%==0 goto :npm_ok
for /d %%D in ("%USERPROFILE%\.workbuddy\binaries\node\versions\*") do (
  if exist "%%D\npm.cmd" set "NODE_DIR=%%D"
)
if not defined NODE_DIR (
  echo [ERROR] npm not found. Install Node.js LTS.
  exit /b 1
)
set "PATH=%NODE_DIR%;%PATH%"
echo [INFO] Using bundled node: %NODE_DIR%

:npm_ok
cd /d "%~dp0SkillHub.Web"
if not exist node_modules (
  echo Installing npm packages...
  call npm install
  if errorlevel 1 goto :fail
)
call npm run build
if errorlevel 1 goto :fail

echo.
echo ============================================================
echo  RELEASE BUILD DONE
echo  Backend : %~dp0SkillHub.Api\bin\Release\
echo  Frontend: %~dp0SkillHub.Web\dist\
echo ============================================================
exit /b 0

:fail
echo.
echo [FAILED] Release build failed. Check errors above.
exit /b 1
