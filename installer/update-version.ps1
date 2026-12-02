<#
.SYNOPSIS
  Package.appxmanifest のバージョンを更新し、csproj の <Version> をそれに合わせる。

.DESCRIPTION
  - 既定: Package.appxmanifest のバージョンの 3 桁目 (Build) をインクリメントし、4 桁目は 0 にする。
	その後、csproj の <Version> を manifest のバージョンに合わせる。
  - -SyncOnly: バージョンは上げず、csproj の <Version> を manifest のバージョンに合わせるだけ。

.EXAMPLE
  .\installer\update-version.ps1
  .\installer\update-version.ps1 -SyncOnly
#>
param(
	[switch]$SyncOnly
)

$ErrorActionPreference = 'Stop'

$root     = Split-Path -Parent $PSScriptRoot
$project  = Join-Path $root 'boo-win\boo-win.csproj'
$manifest = Join-Path $root 'boo-win\Package.appxmanifest'

# 書式・エンコーディング (BOM 有無) を保ったまま、正規表現で最初の一致箇所を置換する。
function Update-FileText([string]$path, [string]$pattern, [string]$replacement) {
	$bytes    = [System.IO.File]::ReadAllBytes($path)
	$hasBom   = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
	$encoding = New-Object System.Text.UTF8Encoding($hasBom)
	$text     = [System.IO.File]::ReadAllText($path, $encoding)
	if ($text -notmatch $pattern) { throw "$pattern が $path に見つかりません。" }
	$newText = ([regex]$pattern).Replace($text, $replacement, 1)
	if ($newText -ne $text) {
		[System.IO.File]::WriteAllText($path, $newText, $encoding)
	}
}

[xml]$manifestXml = Get-Content $manifest -Raw -Encoding UTF8
$version = $manifestXml.Package.Identity.Version
if (-not $version) { throw "Identity/@Version が $manifest に見つかりません。" }

# --- Package.appxmanifest のバージョンを上げる ---
if (-not $SyncOnly) {
	$parts = $version.Split('.')
	if ($parts.Length -ne 4) { throw "manifest のバージョン形式が不正です: $version" }
	$parts[2] = [string]([int]$parts[2] + 1)
	$parts[3] = '0'
	$newVersion = $parts -join '.'
	Update-FileText $manifest '(<Identity\b[^>]*?\bVersion=")[^"]*(")' "`${1}$newVersion`${2}"
	Write-Host "Package.appxmanifest: $version -> $newVersion" -ForegroundColor Cyan
	$version = $newVersion
}

# --- csproj の <Version> を manifest に合わせる ---
Update-FileText $project '<Version>[^<]*</Version>' "<Version>$version</Version>"
Write-Host "csproj <Version>: $version" -ForegroundColor Green
