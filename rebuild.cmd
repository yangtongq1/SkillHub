@echo off
title SkillHub Rebuild
echo ============================================================
echo  Rebuild backend - full log to build.log
echo ============================================================
cd /d "%~dp0"
set "MSBUILD=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
echo [%time%] Step 1/2: NuGet restore...
"%MSBUILD%" "%~dp0SkillHub.sln" -t:Restore -v:m -nologo -flp:logfile=restore.log;verbosity=detailed
echo [%time%] restore exit code: %errorlevel%
echo.
echo [%time%] Step 2/2: Rebuild (force full)...
"%MSBUILD%" "%~dp0SkillHub.sln" -t:Rebuild -p:Configuration=Debug -v:m -nologo -flp:logfile=build.log;verbosity=detailed
echo [%time%] build exit code: %errorlevel%
echo.
echo ============================================================
echo  DONE. Exit codes shown above each step.
echo  Full logs: restore.log / build.log (in SkillHub folder)
echo  Check EXE timestamp:
for %%F in ("%~dp0SkillHub.Api\bin\SkillHub.Api.exe") do echo    %%~tF  %%~fF
echo ============================================================
pause
