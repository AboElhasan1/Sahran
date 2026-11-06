$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

dotnet publish -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o dist

Copy-Item "dist\NeverSleep.exe" "..\NeverSleep.exe" -Force
Write-Host ""
Write-Host "Done: $((Resolve-Path '..\NeverSleep.exe').Path)" -ForegroundColor Green
