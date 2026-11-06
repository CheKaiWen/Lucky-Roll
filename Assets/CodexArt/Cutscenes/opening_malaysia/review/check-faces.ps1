Add-Type -AssemblyName System.Drawing
$root=Split-Path -Parent $PSScriptRoot
$sheet=[System.Drawing.Bitmap]::new(1080,900)
$g=[System.Drawing.Graphics]::FromImage($sheet)
$g.Clear([System.Drawing.Color]::FromArgb(60,62,76))
$font=[System.Drawing.Font]::new('Arial',16)
$shots=@('s02','s07','s10')
$faces=@(@(0.39,0.13,0.56,0.37),@(0.30,0.16,0.48,0.43),@(0.29,0.17,0.43,0.41))
for($r=0;$r -lt 3;$r++) { for($c=0;$c -lt 3;$c++) {
 $suffix=@('','_mouth_open','_blink')[$c]
 $im=[System.Drawing.Image]::FromFile((Join-Path $root ('images/1080p/'+$shots[$r]+'_char'+$suffix+'.png')))
 $f=$faces[$r]
 $src=[System.Drawing.RectangleF]::new([float]($f[0]*1920),[float]($f[1]*1080),[float](($f[2]-$f[0])*1920),[float](($f[3]-$f[1])*1080))
 $dest=[System.Drawing.RectangleF]::new([float]($c*360),[float]($r*300),[float]360,[float]270)
 $g.DrawImage($im,$dest,$src,[System.Drawing.GraphicsUnit]::Pixel)
 $g.DrawString(($shots[$r]+@(' base',' mouth',' blink')[$c]),$font,[System.Drawing.Brushes]::White,[float]($c*360+10),[float]($r*300+272))
 $im.Dispose()
} }
$sheet.Save((Join-Path $root 'review/face_patch_check.jpg'),[System.Drawing.Imaging.ImageFormat]::Jpeg)
$g.Dispose()
$sheet.Dispose()
$font.Dispose()
