# Tests, publishes a self-contained build and packs the installer into dist\.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$dotnet = "$env:ProgramFiles\dotnet\dotnet.exe"
$makensis = "${env:ProgramFiles(x86)}\NSIS\makensis.exe"

& $dotnet test KeyGlide.slnx -c Release
if ($LASTEXITCODE) { throw 'Tests failed.' }

if (Test-Path publish) { Remove-Item publish -Recurse -Force }
& $dotnet publish src\KeyGlide.App -c Release -r win-x64 --self-contained -p:DebugType=none -o publish
if ($LASTEXITCODE) { throw 'Publish failed.' }

New-Item -ItemType Directory -Force dist | Out-Null
& $makensis /V2 installer\KeyGlide.nsi
if ($LASTEXITCODE) { throw 'Installer failed.' }
Get-Item dist\*.exe | Select-Object Name, Length
