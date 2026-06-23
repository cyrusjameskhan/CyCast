param(
    [string]$OutputIco = (Join-Path $PSScriptRoot "cycast.ico")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-CyCastBitmap([int]$size) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.Clear([System.Drawing.Color]::Transparent)

        $padding = [Math]::Round($size * 0.10)
        $diameter = $size - (2 * $padding)
        $circleRect = New-Object System.Drawing.RectangleF $padding, $padding, $diameter, $diameter

        $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $circleRect,
            [System.Drawing.Color]::FromArgb(255, 8, 145, 178),
            [System.Drawing.Color]::FromArgb(255, 0, 120, 212),
            45.0)
        try {
            $graphics.FillEllipse($brush, $circleRect)
        }
        finally {
            $brush.Dispose()
        }

        $center = $size / 2.0
        $screenWidth = $diameter * 0.34
        $screenHeight = $screenWidth * 0.62
        $screenX = $center - ($screenWidth / 2.0)
        $screenY = $center - ($screenHeight * 0.72)

        $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
        try {
            $graphics.FillRectangle($white, $screenX, $screenY, $screenWidth, $screenHeight)

            $triangleHeight = $screenHeight * 0.42
            $triangleWidth = $screenWidth * 0.78
            $triangleTop = $screenY + $screenHeight + ($diameter * 0.04)
            $points = @(
                [System.Drawing.PointF]::new($center, $triangleTop + $triangleHeight),
                [System.Drawing.PointF]::new($center - ($triangleWidth / 2.0), $triangleTop),
                [System.Drawing.PointF]::new($center + ($triangleWidth / 2.0), $triangleTop)
            )
            $graphics.FillPolygon($white, $points)
        }
        finally {
            $white.Dispose()
        }
    }
    finally {
        $graphics.Dispose()
    }

    return $bitmap
}

function Save-MultiSizeIcon([System.Drawing.Bitmap[]]$bitmaps, [string]$path) {
    $stream = [System.IO.File]::Open($path, [System.IO.FileMode]::Create)
    try {
        $writer = New-Object System.IO.BinaryWriter($stream)
        try {
            $writer.Write([UInt16]0)
            $writer.Write([UInt16]1)
            $writer.Write([UInt16]$bitmaps.Length)

            $offset = 6 + (16 * $bitmaps.Length)
            $imageData = New-Object System.Collections.Generic.List[byte[]]

            foreach ($bitmap in $bitmaps) {
                $pngStream = New-Object System.IO.MemoryStream
                try {
                    $bitmap.Save($pngStream, [System.Drawing.Imaging.ImageFormat]::Png)
                    $bytes = $pngStream.ToArray()
                    [void]$imageData.Add($bytes)

                    $width = if ($bitmap.Width -ge 256) { 0 } else { [byte]$bitmap.Width }
                    $height = if ($bitmap.Height -ge 256) { 0 } else { [byte]$bitmap.Height }

                    $writer.Write([byte]$width)
                    $writer.Write([byte]$height)
                    $writer.Write([byte]0)
                    $writer.Write([byte]0)
                    $writer.Write([UInt16]1)
                    $writer.Write([UInt16]32)
                    $writer.Write([UInt32]$bytes.Length)
                    $writer.Write([UInt32]$offset)
                    $offset += $bytes.Length
                }
                finally {
                    $pngStream.Dispose()
                }
            }

            foreach ($bytes in $imageData) {
                $writer.Write($bytes)
            }
        }
        finally {
            $writer.Dispose()
        }
    }
    finally {
        $stream.Dispose()
    }
}

$sizes = @(16, 32, 48, 256)
$bitmaps = foreach ($size in $sizes) {
    New-CyCastBitmap $size
}

try {
    Save-MultiSizeIcon $bitmaps $OutputIco
}
finally {
    foreach ($bitmap in $bitmaps) {
        $bitmap.Dispose()
    }
}

Write-Host "Wrote $OutputIco"
