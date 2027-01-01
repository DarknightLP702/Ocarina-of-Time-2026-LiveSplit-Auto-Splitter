# Builds oot26_capture.dll (next to the .asl) with the C# compiler that comes with Windows.
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
& $csc /nologo /target:library /optimize+ /unsafe /warn:4 /reference:System.Drawing.dll `
    "/out:$root\oot26_capture.dll" (Join-Path $PSScriptRoot 'OoT26Capture.cs') (Join-Path $PSScriptRoot '..\component\Shrink.cs')
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
"Built $root\oot26_capture.dll"
