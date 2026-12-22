# Dessine src\icone.ico (carre sombre arrondi, triangle rouge). PowerShell 5.1.
Add-Type -AssemblyName System.Drawing
$tailles = 16,24,32,48,64,256; $pngs = @()
foreach ($t in $tailles) {
  $b = New-Object Drawing.Bitmap $t,$t; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'
  $r = [single]($t*0.44); $p = New-Object Drawing.Drawing2D.GraphicsPath; $m=[single]($t-1-$r)
  $p.AddArc(0,0,$r,$r,180,90); $p.AddArc($m,0,$r,$r,270,90); $p.AddArc($m,$m,$r,$r,0,90); $p.AddArc(0,$m,$r,$r,90,90); $p.CloseFigure()
  $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(28,28,30))),$p)
  $pts = [Drawing.PointF[]]@((New-Object Drawing.PointF ($t*0.36),($t*0.26)),(New-Object Drawing.PointF ($t*0.36),($t*0.74)),(New-Object Drawing.PointF ($t*0.76),($t*0.5)))
  $g.FillPolygon((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(226,75,74))),$pts); $g.Dispose()
  $s = New-Object IO.MemoryStream; $b.Save($s,[Drawing.Imaging.ImageFormat]::Png); $pngs += ,$s.ToArray()
}
$o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$tailles.Count); $pos = 6+16*$tailles.Count
for ($i=0;$i -lt $tailles.Count;$i++) { $t=$tailles[$i]%256; $w.Write([byte]$t);$w.Write([byte]$t);$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$pngs[$i].Length);$w.Write([uint32]$pos);$pos+=$pngs[$i].Length }
foreach ($x in $pngs) { $w.Write([byte[]]$x) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot '..\src\icone.ico'),$o.ToArray())
