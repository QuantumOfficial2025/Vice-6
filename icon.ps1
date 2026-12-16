# Encode the same PNG as a multi-resolution Windows application icon.
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.Drawing
$source=[Drawing.Image]::FromFile((Resolve-Path 'Vice-6-Discord.png'))
$sizes=16,20,24,32,40,48,64,96,128,256
$frames=@()
try{
 foreach($size in $sizes){
  $bmp=[Drawing.Bitmap]::new($size,$size)
  $g=[Drawing.Graphics]::FromImage($bmp)
  $buf=[IO.MemoryStream]::new()
  try{
   $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   $g.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality
   $g.DrawImage($source,0,0,$size,$size)
   $bmp.Save($buf,[Drawing.Imaging.ImageFormat]::Png)
   $frames+=,($buf.ToArray())
  }finally{$buf.Dispose();$g.Dispose();$bmp.Dispose()}
 }
}finally{$source.Dispose()}
$ico=[IO.BinaryWriter]::new([IO.File]::Create((Join-Path $pwd 'vice.ico')))
try{
 $ico.Write([uint16]0);$ico.Write([uint16]1);$ico.Write([uint16]$sizes.Count)
 $offset=6+16*$sizes.Count
 for($i=0;$i -lt $sizes.Count;$i++){
  $n=[byte]($sizes[$i]%256)
  $ico.Write($n);$ico.Write($n);$ico.Write([uint16]0)
  $ico.Write([uint16]1);$ico.Write([uint16]32)
  $ico.Write([int]$frames[$i].Length);$ico.Write([int]$offset)
  $offset+=$frames[$i].Length
 }
 foreach($data in $frames){$ico.Write([byte[]]$data)}
}finally{$ico.Dispose()}
