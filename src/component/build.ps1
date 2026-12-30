# Builds LiveSplit.OoT26.dll with the C# compiler that comes with Windows.
# Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only
param(
    [string]$LiveSplit = $env:LIVESPLIT_DIR,               # folder with LiveSplit.exe
    [string]$Out = (Join-Path $env:TEMP 'oot26-component'),  # folder for the DLL
    [string]$Helper = (Join-Path $PSScriptRoot '..\capture-helper\OoT26Capture.cs')   # capture card reading, built in
)
$ErrorActionPreference = 'Stop'
if (-not $LiveSplit) { throw 'LiveSplit folder unknown: use -LiveSplit <folder> or set the environment variable LIVESPLIT_DIR' }
if (-not (Test-Path (Join-Path $LiveSplit 'LiveSplit.Core.dll'))) { throw 'LiveSplit.Core.dll not found in the LiveSplit folder' }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force $Out | Out-Null
$dll = Join-Path (Resolve-Path $Out).Path 'LiveSplit.OoT26.dll'
$sources = @(Get-ChildItem $PSScriptRoot -Filter *.cs | ForEach-Object { $_.FullName }) + (Resolve-Path $Helper).Path
& $csc /nologo /target:library /platform:anycpu /define:OOT26_COMPONENT /optimize+ /unsafe /warn:4 /warnaserror+ `
    "/reference:$LiveSplit\LiveSplit.Core.dll" "/reference:$LiveSplit\UpdateManager.dll" `
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Xml.dll /reference:System.IO.Compression.dll /reference:System.Web.Extensions.dll `
    "/resource:$PSScriptRoot\art\menu.jpg,menu.jpg" "/resource:$PSScriptRoot\art\menu-alpha.png,menu-alpha.png" `
    "/resource:$PSScriptRoot\art\page.jpg,page.jpg" "/resource:$PSScriptRoot\art\wood.jpg,wood.jpg" `
    "/out:$dll" $sources
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
"Built $dll"
