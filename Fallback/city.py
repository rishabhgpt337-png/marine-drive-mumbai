"""Waterfront architecture, signage, street activity and traffic."""
from math import sin, cos, floor
import random, builtins
from pathlib import Path
from panda3d.core import CardMaker,NodePath,Point2,TexturePool,Filename,SamplerState
from geo import box,cyl,node,batch,at,heading,length

PAINT='ebd199 e0ba9a c7cfbf e8cbab ccc8b9 e2d5ae b2c9bc e5bf82 aac9c5 b99179 cead81 ccb29d c4b394 dedfc3 d6b793 e8d8bf'.split()
TRIM='f9edd6 e4dbca e2d6c3 fff6da'.split()
BANDS='964338 8c5730 5a7372 266364 9f7125 695945 64686f'.split()
GLASS='405460 33424c 506a78 30424c 495961 303d48 29353c'.split()
BLACK='202329'
GREY='797d7e'

def blocked(s,x,r=.4):
    """Quick frontage and service street collision test in road coordinates."""
    if x<14-r:
        return False
    q=s%144
    if q<8 or q>136:
        return x>76-r
    d=abs((q-8)%32-16)
    if q>72 and q<98 and int(s//144)%2==0 and abs(q-93)<2.16+r and 11.13-r<x<12.9+r:return True
    return (d<14+r and 15.6-r<x<37.2+r) or (d<13+r and 48-r<x<75+r) or x>76-r

def sign(root,tex,slot,y):
    if not tex: return
    maker=CardMaker('sign')
    maker.setFrame(-5.45,5.45,-.66,.66)
    u=(slot%2)*.5
    v=1-(slot//2+1)/8
    maker.setUvRange(Point2(u+.002,v+.003),Point2(u+.498,v+.122))
    card=root.attachNewNode(maker.generate())
    card.setH(-90)
    card.setPos(5.54,y,3.43)
    card.setTexture(tex)
    card.setLightOff()

def frontage(seed,tex):
    rng=random.Random(seed+700)
    pick=rng.choice
    b=NodePath('Coastal apartments')
    lights=NodePath('Occupancy')
    fine=NodePath('Balcony railings')
    wall=PAINT[seed%len(PAINT)]
    accent=pick(BANDS)
    trim=pick(TRIM)
    floors=pick([4,5,5,6,6,7])
    h=4.1+3.08*floors
    curved=seed%3!=1
    x=7.
    box(b,(x+10,0,h*.5),(20,28,h),wall)
    box(b,(x+10,0,h),(20.86,28.86,.52),trim)
    box(b,(x+6,3,h+1.7),(5,6,3.4),wall)
    box(b,(x+6,3,h+3.37),(5.4,6.4,.28),trim)
    for offset in (-9,-5):
        cyl(b,(x+6,offset,h+1.24),(3.38,3.38,2.42),BLACK)
        cyl(b,(x+6,offset,h+2.42),(3.45,3.45,.18),GREY)
    box(b,(x+6,1,h+5),(.09,.09,4),GREY)
    box(b,(x-.44,0,h*.5+.5),(1.1,3.69,h+1.02),trim)
    for k in (-1,0,1):
        box(b,(x-1.06,.79*k,h*.5+1),(.27,.34,h+2.4-1.5*abs(k)),accent)
    for k in range(floors):
        z=4.1+k*3.08
        box(b,(x-.31,0,z),(1.52,28.4,.27),trim)
        box(b,(x-.75,0,z-.16),(.26,28.3,.1),accent)
        for direction in (-1,1):
            y=direction*10.68
            if curved:
                cyl(b,(x+1.03,y,z),(6.76,6.76,.31),trim)
                cyl(b,(x+1.03,y,z+.52),(6.51,6.51,.82),wall)
                cyl(b,(x+1.03,y,z+.91),(6.68,6.68,.16),accent)
                cyl(fine,(x+1.03,y,z+1.07),(6.44,6.44,.08),trim)
            else:
                box(b,(x-1,y,z),(2.3,6.51,.31),trim)
                box(b,(x-2,y,z+.46),(.21,6.51,.83),wall)
                box(b,(x-2,y,z+.96),(.28,6.51,.18),accent)
            for j in range(4):
                p=direction*(3.19+2.96*j)
                pane=lights if rng.random()<.31 else b
                glass=pick(['ffeac0','ffe5aa','e6be87']) if pane==lights else pick(GLASS)
                box(pane,(x-.09,p,z+1.51),(.18,2.2,1.91),glass)
                box(fine,(x-.22,p,z+1.52),(.1,.091,1.91),trim)
                box(fine,(x-.33,p,z+2.54),(.7,2.5,.17),trim)
                if j<2 and rng.random()<.39:
                    box(fine,(x-.43,p,z+.54),(.72,.95,.71),'c7c5ba')
                    box(fine,(x-.8,p,z+.54),(.04,.63,.45),GREY)
            for j in range(5):
                box(b,(x+2.1+j*3.85,14*direction,z+1.6),(2.2,.2,1.8),pick(GLASS))
            box(fine,(x-1.08,direction*4.77,z+1.01),(.074,5.85,.084),BLACK)
            for j in range(9):
                box(fine,(x-1.08,direction*(2+j*.69),z+.56),(.056,.057,.93),GREY)
    slot=rng.randrange(8)
    for direction in (-1,1):
        y=direction*7.83
        box(b,(x-.24,y,1.56),(.53,11.74,3.07),'364853')
        box(b,(x-.9,y,3.43),(.96,11.44,1.4),accent)
        sign(fine,tex,slot*2+int(direction<0),y)
        box(b,(x-.94,y,2.66),(2.29,11.8,.19),trim)
        for j in range(7):
            box(fine,(x-.56,direction*(2.4+1.81*j),1.34),(.26,.08,2.61),BLACK)
        box(fine,(x-.18,direction*13.84,h*.5),(.23,.24,h),GREY)
        box(fine,(x-.28,direction*13.86,1.48),(.8,.69,2.92),trim)
        box(fine,(x-.99,direction*7.85,.22),(1.51,11.7,.38),'868179')
        box(fine,(x-1.92,direction*7.85,.13),(.43,11.7,.22),'908e8a')
    box(b,(x-1.17,0,1.6),(.15,2.57,3.2),BLACK)
    box(b,(x-1.44,0,.21),(.79,3,.4),GREY)
    return batch(b), batch(fine), batch(lights)

def tower(seed):
    rng=random.Random(seed)
    pick=rng.choice
    b=NodePath('Nariman offices')
    lamps=NodePath('Tower windows')
    h=pick([33,38,42,51,65,71,77,95,102,115,78,90])
    wall=pick(TRIM+PAINT)
    glass=pick(GLASS)
    box(b,(52,0,h*.5),(25,26,h),wall)
    for j in range(1,int(h/3.3)):
        z=j*3.3
        box(b,(52,0,z),(25.32,26.32,2.17),glass)
        if rng.random()<.7:
            box(lamps,(39.16,rng.randrange(-9,10),z),(.12,rng.randrange(2,7),1.95),pick(['ffe3a3','cbd2d6','fff0cc']))
    for i in range(-12,13,3):
        box(b,(39.24,i,h*.5),(.45,.41,h),wall)
    box(b,(52,0,h+2.5),(12,12,5),GREY)
    box(b,(52,0,h+7.5),(.36,.36,8),BLACK)
    box(lamps,(52,0,h+11.5),(.77,.77,.66),'ff4e23')
    return batch(b),batch(lamps)

def crossing():
    b=NodePath('Crossing')
    for x in range(4,66,6): box(b,(x,0,.026),(3,.12,.02),'e7e3ce')
    for y in range(-6,7): box(b,(3,y,.044),(3,.51,.02),'ece9db')
    box(b,(67,0,.42),(1,17,.85),GREY)
    for y in range(-7,8,2): box(b,(66.47,y,.59),(.18,1,.31),'eab643')
    return batch(b)

def vehicle(body,bus=False):
    b=NodePath('Kaali Peeli' if body==BLACK else 'BEST' if bus else 'Sedan')
    w,l=(2.35,9) if bus else (1.77,4.27)
    box(b,(0,0,.73),(w,l,.88),body)
    box(b,(0,0,.41),(w+.05,l+.08,.18),'303239')
    if bus:
        box(b,(0,0,1.84),(w,l,1.87),body)
        box(b,(0,0,2),(w+.05,l+.05,1.17),'263645')
        box(b,(0,0,2.83),(w+.11,l+.05,.19),'ddd6ba')
        box(b,(0,0,1.23),(w+.08,l+.07,.19),'d39b37')
        for j in range(9):box(b,(0,-4.4+j*1.1,2),(w+.09,.08,1.22),BLACK)
    else:
        box(b,(0,-.19,1.31),(1.58,2.47,.63),'283747')
        roof='f4ba35' if body==BLACK else body
        box(b,(0,-.23,1.62),(1.68,2.49,.19),roof)
        box(b,(0,-.27,1.3),(1.63,.14,.57),BLACK)
        box(b,(0,1.59,1.07),(1.71,.81,.22),body)
        box(b,(0,l*.5,.79),(.89,.09,.23),BLACK)
        if body==BLACK:box(b,(0,.1,1.79),(.49,.22,.18),'f3b83a')
    for d in (-1,1):
        for i in (-1,1):
            cyl(b,(d*w*.46,i*l*.32,.36),(.73,.73,.24),'121316').setR(90)
            cyl(b,(d*w*.46,i*l*.32,.36),(.44,.44,.26),'a7a6a3').setR(90)
        box(b,(d*w*.36,l*.5,.84),(.39,.13,.23),'fff7df').setLightOff()
        box(b,(d*w*.36,-l*.5,.87),(.4,.13,.22),'f43a21').setLightOff()
        box(b,(d*w*.54,l*.21,1.19),(.28,.21,.16),body)
    box(b,(0,-l*.5,.53),(.46,.19,.16),'e7b140' if body==BLACK or bus else 'e6e2d5')
    cyl(b,(0,0,.031),(w*1.18,l*1.13,.005),'373739')
    cyl(b,(0,0,.035),(w*1.06,l*1.05,.002),'292a2c')
    return batch(b)

def walker(root,rng):
    pick=rng.choice
    skin=pick(['a76442','a57759','72462f','8a5b3c'])
    shirt=pick('772e2c 336777 c58d44 547890 e0c5ac e0a0a1 2e4546 98818c b49eab'.split())
    trouser=pick(['354256','574845','373435','2c3c43'])
    tr=node(root)
    torso=node(tr)
    box(torso,(0,0,1.15),(.41,.24,.61),shirt)
    box(torso,(0,0,1.56),(.22,.26,.33),skin)
    box(torso,(0,-.03,1.69),(.24,.26,.14),BLACK)
    box(torso,(0,.13,1.55),(.06,.055,.07),skin)
    cyl(torso,(0,0,.003),(.6,.57,.004),'988d7e')
    if rng.random()<.28:
        cyl(torso,(0,.04,1.754),(.3,.38,.045),shirt)
        cyl(torso,(0,-.016,1.783),(.25,.26,.082),shirt)
    if rng.random()<.21:
        box(torso,(0,-.188,1.16),(.34,.18,.49),trouser)
        for side in (-.15,.15):
            box(torso,(side,.116,1.29),(.045,.06,.348),trouser)
    batch(torso)
    limbs=[]
    for d in (-1,1):
        arm=node(tr,(d*.264,0,1.38))
        box(arm,(0,0,-.115),(.14,.21,.25),shirt)
        box(arm,(0,0,-.41),(.105,.12,.38),skin)
        leg=node(tr,(d*.108,0,.88))
        box(leg,(0,0,-.394),(.17,.2,.79),trouser)
        box(leg,(0,.048,-.81),(.18,.31,.12),BLACK)
        limbs.extend((batch(arm),batch(leg)))
    tr.setScale(rng.uniform(.9,1.07))
    return tr,limbs

def build(parent):
    rng=random.Random(871)
    texpath=Path(__file__).with_name('shops.png')
    texture=TexturePool.loadTexture(Filename.fromOsSpecific(str(texpath))) if texpath.is_file() else None
    if texture: texture.setMinfilter(SamplerState.FTLinearMipmapLinear)
    blocks=[frontage(seed,texture) for seed in range(10)]
    towers=[tower(seed) for seed in range(10)]
    junction=crossing()
    stop=NodePath('Seaward bus stop')
    for y in (-1.98,1.98):
        cyl(stop,(0,y,1.35),(.11,.11,2.7),GREY)
        cyl(stop,(-1.5,y,1.35),(.11,.11,2.7),GREY)
    box(stop,(-.75,0,2.71),(1.95,4.36,.19),'b63823')
    box(stop,(-.75,0,2.87),(1.85,4.21,.12),'ebbd62')
    box(stop,(0,0,1.41),(.12,3.92,1.9),'465963')
    box(stop,(-.37,0,.53),(.59,3.89,.13),'b6b5b1')
    batch(stop)
    wall=NodePath('Service wall')
    box(wall,(66.8,0,.8),(.54,32.48,1.61),'877762')
    box(wall,(66.8,0,1.66),(.75,32.48,.16),'dbcfb6')
    batch(wall)
    district=node(parent)
    district.setName('Marine Lines')
    detail=[]
    lamps=node(parent)
    lamps.setLightOff()
    for i in range(int(length/144)+1):
        if i:
            p=node(district,at(144*i,10))
            p.setH(heading(144*i))
            junction.instanceTo(p)
        for j in range(4):
            s=144*i+24+32*j
            if s+14>length:break
            row=node(district,at(s,10)); row.setH(heading(s))
            light=node(lamps,at(s,10)); light.setH(heading(s))
            f=node(row)
            wall.instanceTo(row)
            if j==2 and i%2==0:stop.instanceTo(node(f,(2.76,5,.1)))
            a,b,c=blocks[(7*i+3*j)%len(blocks)]
            a.instanceTo(row); b.instanceTo(f); c.instanceTo(light)
            t=node(row); u=node(light)
            for tr in (t,u):tr.setSz(1 if s<770 else .47+(i+j)%4*.077)
            m,n=rng.choice(towers);m.instanceTo(t);n.instanceTo(u)
            detail.append((s,row,f,light))
            box(district,at(s,27,.048),(33.99,31.97,.09),'9c9b90').setH(heading(s))
            box(district,at(s,10.28,.097),(.55,31.99,.19),'c9c7b7').setH(heading(s))
    models=[vehicle(c,c=='af3429') for c in [BLACK,BLACK,'af3429','d8d7cd','36576a','99332a','919fa8']]
    traffic=[]
    for direction in (-1,1):
        for i in range(int(length/80)):
            tr=node(parent)
            idx=rng.randrange(len(models));models[idx].instanceTo(tr)
            traffic.append([tr,i*80+rng.uniform(0,22),direction,4.6 if idx==2 else 2.16,0])
    crowd=[]
    for i in range(int(length/24)):
        tr,limbs=walker(parent,rng)
        crowd.append([tr,limbs,rng.uniform(0,length),rng.uniform(-16.93,-13.2),rng.choice((-1,1))*rng.uniform(.95,1.68)])
    last=[-9999]
    def update(dt,s,night):
        lamps.setColorScale(.21+.86*night,.28+.77*night,.43+.59*night,1)
        if abs(last[0]-s)>6:
            for d,row,f,light in detail:
                if abs(d-s)<790:row.show();light.show()
                else:row.hide();light.hide()
                if abs(d-s)<125:f.show()
                else:f.hide()
            last[0]=s
        base=getattr(builtins,'base',None)
        cam=base.cam.getPos(parent) if base and base.cam else None
        for car in traffic:
            tr,d,direction,half,v=car
            cruise=12.6 if direction==1 else 11.3
            if abs(d-s)>390:
                tr.hide();car[1]=(d+direction*cruise*dt)%length; car[4]=cruise
                continue
            target=cruise
            p=at(d,-4.95*direction)
            if cam is not None and abs(s-d)<32 and (s-d)*direction>-1:
                front=at(s,-4.95*direction)
                if (front-cam).lengthSquared()<13:
                    target=min(target,max(0,(abs(s-d)-half-3)*.85))
            for other in traffic:
                if other[2]!=direction:continue
                ahead=(other[1]-d)*direction
                if 0<ahead<24:
                    target=min(target,max(0,(ahead-half-other[3]-2)*1.15))
            v=max(v-9*dt,min(target,v+2.9*dt))
            car[4]=v; car[1]=(d+direction*v*dt)%length
            tr.show();tr.setPos(p);tr.setH(heading(d)+(180 if direction<0 else 0))
        for person in crowd:
            tr,limbs,d,x,v=person
            person[2]=(d+v*dt)%length
            if abs(s-d)>109:tr.hide();continue
            tr.show();tr.setPos(at(d,x,.022));tr.setH(heading(d)+(180 if v<0 else 0))
            swing=24*sin(d*4.15)
            for limb,angle in zip(limbs,[swing,-swing,-swing,swing]):limb.setP(angle)
    update(0,60,0)
    return update
