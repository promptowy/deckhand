# Generuje deckhand.ico - pomaranczowa kotwica na granatowym tle
Add-Type -AssemblyName System.Drawing

function Draw-Anchor([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::FromArgb(255, 24, 38, 58))          # granat
    $accent = [System.Drawing.Color]::FromArgb(255, 233, 96, 26)         # pomarancz
    $penW = [Math]::Max(1.5, $size * 0.075)
    $pen = New-Object System.Drawing.Pen($accent, $penW)
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $c = $size / 2.0
    # ucho (pierscien) u gory
    $rRing = $size * 0.09
    $g.DrawEllipse($pen, [float]($c - $rRing), [float]($size * 0.10), [float]($rRing * 2), [float]($rRing * 2))
    # trzon
    $g.DrawLine($pen, [float]$c, [float]($size * 0.10 + $rRing * 2), [float]$c, [float]($size * 0.80))
    # poprzeczka
    $g.DrawLine($pen, [float]($size * 0.30), [float]($size * 0.40), [float]($size * 0.70), [float]($size * 0.40))
    # ramiona (luk dolny)
    $g.DrawArc($pen, [float]($size * 0.20), [float]($size * 0.34), [float]($size * 0.60), [float]($size * 0.92), 25, 130)
    $g.Dispose()
    return $bmp
}

$sizes = 16, 32, 48, 256
$pngs = @()
foreach ($s in $sizes) {
    $bmp = Draw-Anchor $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,@($s, $ms.ToArray())
    $bmp.Dispose()
}

$out = Join-Path $PSScriptRoot 'deckhand.ico'
$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$pngs.Count)
$offset = 6 + 16 * $pngs.Count
foreach ($p in $pngs) {
    $s = $p[0]; $data = $p[1]
    $bw.Write([byte]($(if ($s -eq 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -eq 256) { 0 } else { $s })))
    $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$data.Length); $bw.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($p in $pngs) { $bw.Write($p[1]) }
$bw.Close()
Write-Output "OK: $out"
