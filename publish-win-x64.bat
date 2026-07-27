@echo off
dotnet publish "%~dp0src\RotinaC\RotinaC.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%~dp0publish\win-x64"
echo.
echo Publicado em publish\win-x64
