param([Parameter(Mandatory)][string]$Media, [Parameter(Mandatory)][string]$Output)
Add-Type -AssemblyName System.Drawing
$views = @('01-entry','02-workshop','03-gate-01','04-gate-02','05-gate-03','06-finish')
$labels = @('Entry','Hoverboard service','Gate 01','Gate 02','Gate 03','Finish')
$layout = [System.Drawing.Bitmap]::new(1920, 1540)
$g = [System.Drawing.Graphics]::FromImage($layout)
$g.Clear([System.Drawing.ColorTranslator]::FromHtml('#171b27'))
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$font = [System.Drawing.Font]::new('Segoe UI',18)
$heading = [System.Drawing.Font]::new('Segoe UI',24,[System.Drawing.FontStyle]::Bold)
$light = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#fff1df'))
$dim = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#c3bece'))
$g.DrawString('CART DOWNHILL', $heading, $light, 24, 12)
$g.DrawString('Unity 6000.1.9f1   /   player-eye comparison', $font, $dim, 332, 21)
for ($i=0; $i -lt $views.Count; $i++) {
    $col = $i % 3
    $row = [Math]::Floor($i / 3)
    $panelX = 24 + $col * 632
    $panelY = 70 + $row * 730
    $g.DrawString($labels[$i], $font, $light, $panelX, $panelY)
    foreach ($v in @('before','after')) {
        $y = $panelY + $(if ($v -eq 'before') { 34 } else { 380 })
        $img = [System.Drawing.Image]::FromFile((Join-Path $Media "$v-$($views[$i]).png"))
        try {
            $g.DrawImage($img,$panelX,$y,600,338)
        } finally { $img.Dispose() }
        $badge = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(210,23,27,39))
        $g.FillRectangle($badge,$panelX,$y,112,31)
        $g.DrawString($v.ToUpperInvariant(),$font,$light,$panelX+7,$y-2)
        $badge.Dispose()
    }
}
$layout.Save($Output,[System.Drawing.Imaging.ImageFormat]::Jpeg)
$g.Dispose()
$layout.Dispose()
$font.Dispose()
$heading.Dispose()
$light.Dispose()
$dim.Dispose()

