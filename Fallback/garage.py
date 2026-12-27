"""Kestrel GT and Krait 1000 procedural bodies. Dimensions in metres.
Section coordinates in coachwork routines use (width, height, length).
V converts to Panda's +Y forward system.
"""
from panda3d.core import (Vec3, Geom, GeomVertexData, GeomVertexFormat,
    GeomVertexWriter, GeomTriangles, GeomNode, TextNode, BitMask32)
from math import pi, sin, cos, sqrt, atan2, degrees, copysign, hypot
from geo import box, cyl, node, batch, color

rubber, trim, alloy = '11151b', '252831', 'b3bec8'
panel, leather, accent = '07101d', '3a3d45', 'd99540'
white, red = 'f0f7ff', 'ff391e'

def V(x,y,z): return Vec3(x,z,y)
def Box(p,mat,x,y,z,w,h,d,a=0,b=0,c=0):
    t=box(p,V(x,y,z),V(w,h,d),mat)
    t.setHpr(-b,-a,-c)
    return t

def Rod(p,mat,a,b,diameter):
    d=b-a
    result=cyl(p,(a+b)*.5,(diameter,diameter,d.length()),mat)
    result.setHpr(degrees(atan2(-d.x,d.y)),degrees(atan2(d.z,hypot(d.x,d.y)))-90,0)
    return result

def Hull(p,mat,x,power,*sections):
    n=40
    v=GeomVertexData('coachwork',GeomVertexFormat.getV3n3c4(),Geom.UHStatic)
    w=GeomVertexWriter(v,'vertex')
    k=GeomVertexWriter(v,'normal')
    col=GeomVertexWriter(v,'color')
    tri=GeomTriangles(Geom.UHStatic)
    def shape(q):
        return copysign(abs(q)**power,q)
    verts=[]
    for z,y,width,height in sections:
        for i in range(n):
            a=i*2*pi/n
            verts.append(V(x+width*shape(cos(a)),y+height*shape(sin(a)),z))
    for j in range(len(sections)):
        for i in range(n):
            idx=j*n+i
            pt=verts[idx]
            across=verts[j*n+(i+1)%n]-verts[j*n+(i-1)%n]
            along=verts[min(idx+n,len(verts)-n+i)]-verts[max(i,idx-n)]
            normal=along.cross(across).normalized()
            w.addData3(pt)
            k.addData3(normal)
            shine=.17*max(0,1-abs(normal.z-.64)*10)
            diffuse=.63+.37*max(0,normal.z)
            rgb=color(mat)[:3]
            col.addData4(*(min(1,c*diffuse+shine) for c in rgb),1)
            if j:
                a,b=idx-n,(j-1)*n+(i+1)%n
                tri.addVertices(a,a+n,b)
                tri.addVertices(a+n,b+n,b)
    end=len(verts)-n
    for i in range(1,n-1):
        tri.addVertices(0,i,i+1)
        tri.addVertices(end,end+i+1,end+i)
    g=Geom(v)
    g.addPrimitive(tri)
    m=GeomNode('coachwork')
    m.addGeom(g)
    return p.attachNewNode(m)


class RearView:
    """A single cropped rear camera feeds the three mirrors, at a reduced refresh rate."""
    def __init__(self,parent,bike):
        self.parts=[]
        self.parent=parent
        self.bike=bike
        self.buffer=None
        self.enabled=True
        self.elapsed=1

    def glass(self,anchor,x,y,z,width,height,crop):
        # Rounded octagonal visor. Horizontal UV reversal gives a mirror image.
        v=GeomVertexData('mirror',GeomVertexFormat.getV3t2(),Geom.UHStatic)
        w=GeomVertexWriter(v,'vertex')
        uv=GeomVertexWriter(v,'texcoord')
        tri=GeomTriangles(Geom.UHStatic)
        lo,hi,bot,top=crop
        a=.18*height/width
        for u,s in ((a,0),(1-a,0),(1,.18),(1,.82),(1-a,1),(a,1),(0,.82),(0,.18)):
            w.addData3(V(x+(u-.5)*width,y+(s-.5)*height,z))
            uv.addData2(hi-u*(hi-lo),bot+s*(top-bot))
        for i in range(1,7):tri.addVertices(0,i,i+1)
        g=Geom(v)
        g.addPrimitive(tri)
        m=GeomNode('mirror')
        m.addGeom(g)
        np=anchor.attachNewNode(m)
        np.setColor(.35,.45,.53,1)
        np.setLightOff(1)
        np.setFogOff()
        self.parts.append(np)

    def setup(self):
        from direct.showbase import ShowBaseGlobal
        from panda3d.core import PerspectiveLens
        base=getattr(ShowBaseGlobal,'base',None)
        if not base or not base.win:
            self.enabled=False
            return
        self.buffer=base.win.makeTextureBuffer('Rear camera',256,96)
        if not self.buffer:
            self.enabled=False
            return
        self.buffer.setSort(-60)
        self.buffer.setClearColor((.45,.58,.69,1))
        lens=PerspectiveLens()
        lens.setFov(108,39)
        lens.setNearFar(.15,210)
        self.camera=base.makeCamera(self.buffer,lens=lens,scene=base.render)
        self.camera.reparentTo(self.parent)
        self.camera.setPos(0,-1.15 if self.bike else -2.26,1.17)
        self.camera.setHpr(180,-4,0)
        self.render=base.render
        for glass in self.parts:
            glass.setTexture(self.buffer.getTexture())
            glass.setColor(.82,.91,.98,1)

    def tick(self,active,dt):
        if not self.enabled:return
        if active and self.buffer is None:self.setup()
        if not self.buffer:return
        self.elapsed+=dt
        refresh=active and self.elapsed>=1/({720:12,900:16}.get(getattr(base,'quality',720),22))
        self.buffer.setActive(refresh)
        if not refresh:return
        self.elapsed=0
        # Override the screen-space sky shader's view basis for the reflected view.
        from panda3d.core import NodePath
        from math import tan,radians
        view=NodePath('reflected view')
        q=self.camera.getQuat(self.render)
        view.setShaderInput('eye',self.camera.getPos(self.render),100)
        view.setShaderInput('rightv',q.getRight()*tan(radians(54)),100)
        view.setShaderInput('upv',q.getUp()*tan(radians(19.5)),100)
        view.setShaderInput('forward',q.getForward(),100)
        self.camera.node().setInitialState(view.getState())

def make(parent,bike):
    mirrors=RearView(parent,bike)
    paint='1cb984' if bike else 'de3421'
    eye=node(parent,V(0,1.34,-.36) if bike else V(.38,1.126,-.33))
    shell=node(parent)
    lamps={key:node(parent) for key in ('head','stop','left','right')}
    front,rear,left,right='fefbea','eb2311','ff910d','ff910d'
    for lamp in lamps.values(): lamp.setLightOff(1)
    wiper=None
    if not bike:
        Hull(shell,paint,0,.48,(-2.2,.46,.79,.225),(-2.07,.48,.929,.289), (-1.49,.498,.974,.355),(-.85,.478,.95,.344),(-.728,.23,.916,.115),(.408,.23,.891,.115),(.491,.46,.912,.326), (1.31,.438,.957,.298),(1.97,.366,.903,.23),(2.19,.332,.77,.165))
        Hull(shell,trim,0,.45,(-1.79,.78,.81,.045),(-.92,.986,.765,.28),(-.87,1,.77,.29))
        Hull(shell,paint,0,.6,(-1.28,1.163,.714,.036),(-.82,1.312,.744,.057),(-.36,1.34,.72,.051),(.24,1.307,.71,.034))
        Box(shell,rubber,0,.393,-.211,1.61,.136,1.344)
        Box(shell,trim,0,.594,.427,1.66,.31,.238)
        Box(shell,trim,0,.57,-.145,.275,.263,.89)
        Box(shell,leather,0,.709,-.296,.245,.05,.513)
        Rod(shell,alloy,V(0,.655,.116),V(0,.738,.116),.026)
        Rod(shell,rubber,V(0,.733,.116),V(0,.789,.116),.051)
        for s in (-1,1):
            Box(shell,paint,s*.867,.48,-.144,.13,.544,1.478)
            Box(shell,leather,s*.799,.585,-.144,.044,.307,1.478)
            Box(shell,trim,s*.38,.482,-.411,.437,.17,.531)
            Box(shell,rubber,s*.773,.566,-.19,.106,.06,.496)
        Box(shell,trim,0,1.279,-.318,1.42,.023,1.084)
        Box(shell,rubber,0,.15,.05,1.74,.083,4.26)
        Box(shell,panel,0,.321,2.191,1.33,.19,.035)
        Box(shell,trim,0,.199,2.145,1.818,.044,.158)
        for i in range(-7,8): Box(shell,trim,i*.078,.319,2.212,.016,.174,.022)
        Box(shell,panel,0,.551,-2.206,1.55,.141,.027)
        Box(lamps["stop"],rear,0,.59,-2.226,1.436,.018,.012)
        Box(shell,white,0,.389,-2.207,.434,.105,.009)
        for s in (-1,1):
            Box(shell,panel,.704*s,.86,.227,.139,.062,.024)
            for j in range(4): Box(shell,alloy,.704*s,.843+j*.011,.213,.13,.002,.008)
        Box(shell,trim,0,.79,.547,1.788,.224,.542)
        Box(shell,leather,0,.828,.406,1.691,.126,.288)
        Box(shell,alloy,0,.817,.26,1.656,.009,.012)
        Box(shell,paint,0,.829,.255,1.656,.007,.012)
        Box(shell,panel,0,.868,.249,.319,.131,.019,9)
        for j in range(5): Box(shell,red if j==0 else trim,-.12+j*.06,.906,.229,.047,.009,.005)
        for j in range(3): Rod(shell,alloy,V(-.081+j*.081,.796,.236),V(-.081+j*.081,.796,.215),.046)
        center=node(parent,V(0,1.211,.405))
        center.setHpr(13,-3,0)
        Box(center,rubber,0,0,0,.23,.077,.026)
        mirrors.glass(center,0,0,-.014,.218,.066,(.18,.82,.22,.77))
        Rod(shell,trim,V(0,1.231,.43),V(0,1.31,.33),.019)
        for s in (-1,1):
            Hull(shell,paint,.738*s,.92,(.45,.633,.144,.093),(1.24,.593,.216,.222),(1.68,.545,.194,.214),(2.078,.509,.129,.081))
            Box(shell,panel,s*.697,.531,2.085,.281,.095,.067,15,s*15)
            Box(lamps["head"],front,s*.697,.55,2.11,.226,.023,.038,15,s*15)
            Box(lamps["left" if s<0 else "right"],left if s<0 else right,s*.758,.504,2.103,.124,.018,.024,15,s*15)
            Box(lamps["stop"],rear,s*.651,.552,-2.222,.266,.033,.019)
            Rod(shell,alloy,V(s*.574,.242,-2.269),V(s*.574,.242,-2.04),.113)
            Rod(shell,rubber,V(s*.574,.242,-2.271),V(s*.574,.242,-2.25),.091)
            Rod(shell,paint,V(s*.858,.75,.882),V(s*.692,1.31,.193),.098)
            Rod(shell,trim,V(s*.817,.77,.867),V(s*.672,1.294,.183),.079)
            Rod(shell,trim,V(s*.693,1.294,.19),V(s*.72,1.291,-.86),.066)
            Rod(shell,paint,V(s*.729,1.29,-.786),V(s*.891,.725,-.899),.14)
            Box(shell,trim,s*.854,.76,-.14,.106,.146,1.735)
            Box(shell,alloy,s*.805,.79,-.14,.017,.009,1.63)
            Box(shell,trim,s*.38,.888,-.689,.49,.56,.146,10)
            Box(shell,leather,s*.38,1.155,-.75,.31,.232,.124)
            Box(shell,alloy,s*.949,.685,-.536,.031,.03,.16)
            Rod(shell,trim,V(s*.853,.793,.566),V(s*1.048,.897,.455),.045)
            side=node(parent,V(s*1.062,.913,.418))
            side.setH(s*22)
            Hull(side,paint,0,.48,(0,0,.114,.06),(.036,0,.124,.066),(.078,0,.112,.058),(.146,0,.038,.029))
            Box(side,rubber,0,0,0,.218,.107,.012)
            mirrors.glass(side,0,0,-.007,.206,.095,(.61,1,.21,.78) if s<0 else (0,.39,.21,.78))
            Box(shell,rubber,s*.56,.815,-1.708,.035,.235,.105)
        Box(shell,trim,0,.931,-1.782,1.816,.039,.206,6)
        column=node(parent,V(.38,.764,.172))
        column.setP(-18)
        wheel=node(column)
        steering=node(wheel)
        for i in range(48):
            a,b=i*pi/24,(i+1)*pi/24
            Rod(steering,accent if i in (11,12) else rubber,V(.173*cos(a),.171*sin(a),0),V(.173*cos(b),.171*sin(b),0),.033)
        for i in (-1,0,1):
            spoke=node(steering)
            spoke.setR(-i*83)
            Box(spoke,alloy,0,-.102,0,.041,.131,.017)
            Box(spoke,trim,0,-.097,-.012,.034,.117,.014)
            if i:
                for j in range(3):Box(spoke,leather,0,-.084-.019*j,-.023,.026,.014,.007)
        Rod(steering,trim,V(0,0,-.036),V(0,0,.036),.138)
        Rod(steering,alloy,V(0,0,-.038),V(0,0,-.036),.049)
        Rod(steering,panel,V(0,0,-.039),V(0,0,-.038),.043)
        Box(steering,accent,0,0,-.041,.018,.018,.003,0,0,45)
        arm=node(parent,V(.018,.923,.763))
        arm.setP(46)
        wiper=node(arm)
        Rod(wiper,rubber,V(0,0,0),V(.72,0,0),.012)
        Box(wiper,trim,.472,0,0,.566,.019,.019)
    else:
        Hull(shell,trim,0,.62,(-.72,.71,.134,.047),(-.49,.607,.132,.088),(-.16,.482,.185,.267),(.22,.492,.194,.275),(.379,.55,.134,.198))
        Hull(shell,paint,0,.64,(-.241,.789,.089,.05),(-.099,.844,.178,.135),(.059,.869,.193,.139),(.198,.862,.182,.133),(.31,.824,.101,.079))
        Hull(shell,paint,0,.72,(-1,.895,.053,.041),(-.755,.857,.153,.061),(-.491,.776,.138,.064),(-.185,.735,.139,.051))
        Hull(shell,rubber,0,.52,(-.793,.907,.097,.029),(-.648,.877,.135,.042),(-.489,.81,.148,.038),(-.234,.77,.12,.028),(-.17,.798,.106,.032))
        Hull(shell,paint,0,.89,(.473,.849,.226,.119),(.598,.865,.253,.176),(.772,.887,.183,.123),(.936,.897,.091,.024))
        Hull(shell,panel,0,.82,(.476,1.01,.179,.071),(.644,.992,.164,.085),(.871,.926,.089,.033))
        Rod(shell,alloy,V(0,.978,.091),V(0,1.016,.091),.128)
        Rod(shell,trim,V(0,1.012,.091),V(0,1.019,.091),.099)
        Box(shell,alloy,0,1.021,.09,.046,.004,.038)
        wheel=node(parent,V(0,1.016,.326))
        steering=node(wheel)
        Rod(steering,trim,V(-.22,0,0),V(.22,0,0),.042)
        Rod(steering,alloy,V(0,0,0),V(0,.027,0),.067)
        Rod(steering,panel,V(0,.026,0),V(0,.028,0),.041)
        for s in (-1,1):
            Hull(shell,paint,s*.17,.6,(-.29,.282,.034,.053),(-.128,.387,.041,.187),(.142,.498,.065,.291),(.326,.571,.058,.279),(.398,.738,.047,.104))
            Rod(shell,trim,V(.081*s,.431,-.096),V(.081*s,.318,-.737),.068)
            Rod(shell,alloy,V(.092*s,.387,-.201),V(.231*s,.387,-.201),.028)
            Rod(shell,alloy,V(.101*s,.324,.746),V(.101*s,.667,.55),.047)
            Rod(shell,accent,V(.101*s,.606,.589),V(.101*s,1.009,.341),.052)
            Rod(shell,trim,V(.141*s,.981,.666),V(.366*s,1.139,.547),.021)
            side=node(parent,V(s*.38,1.143,.507))
            side.setHpr(s*18,-5,s*9)
            Hull(side,trim,0,.55,(0,0,.081,.043),(.033,0,.084,.045),(.066,0,.038,.022))
            mirrors.glass(side,0,0,-.002,.144,.072,(.52,1,.16,.85) if s<0 else (0,.48,.16,.85))
            Box(lamps["head"],front,s*.112,.897,.849,.139,.036,.086,9,s*41,s*12)
            Box(lamps["left" if s<0 else "right"],left if s<0 else right,s*.382,1.147,.566,.101,.019,.026,0,-s*18)
            Rod(steering,rubber,V(s*.184,0,0),V(s*.363,0,0),.035)
            Rod(steering,alloy,V(s*.348,0,0),V(s*.363,0,0),.04)
            Rod(steering,alloy,V(s*.184,0,.025),V(s*.352,-.007,.061),.012)
            Box(steering,rubber,s*.178,.014,0,.049,.076,.066)
            Box(steering,red if s>0 else trim,s*.178,.047,-.025,.028,.019,.03,25)
            Rod(steering,alloy,V(s*.109,-.018,0),V(s*.109,.031,0),.058)
            Rod(steering,accent,V(s*.109,.03,0),V(s*.109,.035,0),.04)
            Rod(steering,trim,V(s*.109,.034,0),V(s*.109,.038,0),.017)
        Rod(shell,alloy,V(.166,.287,-.133),V(.186,.528,-.847),.115)
        Rod(shell,rubber,V(.186,.532,-.858),V(.186,.497,-.793),.09)
        Box(lamps["stop"],rear,0,.901,-1.005,.113,.031,.016)

    # Arms and riding gloves follow the steering assembly.
    wrists=node(wheel)
    for s in (-1,1):
        hand=node(wrists,V((.264 if bike else .174)*s,0 if bike else .029,0))
        if not bike: hand.setR(s*74)
        Box(hand,rubber,0,.015,-.016,.099,.052,.067,19)
        Box(hand,leather,0,.033,-.024,.085,.022,.055,19)
        Box(hand,accent,0,.035,-.041,.064,.007,.024,19)
        for i in range(4):
            x=(i-1.5)*.022
            Rod(hand,leather,V(x,.038,-.018),V(x,.024,.018),.023)
            Rod(hand,rubber,V(x,.024,.018),V(x,-.013,.022),.021)
        Rod(hand,trim,V(-s*.036,0,-.029),V(-s*.054,-.018,.012),.026)
        Rod(hand,rubber,V(0,.009,-.044),V(0,-.012,-.125),.084)
        Rod(hand,leather,V(0,-.007,-.091),V(.098*s,-.179,-.444) if bike else V(.14*s,.02,-.317),.104)
    batch(wrists)
    wrists.hide()
    batch(steering)
    tires=[]
    for sign in ([0] if bike else [-1,1]):
        for fore in (1,-1):
            pivot=node(parent,V(sign*.862,.329,(.733 if bike else 1.339)*fore))
            w=node(pivot)
            tires.append((pivot,w,fore))
            wid=(.067 if fore==1 else .087) if bike else .131
            Rod(w,rubber,V(-wid,0,0),V(wid,0,0),.658)
            for face in (-1,1) if bike else [sign]:
                ax=wid*face
                for mat,a,b,d in [(trim,.96,1.04,.511),(alloy,1.03,1.067,.464),
                                  (panel,1.065,1.09,.439),(trim,1.085,1.11,.331),
                                  (accent,1.11,1.22,.087)]:
                    Rod(w,mat,V(ax*a,0,0),V(ax*b,0,0),d)
                Box(pivot,paint,ax*1.13,0,-.143,.015,.122,.056)
                for k in range(10):
                    spoke=node(w,V(ax*1.152,0,0))
                    spoke.setP(k*36)
                    Box(spoke,trim if bike else alloy,0,.124,.012,.015,.192,.022,8)
            batch(w)
    # Right-hand drive, metric digital binnacle.
    dash=node(parent,V(0,1.067,.486) if bike else V(.38,.949,.346))
    dash.setP(-28 if bike else -15)
    dash.setScale(.64 if bike else 1)
    Box(dash,trim,0,0,.016,.325,.142,.079)
    Box(dash,panel,0,0,-.026,.303,.119,.008)

    dash.setLightOff(1)
    def label(x,y,size,text,ink):
        l=TextNode('instrument')
        l.setAlign(TextNode.ACenter)
        l.setTextColor(*color(ink))
        l.setText(text)
        t=dash.attachNewNode(l)
        t.setScale(size)
        t.setPos(x,-.034,y)
        return l
    speed=label(.005,-.028,.069,'0',white)
    gear=label(-.099,-.023,.045,'1','ffb453')
    label(.098,-.015,.019,'KM/H','9dc8dd')
    bars=[]
    for i in range(18):
        bars.append(Box(dash,red if i>14 else '71dde5',(i-8.5)*.015,.036,-.032,.012,.006+i*.00085,.001,0,0,-11))
    if not bike:
        # Compact navigation screen. Diagram follows the actual mapped coastline.
        from geo import pts
        screen=node(parent,V(0,.862,.226))
        screen.setLightOff(1)
        screen.setP(-9)
        xy=[(pt.x,pt.y) for pt in pts]
        xmin,ymin=min(x for x,y in xy),min(y for x,y in xy)
        xmax,ymax=max(x for x,y in xy),max(y for x,y in xy)
        def dot(x,y):return V(-.083+.062*(x-xmin)/(xmax-xmin),-.033+.060*(y-ymin)/(ymax-ymin),0)
        for i in range(10):
            Box(screen,'23303d',-.121+.011*i,-.006,.003,.001,.073,.001)
        for i in range(7):
            Box(screen,'23303d',-.071,-.042+.012*i,.003,.102,.001,.001)
        route=[dot(x,y) for x,y in xy[::10]]
        for a,b in zip(route,route[1:]): Rod(screen,'31cfe8',a,b,.003)
        Box(screen,'f3b04f',-.083,-.033,-.003,.007,.007,.002,0,0,45)
        def text(x,y,size,string,ink):
            l=TextNode('display')
            l.setAlign(TextNode.ACenter)
            l.setTextColor(*color(ink))
            l.setText(string)
            t=screen.attachNewNode(l)
            t.setScale(size)
            t.setPos(x,-.001,y)
        text(.064,.008,.019,'MARINE DRIVE','e8f6fd')
        text(.064,-.014,.014,'M U M B A I','66dbe7')
        text(.064,-.029,.01,'COASTAL ROUTE','9ba8b9')
        batch(screen)
    batch(shell)
    for lamp in lamps.values():batch(lamp)
    wheel.setPythonTag('ride',dict(bike=bike,mirrors=mirrors,speed=speed,gear=gear,bars=bars,gloves=wrists,
                        tires=tires,lights=lamps,wiper=wiper,phase=0,t=0))
    update(wheel,False,0,0,1,0)
    return eye,wheel

def update(wheel,active,speed_kmh,rpm,gear,dt,brake=False,lights=False,indicator=0,wipers=False):
    d=wheel.getPythonTag('ride')
    d['mirrors'].tick(active,dt)
    d['t']+=dt
    d['speed'].setText(str(round(abs(speed_kmh))))
    d['gear'].setText('R' if str(gear)=='-1' else str(gear))
    if active:d['gloves'].show()
    else:d['gloves'].hide()
    for i,bar in enumerate(d['bars']):
        s=1 if i<rpm/(775 if d['bike'] else 430) else .15
        bar.setColorScale(s,s,s,1)
    for pivot,tire,fore in d['tires']:
        tire.setP((tire.getP()-degrees(speed_kmh*dt/(3.6*.329)))%360)
        if fore>0:pivot.setH(wheel.getH() if d['bike'] else -wheel.getR()*.36)
    blink=d['t']%.85<.42
    for name,enabled in (('head',lights),('stop',brake),('left',indicator==-1 and blink),('right',indicator==1 and blink)):
        value=1.6 if enabled else .68 if name=='stop' and lights else .36
        d['lights'][name].setColorScale(value,value,value,1)
    if d['wiper'] is not None:
        if wipers or d['phase']>0:
            d['phase']+=dt*6
            if d['phase']>=2*pi:d['phase']=0
        d['wiper'].setR(-54*(1-cos(d['phase'])))

