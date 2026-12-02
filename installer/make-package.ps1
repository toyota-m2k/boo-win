<#
.SYNOPSIS
  boo-win (ButlerDeck) の MSIX パッケージを作成する。バージョンは操作しない。

.DESCRIPTION
  - 出力: installer\out\msix\

.EXAMPLE
  .\installer\make-package.ps1
  .\installer\make-package.ps1 -Arch arm64
#>
param(
	[ValidateSet('x64', 'x86', 'arm64')]
	[string]$Arch = 'x64',
	[string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$root     = Split-Path -Parent $PSScriptRoot
$project  = Join-Path $root 'boo-win\boo-win.csproj'
$msixDir  = Join-Path $PSScriptRoot 'out\msix\'
$zipDir   = Join-Path $PSScriptRoot 'out\'
$platform = if ($Arch -eq 'arm64') { 'ARM64' } else { $Arch }

Write-Host "MSIX package build... (Arch: $Arch)" -ForegroundColor Cyan
dotnet build $project `
	-c $Configuration `
	-p:Platform=$platform `
	-p:GenerateAppxPackageOnBuild=true `
	-p:UapAppxPackageBuildMode=SideloadOnly `
	-p:AppxBundle=Never `
	-p:AppxPackageDir=$msixDir
if ($LASTEXITCODE -ne 0) { throw 'MSIX パッケージのビルドに失敗しました。' }

# --- ZIP 作成 (boo-win_<Version>_<Arch>_Test -> boo-win_<Version>_<Arch>.zip) ---
$testDir = Get-ChildItem $msixDir -Directory -Filter "*_$($Arch)*_Test" |
	Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $testDir) { throw "出力フォルダ (*_$($Arch)*_Test) が $msixDir に見つかりません。" }
$zip = Join-Path $zipDir (($testDir.Name -replace '_Test$', '') + '.zip')
if (Test-Path $zip) { Remove-Item $zip -Force }
Write-Host "ZIP 作成: $zip" -ForegroundColor Cyan
Compress-Archive -Path $testDir.FullName -DestinationPath $zip

Write-Host "完了: $zip" -ForegroundColor Green
