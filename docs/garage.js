// Original Kestrel GT and Krait 1000. Dimensions in metres.
// The section tables are in width, height, forward order, mapped to Three's -Z.
import * as T from './three.module.js'
const rad=Math.PI/180
const V=(x,y,z)=>new T.Vector3(x,y,-z)
const Y=new T.Vector3(0,1,0)
const cube=new T.BoxGeometry()
const tube=new T.CylinderGeometry(.5,.5,1,16)
const rubber=0x11151b, trim=0x252831, alloy=0xb3bec8
const panel=0x07101d, leather=0x3a3d45, accent=0xd99540
const red=0xff391e, white=0xf0f7ff
const matte=new T.MeshPhongMaterial({vertexColors:true,shininess:20,specular:0x13161a})
const enamel=new T.MeshPhongMaterial({vertexColors:true,shininess:65,specular:0x726766})
function node(parent,pos){
  const g=new T.Group()
  parent.add(g)
  if(pos)g.position.copy(pos)
  return g
}
function piece(parent,geo,color){
  const part=new T.Mesh(geo,matte)
  part.userData.paint=color
  parent.add(part)
  return part
}
function Box(p,c,x,y,z,w,h,d,a=0,b=0,r=0){
  const o=piece(p,cube,c)
  o.position.copy(V(x,y,z))
  o.scale.set(w,h,d)
  o.rotation.set(-a*rad,-b*rad,r*rad,'YXZ')
  return o
}
function Rod(p,c,a,b,d){
  const o=piece(p,tube,c),dir=b.clone().sub(a)
  o.position.lerpVectors(a,b,.5)
  o.scale.set(d,dir.length(),d)
  o.quaternion.setFromUnitVectors(Y,dir.normalize())
  return o
}
function Hull(p,c,x,power,...sections){
  const n=32, verts=[],idx=[]
  const shape=q=>Math.sign(q)*Math.abs(q)**power
  for(const [z,y,width,height] of sections){
    const start=verts.length/3
    for(let i=0;i<n;i++){
      const angle=i*2*Math.PI/n
      verts.push(x+width*shape(Math.cos(angle)),y+height*shape(Math.sin(angle)),-z)
      if(start){
        const a=start+i,b=start+(i+1)%n
        idx.push(a-n,a,b-n,a,b,b-n)
      }
    }
  }
  const end=verts.length/3-n
  for(let i=1;i<n-1;i++)idx.push(0,i,i+1,end,end+i+1,end+i)
  const geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(verts,3))
  geo.setIndex(idx)
  geo.computeVertexNormals()
  return piece(p,geo,c)
}

// Bake assembly-local transforms, normals and linear vertex colours. Only
// distinct moving mechanisms, luminous parts and paint require separate draws.
function batch(g,paint,override){
  g.updateWorldMatrix(true,true)
  const inv=g.matrixWorld.clone().invert()
  const pos=new T.Vector3(),norm=new T.Vector3(),color=new T.Color()
  const groups=new Map(), old=[]
  g.traverse(o=>{
    if(o.userData.paint===undefined)return
    const mat=override||(o.userData.paint===paint||o.userData.paint===alloy?enamel:matte)
    if(!groups.has(mat))groups.set(mat,{p:[],n:[],c:[],idx:[]})
    const {p,n,c,idx}=groups.get(mat)
    const m=inv.clone().multiply(o.matrixWorld),normal=new T.Matrix3().getNormalMatrix(m)
    const geo=o.geometry,base=p.length/3
    color.setHex(o.userData.paint)
    for(let i=0;i<geo.attributes.position.count;i++){
      pos.fromBufferAttribute(geo.attributes.position,i).applyMatrix4(m)
      norm.fromBufferAttribute(geo.attributes.normal,i).applyNormalMatrix(normal)
      p.push(pos.x,pos.y,pos.z)
      n.push(norm.x,norm.y,norm.z)
      const sheen=mat===enamel?.09*Math.max(0,1-Math.abs(norm.y-.59)*8):0
      c.push(color.r+sheen,color.g+sheen,color.b+sheen)
    }
    for(let i of geo.index.array)idx.push(base+i)
    old.push(o)
  })
  old.forEach(o=>o.removeFromParent())
  for(const [mat,{p,n,c,idx}] of groups){
    const geo=new T.BufferGeometry()
    geo.setAttribute('position',new T.Float32BufferAttribute(p,3))
    geo.setAttribute('normal',new T.Float32BufferAttribute(n,3))
    geo.setAttribute('color',new T.Float32BufferAttribute(c,3))
    geo.setIndex(idx)
    geo.computeBoundingSphere()
    const combined=new T.Mesh(geo,mat)
    combined.castShadow=true
    combined.receiveShadow=true
    g.add(combined)
  }
}
function makeMirrors(root){
  const cam=new T.PerspectiveCamera(39,3.8,.16,1180)
  cam.rotation.order='YXZ'
  cam.rotation.set(-4*rad,Math.PI,0)
  root.add(cam)
  const glass=new T.MeshBasicMaterial({color:0x8da5b8,toneMapped:false})
  let target, previous=-1
  function pane(parent,x,y,z,w,h,crop){
    const geo=new T.PlaneGeometry(w,h)
    const [a,b,c,d]=crop
    const uv=geo.attributes.uv
    for(let i=0;i<4;i++)
      uv.setXY(i,b-uv.getX(i)*(b-a),c+uv.getY(i)*(d-c))
    const m=new T.Mesh(geo,glass)
    m.position.copy(V(x,y,z))
    parent.add(m)
  }
  function render(renderer,scene,active,time){
    if(!active||!renderer||time-previous<.08&&time>=previous)return
    previous=time
    if(!target){
      target=new T.WebGLRenderTarget(288,104)
      glass.map=target.texture
      glass.color.setHex(0xd9e9fc)
      glass.needsUpdate=true
    }
    const before=renderer.getRenderTarget()
    const visible=root.visible
    const shadow=renderer.shadowMap?.autoUpdate
    try{
      if(renderer.shadowMap)renderer.shadowMap.autoUpdate=false
      root.visible=false
      renderer.setRenderTarget(target)
      renderer.clear()
      renderer.render(scene,cam)
    }finally{
      root.visible=visible
      renderer.setRenderTarget(before)
      if(renderer.shadowMap)renderer.shadowMap.autoUpdate=shadow
    }
  }
  return {cam,pane,render}
}
export function makeRide(scene,bike){
  const root=node(scene),parent=root
  root.name=bike?'Krait 1000':'Kestrel GT'
  const mirrors=makeMirrors(root)
  mirrors.cam.position.set(0,1.17,bike?1.15:2.26)
  const eye=node(root,bike?V(0,1.34,-.36):V(.38,1.126,-.33))
  const shell=node(parent)
  const paint=bike?0x1cb984:0xde3421
  const front=0xfefbea,rear=0xeb2311,left=0xff910d,right=0xff910d
  const lamps={head:node(parent),stop:node(parent),left:node(parent),right:node(parent)}
  const bulbs={}
  let wheel,steering,wiper
  if(!bike){
    Hull(shell,paint,0,.48,[-2.2,.46,.79,.225],[-2.07,.48,.929,.289], [-1.49,.498,.974,.355],[-.85,.478,.95,.344],[-.728,.23,.916,.115],[.408,.23,.891,.115],[.491,.46,.912,.326], [1.31,.438,.957,.298],[1.97,.366,.903,.23],[2.19,.332,.77,.165])
    Hull(shell,trim,0,.45,[-1.79,.78,.81,.045],[-.92,.986,.765,.28],[-.87,1,.77,.29])
    Hull(shell,paint,0,.6,[-1.28,1.163,.714,.036],[-.82,1.312,.744,.057],[-.36,1.34,.72,.051],[.24,1.307,.71,.034])
    Box(shell,rubber,0,.393,-.211,1.61,.136,1.344)
    Box(shell,trim,0,.594,.427,1.66,.31,.238)
    Box(shell,trim,0,.57,-.145,.275,.263,.89)
    Box(shell,leather,0,.709,-.296,.245,.05,.513)
    Rod(shell,alloy,V(0,.655,.116),V(0,.738,.116),.026)
    Rod(shell,rubber,V(0,.733,.116),V(0,.789,.116),.051)
    for(const s of [-1,1]) {
      Box(shell,paint,s*.867,.48,-.144,.13,.544,1.478)
      Box(shell,leather,s*.799,.585,-.144,.044,.307,1.478)
      Box(shell,trim,s*.38,.482,-.411,.437,.17,.531)
      Box(shell,rubber,s*.773,.566,-.19,.106,.06,.496)
    }
    Box(shell,trim,0,1.279,-.318,1.42,.023,1.084)
    Box(shell,rubber,0,.15,.05,1.74,.083,4.26)
    Box(shell,panel,0,.321,2.191,1.33,.19,.035)
    Box(shell,trim,0,.199,2.145,1.818,.044,.158)
    for(let i=-7;i<8;i++) Box(shell,trim,i*.078,.319,2.212,.016,.174,.022)
    Box(shell,panel,0,.551,-2.206,1.55,.141,.027)
    Box(lamps["stop"],rear,0,.59,-2.226,1.436,.018,.012)
    Box(shell,white,0,.389,-2.207,.434,.105,.009)
    for(const s of [-1,1]) {
      Box(shell,panel,.704*s,.86,.227,.139,.062,.024)
      for(let j=0;j<4;j++) Box(shell,alloy,.704*s,.843+j*.011,.213,.13,.002,.008)
    }
    Box(shell,trim,0,.79,.547,1.788,.224,.542)
    Box(shell,leather,0,.828,.406,1.691,.126,.288)
    Box(shell,alloy,0,.817,.26,1.656,.009,.012)
    Box(shell,paint,0,.829,.255,1.656,.007,.012)
    Box(shell,panel,0,.868,.249,.319,.131,.019,9)
    for(let j=0;j<5;j++) Box(shell,j===0?red:trim,-.12+j*.06,.906,.229,.047,.009,.005)
    for(let j=0;j<3;j++) Rod(shell,alloy,V(-.081+j*.081,.796,.236),V(-.081+j*.081,.796,.215),.046)
    const center=node(parent,V(0,1.211,.405))
    center.rotation.set((-3)*rad,(13)*rad,-(0)*rad,'YXZ')
    Box(center,rubber,0,0,0,.23,.077,.026)
    mirrors.pane(center,0,0,-.014,.218,.066,[.18,.82,.22,.77])
    Rod(shell,trim,V(0,1.231,.43),V(0,1.31,.33),.019)
    for(const s of [-1,1]) {
      Hull(shell,paint,.738*s,.92,[.45,.633,.144,.093],[1.24,.593,.216,.222],[1.68,.545,.194,.214],[2.078,.509,.129,.081])
      Box(shell,panel,s*.697,.531,2.085,.281,.095,.067,15,s*15)
      Box(lamps["head"],front,s*.697,.55,2.11,.226,.023,.038,15,s*15)
      Box(lamps[s<0?"left":"right"],s<0?left:right,s*.758,.504,2.103,.124,.018,.024,15,s*15)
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
      const side=node(parent,V(s*1.062,.913,.418))
      side.rotation.y=(s*22)*rad
      Hull(side,paint,0,.48,[0,0,.114,.06],[.036,0,.124,.066],[.078,0,.112,.058],[.146,0,.038,.029])
      Box(side,rubber,0,0,0,.218,.107,.012)
      mirrors.pane(side,0,0,-.007,.206,.095,s<0?[.61,1,.21,.78]:[0,.39,.21,.78])
      Box(shell,rubber,s*.56,.815,-1.708,.035,.235,.105)
    }
    Box(shell,trim,0,.931,-1.782,1.816,.039,.206,6)
    const column=node(parent,V(.38,.764,.172))
    column.rotation.x=(-18)*rad
    wheel=node(column)
    steering=node(wheel)
    for(let i=0;i<48;i++) {
      const a=i*Math.PI/24,b=(i+1)*Math.PI/24
      Rod(steering,i===11||i===12?accent:rubber,V(.173*Math.cos(a),.171*Math.sin(a),0),V(.173*Math.cos(b),.171*Math.sin(b),0),.033)
    }
    for(const i of [-1,0,1]) {
      const spoke=node(steering)
      spoke.rotation.z=-(-i*83)*rad
      Box(spoke,alloy,0,-.102,0,.041,.131,.017)
      Box(spoke,trim,0,-.097,-.012,.034,.117,.014)
      if(i) {
        for(let j=0;j<3;j++) Box(spoke,leather,0,-.084-.019*j,-.023,.026,.014,.007)
      }
    }
    Rod(steering,trim,V(0,0,-.036),V(0,0,.036),.138)
    Rod(steering,alloy,V(0,0,-.038),V(0,0,-.036),.049)
    Rod(steering,panel,V(0,0,-.039),V(0,0,-.038),.043)
    Box(steering,accent,0,0,-.041,.018,.018,.003,0,0,45)
    const arm=node(parent,V(.018,.923,.763))
    arm.rotation.x=(46)*rad
    wiper=node(arm)
    Rod(wiper,rubber,V(0,0,0),V(.72,0,0),.012)
    Box(wiper,trim,.472,0,0,.566,.019,.019)
  }
  else {
    Hull(shell,trim,0,.62,[-.72,.71,.134,.047],[-.49,.607,.132,.088],[-.16,.482,.185,.267],[.22,.492,.194,.275],[.379,.55,.134,.198])
    Hull(shell,paint,0,.64,[-.241,.789,.089,.05],[-.099,.844,.178,.135],[.059,.869,.193,.139],[.198,.862,.182,.133],[.31,.824,.101,.079])
    Hull(shell,paint,0,.72,[-1,.895,.053,.041],[-.755,.857,.153,.061],[-.491,.776,.138,.064],[-.185,.735,.139,.051])
    Hull(shell,rubber,0,.52,[-.793,.907,.097,.029],[-.648,.877,.135,.042],[-.489,.81,.148,.038],[-.234,.77,.12,.028],[-.17,.798,.106,.032])
    Hull(shell,paint,0,.89,[.473,.849,.226,.119],[.598,.865,.253,.176],[.772,.887,.183,.123],[.936,.897,.091,.024])
    Hull(shell,panel,0,.82,[.476,1.01,.179,.071],[.644,.992,.164,.085],[.871,.926,.089,.033])
    Rod(shell,alloy,V(0,.978,.091),V(0,1.016,.091),.128)
    Rod(shell,trim,V(0,1.012,.091),V(0,1.019,.091),.099)
    Box(shell,alloy,0,1.021,.09,.046,.004,.038)
    wheel=node(parent,V(0,1.016,.326))
    steering=node(wheel)
    Rod(steering,trim,V(-.22,0,0),V(.22,0,0),.042)
    Rod(steering,alloy,V(0,0,0),V(0,.027,0),.067)
    Rod(steering,panel,V(0,.026,0),V(0,.028,0),.041)
    for(const s of [-1,1]) {
      Hull(shell,paint,s*.17,.6,[-.29,.282,.034,.053],[-.128,.387,.041,.187],[.142,.498,.065,.291],[.326,.571,.058,.279],[.398,.738,.047,.104])
      Rod(shell,trim,V(.081*s,.431,-.096),V(.081*s,.318,-.737),.068)
      Rod(shell,alloy,V(.092*s,.387,-.201),V(.231*s,.387,-.201),.028)
      Rod(shell,alloy,V(.101*s,.324,.746),V(.101*s,.667,.55),.047)
      Rod(shell,accent,V(.101*s,.606,.589),V(.101*s,1.009,.341),.052)
      Rod(shell,trim,V(.141*s,.981,.666),V(.366*s,1.139,.547),.021)
      const side=node(parent,V(s*.38,1.143,.507))
      side.rotation.set((-5)*rad,(s*18)*rad,-(s*9)*rad,'YXZ')
      Hull(side,trim,0,.55,[0,0,.081,.043],[.033,0,.084,.045],[.066,0,.038,.022])
      mirrors.pane(side,0,0,-.002,.144,.072,s<0?[.52,1,.16,.85]:[0,.48,.16,.85])
      Box(lamps["head"],front,s*.112,.897,.849,.139,.036,.086,9,s*41,s*12)
      Box(lamps[s<0?"left":"right"],s<0?left:right,s*.382,1.147,.566,.101,.019,.026,0,-s*18)
      Rod(steering,rubber,V(s*.184,0,0),V(s*.363,0,0),.035)
      Rod(steering,alloy,V(s*.348,0,0),V(s*.363,0,0),.04)
      Rod(steering,alloy,V(s*.184,0,.025),V(s*.352,-.007,.061),.012)
      Box(steering,rubber,s*.178,.014,0,.049,.076,.066)
      Box(steering,s>0?red:trim,s*.178,.047,-.025,.028,.019,.03,25)
      Rod(steering,alloy,V(s*.109,-.018,0),V(s*.109,.031,0),.058)
      Rod(steering,accent,V(s*.109,.03,0),V(s*.109,.035,0),.04)
      Rod(steering,trim,V(s*.109,.034,0),V(s*.109,.038,0),.017)
    }
    Rod(shell,alloy,V(.166,.287,-.133),V(.186,.528,-.847),.115)
    Rod(shell,rubber,V(.186,.532,-.858),V(.186,.497,-.793),.09)
    Box(lamps["stop"],rear,0,.901,-1.005,.113,.031,.016)
  }
  const wrists=node(wheel)
  for(const s of [-1,1]) {
    const hand=node(wrists,V((bike?.264:.174)*s,bike?0:.029,0))
    if(!bike) hand.rotation.z=-(s*74)*rad
    Box(hand,rubber,0,.015,-.016,.099,.052,.067,19)
    Box(hand,leather,0,.033,-.024,.085,.022,.055,19)
    Box(hand,accent,0,.035,-.041,.064,.007,.024,19)
    for(let i=0;i<4;i++) {
      const x=(i-1.5)*.022
      Rod(hand,leather,V(x,.038,-.018),V(x,.024,.018),.023)
      Rod(hand,rubber,V(x,.024,.018),V(x,-.013,.022),.021)
    }
    Rod(hand,trim,V(-s*.036,0,-.029),V(-s*.054,-.018,.012),.026)
    Rod(hand,rubber,V(0,.009,-.044),V(0,-.012,-.125),.084)
    Rod(hand,leather,V(0,-.007,-.091),bike?V(.098*s,-.179,-.444):V(.14*s,.02,-.317),.104)
  }
  batch(wrists,paint)
  wrists.visible=false
  batch(steering,paint)
  const tires=[]
  for(const sign of bike?[0]:[-1,1]){
    for(const fore of [1,-1]){
      const pivot=node(root,V(sign*.862,.329,(bike?.733:1.339)*fore))
      const w=node(pivot)
      tires.push({pivot,w,fore})
      const wid=bike?(fore===1?.067:.087):.131
      Rod(w,rubber,V(-wid,0,0),V(wid,0,0),.658)
      for(const face of bike?[-1,1]:[sign]){
        const ax=wid*face
        for(const [mat,a,b,d] of [[trim,.96,1.04,.511],[alloy,1.03,1.067,.464],
          [panel,1.065,1.09,.439],[trim,1.085,1.11,.331],[accent,1.11,1.22,.087]])
          Rod(w,mat,V(ax*a,0,0),V(ax*b,0,0),d)
        Box(pivot,paint,ax*1.13,0,-.143,.015,.122,.056)
        for(let k=0;k<10;k++){
          const spoke=node(w,V(ax*1.152,0,0))
          spoke.rotation.x=k*36*rad
          Box(spoke,bike?trim:alloy,0,.124,.012,.015,.192,.022,8)
        }
      }
      batch(w,paint,matte)
      batch(pivot,paint)
    }
  }
  const dash=node(root,bike?V(0,1.067,.486):V(.38,.949,.346))
  dash.rotation.x=(bike?-28:-15)*rad
  dash.scale.setScalar(bike?.64:1)
  Box(dash,trim,0,0,.016,.325,.142,.079)
  Box(dash,panel,0,0,-.026,.303,.119,.008)
  function screen(g,w,h,x,y,z){
    const canvas=document.createElement('canvas')
    canvas.width=512
    canvas.height=192
    const map=new T.CanvasTexture(canvas)
    map.colorSpace=T.SRGBColorSpace
    map.minFilter=T.LinearFilter
    map.generateMipmaps=false
    const surface=new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshBasicMaterial({map,toneMapped:false}))
    surface.position.copy(V(x,y,z))
    g.add(surface)
    return {map,ctx:canvas.getContext('2d')}
  }
  const instruments=screen(dash,.299,.115,0,0,-.032)
  if(!bike){
    const nav=node(root,V(0,.862,.226))
    nav.rotation.x=-9*rad
    const {ctx}=screen(nav,.305,.088,0,-.006,0)
    ctx.fillStyle='#07101d'
    ctx.fillRect(0,0,512,192)
    ctx.fillStyle='#122536'
    ctx.fillRect(0,0,216,192)
    ctx.strokeStyle='#263b48'
    for(let i=0;i<12;i++){
      ctx.beginPath()
      ctx.moveTo(i*21,0)
      ctx.lineTo(i*21,192)
      ctx.moveTo(0,i*22)
      ctx.lineTo(216,i*22)
      ctx.stroke()
    }
    ctx.strokeStyle='#50e2eb'
    ctx.lineWidth=6
    ctx.beginPath()
    ctx.moveTo(40,175)
    ctx.bezierCurveTo(144,151,218,73,81,18)
    ctx.stroke()
    ctx.fillStyle='#eeb16e'
    ctx.beginPath()
    ctx.arc(40,175,9,0,Math.PI*2)
    ctx.fill()
    ctx.font='bold 29px sans-serif'
    ctx.fillStyle='#f4f8fd'
    ctx.fillText('MARINE DRIVE',248,77)
    ctx.font='24px sans-serif'
    ctx.fillStyle='#65d9ec'
    ctx.fillText('M U M B A I',279,121)
  }
  let prev='',lastTime=0,inCar=false
  function gauge(speed,rpm,gear){
    const speedText=String(Math.round(Math.abs(speed)))
    const bars=Math.min(24,Math.round(24*rpm/(bike?14000:8000)))
    const key=speedText+'/'+gear+'/'+bars
    if(key===prev)return
    prev=key
    const {ctx,map}=instruments
    ctx.fillStyle='#07101d'
    ctx.fillRect(0,0,512,192)
    for(let i=0;i<24;i++){
      ctx.fillStyle=i>=bars?'#1e2a36':i>19?'#ff5639':'#54dce7'
      ctx.fillRect(18+i*20,35-i,15,10+i)
    }
    ctx.textAlign='center'
    ctx.font='bold 100px sans-serif'
    ctx.fillStyle='#f3faff'
    ctx.fillText(speedText,256,147)
    ctx.font='bold 68px sans-serif'
    ctx.fillStyle='#ffbc6b'
    ctx.fillText(gear===-1?'R':gear,65,134)
    ctx.font='26px sans-serif'
    ctx.fillStyle='#a6cad7'
    ctx.fillText('KM/H',444,124)
    map.needsUpdate=true
  }
  gauge(0,0,1)
  for(const key of Object.keys(lamps)){
    const material=bulbs[key]=new T.MeshBasicMaterial({vertexColors:true,toneMapped:false})
    batch(lamps[key],paint,material)
  }
  // Batch every static part left over. Dynamically moving parts have already
  // been batched in their local frame and do not carry procedural colour tags.
  batch(root,paint)
  const beam=new T.SpotLight(0xffedcf,160,50,.53,.61,1.6)
  beam.position.set(0,bike?.9:.64,bike?-1.05:-2.3)
  beam.target.position.set(0,-.52,-19)
  beam.visible=false
  root.add(beam,beam.target)
  const reflect=renderer=>mirrors.render(renderer,scene,inCar,lastTime)
  let sweep=0
  function update({active=false,speed=0,rpm=0,gear=1,steer=0,night=0,rain=0,time=0,brake=false,lights=false,indicator=0,wipers=false}={}){
    const dt=Math.max(0,Math.min(.12,time-lastTime))
    lastTime=time
    inCar=active
    wrists.visible=active
    if(bike)wheel.rotation.y=-steer*.32
    else wheel.rotation.z=-steer*1.22
    for(const {pivot,w,fore} of tires){
      if(fore===1)pivot.rotation.y=-steer*.32
      w.rotation.x-=dt*speed/(3.6*.329)*(gear===-1&&speed>0?-1:1)
    }
    if(wiper){
      if(wipers||rain>.2||sweep>0)sweep+=dt*(5+2*rain)
      if(sweep>2*Math.PI)sweep=0
      wiper.rotation.z=.94*(1-Math.cos(sweep))
    }
    const on=lights||night>.37
    beam.visible=active&&on
    bulbs.head.color.setScalar(on?1:.32)
    bulbs.stop.color.setScalar(brake?1.6:on?.72:.22)
    bulbs.left.color.setScalar(indicator===-1&&time%.85<.42?1:.24)
    bulbs.right.color.setScalar(indicator===1&&time%.85<.42?1:.24)
    if(active)gauge(speed,rpm,gear)
  }
  update()
  return {root,eye,update,reflect}
}


