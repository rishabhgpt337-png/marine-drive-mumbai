import * as T from './three.module.js';

// One indexed static mesh per 128 m of waterfront, plus instanced breakwaters.
const V=(x,y,z)=>new T.Vector3(x,y,z),up=V(0,1,0),right=V(1,0,0);
const add=(a,b,k=1)=>a.clone().addScaledVector(b,k);
const cross=(a,b)=>new T.Vector3().crossVectors(a,b);
const palette=new Map();
function rgb(hex){
 if(!palette.has(hex)) palette.set(hex,new T.Color(hex));
 return palette.get(hex);
}
class Batch {
 constructor(){this.p=[];this.c=[];this.i=[];this.u=[]}
 face(hex,a,b,c,d,uv){
  let i=this.p.length/3, color=rgb(hex);
  for(const p of d?[a,b,c,d]:[a,b,c]) {
   this.p.push(p.x,p.y,p.z);
   this.c.push(color.r,color.g,color.b);
   if(!uv)this.u.push(0,-1);
  }
  if(uv)this.u.push(...uv);
  this.i.push(i,i+1,i+2);
  if(d)this.i.push(i,i+2,i+3);
 }
 box(hex,o,w,h,l,yaw){
  let x=V(Math.cos(yaw),0,-Math.sin(yaw)).multiplyScalar(w/2);
  let y=V(0,h/2,0),z=cross(x,up).normalize().multiplyScalar(l/2);
  const p=(a,b,c)=>o.clone().addScaledVector(x,a).addScaledVector(y,b).addScaledVector(z,c);
  for(let j=0;j<3;j++){
   this.face(hex,p(-1,-1,1),p(1,-1,1),p(1,1,1),p(-1,1,1));
   this.face(hex,p(1,-1,-1),p(-1,-1,-1),p(-1,1,-1),p(1,1,-1));
   [x,y,z]=[y,z,x];
  }
 }
 tube(hex,a,b,r,e,n=6){
  let axis=b.clone().sub(a).normalize(),x=cross(axis,Math.abs(axis.y)>.9?right:up).normalize(),y=cross(axis,x),last=x;
  for(let j=1;j<=n;j++){
   const t=2*Math.PI*j/n,f=x.clone().multiplyScalar(Math.cos(t)).addScaledVector(y,Math.sin(t));
   this.face(hex,add(a,last,r),add(a,f,r),add(b,f,e),add(b,last,e));
   this.face(hex,b,add(b,last,e),add(b,f,e));
   last=f;
  }
 }
 geometry(){
  let g=new T.BufferGeometry();
  for(const [name,data,n] of [['position',this.p,3],['color',this.c,3],['uv',this.u,2]])
   g.setAttribute(name,new T.Float32BufferAttribute(data,n));
  g.setIndex(this.i);g.computeVertexNormals();g.computeBoundingSphere();
  return g;
 }
}

export function makeCoast(scene,at,heading,length){
 let seed=1897;
 const rng=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 const night={value:0},rain={value:0};
 const noise=new T.DataTexture(Uint8Array.from({length:65536},()=>rng()*256),256,256,T.RedFormat);
 noise.wrapS=noise.wrapT=T.RepeatWrapping;
 noise.minFilter=T.LinearMipmapLinearFilter;noise.magFilter=T.LinearFilter;
 noise.generateMipmaps=true;noise.needsUpdate=true;
 const mat=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide});
 mat.onBeforeCompile=shader=>{
  Object.assign(shader.uniforms,{coastNight:night,coastRain:rain,grain:{value:noise}});
  shader.vertexShader='varying vec2 coastCoord;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n coastCoord=uv;');
  shader.fragmentShader='varying vec2 coastCoord;uniform sampler2D grain;uniform float coastNight,coastRain;\n'+shader.fragmentShader.replace('#include <emissivemap_fragment>',`
  #include <emissivemap_fragment>
  if(coastCoord.y>=0.){
   vec2 q=coastCoord;
   float g=texture2D(grain,q*.28).r-.5;
   float m=texture2D(grain,q*.026).r-.5;
   float l=texture2D(grain,q*.00195).r-.5;
   float rough=1.+g*.57+m*.23+l*.18;
   if(q.x< -10.){
    rough*=.82+.15*texture2D(grain,(floor(q*vec2(.5,1.))+.5)/256.).r;
    rough*=.65+.35*smoothstep(.21,1.3,q.x+22.);
   } else {
    float track=abs(mod(abs(q.x)-.36,3.15)-1.575);
    rough*=.83+.17*smoothstep(.04,.48,abs(track-.76));
   }
   vec2 delta=vec2((q.x+10.7)*.82,mod(q.y+9.,24.)-12.);
   float pool=exp(-.022*dot(delta,delta));
   float wet=coastRain*clamp(.6+l*.65+m*.48,0.,1.);
   diffuseColor.rgb*=rough*(1.-.33*wet);
   totalEmissiveRadiance+=coastNight*pool*vec3(.81,.43,.125)*(diffuseColor.rgb+.045)*(1.+wet);
   totalEmissiveRadiance+=wet*vec3(.067,.083,.108)*(1.-coastNight*.83);
  }`);
 };
 const pod=new Batch();
 for(const d of [V(1,1,1),V(-1,-1,1),V(-1,1,-1),V(1,-1,-1)])
   pod.tube(0xffffff,V(0,0,0),d.multiplyScalar(.69),.52,.3);
 const podGeom=pod.geometry(),stone=new T.MeshLambertMaterial(),trans=new T.Object3D();
 const lamps=[],glass=new Batch(),blocks=[];
 for(let start=0;start<length;start+=128){
  const end=Math.min(length,start+128),m=new Batch();
  const count=Math.max(0,Math.min(end,3104)-start)*2;
  const rocks=count?new T.InstancedMesh(podGeom,stone,count):null;
  let index=0;
  const strip=(hex,s,t,a,b,h=0,k=h,textured=false)=>
   m.face(hex,at(s,a,h),at(s,b,k),at(t,b,k),at(t,a,h),textured?[a,s,b,s,b,t,a,t]:null);
  const box=(hex,s,x,y,w,h,l)=>m.box(hex,at(s,x,y),w,h,l,heading(s));
  function palm(s,x){
   const bottom=at(s,x),peak=bottom.clone().add(V(rng()*2-1,6.4+rng()*3.6,rng()*2-1));
   const mid=bottom.clone().lerp(peak,.55).addScaledVector(right,.24);
   m.tube(0x74573d,bottom,mid,.24,.16);
   m.tube(0x896951,mid,peak,.16,.14);
   for(let j=0;j<16;j++){
    const a=s+j*2.4,f=V(Math.sin(a),0,Math.cos(a)),r=cross(f,up);
    let lift=1+rng()*2.7,span=2.2+rng()*1.5,last=peak;
    const c=[0x708545,0x476334,0x374c26][j%3];
    for(let k=1;k<=7;k++){
     const t=k/7,p=add(peak,f,span*t).addScaledVector(up,lift*t-3*t*t);
     for(const sign of [-1,1]){
      const flap=r.clone().multiplyScalar(sign*.46*Math.sin(t*2.95)).addScaledVector(f,.34).addScaledVector(up,-.18);
      m.face(c,last,add(last,flap),add(p,flap,.86),p);
     }
     last=p;
    }
   }
  }
  for(let s=start;s<end;s+=4){
   strip(0x48484a,s,s+4,-10,80,0,0,true);
   strip(0xb7aa99,s,s+4,-22,-10,0,0,true);
   for(let x=-21;x< -10;x+=2)strip(0x84786a,s,s+4,x,x+.025,.005);
   for(let j=0;j<4;j++)strip(0x887a70,s+j,s+j+.022,-22,-10,.005);
   strip(0xb36d52,s,s+4,-11,-10.45,.007);
   strip(0xb36d52,s,s+4,-21.6,-21.05,.007);
   strip(0xd9ac48,s,s+4,-10,-9.84,.014);
   const k=s%144;
   for(const side of [-1,1]){
    if(s%8===0&&k>8&&k<132)for(const lane of [3.5,6.65])
      strip(0xdedacb,s,s+3,side*lane-.067,side*lane+.067,.019);
    if(k>4&&k<136)strip(0xdbd9ca,s,s+4,side*9.56-.06,side*9.56+.06,.017);
   }
   if(k>=12&&k<132){
    box(0xd59834,s+1,0,.135,.54,.27,2.015);
    box(0x302f2e,s+3,0,.135,.54,.27,2.015);
   }
   if(k===8)for(let i=-9;i<=9;i++)strip(0xd8d5c8,s,s+2.8,i-.24,i+.24,.022);
   if(k===20||k===120){
    const sign=k===20?1:-1;
    for(const lane of [1.92,5.06,8.21]){
     const x=lane*sign,o=s+2;
     strip(0xd8d5c8,o+sign*1.8,o-sign*.49,x-.09,x+.09,.016);
     m.face(0xd8d5c8,at(o-sign*.48,x-.57,.017),at(o-sign*.48,x+.57,.017),at(o-sign*1.85,x,.017));
    }
   }
   if(s%32===0){
    strip(0x313233,s+.45,s+1.18,-9.5,-9.02,.013);
    for(let i=0;i<7;i++) strip(0x60605d,s+.49+i*.1,s+.535+i*.1,-9.47,-9.05,.018);
    palm(s+10,-11.58);
   }
   if(s%24===0){
    const t=s+3,root=at(t,-10.7),top=at(t,-10.7,8.2);
    m.tube(0x44494c,root,top,.099,.047);
    m.tube(0x33383b,root,add(root,up,.8),.175,.12);
    for(const x of [-12.55,-8.85]){
     m.tube(0x43474a,top,at(t,x,9),.05,.04);
     box(0x42474c,t,x,9,1.16,.12,.5);
     const bulb=at(t,x,8.83);
     glass.box(0xfff1cb,bulb,1.04,.225,.46,heading(t));
     lamps.push(...bulb.toArray());
    }
   }
   if(s%60===0&&s>0){
    for(const i of [-.83,.83]){
     box(0x93877c,s+i,-19,.21,.55,.42,.14);
     box(0x3d3833,s+i,-18.66,.64,.06,.53,.07);
    }
    for(let i=-2;i<=2;i++)box(0x925234,s,-19+i*.118,.45,.104,.06,2.2);
    for(let i=0;i<3;i++)box(0x804526,s,-18.718,.57+i*.12,.064,.105,2.2);
   }
   if(s<3104){
    box(0x756d66,s+2,-22,-.87,.53,2.5,4.09);
    box(0xae9f8c,s+2,-22,.406,.61,.115,4.08);
    for(const x of [-23,-24.75,-26.5,-28.25])for(const i of [0,2]){
     trans.position.copy(at(s+i+rng(),x+(rng()-.5)*.86,-.72+rng()*.47+(x+23)*.155));
     trans.rotation.set(rng()*6.28,rng()*6.28,rng()*6.28);
     trans.scale.setScalar(.8+rng()*.37);trans.updateMatrix();
     rocks.setMatrixAt(index,trans.matrix);
     rocks.setColorAt(index++,rgb(x>-26?(rng()<.5?0x888479:0x625f5a):(rng()<.5?0x484845:0x746f66)));
    }
   }else{
    strip(0xccae7f,s,s+4,-70,-22,-.72,0);
    strip(0xa18a6d,s,s+4,-97,-70,-2.15,-.72);
    if(s%48===0)palm(s+10,-29);
   }
  }
  if(!start||end===length)
   for(let x=-20;x<80;x+=4)box(x%8?0x303132:0xd19d40,start?length-.7:.7,x,.51,4.01,1.02,.75);
  const mesh=new T.Mesh(m.geometry(),mat);
  scene.add(mesh);
  if(rocks){rocks.computeBoundingSphere();scene.add(rocks)}
  blocks.push({mesh,rocks,s:start+64});
 }
 const bulbMat=new T.MeshBasicMaterial({color:0xffefd0});
 scene.add(new T.Mesh(glass.geometry(),bulbMat));
 const geo=new T.BufferGeometry();
 geo.setAttribute('position',new T.Float32BufferAttribute(lamps,3));
 const halos=new T.Points(geo,new T.ShaderMaterial({
  uniforms:{power:night},transparent:true,blending:T.AdditiveBlending,depthWrite:false,
  vertexShader:`varying float fade;
  void main(){
   vec4 p=modelViewMatrix*vec4(position,1.);
   fade=1.-smoothstep(130.,1000.,-p.z);
   p.z+=.35; gl_Position=projectionMatrix*p;
   gl_PointSize=clamp(1740./max(1.,-p.z),6.,105.);
  }`,
  fragmentShader:`uniform float power;varying float fade;
  void main(){float d=length(gl_PointCoord-.5)*2.;
  gl_FragColor=vec4(1.,.65,.26,(exp(-10.*d)+.14*exp(-5.*d*d))*power*fade);}`
 }));
 scene.add(halos);
 return (s,n,r,time)=>{
  night.value=n;rain.value=r;halos.visible=n>.001;
  for(const b of blocks){
   const d=Math.abs(b.s-s);
   b.mesh.visible=d<1152;
   if(b.rocks)b.rocks.visible=d<395;
  }
 };
}
