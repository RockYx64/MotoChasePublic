@echo off
rem Builds dist\MotoChase.exe.   Usage:  build          build only
rem                                      build run      build and start the game
rem                                      build package  also create dist\MotoChase.zip
setlocal
set "ROOT=%~dp0"
set "DOTNET=dotnet"

rem Prefer the portable SDK that sits next to the repo.
if not exist "%ROOT%..\dotnet-sdk\dotnet.exe" goto build
set "DOTNET=%ROOT%..\dotnet-sdk\dotnet.exe"
set "DOTNET_ROOT=%ROOT%..\dotnet-sdk"
set "NUGET_PACKAGES=%ROOT%..\dotnet-packages"
set "DOTNET_CLI_HOME=%ROOT%..\dotnet-packages\.cli-home"
set "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0"
set "DOTNET_GENERATE_ASPNET_CERTIFICATE=false"

:build
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_NOLOGO=1"
"%DOTNET%" publish "%ROOT%src\MotoChase\MotoChase.csproj" -c Release -o "%ROOT%dist" -v minimal
if errorlevel 1 goto failed
if not exist "%ROOT%dist\MotoChase.exe" goto removed
echo.
echo Done: %ROOT%dist\MotoChase.exe
if /i "%~1"=="package" goto package
if /i "%~1"=="run" start "" "%ROOT%dist\MotoChase.exe"
exit /b 0

:package
rem The ZIP contains the game as a normal folder: nothing is packed into the .exe or unpacked at startup,
rem and the .NET files keep their original Microsoft signatures. Antivirus programs like that best.
set "BUNDLE=%ROOT%dist\MotoChase"
if exist "%BUNDLE%" rmdir /s /q "%BUNDLE%"
"%DOTNET%" publish "%ROOT%src\MotoChase\MotoChase.csproj" -c Release -o "%BUNDLE%" -v minimal -p:PublishSingleFile=false -p:IncludeNativeLibrariesForSelfExtract=false
if errorlevel 1 goto failed
if not exist "%BUNDLE%\MotoChase.exe" goto removed
powershell -NoProfile -Command "$ErrorActionPreference = 'Stop'; Compress-Archive -Force -Path $env:BUNDLE -DestinationPath ($env:ROOT + 'dist\MotoChase.zip')"
if errorlevel 1 goto failed
echo Done: %ROOT%dist\MotoChase.zip
exit /b 0

:removed
echo.
echo The finished game has disappeared right after building. Most likely your antivirus removed it, check its log.
exit /b 1

:failed
echo.
echo Build failed. The .NET 10 SDK is needed, see README.md.
exit /b 1
