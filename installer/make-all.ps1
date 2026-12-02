<#
.SYNOPSIS
  バージョン更新 → MSIX 作成 → MSI 作成 をまとめて行う。

.DESCRIPTION
  update-version.ps1, make-package.ps1, make-msi.ps1 の順に実行する。
  - -SyncOnly: バージョンを上げず、csproj の <Version> を Package.appxmanifest に合わせるだけにする。

.EXAMPLE
  .\installer\make-all.ps1
  .\installer\make-all.ps1 -SyncOnly
  .\installer\make-all.ps1 -Arch arm64
#>
param(
	[ValidateSet('x64', 'x86', 'arm64')]
	[string]$Arch = 'x64',
	[string]$Configuration = 'Release',
	[switch]$SyncOnly
)

$ErrorActionPreference = 'Stop'

& (Join-Path $PSScriptRoot 'update-version.ps1') -SyncOnly:$SyncOnly
& (Join-Path $PSScriptRoot 'make-package.ps1') -Arch $Arch -Configuration $Configuration
& (Join-Path $PSScriptRoot 'make-msi.ps1') -Arch $Arch -Configuration $Configuration

Write-Host '完了: MSIX / MSI' -ForegroundColor Green
