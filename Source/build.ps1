param([string]$OutExe)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw "找不到 .NET Framework 4.x 编译器：$csc" }

$iconExe = Join-Path $PSScriptRoot 'make-icon.tmp.exe'
$ico = Join-Path $PSScriptRoot 'app.ico'
& $csc /nologo /codepage:65001 /target:exe /out:$iconExe /r:System.Drawing.dll (Join-Path $PSScriptRoot 'MakeIcon.cs')
if ($LASTEXITCODE -ne 0) { throw '图标生成器编译失败' }
$iconSource = Join-Path $PSScriptRoot 'app-icon.jpg'
if (-not (Test-Path -LiteralPath $iconSource)) { throw "找不到图标源图：$iconSource" }
$logoSource = Join-Path $PSScriptRoot 'window-logo.jpg'
if (-not (Test-Path -LiteralPath $logoSource)) { throw "找不到窗口 Logo 源图：$logoSource" }
$bgSource = Join-Path $PSScriptRoot 'background.jpg'
if (-not (Test-Path -LiteralPath $bgSource)) { throw "找不到背景图源图：$bgSource" }
& $iconExe $iconSource $ico
if ($LASTEXITCODE -ne 0) { throw '图标生成失败' }
Remove-Item -LiteralPath $iconExe -Force -ErrorAction SilentlyContinue

$sources = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | Where-Object { $_.Name -ne 'MakeIcon.cs' } | Sort-Object Name | ForEach-Object { $_.FullName }
if ([string]::IsNullOrWhiteSpace($OutExe)) { $OutExe = Join-Path $root '梦心启动器.exe' }
$outExe = [System.IO.Path]::GetFullPath($OutExe)
$arguments = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize+', '/debug-',
    "/win32icon:$ico",
    "/win32manifest:$(Join-Path $PSScriptRoot 'app.manifest')",
    "/resource:$logoSource,MengxinLauncher.window-logo.jpg",
    "/resource:$bgSource,MengxinLauncher.background.jpg",
    "/out:$outExe",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
) + $sources
& $csc @arguments
if ($LASTEXITCODE -ne 0) { throw '梦心启动器编译失败' }
Write-Output "Build OK: $outExe ($((Get-Item -LiteralPath $outExe).Length) bytes)"