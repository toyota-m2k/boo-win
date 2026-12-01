# Assets/bd.svg から Assets/*.png を生成する (ImageMagick 7 が必要)
param(
	[string]$Source = (Join-Path $PSScriptRoot 'Assets\bd.svg'),
	[string]$OutDir = (Join-Path $PSScriptRoot 'Assets'),
	[string]$Magick = 'magick'
)

$ErrorActionPreference = 'Stop'

if (-not (Get-Command $Magick -ErrorAction SilentlyContinue)) {
	throw "ImageMagick ($Magick) が見つかりません。"
}
if (-not (Test-Path $Source)) {
	throw "ソースファイルが見つかりません: $Source"
}

# Name, Width, Height, IconSize (アイコン本体のサイズ。キャンバス中央に配置)
$targets = @(
	@{ Name = 'LockScreenLogo.scale-200.png';                      W = 48;   H = 48;  Icon = 48  }
	@{ Name = 'Square150x150Logo.scale-200.png';                   W = 300;  H = 300; Icon = 300 }
	@{ Name = 'Square44x44Logo.scale-200.png';                     W = 88;   H = 88;  Icon = 88  }
	@{ Name = 'StoreLogo.png';                                     W = 50;   H = 50;  Icon = 50  }
	@{ Name = 'Wide310x150Logo.scale-200.png';                     W = 620;  H = 300; Icon = 300 }
	@{ Name = 'SplashScreen.scale-200.png';                        W = 1240; H = 600; Icon = 600 }
)
# タスクバー/スタートメニュー用 (プレートなし)
foreach ($n in 16,20,24,30,32,36,40,48,60,64,72,80,96,256) {
	$targets += @{ Name = "Square44x44Logo.targetsize-${n}_altform-unplated.png";      W = $n; H = $n; Icon = $n }
	$targets += @{ Name = "Square44x44Logo.targetsize-${n}_altform-lightunplated.png"; W = $n; H = $n; Icon = $n }
}

foreach ($t in $targets) {
	$out = Join-Path $OutDir $t.Name
	$size = "$($t.Icon)x$($t.Icon)"
	& $Magick -background none -density 1200 $Source `
		-resize $size -gravity center -extent "$($t.W)x$($t.H)" `
		"PNG32:$out"
	if ($LASTEXITCODE -ne 0) { throw "変換失敗: $($t.Name)" }
	Write-Host "Generated $($t.Name) ($($t.W)x$($t.H))"
}

$out = Join-Path $OutDir 'WindowIcon.ico'
magick -background none -density 1024 $Source -define icon:auto-resize=16,20,24,32,40,48,64,128,256 $out
