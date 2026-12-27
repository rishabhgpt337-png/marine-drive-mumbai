Add-Type -AssemblyName System.Drawing
$image = [Drawing.Bitmap]::new(1024,1024)
$g = [Drawing.Graphics]::FromImage($image)
$g.TextRenderingHint = [Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$shops = @('ARABIAN CAFE','सागर उपहारगृह','SEA VIEW','मरीन ड्राइव्ह','IRANI BAKERY','चहा आणि नाश्ता','MALABAR OPTICS','मुंबई दर्शन','LOTUS CHEMIST','औषधालय','BOMBAY STORES','पुस्तक घर','COAST COFFEE','नारळ पाणी','MARINE LINES','गिरगाव चौपाटी')
$colors = @('803628','205051','203045','91321E','326277','475347','A34F23','154769')
$fmt = [Drawing.StringFormat]::new()
$fmt.Alignment='Center'
$fmt.LineAlignment='Center'
for($i=0; $i -lt 16; $i++){
 $x=512*($i%2)
 $y=64*[math]::Floor($i/2)
 $bg=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$colors[[math]::Floor($i/2)]))
 $g.FillRectangle($bg,$x,$y,512,64)
 $font=[Drawing.Font]::new($(if($i%2){'Nirmala UI'}else{'Arial'}),38,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $g.DrawString($shops[$i],$font,[Drawing.Brushes]::Cornsilk,[Drawing.RectangleF]::new($x,$y,512,64),$fmt)
}
$palette='22232A 40464B 6F7470 90948D C4C5BA EBE5CF 254052 516577 703322 A88564 5E3B2A EAB643 922823 315C51 404E29 728442 D1B592 E2CEAB C7C9B6 D6AB93 CCC8BA C1B89C B2C9BC E5C490 88A4A0 BD8D77 CBAC80 CEBBAC C3B69E D3D4BC D1B58D E7DEC9 E9C481 FADFAA FFF8CF FFB755 EDEADA EE441B EEA025 BDD6DE 23242B 962E1D 184462 F2EDE1 385859 D8C3A7 E1AD35 C4C8DA D5873B DE6C7E 408297 B7A26E 295252 5B7484 9F5241 E6CBAF 5B3D2F 6A5643 442F25 34435F 777071 886552 AE8869 0F191D' -split ' '
$rand=[Random]::new(38)
for($i=0;$i -lt $palette.Count;$i++){
 $x=64*($i%16)
 $y=512+64*[math]::Floor($i/16)
 $color=[Drawing.ColorTranslator]::FromHtml('#'+$palette[$i])
 $g.FillRectangle([Drawing.SolidBrush]::new($color),$x,$y,64,64)
 if($i -ge 32){continue}
 for($a=0;$a -lt 64;$a++){
   $streak=$rand.Next(0,14)
   for($b=0;$b -lt 64;$b++){
    $d=$rand.Next(-6,6)-[int]($streak*[math]::Exp(-$b/15))
    $image.SetPixel(($x+$a),($y+$b),[Drawing.Color]::FromArgb(($color.R+$d),($color.G+$d),($color.B+$d)))
   }
 }
}
$image.Save((Join-Path $PSScriptRoot '../UnityProject/Assets/Resources/CityAtlas.png'),[Drawing.Imaging.ImageFormat]::Png)
