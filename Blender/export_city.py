"""Serialize original geometry recipes from the game for Blender's Python environment."""
import json, sys
from pathlib import Path
root = Path(__file__).resolve().parent
sys.path.insert(0,str(root.parent/'Fallback'))
import city

class Model(list):
    def __init__(self,name):
        super().__init__()
        self.name = name

class Object(dict):
    def setR(self,angle): self['roll'] = angle
    def setLightOff(self): self['lamp'] = True

def part(kind):
    def make(model,pos,size,color):
        o = Object(kind=kind,pos=pos,size=size,color=color)
        model.append(o)
        return o
    return make

city.box = part('box')
city.cyl = part('cylinder')
city.NodePath = Model
city.batch = lambda model:model
groups=[]
for seed in [0,1,3]:
    for model in city.frontage(seed,None):
        groups.append((model.name, (0,32*seed if seed<2 else 64,0),model))
for model in city.tower(3):
    groups.append((model.name,(0,0,0),model))
for name,body,pos in [('Kaali Peeli',city.BLACK,(0,0,0)),('BEST Bus','af3429',(-4,0,0)),('Saloon','36576a',(-8,0,0))]:
    groups.append((name,pos,city.vehicle(body,body=='af3429')))
(root/'templates.json').write_text(json.dumps(groups,separators=(',',':')),encoding='utf8')
