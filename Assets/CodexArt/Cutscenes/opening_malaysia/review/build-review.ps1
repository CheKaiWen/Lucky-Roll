$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Split-Path -Parent $PSScriptRoot
$timeline=Get-Content -LiteralPath (Join-Path $root 'cutscene.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$cache=@{}
function Get-Art([string]$relative) {
 if(!$cache.ContainsKey($relative)) { $cache[$relative]=[System.Drawing.Image]::FromFile((Join-Path $root $relative)) }
 return $cache[$relative]
}
$reviewWidth=1280
$reviewHeight=720
$contact=[System.Drawing.Bitmap]::new(1920,1568)
$cg=[System.Drawing.Graphics]::FromImage($contact)
$cg.Clear([System.Drawing.Color]::FromArgb(23,21,38))
$labelFont=[System.Drawing.Font]::new('Arial',15)
$white=[System.Drawing.Brushes]::White
$index=0
try {
 foreach($shot in $timeline.shots) {
  $bitmap=[System.Drawing.Bitmap]::new($reviewWidth,$reviewHeight)
  $graphics=[System.Drawing.Graphics]::FromImage($bitmap)
  $graphics.Clear([System.Drawing.Color]::FromArgb(23,21,38))
  $graphics.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::Bilinear
  $graphics.CompositingMode=[System.Drawing.Drawing2D.CompositingMode]::SourceOver
  $graphics.CompositingQuality=[System.Drawing.Drawing2D.CompositingQuality]::HighQuality
  foreach($layer in ($shot.layers | Sort-Object order)) {
   $texture=Get-Art $layer.file
   $scale=([double]$layer.fromScale+[double]$layer.toScale)/2
   $x=([double]$layer.fromPosition[0]+[double]$layer.toPosition[0])/2
   $y=([double]$layer.fromPosition[1]+[double]$layer.toPosition[1])/2
   $rect=[System.Drawing.RectangleF]::new([float]($reviewWidth*(0.5+$x-$scale/2)),[float]($reviewHeight*(0.5-$y-$scale/2)),[float]($reviewWidth*$scale),[float]($reviewHeight*$scale))
   $graphics.DrawImage($texture,$rect)
  }
  $path=Join-Path $PSScriptRoot ($shot.id+'_composite.jpg')
  $bitmap.Save($path,[System.Drawing.Imaging.ImageFormat]::Jpeg)
  $column=$index%3
  $row=[Math]::Floor($index/3)
  $tile=[System.Drawing.Rectangle]::new([int]($column*640),[int]($row*392),640,360)
  $cg.DrawImage($bitmap,$tile)
  $cg.DrawString(('{0}  {1:00}-{2:00}s' -f $shot.id,$shot.start,$shot.end),$labelFont,$white,[float]($column*640+10),[float]($row*392+363))
  $graphics.Dispose()
  $bitmap.Dispose()
  $index++
 }
 $contact.Save((Join-Path $PSScriptRoot 'opening_contact_sheet.jpg'),[System.Drawing.Imaging.ImageFormat]::Jpeg)
 Write-Output ('Saved '+$index+' reference composites and contact sheet. These are static QA exports, not Unity runtime captures, not 1080p source art and not generated video.')
} finally {
 foreach($im in $cache.Values) {$im.Dispose()}
 $cg.Dispose()
 $contact.Dispose()
 $labelFont.Dispose()
}

