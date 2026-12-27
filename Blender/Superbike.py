"""Krait S4. Parametric supersport vehicle, authored in metres.
Run Blender in background mode with this script. Local coordinates are
(right, forward, up). Export converts to FBX -Z forward for Unity.
"""
import bpy, bmesh, os, math, sys
from math import sin,cos,pi,tau,sqrt
from mathutils import Vector as V
from pathlib import Path
root=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
bpy.context.preferences.filepaths.save_version=0
def c(v):return V((-v[0],-v[1],v[2]))
def material(name,hex,metal=0,rough=.43,emit=0):
    mat=bpy.data.materials.new(name+'_'+hex);mat.use_nodes=True
    color=tuple((v/255)**2.2 for v in bytes.fromhex(hex))+(1,)
    mat.diffuse_color=color;mat.roughness=rough;mat.metallic=metal
    shader=mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=color
    shader.inputs['Roughness'].default_value=rough
    shader.inputs['Metallic'].default_value=metal
    if emit:
        shader.inputs['Emission Color'].default_value=color
        shader.inputs['Emission Strength'].default_value=emit
    if name=='Paint':
        shader.inputs['Coat Weight'].default_value=.65
        shader.inputs['Coat Roughness'].default_value=.12
    if name=='Glass':shader.inputs['Alpha'].default_value=.19
    return mat
paint=material('Paint','00AE71',.55,.2)
dark=material('Paint','00674F',.45,.22)
lime=material('Stripe','BEF546',.15,.29)
carbon=material('Carbon','1E262A',.28,.38)
seat=material('Suede','22252B',.02,.78)
black=material('Rubber','101215',.02,.58)
tire=material('Tyre','222326',.01,.64)
rim=material('Rim','343B43',.74,.24)
silver=material('Alloy','BFC8CB',.85,.25)
steel=material('Steel','717C85',.72,.3)
brass=material('Titanium','988365',.68,.29)
gold=material('Anodized','F7B43F',.66,.21)
red=material('Caliper','E5322A',.34,.26)
leather=material('Leather','252630',.03,.5)
mirror=material('Mirror','829FB0',.78,.085)
light=material('Headlight','D7F5FF',.18,.18,.9)
rear=material('Taillight','FF2B1A',.2,.25,.8)
amber=material('Amber','FFA42C',.21,.29)
glass=material('Glass','425B6E',.1,.14)
screen=material('Screen','0D1B22',.02,.3)
white=material('Enamel','F1F1E9',.15,.32)
def obj(name,data=None):
    o=bpy.data.objects.new(name,data);sc.collection.objects.link(o);return o
def pivot(name,p=(0,0,0),parent=None):
    o=obj(name);o.empty_display_size=.02
    o.parent=parent;o.location=c(p)-(parent.matrix_world.translation if parent else V())
    bpy.context.view_layer.update()
    return o
base=pivot('KraitS4')
eye=pivot('Eye',(0,-.345,1.32),base)
inst=pivot('Instruments',(0,.439,1.04),base)
front=pivot('WheelF',(0,.715,.305),base)
back=pivot('WheelR',(0,-.715,.316),base)
bars=pivot('Steering',(0,.325,.93),base)
hands=pivot('Gloves',(0,.325,.93),bars)
def group(name,parent=base):
    global verts,faces,mids,mats,node,par
    verts=[];faces=[];mids=[];mats=[];node=name;par=parent
def face(mat,f):
    if mat not in mats:mats.append(mat)
    faces.append(f);mids.append(mats.index(mat))
def add(mat,v,f):
    idx=len(verts)
    verts.extend(v)
    for poly in f:face(mat,tuple(i+idx for i in poly))
def finish():
    mesh=bpy.data.meshes.new(node); org=par.matrix_world.translation
    mesh.from_pydata([c(v)-org for v in verts],[],faces)
    for m in mats:mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',mids)
    mesh.update()
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    for f in bm.faces:f.smooth=True
    for e in bm.edges:
        if len(e.link_faces)==2:e.smooth=e.calc_face_angle()<.69
    uv=bm.loops.layers.uv.new('SurfaceUV')
    for f in bm.faces:
        a=max(range(3),key=lambda i:abs(f.normal[i]))
        for l in f.loops:
            p=l.vert.co+org
            l[uv].uv=(.5+p[(a+1)%3]*.45,.5+p[(a+2)%3]*.45)
    bm.to_mesh(mesh);bm.free()
    o=obj(node,mesh);o.parent=par
def grid(m,rows,close=True,caps=True,loop=False):
    n=len(rows[0]);k=len(rows);f=[]
    for j in range(k if loop else k-1):
        for i in range(n if close else n-1):
            a=j*n;b=((j+1)%k)*n;t=(i+1)%n
            f.append((a+i,a+t,b+t,b+i))
    if caps and not loop:f.extend([tuple(range(n-1,-1,-1)),tuple(range(n*(k-1),n*k))])
    add(m,[p for row in rows for p in row],f)
def angles(n):return [tau*i/n for i in range(n)]
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def rod(m,p,q,r,n=12,r2=None,bevel=.0):
    p=V(p);q=V(q);d=(q-p).normalized()
    u=d.cross(Y if abs(d.y)<.88 else Z).normalized();v=d.cross(u)
    r2=r if r2 is None else r2
    rings=[(p,r),(q,r2)]
    if bevel:
        b=min(r*.4,r2*.4,(q-p).length*.3,bevel)
        rings=[(p,r-b),(p+d*b,r),(q-d*b,r2),(q,r2-b)]
    grid(m,[[a+(cos(t)*u+sin(t)*v)*radius for t in angles(n)] for a,radius in rings])
def pipe(m,points,r,n=9,closed=False):
    points=list(map(V,points));rows=[];u=None
    for i,p in enumerate(points):
        d=(points[(i+1)%len(points) if closed else min(i+1,len(points)-1)]-points[i-1 if closed else max(i-1,0)]).normalized()
        if u is None:u=d.cross(X if abs(d.x)<.92 else Y).normalized()
        v=d.cross(u).normalized();u=v.cross(d)
        rows.append([p+r*(u*cos(t)+v*sin(t)) for t in angles(n)])
    grid(m,rows,loop=closed)
def hoop(m,p,profile,n=48):
    grid(m,[[V(p)+V((x,r*sin(t),r*cos(t))) for x,r in profile] for t in angles(n)],loop=True)
def band(m,p,x,r,w,b,n=48):
    hoop(m,p,[(x-w/2,r-b/2),(x-w/2,r+b/2),(x+w/2,r+b/2),(x+w/2,r-b/2)],n)
def power(x,f):return math.copysign(abs(x)**f,x)
def hull(m,rows,n=24,pow=.72):
    # stations: distance, width radius, bottom, top, optional lateral center
    profile=[]
    for st in rows:
        s,w,lo,hi=st[:4];x=st[4] if len(st)>4 else 0
        profile.append([(x+w*power(cos(a),pow)*(1-.1*sin(a)),s,(hi+lo)/2+(hi-lo)/2*power(sin(a),pow)) for a in angles(n)])
    grid(m,profile)
def oval(m,p,w,l,h,n=12,f=.63):
    x,y,z=p
    hull(m,[(y+l*power(sin(a),f),w*cos(a)**f,z-h*cos(a)**f,z+h*cos(a)**f,x) for a in [-1.53,-1.17,-.65,0,.65,1.17,1.53]],n,f)
def plate(m,pts,shift,bevel=.03):
    pts=list(map(V,pts));off=V(shift);mid=sum(pts,V())/len(pts)
    grid(m,[[p.lerp(mid,b)+off*a for p in pts] for a,b in [(0,bevel),(.21,0),(.79,0),(1,bevel)]])
def xy(x,s,z):return V((x,s,z))
def wheel(frontwheel):
    s=.715 if frontwheel else -.715
    R=.305 if frontwheel else .316
    w=.06 if frontwheel else .095
    p=V((0,s,R))
    group('Radial front' if frontwheel else 'Radial rear',front if frontwheel else back)
    profile=[(-w*.91,.214),(-w,.242),(-w,.263),(-w*.9,R-.023),(-w*.67,R-.009),(-w*.34,R-.002),(0,R),(w*.34,R-.002),(w*.67,R-.009),(w*.9,R-.023),(w,.263),(w,.242),(w*.91,.214)]
    hoop(tire,p,profile,64)
    hoop(rim,p,[(-w*.94,.22),(-w*.94,.201),(-w*.65,.196),(w*.65,.196),(w*.94,.201),(w*.94,.22)],48)
    rod(rim,p-X*.058,p+X*.058,.038,18,bevel=.004)
    for q in (-1,1):
        band(lime,p,q*w*.944,.212,.002,.004)
        band(black,p,q*w*.99,.248,.003,.004)
        for t in angles(34):
            row=[]
            for j in [0,.32,.66,1]:
                a=t+.12*j+.08*(q<0)
                radius=R+.0001-.021*j*j
                row.append(p+V((q*w*(.09+j*.76),radius*sin(a),radius*cos(a))))
            pipe(black,row,.0024,4)
    for t in angles(5):
        for k in (-1,1):
            rads=[(.034,0,.014),(.075,.075,.012),(.127,.14+k*.085,.009),(.198,.21+k*.215,.008)]
            rows=[]
            for r,a,h in rads:
                d=V((0,sin(t+a),cos(t+a)));u=V((0,cos(t+a),-sin(t+a)))
                rows.append([p+d*r+u*(h*power(cos(b),.54))+X*(.018*power(sin(b),.57)) for b in angles(8)])
            grid(rim,rows)
    for q in ((1,-1) if frontwheel else (1,)):
        x=q*(.054 if frontwheel else .078);rr=.154 if frontwheel else .114
        band(silver,p,x,rr-.018,.005,.036)
        band(steel,p,x,rr-.04,.004,.009)
        for t in angles(8):
            radial=V((0,sin(t),cos(t)))
            rod(brass,p+X*x+radial*.027,p+X*x+radial*(rr-.04),.011,6,.007)
            a=p+X*x+radial*(rr-.036)
            rod(gold,a-X*.004,a+X*.004,.0055,9)
        for j,t in enumerate(angles(42)):
            a=p+X*x+V((0,sin(t),cos(t)))*(rr-.011-.013*(j%2))
            rod(black,a-X*.003,a+X*.003,.0031,6)
    if not frontwheel:
        band(brass,p,-.105,.109,.009,.015)
        for t in angles(8):
            rod(rim,p-X*.105,p-X*.105+V((0,sin(t),cos(t)))*.1,.012,6)
    finish()
wheel(True);wheel(False)
group('Twin spar chassis')
for q in (-1,1):
    p=lambda x,s,z:V((x*q,s,z))
    plate(rim,[p(.107,.34,.868),p(.146,.26,.874),p(.164,-.239,.574),p(.143,-.292,.382),p(.129,-.181,.364),p(.121,-.114,.547),p(.104,.34,.793)],(.029*q,0,0))
    rod(steel,p(.098,-.235,.458),p(.19,-.235,.458),.044,18,bevel=.005)
    rod(rim,p(.18,-.235,.458),p(.193,-.235,.458),.025,6)
    plate(steel,[p(.111,-.735,.339),p(.096,-.48,.435),p(.097,-.243,.483),p(.097,-.238,.349),p(.111,-.73,.29)],(.027*q,0,0))
    pipe(carbon,[p(.117,-.184,.53),p(.108,-.48,.772),p(.046,-.851,.89)],.022)
    pipe(rim,[p(.132,-.231,.441),p(.137,-.373,.39),p(.15,-.284,.317)],.015)
    rod(steel,p(.13,-.314,.349),p(.241,-.314,.349),.014,10,bevel=.003)
    rod(silver,p(.084,-.715,.316),p(.155,-.715,.316),.017,10)
    rod(steel,p(.139,-.715,.316),p(.159,-.715,.316),.024,6,bevel=.003)
# Roller chain
for j in [-1,1]:
    a=V((-.105,-.715,.316+j*.111));b=V((-.105,-.168,.399+j*.051))
    for i in range(25):
        p=a.lerp(b,i/25);v=a.lerp(b,(i+1)/25)
        rod(brass,p,v,.006,5)
        rod(steel,p-X*.008,p+X*.008,.004,6)
# rising rate monoshock
a=V((0,-.36,.438));b=V((0,-.233,.745))
rod(silver,a,b,.024,12)
pipe(gold,[a.lerp(b,i/96)+V((cos(i*.5),sin(i*.5),-.4*sin(i*.5)))*.036 for i in range(97)],.006,6)
finish()
group('Inline four and dry clutch')
hull(rim,[(-.22,.104,.25,.513),(-.115,.151,.207,.618),(.112,.151,.211,.64),(.217,.132,.377,.607)],14)
for q in (-1,1):
    p=lambda x,s,z:V((x*q,s,z))
    for s,z,r in [(-.049,.429,.112),(.111,.447,.066),(-.132,.524,.047)]:
        rod(steel,p(.126,s,z),p(.165,s,z),r,24,bevel=.009)
        rod(brass,p(.163,s,z),p(.18,s,z),r*.86,24,bevel=.006)
        rod(rim,p(.179,s,z),p(.184,s,z),r*.55,20,bevel=.003)
        for t in angles(8):
            v=p(.166,s+r*.92*sin(t),z+r*.92*cos(t));rod(silver,v,v+q*X*.004,.005,6)
    for i in range(7):
        rod(steel,p(.147,.026,.563+i*.012),p(.151,.178,.563+i*.012),.0038,6)
for x in [-.096,-.032,.032,.096]:
    pipe(brass,[(x,.19,.559),(x,.266,.536),(x,.277,.469),(x,.251,.301),(x,.197,.203),(x,.093,.168),(x*.45,-.136,.155)],.022)
pipe(brass,[(0,-.131,.159),(.076,-.234,.163),(.174,-.349,.223),(.191,-.457,.329)],.036)
rod(steel,(.18,-.368,.267),(.214,-.697,.498),.058,12,.092,.009)
rod(carbon,(.214,-.689,.493),(.214,-.729,.521),.092,12,.067,.006)
rod(black,(.214,-.727,.52),(.214,-.734,.526),.048,16)
finish()
group('Fuel cell and seat')
hull(paint,[(-.263,.072,.697,.771),(-.232,.111,.666,.802),(-.154,.138,.654,.843),(-.119,.166,.644,.887),(-.065,.185,.627,.934),(.029,.207,.645,.973),(.084,.203,.658,.981),(.149,.188,.701,.976),(.199,.147,.743,.955),(.239,.097,.771,.919),(.269,.064,.802,.867)],28,.81)
hull(carbon,[(-.261,.072,.761,.776),(-.154,.059,.816,.849),(-.119,.048,.872,.894),(-.065,.047,.924,.94),(.029,.063,.96,.979),(.084,.067,.969,.987),(.143,.066,.962,.984),(.209,.056,.934,.954),(.243,.045,.901,.92)],12,.68)
for radius,z,m in [(.054,.988,black),(.049,.99,silver),(.037,.992,carbon),(.022,.994,steel)]:
    rod(m,(0,.081,z-.004),(0,.081,z),radius,32)
for t in angles(7):rod(steel,(.043*cos(t),.081+.043*sin(t),.99),(.043*cos(t),.081+.043*sin(t),.992),.0026,6)
hull(carbon,[(-.942,.021,.912,.931),(-.865,.102,.843,.914),(-.705,.151,.753,.902),(-.568,.148,.666,.865),(-.426,.139,.615,.785),(-.241,.106,.608,.746),(-.115,.135,.635,.749)],20,.64)
hull(seat,[(-.624,.12,.804,.851),(-.561,.14,.769,.841),(-.516,.15,.747,.808),(-.441,.141,.707,.79),(-.325,.112,.71,.783),(-.241,.096,.721,.799),(-.19,.091,.756,.815)],22,.75)
hull(paint,[(-.979,.007,.926,.931),(-.943,.062,.901,.949),(-.874,.107,.869,.959),(-.758,.138,.824,.94),(-.668,.155,.782,.913),(-.569,.142,.739,.857)],24,.67)
hull(seat,[(-.876,.083,.921,.948),(-.815,.101,.911,.97),(-.715,.109,.887,.949),(-.651,.121,.846,.918),(-.626,.111,.832,.884)],16,.62)
for k in (-1,1):
    p=lambda x,s,z:V((x*k,s,z))
    pipe(rear,[p(.007,-.969,.924),p(.054,-.946,.921),p(.091,-.91,.914),p(.124,-.813,.893)],.008)
    pipe(lime,[p(.094,-.91,.927),p(.134,-.806,.893),p(.155,-.69,.852),p(.145,-.587,.792)],.003)
    pipe(steel,[p(.115,-.575,.762),p(.153,-.621,.549),p(.122,-.718,.768)],.011,7)
    rod(steel,p(.149,-.621,.55),p(.199,-.621,.55),.011)
    # knee friction patches
    plate(carbon,[p(.164,-.109,.746),p(.207,.035,.815),p(.21,.087,.792),p(.181,.064,.708),p(.132,-.148,.681)],(k*.007,0,0))
    pipe(lime,[p(.155,-.118,.857),p(.193,-.044,.88),p(.207,.024,.88),p(.207,.084,.882),p(.186,.141,.897)],.0026)
finish()
group('Forks and front brakes',bars)
for k in (-1,1):
    p=lambda x,s,z:V((x*k,s,z))
    for h1,h2,r,m in [(0,.072,.037,steel),(.077,.317,.022,silver),(.208,.237,.033,black),(.232,.267,.032,rim),(.263,.685,.031,gold),(.649,.691,.035,carbon),(.687,.708,.026,gold),(.706,.713,.012,steel)]:
        rod(m,p(.104,.715-.48*h1,.305+h1),p(.104,.715-.48*h2,.305+h2),r,16,bevel=.002)
    rod(steel,p(.049,.715,.305),p(.144,.715,.305),.019,16)
    rod(carbon,p(.141,.715,.305),p(.15,.715,.305),.016,6)
    rod(carbon,p(.091,.648,.394),p(.078,.567,.351),.027,10)
    oval(red,p(.075,.581,.369),.03,.042,.062,10)
    for z in [.345,.394]:
        rod(steel,p(.103,.577,z),p(.11,.577,z),.009,7)
    pipe(black,[p(.092,.585,.39),p(.113,.607,.54),p(.117,.543,.833),p(.174,.389,.93)],.005,6)
    # fender
grid(paint,[[V((x,.715+r*sin(t),.305+r*cos(t))) for x,r in [(-.073,.296),(-.074,.318),(-.049,.332),(0,.337),(.049,.332),(.074,.318),(.073,.296),(.03,.314),(-.03,.314)]] for t in [-1.08+i*.095 for i in range(21)]])
for k in (-1,1):
    plate(carbon,[(k*.071,.561,.589),(k*.071,.67,.618),(k*.071,.665,.501),(k*.071,.657,.443),(k*.071,.633,.45)],(k*.007,0,0))
finish()
group('Front cowl and ram air')
# Sculpted side fairings and intake openings.
for k in (-1,1):
    p=lambda x,s,z:V((x*k,s,z))
    def sheet(m,stations):
        rows=[]
        for s,li,xi,lo,xo,hi,xu,he,xe in stations:
            rows.append([p(xi,s,li),p(xo,s,lo),p(xu,s,hi),p(xe,s,he),p(xe-.011,s,he-.008),p(xu-.015,s,hi),p(xo-.018,s,lo+.007),p(xi-.007,s,li+.003)])
        grid(m,rows)
    sheet(paint,[
      (-.101,.572,.149,.58,.154,.6,.152,.613,.149),
      (.011,.553,.158,.588,.188,.666,.202,.708,.19),
      (.124,.532,.161,.611,.219,.738,.245,.812,.19),
      (.22,.484,.141,.564,.2,.752,.253,.899,.158),
      (.332,.397,.138,.514,.191,.769,.244,.958,.173),
      (.4,.411,.136,.513,.185,.772,.235,.979,.173),
      (.506,.661,.126,.706,.165,.785,.219,.998,.167),
      (.578,.691,.115,.751,.162,.821,.196,.966,.149),
      (.663,.738,.079,.77,.115,.851,.163,.913,.118),
      (.745,.783,.049,.793,.091,.838,.11,.874,.091),
      (.802,.811,.017,.817,.034,.839,.045,.852,.021)])
    sheet(carbon,[
      (-.204,.202,.13,.225,.151,.237,.153,.257,.15),
      (.012,.161,.113,.194,.177,.251,.188,.302,.156),
      (.163,.152,.101,.203,.181,.272,.193,.404,.168),
      (.317,.176,.108,.223,.183,.456,.201,.673,.189),
      (.407,.292,.109,.356,.181,.54,.207,.686,.187),
      (.452,.612,.155,.654,.199,.693,.213,.723,.199)])
    sheet(dark,[
      (-.26,.19,.101,.22,.146,.237,.148,.254,.14),
      (.027,.138,.089,.172,.175,.222,.187,.269,.173),
      (.215,.133,.091,.189,.187,.252,.197,.391,.177),
      (.328,.175,.091,.208,.194,.314,.203,.512,.184),
      (.384,.256,.103,.288,.184,.435,.203,.484,.195)])
    plate(black,[p(.194,.043,.557),p(.234,.155,.661),p(.257,.311,.745),p(.247,.416,.749),p(.219,.355,.655),p(.204,.285,.596)],(.009*k,0,0))
    for j in range(3):
        a=.216+.042*j
        plate(steel,[p(.25,a,.689+j*.019),p(.251,a+.009,.7+j*.019),p(.227,a+.03,.614+j*.018),p(.222,a+.011,.61+j*.018)],(.004*k,0,0))
    pipe(lime,[p(.172,-.038,.609),p(.23,.107,.706),p(.261,.218,.761),p(.255,.35,.788),p(.222,.493,.816),p(.178,.609,.862)],.0043)
    plate(lime,[p(.215,.186,.316),p(.215,.26,.379),p(.216,.345,.537),p(.214,.304,.434)],(.002*k,0,0))
    for j in range(2):
        plate(carbon,[p(.187,.47,.714-j*.041),p(.256,.482,.716-j*.041),p(.282,.615,.751-j*.041),p(.18,.648,.765-j*.041)],(0,0,.009))
    # Angular DRL within dark optical housing
    plate(black,[p(.036,.808,.815),p(.113,.767,.817),p(.182,.644,.857),p(.166,.667,.894),p(.095,.759,.86),p(.035,.809,.837)],(0,.009,.005))
    pipe(light,[p(.04,.82,.833),p(.103,.765,.857),p(.167,.676,.883)],.006)
    rod(steel,p(.092,.735,.829),p(.093,.784,.838),.022,14)
    rod(light,p(.093,.784,.838),p(.093,.787,.838),.016,14)
    pipe(amber,[p(.197,.575,.876),p(.179,.632,.883)],.004)
    for a,b,h in [(.243,.16,.721),(.219,.487,.812),(.199,.265,.329),(.246,.322,.813),(.24,.364,.83)]:rod(steel,p(a,b,h),p(a+.007,b,h),.005,8)
hull(paint,[(.601,.119,.812,.987),(.674,.125,.791,.952),(.754,.098,.784,.899),(.816,.052,.809,.848),(.821,.035,.813,.837)],18,.72)
hull(black,[(.72,.064,.736,.805),(.778,.051,.761,.815),(.813,.044,.789,.827),(.823,.021,.8,.824)],14,.65)
# Smoked screen with nested elliptical wake.
def screenpoint(i,j):
    u=i/9-1;z=j/8
    return V((u*(.142+.04*z),.698-.272*z-.122*u*u,.906+.262*z+.012*sin(pi*z)-.087*u*u))
grid(glass,[[screenpoint(i,j) for i in range(19)] for j in range(9)],False,False)
pipe(carbon,[screenpoint(i,8) for i in range(19)],.003,6)
for i in [0,18]:
    pipe(carbon,[screenpoint(i,j) for j in range(9)],.008,6)
    for j in [1,3,5]:
        v=screenpoint(i,j)
        rod(silver,v-Y*.009,v+Y*.009,.005,6)
finish()
group('Forged yoke and clipons',bars)
plate(rim,[(-.146,.416,.946),(-.118,.442,.946),(.118,.442,.946),(.146,.416,.946),(.141,.367,.946),(.089,.336,.946),(.053,.289,.946),(-.053,.289,.946),(-.089,.336,.946),(-.141,.367,.946)],(0,0,.022))
for rad,z,m in [(.041,.969,black),(.032,.973,steel),(.026,.977,carbon),(.018,.981,silver)]:
    rod(m,(0,.34,z-.006),(0,.34,z),rad,20)
plate(black,[(-.003,.327,.982),(.003,.327,.982),(.003,.353,.982),(-.003,.353,.982)],(0,0,.001))
for k in (-1,1):
    p=lambda x,s,z:V((x*k,s,z))
    axis=p(.958,-.26,-.094).normalized()
    grip=p(.12,.353,.935)
    pt=lambda d:grip+axis*d
    for a,b,r,m in [(0,.22,.012,steel),(.061,.086,.027,rim),(.083,.117,.033,black),(.115,.124,.023,carbon),(.123,.222,.0167,black),(.222,.238,.018,steel)]:
        rod(m,pt(a),pt(b),r,12,bevel=.0025)
    for i in range(17):rod(tire,pt(.124+i*.0057),pt(.126+i*.0057),.0177,10)
    for i in range(3):
        s=pt(.09)+p(.008,.017*cos(i*1.4),.024*sin(i*1.4))
        oval(red if k==1 and i==1 else steel,s,.009,.008,.008,8)
    pipe(steel,[pt(.063)+Y*.014,pt(.078)+Y*.068,pt(.122)+Y*.076,pt(.226)+Y*.058],.006)
    oval(steel,pt(.226)+Y*.058,.009,.009,.009,8,1)
    pipe(black,[pt(.089)-Y*.018,pt(.067)-Y*.047,pt(.022)-Y*.044,p(.051,.426,.931),p(.077,.465,.925)],.006)
    for i in [0,1]:
        rod(silver,p(.127,.383+i*.026,.966),p(.127,.383+i*.026,.976),.006,6)
    plate(black,[p(.042,.375,.969),p(.063,.367,.969),p(.067,.403,.969),p(.031,.396,.969)],(0,0,.001))
    # mirror stalk and insert
    pipe(carbon,[p(.174,.442,.985),p(.229,.411,1.035),p(.28,.393,1.112),p(.325,.401,1.125)],.012)
    outline=[p(.254,.398,1.124),p(.344,.412,1.166),p(.411,.419,1.16),p(.397,.419,1.091),p(.298,.41,1.077),p(.254,.398,1.094)]
    plate(carbon,outline,(0,.039,.007),.077)
    mid=sum(outline,V())/6
    plate(mirror,[a.lerp(mid,.135)-Y*.002 for a in outline],(0,-.002,0),.02)
    pipe(amber,[p(.29,.446,1.133),p(.338,.453,1.15),p(.389,.461,1.146)],.0035)
# Reservoir
rod(steel,(.165,.359,.945),(.165,.359,.987),.009,10)
rod(white,(.165,.359,.978),(.165,.359,1.017),.021,14)
rod(rim,(.165,.359,1.017),(.165,.359,1.027),.024,14,bevel=.003)
finish()
group('TFT instrument cluster')
panel=V((0,.439,1.04));up=V((0,.942,.335));toward=V((0,-.335,.942))
normal=V((0,-.942,.335));up=V((0,.335,.942))
for w,h,z,thick,m in [(.108,.055,-.041,.034,black),(.103,.053,-.009,.004,rim),(.099,.049,-.006,.004,carbon),(.086,.039,-.002,.0015,screen)]:
    plate(m,[panel+X*w*power(cos(t),.31)+up*h*power(sin(t),.31)+normal*z for t in angles(24)],normal*thick,.015)
for k in [-1,1]:
    for j in [-1,1]:
        p=panel+X*k*.094+up*j*.032
        rod(steel,p-normal*.004,p,.0027,8)
    pipe(carbon,[(k*.076,.401,.938),(k*.076,.464,.993),(k*.076,.464,1.035)],.008)
finish()
group('Leather gauntlets',hands)
for k in (-1,1):
    p=lambda x,s,z:V((x*k,s,z))
    # wrist and jacket sleeve
    hull(leather,[(-.119,.068,.622,.775,k*.359),(.037,.059,.714,.835,k*.343),(.16,.049,.79,.88,k*.312),(.23,.045,.845,.919,k*.297)],14,.82)
    rod(black,p(.316,.139,.829),p(.301,.207,.873),.054,16,.049,.005)
    rod(lime,p(.313,.151,.836),p(.312,.156,.839),.055,16)
    hull(black,[(.194,.041,.822,.908,k*.301),(.236,.046,.849,.936,k*.29),(.265,.054,.881,.958,k*.277),(.303,.051,.908,.962,k*.277),(.317,.046,.918,.948,k*.277)],14,.84)
    for j in range(4):
        x=.243+.022*j;y=.319-.0055*j
        pipe(leather,[p(x,y-.05,.943),p(x,y,.943),p(x,y+.018,.923),p(x,y+.009,.893),p(x,y-.018,.889)],.0103,8)
        oval(rim,p(x,y-.032,.955),.009,.014,.007,8)
    pipe(black,[p(.255,.236,.896),p(.228,.263,.903),p(.231,.307,.887)],.015,8)
    pipe(lime,[p(.255,.219,.918),p(.278,.231,.936),p(.316,.243,.931)],.0028,6)
finish()
print('Geometry',sum(len(o.data.polygons) for o in sc.objects if o.type=='MESH'))
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Superbike.blend'))
output=root.parent/'UnityProject'/'Assets'/'Resources'/'Superbike.fbx'
bpy.ops.export_scene.fbx(filepath=str(root/'Superbike.fbx'),object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=False,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='EDGE',path_mode='STRIP')
os.replace(root/'Superbike.fbx',output)
print('Asset',output)
if '--proof' in sys.argv:
    for o in sc.objects:
        if o.name=='Leather gauntlets':o.hide_render=True
    sc.render.engine='CYCLES';sc.cycles.samples=4
    sc.render.resolution_x=960;sc.render.resolution_y=600;sc.render.resolution_percentage=100
    sc.world=bpy.data.worlds.new('studio');sc.world.color=(.45,.46,.49)
    for i,p in enumerate([(0,1,3),(-1,1,2),(2,-1,1)]):
        data=bpy.data.lights.new('softbox','AREA');data.energy=85;data.shape='DISK';data.size=2
        ob=obj('Fill',data);ob.location=p;ob.rotation_euler=(V((0,0,.58))-V(p)).to_track_quat('-Z','Y').to_euler()
    data=bpy.data.cameras.new('Proof');camera=obj('Proof',data);sc.camera=camera
    camera.location=(-3.2,-1.9,1.43);data.lens=60
    camera.rotation_euler=(V((0,0,.58))-camera.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(root/'SuperbikeProof.png');bpy.ops.render.render(write_still=True)
    bpy.data.objects['Leather gauntlets'].hide_render=False
    camera.location=c((0,-.345,1.32));data.lens=22
    camera.rotation_euler=(c((0,.451,1.122))-camera.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(root/'SuperbikeCockpit.png');bpy.ops.render.render(write_still=True)
