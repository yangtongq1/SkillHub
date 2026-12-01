@echo off
title SkillHub Backend (direct run)
echo ============================================================
echo  SkillHub Backend direct launcher - this window NEVER closes
echo  EXE: SkillHub.Api\bin\SkillHub.Api.exe
echo ============================================================
echo.
cd /d "%~dp0"
echo [%time%] Launching backend EXE...
echo.
"SkillHub.Api\bin\SkillHub.Api.exe"
echo.
echo ============================================================
echo  [%time%] BACKEND EXITED with code %errorlevel%
echo  If you see an error above, that is the crash reason.
echo  This window stays open. Take a screenshot and send it.
echo ============================================================
pause
