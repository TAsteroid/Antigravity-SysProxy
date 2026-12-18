param(
    [string]$OutputPath = '',
    [switch]$RegenerateIcon
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $repoRoot 'dist\AntigravityProxySetup.exe'
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $csc)) {
    throw 'Built-in .NET Framework 4.x csc.exe not found.'
}

$fxDir = Split-Path -Parent $csc
$wpfDir = Join-Path $fxDir 'WPF'
$srcDir = Join-Path $repoRoot 'src'
$vbsRes = Join-Path $repoRoot 'launch-with-sysproxy.vbs'
$manifest = Join-Path $srcDir 'app.manifest'
$iconPath = Join-Path $srcDir 'app.ico'

if (-not (Test-Path -LiteralPath $vbsRes)) {
    throw "Required resource not found: $vbsRes"
}

function New-AppIcon {
    param([string]$DestPath)
    Add-Type -AssemblyName System.Drawing

    $sizes = @(16, 32, 48, 256)
    $pngStreams = @()

    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = [float]($sz * 0.06)
        $box = [float]($sz - 2 * $pad)
        $radius = [float]($box * 0.24)
        $diam = [float]($radius * 2)

        $gp = New-Object System.Drawing.Drawing2D.GraphicsPath
        $gp.AddArc($pad, $pad, $diam, $diam, 180, 90)
        $gp.AddArc($pad + $box - $diam, $pad, $diam, $diam, 270, 90)
        $gp.AddArc($pad + $box - $diam, $pad + $box - $diam, $diam, $diam, 0, 90)
        $gp.AddArc($pad, $pad + $box - $diam, $diam, $diam, 90, 90)
        $gp.CloseFigure()

        $rect = New-Object System.Drawing.RectangleF($pad, $pad, $box, $box)
        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $rect,
            [System.Drawing.Color]::FromArgb(255, 37, 99, 235),
            [System.Drawing.Color]::FromArgb(255, 14, 165, 233),
            45.0
        )
        $g.FillPath($bgBrush, $gp)

        # Crisp white proxy route glyph (two horizontal opposing arrows + center node)
        $stroke = [Math]::Max(1.4, [float]($sz * 0.085))
        $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, $stroke)
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

        $x1 = [float]($sz * 0.26)
        $x2 = [float]($sz * 0.74)
        $yTop = [float]($sz * 0.38)
        $yBot = [float]($sz * 0.62)
        $head = [float]($sz * 0.11)

        # Top right-pointing arrow
        $g.DrawLine($pen, $x1, $yTop, $x2, $yTop)
        $g.DrawLine($pen, $x2 - $head, $yTop - $head, $x2, $yTop)
        $g.DrawLine($pen, $x2 - $head, $yTop + $head, $x2, $yTop)

        # Bottom left-pointing arrow
        $g.DrawLine($pen, $x2, $yBot, $x1, $yBot)
        $g.DrawLine($pen, $x1 + $head, $yBot - $head, $x1, $yBot)
        $g.DrawLine($pen, $x1 + $head, $yBot + $head, $x1, $yBot)

        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngStreams += ,@($sz, $ms.ToArray())

        $ms.Dispose()
        $pen.Dispose()
        $bgBrush.Dispose()
        $gp.Dispose()
        $g.Dispose()
        $bmp.Dispose()
    }

    $outStream = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($outStream)
    $bw.Write([uint16]0)                   # reserved
    $bw.Write([uint16]1)                   # icon type
    $bw.Write([uint16]$pngStreams.Count)   # image count

    $offset = 6 + (16 * $pngStreams.Count)
    foreach ($item in $pngStreams) {
        $sz = [int]$item[0]
        $bytes = [byte[]]$item[1]
        $w = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
        $bw.Write($w)
        $bw.Write($w)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([uint16]1)
        $bw.Write([uint16]32)
        $bw.Write([uint32]$bytes.Length)
        $bw.Write([uint32]$offset)
        $offset += $bytes.Length
    }
    foreach ($item in $pngStreams) {
        $bw.Write([byte[]]$item[1])
    }
    $bw.Flush()
    [System.IO.File]::WriteAllBytes($DestPath, $outStream.ToArray())
    $bw.Dispose()
    $outStream.Dispose()
}

if ($RegenerateIcon -or -not (Test-Path -LiteralPath $iconPath)) {
    Write-Host '[INFO] Generating application icon...' -ForegroundColor Cyan
    New-AppIcon -DestPath $iconPath
}

$outDir = Split-Path -Parent $OutputPath
if (-not (Test-Path -LiteralPath $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}

$csFiles = @(Get-ChildItem -LiteralPath $srcDir -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
if ($csFiles.Count -eq 0) {
    throw "No C# source files found in $srcDir"
}

$refs = @(
    (Join-Path $fxDir 'System.dll'),
    (Join-Path $fxDir 'System.Core.dll'),
    (Join-Path $fxDir 'Microsoft.CSharp.dll'),
    (Join-Path $fxDir 'System.Xaml.dll'),
    (Join-Path $wpfDir 'WindowsBase.dll'),
    (Join-Path $wpfDir 'PresentationCore.dll'),
    (Join-Path $wpfDir 'PresentationFramework.dll')
)

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/utf8output',
    "/out:$OutputPath",
    "/win32manifest:$manifest",
    "/win32icon:$iconPath",
    "/resource:$vbsRes,launch-with-sysproxy.vbs"
)
foreach ($r in $refs) {
    $cscArgs += "/reference:$r"
}
$cscArgs += $csFiles

Write-Host "[INFO] Compiling $OutputPath ..." -ForegroundColor Cyan
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

$fi = Get-Item -LiteralPath $OutputPath
$kb = [Math]::Round($fi.Length / 1024.0, 1)
Write-Host "[OK] Built $($fi.FullName) ($kb KB)" -ForegroundColor Green
