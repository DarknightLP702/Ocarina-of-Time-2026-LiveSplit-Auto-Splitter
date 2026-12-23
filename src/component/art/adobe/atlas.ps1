# OoT26 Autosplitter. Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only
# Puts the parts from Photoshop into the picture of the settings page: colours as JPEG, cover as grey PNG
param([string]$Dir)
$ErrorActionPreference='Stop'
Add-Type -ReferencedAssemblies System.Drawing @'
using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class Px {
  static byte[] Get(Bitmap b, out BitmapData d, ImageLockMode m) { d = b.LockBits(new Rectangle(Point.Empty, b.Size), m, PixelFormat.Format32bppArgb); var a = new byte[d.Stride * d.Height]; Marshal.Copy(d.Scan0, a, 0, a.Length); return a; }
  public static Bitmap Join(string colours, string cover) { using (var c = new Bitmap(colours)) using (var k = new Bitmap(cover)) { var r = c.Clone(new Rectangle(Point.Empty, c.Size), PixelFormat.Format32bppArgb); BitmapData d, e; var a = Get(r, out d, ImageLockMode.ReadWrite); using (var kk = k.Clone(new Rectangle(Point.Empty, k.Size), PixelFormat.Format32bppArgb)) { var b = Get(kk, out e, ImageLockMode.ReadOnly); for (int i = 0; i < a.Length; i += 4) a[i + 3] = b[i]; kk.UnlockBits(e); } Marshal.Copy(a, 0, d.Scan0, a.Length); r.UnlockBits(d); return r; } }
  public static void Split(Bitmap all, out Bitmap colours, out Bitmap cover) { BitmapData d, e, f; var a = Get(all, out d, ImageLockMode.ReadOnly); all.UnlockBits(d); colours = new Bitmap(all.Width, all.Height, PixelFormat.Format32bppArgb); cover = new Bitmap(all.Width, all.Height, PixelFormat.Format32bppArgb); var b = Get(colours, out e, ImageLockMode.ReadWrite); var c = Get(cover, out f, ImageLockMode.ReadWrite);
    for (int i = 0; i < a.Length; i += 4) { for (int k = 0; k < 3; k++) { b[i + k] = a[i + 3] == 0 ? (byte)0 : a[i + k]; c[i + k] = a[i + 3]; } b[i + 3] = c[i + 3] = 255; } Marshal.Copy(b, 0, e.Scan0, b.Length); Marshal.Copy(c, 0, f.Scan0, c.Length); colours.UnlockBits(e); cover.UnlockBits(f); }
}
'@
$all=[Px]::Join("$Dir\menu.png","$Dir\menu-alpha.png"); $g=[Drawing.Graphics]::FromImage($all)
$g.InterpolationMode='HighQualityBicubic'; $g.PixelOffsetMode='HighQuality'
function Put($image,$x,$y,$w,$h,$from,[bool]$clear=$true) { if($clear){$g.CompositingMode='SourceCopy';$g.FillRectangle([Drawing.Brushes]::Transparent,$x,$y,$w,$h)}; $g.CompositingMode='SourceOver'; if(-not $from){$from=New-Object Drawing.Rectangle 0,0,$image.Width,$image.Height}; $g.DrawImage($image,(New-Object Drawing.Rectangle $x,$y,$w,$h),$from,'Pixel') }
foreach($c in @(1,1266,16),@(3,1266,282)) { $i=[Drawing.Bitmap]::FromFile("$Dir\p-corner$($c[0]).png"); Put $i $c[1] $c[2] 110 110 $null $false }
Put ([Drawing.Bitmap]::FromFile("$Dir\p-title.png")) 216 1080 900 144
foreach($n in 0..2){ Put ([Drawing.Bitmap]::FromFile("$Dir\p-gem$n.png")) (156*$n) 1236 144 240 }
Put ([Drawing.Bitmap]::FromFile("$Dir\p-emblem.png")) 480 1248 240 240 (New-Object Drawing.Rectangle 92,112,840,840)
$c=$null;$k=$null;[Px]::Split($all,[ref]$c,[ref]$k); $c.Save("$Dir\m-colours.png"); $k.Save("$Dir\m-cover.png"); 'm-colours.png and m-cover.png done'
