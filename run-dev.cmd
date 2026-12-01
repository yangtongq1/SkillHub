@echo off
setlocal
title SkillHub Dev Launcher

set "MSBUILD=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if not exist "%MSBUILD%" (
  echo [ERROR] MSBuild not found. Check VS 2022 install.
  pause
  exit /b 1
)

rem ---- 清理旧实例（避免端口占用/多实例混乱）----
for /f "tokens=5" %%P in ('netstat -ano ^| findstr /C:":5173 " ^| findstr /C:"LISTENING"') do taskkill /F /PID %%P >nul 2>nul
for /f "tokens=5" %%P in ('netstat -ano ^| findstr /C:":8090 " ^| findstr /C:"LISTENING"') do taskkill /F /PID %%P >nul 2>nul

echo [1/4] NuGet restore...
"%MSBUILD%" "%~dp0SkillHub.sln" -t:Restore -v:m -nologo
if errorlevel 1 goto :fail

echo [2/4] Build backend...
rem -t:Rebuild 强制全量重编（旧式 csproj 增量判定偶发漏检，曾导致改了代码没编进去）
"%MSBUILD%" "%~dp0SkillHub.sln" -t:Rebuild -p:Configuration=Debug -v:m -nologo
if errorlevel 1 goto :fail

echo [3/4] Starting backend (OWIN self-host, port 8090)...
rem cmd /k：EXE 退出后窗口保留，显示完整日志（防闪退丢信息）
start "SkillHub-Api" cmd /k ""%~dp0SkillHub.Api\bin\SkillHub.Api.exe" & echo. & echo ===== BACKEND EXITED. See log above. ===== & pause"

rem ---- 等后端就绪（最多 30 秒），失败则显示日志 ----
set /a WAITED=0
:wait_backend
timeout /t 2 /nobreak >nul
set /a WAITED=WAITED+2
netstat -ano | findstr /C:":8090 " | findstr /C:"LISTENING" >nul
if not errorlevel 1 goto :backend_ok
if %WAITED% GEQ 30 goto :backend_fail
goto :wait_backend

:backend_ok
echo [OK] Backend is listening on 8090.
goto :frontend

:backend_fail
echo [ERROR] Backend did NOT start within 30s. Startup log:
echo ============================================================
type "%~dp0SkillHub.Api\bin\skillhub.log" 2>nul
echo ============================================================
echo See the SkillHub-Api window for details.
pause
goto :frontend

:frontend

echo [4/4] Starting frontend dev server...

rem ---- node/npm 探测：系统 PATH 优先，回退 WorkBuddy 内置 node ----
where npm >nul 2>nul
if %errorlevel%==0 goto :npm_ok

for /d %%D in ("%USERPROFILE%\.workbuddy\binaries\node\versions\*") do (
  if exist "%%D\npm.cmd" set "NODE_DIR=%%D"
)
if not defined NODE_DIR (
  echo [ERROR] npm not found.
  echo   Option A: install Node.js LTS from https://nodejs.org
  echo   Option B: keep using this chat session to run the frontend ^(npm works here^)
  echo Backend is still running at http://localhost:8090
  echo.
  pause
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
call npm run dev
echo.
echo Frontend exited. Press any key to close...
pause >nul
goto :eof

:fail
echo.
echo [FAILED] See errors above.
pause
