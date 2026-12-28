Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase

$root = Split-Path -Parent $PSScriptRoot
$designDir = Join-Path $root 'design\clipboard'
$pngDir = Join-Path $designDir 'png'
$resDir = Join-Path $root 'SigXorClipboard\Resources'
New-Item -ItemType Directory -Force -Path $pngDir, $resDir | Out-Null

# 与 design\clipboard\clipboard.svg 保持一致的路径数据（1024 画布）
$shapes = @(
    @{ Fill = '#030000'; Data = 'M480.1 192.2v-0.2h-288v64H544v-63.8h-63.9z' },
    @{ Fill = '#E6C27C'; Data = 'M672 274.7V448H544.1v416H150.4c-47.6 0-86.4-37.1-86.4-82.7V274.7c0-45.6 38.8-82.7 86.4-82.7h41.7v155.8l351.9 0.2 0.1-92v-63.8h-63.9v-0.2h105.5c47.5 0.1 86.3 37.1 86.3 82.7z' },
    @{ Fill = '#727272'; Data = 'M480.1 192.2v-0.2l0.1-127.9-224-0.1-0.1 128h-64v155.8l351.9 0.2 0.1-92v-63.8h-64z m-160-0.2v-64l95.9 0.1v64h-48l-47.9-0.1z' },
    @{ Fill = '#727272'; Data = 'M480.1 384v576h329L960 783.4V384H480.1z m64 64H896v256H722.1v192h-178V448z m242 440.4V768H889L786.1 888.4z' },
    @{ Fill = '#727272'; Data = 'M607.1 512H831v64H607.1zM607.1 608H831v64H607.1z' }
)

$geometries = @()
foreach ($shape in $shapes) {
    $geo = [System.Windows.Media.Geometry]::Parse($shape.Data)
    if ($geo -is [System.Windows.Media.PathGeometry]) {
        $geo = $geo.Clone()
        $geo.FillRule = [System.Windows.Media.FillRule]::Nonzero
    }
    $geo.Freeze()
    $brush = New-Object System.Windows.Media.SolidColorBrush(
        [System.Windows.Media.ColorConverter]::ConvertFromString($shape.Fill))
    $brush.Freeze()
    $geometries += ,@($geo, $brush)
}

function New-IconPng([int]$size) {
    $visual = New-Object System.Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    $scale = $size / 1024.0
    $dc.PushTransform((New-Object System.Windows.Media.ScaleTransform($scale, $scale)))
    foreach ($entry in $geometries) {
        $dc.DrawGeometry($entry[1], $null, $entry[0])
    }
    $dc.Pop()
    $dc.Close()

    $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap(
        $size, $size, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($visual)

    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = New-Object System.IO.MemoryStream
    $encoder.Save($ms)
    $bytes = $ms.ToArray()
    $ms.Dispose()
    return $bytes
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = @()
foreach ($size in $sizes) {
    $bytes = New-IconPng $size
    [System.IO.File]::WriteAllBytes((Join-Path $pngDir "clipboard-$size.png"), $bytes)
    $frames += ,@($size, $bytes)
}

# ICO container with PNG frames
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $size = [int]$frame[0]
    $bytes = [byte[]]$frame[1]
    $bw.Write([Byte]$(if ($size -ge 256) { 0 } else { $size }))
    $bw.Write([Byte]$(if ($size -ge 256) { 0 } else { $size }))
    $bw.Write([Byte]0)
    $bw.Write([Byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$bytes.Length)
    $bw.Write([UInt32]$offset)
    $offset += $bytes.Length
}
foreach ($frame in $frames) {
    $bw.Write([byte[]]$frame[1])
}
$bw.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $resDir 'icon.ico'), $ms.ToArray())
[System.IO.File]::WriteAllBytes((Join-Path $designDir 'clipboard.ico'), $ms.ToArray())
# 界面内展示用的大尺寸 PNG（256px），避免 WPF 从 ico 里取到小尺寸帧导致模糊
$icon256 = ($frames | Where-Object { [int]$_[0] -eq 256 } | Select-Object -First 1)[1]
[System.IO.File]::WriteAllBytes((Join-Path $resDir 'icon-256.png'), [byte[]]$icon256)
$bw.Dispose(); $ms.Dispose()
Write-Host "[ok] icon generated"
