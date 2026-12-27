@echo off
setlocal
cd /d "%~dp0"

rem StillDeep Camping: builds a program and runs it against the hosted demo
rem (grpc-camping.stilldeeppos.com, demo\demo-identity.enc). The .NET SDK of global.json is enough.
rem
rem   run.cmd            asks which program; the front desk after 10 seconds
rem   run.cmd NAME       front-desk, store, nightclub, staff, website or all
set "PROGRAM=%~1"
if not "%PROGRAM%"=="" goto :chosen
echo StillDeep Camping
echo   1  Front desk
echo   2  Camp store
echo   3  Nightclub
echo   4  Staff app
echo   5  Booking website
echo   6  All of them
choice /C 123456 /N /T 10 /D 1 /M "Program to start (the front desk in 10 seconds): "
set "PICK=%ERRORLEVEL%"
if "%PICK%"=="0" exit /b 1
set "PROGRAM=front-desk"
if "%PICK%"=="2" set "PROGRAM=store"
if "%PICK%"=="3" set "PROGRAM=nightclub"
if "%PICK%"=="4" set "PROGRAM=staff"
if "%PICK%"=="5" set "PROGRAM=website"
if "%PICK%"=="6" set "PROGRAM=all"

:chosen
if /I "%PROGRAM%"=="front-desk" (call :desktop FrontDesk & goto :end)
if /I "%PROGRAM%"=="store" (call :desktop Store & goto :end)
if /I "%PROGRAM%"=="nightclub" (call :desktop Nightclub & goto :end)
if /I "%PROGRAM%"=="staff" (call :desktop Staff & goto :end)
if /I "%PROGRAM%"=="website" (call :website & goto :end)
if /I "%PROGRAM%"=="all" (call :all & goto :end)
echo Unknown program: %PROGRAM% (front-desk, store, nightclub, staff, website, all)
exit /b 2

:end
if not errorlevel 1 exit /b 0
echo.
echo BUILD FAILED - not started.
pause
exit /b 1

:all
for %%P in (FrontDesk Store Nightclub Staff) do (
    call :desktop %%P
    if errorlevel 1 exit /b 1
)
call :website
exit /b %ERRORLEVEL%

:desktop
echo ====== Building %1 ======
dotnet build "Camping\%1\StillDeep.Examples.Camping.%1.csproj" -c Debug -v q --nologo
if errorlevel 1 exit /b 1
set "BIN=%~dp0Camping\%1\bin\Debug\net11.0-windows"
start "%1" /D "%BIN%" "%BIN%\StillDeep.Examples.Camping.%1.exe"
exit /b 0

:website
echo ====== Building the website ======
dotnet build Camping\Website\StillDeep.Examples.Camping.Website.csproj -c Debug -v q --nologo
if errorlevel 1 exit /b 1
start "Booking website" cmd /k dotnet run --project Camping\Website -c Debug --no-build
echo Booking website: http://localhost:5280 ^(a minute to connect at most^)
timeout /t 5 /nobreak >nul
start "" http://localhost:5280
exit /b 0
