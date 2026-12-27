from PIL import Image,ImageOps
from pathlib import Path
p=Path(__file__).resolve().parent.parent/'UnityProject/Assets/Resources/PBR'
for rough in p.glob('*_Rough.jpg'):
 key=rough.name.split('_Rough.')[0]
 smooth=ImageOps.invert(Image.open(rough).convert("L"))
 ao=Image.open(p/(key+'_AO.jpg')).convert("L")
 black=Image.new("L",ao.size,0)
 Image.merge("RGBA",(black,ao,black,smooth)).save(p/(key+'_Mask.png'),compress_level=2)

