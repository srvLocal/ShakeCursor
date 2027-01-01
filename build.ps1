param(
    [switch]$Test,
    [switch]$Run,
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SrcDir = Join-Path $RootDir 'src'
$InstallerDir = Join-Path $RootDir 'installer'
$TestDir = Join-Path $RootDir 'tests'
$DistDir = Join-Path $RootDir 'dist'
$ExePath = Join-Path $DistDir 'ShakeCursor.exe'
$SetupExePath = Join-Path $DistDir 'ShakeCursor-Setup.exe'
$TestExePath = Join-Path $DistDir 'ShakeCursor.Tests.exe'
$IconPath = Join-Path $DistDir 'app.ico'
$ManifestPath = Join-Path $SrcDir 'app.manifest'

if ($Clean) {
    if (Test-Path $DistDir) {
        Remove-Item -Recurse -Force $DistDir
        Write-Host 'Cleaned dist/' -ForegroundColor Green
    }
    return
}

$CscPath = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $CscPath)) {
    throw "Built-in C# compiler not found at $CscPath"
}

New-Item -ItemType Directory -Force -Path $DistDir | Out-Null

function New-AppIcon {
    param([string]$OutputPath)

    Add-Type -AssemblyName System.Drawing

    $sizes = @(16, 32, 48)
    $pngList = New-Object System.Collections.Generic.List[byte[]]

    foreach ($size in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

            # Rounded blue badge
            $pad = [float]([Math]::Max(1, [Math]::Round($size * 0.04)))
            $bw = [float]($size - $pad * 2)
            $r = [float]([Math]::Max(2.0, $size * 0.22))
            $d = $r * 2.0
            $bgPath = New-Object System.Drawing.Drawing2D.GraphicsPath
            $bgPath.AddArc($pad, $pad, $d, $d, 180, 90)
            $bgPath.AddArc($pad + $bw - $d, $pad, $d, $d, 270, 90)
            $bgPath.AddArc($pad + $bw - $d, $pad + $bw - $d, $d, $d, 0, 90)
            $bgPath.AddArc($pad, $pad + $bw - $d, $d, $d, 90, 90)
            $bgPath.CloseFigure()

            $bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 32, 112, 224))
            $g.FillPath($bgBrush, $bgPath)
            $bgBrush.Dispose()
            $bgPath.Dispose()

            # Vector cursor arrow
            $h = [float]($size * 0.66)
            $ox = [float]($size * 0.28)
            $oy = [float]($size * 0.16)
            $pts = [System.Drawing.PointF[]]@(
                (New-Object System.Drawing.PointF($ox, $oy)),
                (New-Object System.Drawing.PointF($ox, ($oy + 0.84 * $h))),
                (New-Object System.Drawing.PointF(($ox + 0.21 * $h), ($oy + 0.65 * $h))),
                (New-Object System.Drawing.PointF(($ox + 0.36 * $h), ($oy + 0.96 * $h))),
                (New-Object System.Drawing.PointF(($ox + 0.48 * $h), ($oy + 0.90 * $h))),
                (New-Object System.Drawing.PointF(($ox + 0.33 * $h), ($oy + 0.59 * $h))),
                (New-Object System.Drawing.PointF(($ox + 0.60 * $h), ($oy + 0.59 * $h)))
            )

            $arrowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
            $arrowPath.AddPolygon($pts)
            $fillBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
            $strokeWidth = [float]([Math]::Max(1.0, $size * 0.045))
            $strokePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 15, 42, 95), $strokeWidth)
            $strokePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

            $g.FillPath($fillBrush, $arrowPath)
            $g.DrawPath($strokePen, $arrowPath)

            $strokePen.Dispose()
            $fillBrush.Dispose()
            $arrowPath.Dispose()
        }
        finally {
            $g.Dispose()
        }

        $ms = New-Object System.IO.MemoryStream
        try {
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            $pngList.Add($ms.ToArray())
        }
        finally {
            $ms.Dispose()
            $bmp.Dispose()
        }
    }

    $fs = [System.IO.File]::Create($OutputPath)
    $bwWriter = New-Object System.IO.BinaryWriter($fs)
    try {
        # ICONDIR header
        $bwWriter.Write([uint16]0)
        $bwWriter.Write([uint16]1)
        $bwWriter.Write([uint16]$sizes.Count)

        $offset = 6 + (16 * $sizes.Count)
        for ($i = 0; $i -lt $sizes.Count; $i++) {
            $s = $sizes[$i]
            $bytes = $pngList[$i]
            $bwWriter.Write([byte]$s)
            $bwWriter.Write([byte]$s)
            $bwWriter.Write([byte]0)
            $bwWriter.Write([byte]0)
            $bwWriter.Write([uint16]1)
            $bwWriter.Write([uint16]32)
            $bwWriter.Write([uint32]$bytes.Length)
            $bwWriter.Write([uint32]$offset)
            $offset += $bytes.Length
        }

        for ($i = 0; $i -lt $pngList.Count; $i++) {
            $bwWriter.Write($pngList[$i])
        }
    }
    finally {
        $bwWriter.Dispose()
        $fs.Dispose()
    }
}

Write-Host 'Generating app icon...' -ForegroundColor Cyan
New-AppIcon -OutputPath $IconPath

Write-Host 'Compiling ShakeCursor.exe...' -ForegroundColor Cyan
$sourceFiles = Get-ChildItem -Path $SrcDir -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }

$compileArgs = @(
    '/nologo',
    '/platform:x64',
    '/target:winexe',
    '/optimize+',
    '/codepage:65001',
    '/utf8output',
    '/warn:4',
    "/win32manifest:$ManifestPath",
    "/win32icon:$IconPath",
    '/reference:System.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Runtime.Serialization.dll',
    "/out:$ExePath"
) + $sourceFiles

& $CscPath @compileArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$exeInfo = Get-Item $ExePath
$sizeKb = [Math]::Round($exeInfo.Length / 1KB, 1)
Write-Host "Built $ExePath ($sizeKb KB)" -ForegroundColor Green

Write-Host 'Compiling ShakeCursor-Setup.exe...' -ForegroundColor Cyan
$setupSources = @(
    (Join-Path $InstallerDir 'SetupProgram.cs'),
    (Join-Path $SrcDir 'AssemblyInfo.cs'),
    (Join-Path $SrcDir 'AppVersion.cs'),
    (Join-Path $SrcDir 'NativeMethods.cs'),
    (Join-Path $SrcDir 'ThemePalette.cs'),
    (Join-Path $SrcDir 'Localizer.cs'),
    (Join-Path $SrcDir 'AppLogger.cs'),
    (Join-Path $SrcDir 'AniCursorParser.cs'),
    (Join-Path $SrcDir 'CustomCursorCapture.cs'),
    (Join-Path $SrcDir 'CursorRenderer.cs'),
    (Join-Path $SrcDir 'ModernControls.cs')
)

$setupArgs = @(
    '/nologo',
    '/platform:x64',
    '/target:winexe',
    '/optimize+',
    '/codepage:65001',
    '/utf8output',
    '/warn:4',
    "/win32manifest:$ManifestPath",
    "/win32icon:$IconPath",
    "/resource:$ExePath,ShakeCursor.Payload.exe",
    '/reference:System.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    "/out:$SetupExePath"
) + $setupSources

& $CscPath @setupArgs
if ($LASTEXITCODE -ne 0) {
    throw "Installer compilation failed with exit code $LASTEXITCODE"
}

$setupInfo = Get-Item $SetupExePath
$setupSizeKb = [Math]::Round($setupInfo.Length / 1KB, 1)
Write-Host "Built $SetupExePath ($setupSizeKb KB)" -ForegroundColor Green

if ($Test) {
    Write-Host 'Compiling unit tests...' -ForegroundColor Cyan
    $testSources = @(
        (Join-Path $SrcDir 'AssemblyInfo.cs'),
        (Join-Path $SrcDir 'AppVersion.cs'),
        (Join-Path $SrcDir 'AppLogger.cs'),
        (Join-Path $SrcDir 'Localizer.cs'),
        (Join-Path $SrcDir 'AppSettings.cs'),
        (Join-Path $SrcDir 'HotkeySpec.cs'),
        (Join-Path $SrcDir 'ShakeDetector.cs'),
        (Join-Path $SrcDir 'DoubleTapDetector.cs'),
        (Join-Path $SrcDir 'MonitorNavigator.cs'),
        (Join-Path $SrcDir 'AnimationStateMachine.cs'),
        (Join-Path $SrcDir 'AniCursorParser.cs'),
        (Join-Path $SrcDir 'GameDetector.cs'),
        (Join-Path $SrcDir 'GameGuard.cs'),
        (Join-Path $SrcDir 'CustomCursorCapture.cs'),
        (Join-Path $SrcDir 'ThemePalette.cs'),
        (Join-Path $SrcDir 'UpdateChecker.cs'),
        (Join-Path $SrcDir 'NativeMethods.cs'),
        (Join-Path $TestDir 'ShakeCursor.Tests.cs')
    )

    $testArgs = @(
        '/nologo',
        '/platform:x64',
        '/target:exe',
        '/optimize+',
        '/codepage:65001',
        '/utf8output',
        '/warn:4',
        '/reference:System.dll',
        '/reference:System.Drawing.dll',
        '/reference:System.Runtime.Serialization.dll',
        "/out:$TestExePath"
    ) + $testSources

    & $CscPath @testArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Test compilation failed with exit code $LASTEXITCODE"
    }

    Write-Host 'Running unit tests...' -ForegroundColor Cyan
    & $TestExePath
    if ($LASTEXITCODE -ne 0) {
        throw "Unit tests failed with exit code $LASTEXITCODE"
    }
}

if ($Run) {
    Start-Process -FilePath $ExePath
    Write-Host 'Started ShakeCursor.exe' -ForegroundColor Green
}
