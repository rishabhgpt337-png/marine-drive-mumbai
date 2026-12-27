import * as T from './three.module.js';
import {makeCoast} from './coast.js';
import {makeCity} from './city.js';
import {makeRide} from './garage.js';

const $=s=>document.getElementById(s), canvas=$('view'), V=T.Vector3, rad=Math.PI/180, clamp=T.MathUtils.clamp;
const [csv,fragmentShader]=await Promise.all(['centerline.csv','sky.glsl'].map(async path=>{const r=await fetch(path);if(!r.ok)throw Error(path);return r.text()}));
const pts=csv.trim().split(/\r?\n/).slice(1).map(line=>{let [,x,y]=line.split(',').map(Number);return new V(x,0,-y)});
const length=16*(pts.length-1);
function center(s){const i=clamp(Math.floor(s/16),0,pts.length-2);return pts[i].clone().lerp(pts[i+1],s/16-i)}
const tangent=s=>center(s+10).sub(center(s-10)).normalize();
function heading(s){const v=tangent(s);return Math.atan2(-v.x,-v.z)}
function at(s,x=0,h=0){const d=tangent(s);return center(s).add(new V(-d.z*x,h,d.x*x))}
function nearest(p){
 let i=0,dist=Infinity;
 for(let j=0;j<pts.length;j++){const n=pts[j].distanceToSquared(p);if(n<dist){dist=n;i=j}}
 const s=clamp(i*16+p.clone().sub(pts[i]).dot(tangent(i*16)),0,length),d=tangent(s),v=p.clone().sub(center(s));
 return [s,d.x*v.z-d.z*v.x]
}
const scene=new T.Scene(),cam=new T.PerspectiveCamera(58,1,.035,1450),renderer=new T.WebGLRenderer({canvas,antialias:false,powerPreference:'high-performance'});
scene.fog=new T.FogExp2(0xffd4ac,.0019);
const hemi=new T.HemisphereLight(0xfff4df,0x968989,2.25),sun=new T.DirectionalLight(0xffdb99,2);
scene.add(hemi,sun,cam);
const uniforms={};for(const k of ['tm','night','rain','eye','sun','zen','horizon','coast','beach'])uniforms[k]={value:0};
const sky=new T.Mesh(new T.SphereGeometry(1040,32,16),new T.ShaderMaterial({side:T.BackSide,depthWrite:false,uniforms,fragmentShader,vertexShader:'varying vec3 ray; void main(){ ray=position; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }'}));
sky.frustumCulled=false;sky.renderOrder=100;scene.add(sky);
const coast=makeCoast(scene,at,heading,length),city=makeCity(scene,at,heading,length);
const rides=[false,true].map((bike,i)=>Object.assign(makeRide(scene,bike),{bike,velocity:0,speed:0,steer:0,on:true,lights:false}));
function reset(r,s){s=clamp(s,7,length-7);r.root.position.copy(at(s,r.bike?-2:-8));r.yaw=heading(s);r.root.rotation.set(0,r.yaw,0,'YXZ');r.velocity=r.speed=r.steer=0}
reset(rides[0],61);reset(rides[1],53);
const drops=new Float32Array(1300*6);
for(let i=0;i<drops.length;i+=6){drops[i]=Math.random()*22-11;drops[i+1]=Math.random()*20-10;drops[i+2]=Math.random()*22-11;drops[i+3]=drops[i]+.03;drops[i+4]=drops[i+1]-.24;drops[i+5]=drops[i+2]}
const rainMesh=new T.LineSegments(new T.BufferGeometry().setAttribute('position',new T.BufferAttribute(drops,3)),new T.LineBasicMaterial({color:0xc8dcf6,transparent:true,opacity:.4}));scene.add(rainMesh);
let pos=at(60,-16),yaw=99*rad,pitch=-5*rad,height=1.67,vy=0,s=60,x=-16,ride=null,sitting=false,clock=18.42,rain=0,night=0,time=0,trafficTime=0,step=0,mode='',started=false,stats=false,fps=0,mute=false,quality=1,photo=false;
const keys=new Set(),walk=new V(),temp=new V(),forward=a=>new V(-Math.sin(a),0,-Math.cos(a));
function resize(){
 cam.aspect=innerWidth/innerHeight;cam.fov=cam.aspect<1?76:58;cam.updateProjectionMatrix();
 renderer.setPixelRatio(Math.min(devicePixelRatio,quality*1280/Math.max(innerWidth,innerHeight),1.5));renderer.setSize(innerWidth,innerHeight,false)
}
resize();window.addEventListener('resize',resize);
const bank={};
function audio(){
 if(!bank.surf)for(const name of ['surf','rain','gtlo','bikelo','road','horn','breeze']){
  const a=new Audio('sfx/'+name+'.wav');a.loop=true;a.volume=0;bank[name]=a;
 }
 for(const a of Object.values(bank))if(a.paused)a.play().catch(()=>{});
}
function mix(rpm){
 if(!bank.surf)return;
 const engine=ride?.on&&rpm>0,volume=mute||document.hidden?0:mode?.12:.48;
 for(const [name,v] of Object.entries({surf:.58/(1+Math.abs(x+22)/14),breeze:.12,rain:rain*.53,horn:ride&&keys.has('KeyH')?.7:0,gtlo:engine&&!ride.bike?.44:0,bikelo:engine&&ride.bike?.4:0,road:ride?Math.min(.32,Math.abs(ride.speed)*.004):0})){
  bank[name].volume=volume*v;
 }
 if(engine)bank[ride.bike?'bikelo':'gtlo'].playbackRate=clamp(rpm/(ride.bike?3200:2100),.52,2.7)
}
const saveKey='marine-drive-v1';
function save(){
 if(!started||photo)return;
 try{localStorage.setItem(saveKey,JSON.stringify({clock,rain,mute,quality,yaw,pitch,pos:pos.toArray(),ride:rides.indexOf(ride),park:rides.map(r=>[r.root.position.toArray(),r.yaw])}))}catch{}
}
function attach(r){ride=r;sitting=false;photo=false;(r?r.eye:scene).add(cam);cam.position.set(0,0,0);yaw=0;pitch=(r?.bike?-11:-7)*rad;walk.setScalar(0);vy=0}
try{
 const data=JSON.parse(localStorage.getItem(saveKey));
 if(data){data.park.forEach(([p,a],i)=>{let r=rides[i];r.root.position.fromArray(p);r.yaw=r.root.rotation.y=a});
 attach(rides[data.ride]||null);pos.fromArray(data.pos);({clock,rain,mute,quality,yaw,pitch}=data);started=true;resize()}
}catch{}
setInterval(save,10000);window.addEventListener('pagehide',save);
function travel(t){attach(null);pos=at(t,-16);yaw=heading(t)+.35;pitch=-.09;resume()}
function mount(r){
 if(!r&&ride){const a=ride.yaw;pos=ride.root.position.clone().addScaledVector(forward(a+Math.PI/2),1.68);ride.velocity=ride.speed=0;attach(null);yaw=a}
 else if(r){if(ride)ride.velocity=ride.speed=0;attach(r)}
 resume()
}
function nearby(){return rides.find(r=>pos.distanceTo(r.root.position)<3.55)}
function bench(){return clamp(Math.round(s/60)*60,60,length-60)}
function seat(){return pos.distanceTo(at(bench(),-19))<3.8}
function interact(){
 if(ride){if(Math.abs(ride.speed)<7)mount(null)}
 else if(sitting){sitting=false;pos=at(bench(),-16);yaw=heading(s)-Math.PI/2}
 else if(seat()){sitting=true;pos=at(bench(),-19.23);yaw=heading(s)+2.08;pitch=-.055}
 else if(nearby())mount(nearby())
}
function resume(){
 audio();mode='';started=true;$('menu').hidden=true;$('game').hidden=false;
 if(matchMedia('(pointer:fine)').matches)canvas.requestPointerLock?.()?.catch?.(()=>{});
}
function menu(m='home'){
 mode=m;keys.clear();if(document.pointerLockElement)document.exitPointerLock();
 $('menu').hidden=false;$('game').hidden=true;
 const root=$('options');root.replaceChildren();
 function button(label,key,fn){const el=document.createElement('button');el.innerHTML=label+'<b>'+key+'</b>';el.onclick=fn;root.append(el)}
 function note(html){const el=document.createElement('p');el.innerHTML=html;root.append(el);return el}
 function slider(label,v,max,cb){const el=note(label);const input=document.createElement('input');input.type='range';input.max=max;input.value=v;input.oninput=()=>cb(+input.value,el);root.append(input)}
 if(m==='home'){
  button(started?'Continue':'Free roam','Enter',resume);button('Choose vehicle','Tab',()=>menu('rides'));button('Time and weather','T',()=>menu('sky'));button('Coastal map','M',()=>menu('map'));button('Settings & controls','',()=>menu('settings'))
 }else{
  button('Return to game','Enter',resume);
  if(m==='rides'){button('Kestrel GT · Coupe','1',()=>mount(rides[0]));button('Krait 1000 · Motorcycle','2',()=>mount(rides[1]));button('On foot','3',()=>mount(null))}
  if(m==='map'){
   note('Fast travel along the coast. Vehicles stay parked.');for(const [name,n] of [['Nariman Point',60],['South promenade',780],['Marine Lines',1980],['North promenade',2760],['Girgaon Chowpatty',3540]])button(name,(n/1000).toFixed(2)+' km',()=>travel(n))
  }
  if(m==='sky'){
   slider('Time · '+stamp(),clock*60,1439,(v,el)=>{clock=v/60;el.textContent='Time · '+stamp()});
   slider('Rain',rain*100,100,v=>rain=v/100);
   for(const [name,h] of [['Morning',7],['Sunset',18.42],["Queen’s Necklace",21]])button(name,'',()=>{clock=h;resume()})
  }
  if(m==='settings'){
   button(mute?'Sound off':'Sound on','',()=>{mute=!mute;menu(m)});
   button('Resolution',quality===1?'720p':quality===1.25?'900p':'1080p',()=>{quality=quality===1?1.25:quality===1.25?1.5:1;resize();menu(m)});
   note('WASD to move or drive. Mouse or swipe to look. Shift to sprint, Space to jump or brake. E to sit. F to enter or exit. R to recover. I for ignition, L for lights, H for horn. Esc to pause. F3 shows FPS. On mobile, rotate to landscape for a wider view.')
  }
  button('Main menu','',()=>menu())
 }
}
function stamp(){return [Math.floor(clock),Math.floor(clock*60)%60].map(x=>String(x).padStart(2,'0')).join(':')}
$('switcher').onclick=()=>menu('rides');$('pause').onclick=()=>menu();$('action').onclick=interact;
window.addEventListener('keydown',e=>{
 let k=e.code;if(e.ctrlKey||e.metaKey||e.altKey)return;
 if(['Space','Tab','Enter','F3'].includes(k))e.preventDefault();
 if(e.repeat)return;
 if(k==='Escape')return mode?resume():menu();
 if(k==='Enter')return resume();
 if(k==='Tab')return mode==='rides'?resume():menu('rides');
 if(k==='KeyT'||k==='KeyY')return menu('sky');
 if(k==='KeyM')return menu('map');
 if(k==='Digit1'||k==='Digit2'||k==='Digit3')return mount(rides[+k.slice(-1)-1]||null);
 if(mode)return;
 keys.add(k);
 if(k==='KeyF'&&(ride||nearby()))interact();
 if(k==='KeyE'&&!ride)interact();
 if(k==='KeyR'){if(ride){reset(ride,s);yaw=0;pitch=-.14}else travel(clamp(s,6,length-6))}
 if(ride&&(k==='KeyQ'||k==='KeyE')){const n=k==='KeyQ'?-1:1;ride.indicator=ride.indicator===n?0:n}
 if(ride&&k==='KeyV')ride.wipers=!ride.wipers;
 if(k==='KeyI'&&ride)ride.on=!ride.on;
 if(k==='KeyL'&&ride)ride.lights=!ride.lights;
 if(k==='Space'&&!ride&&!sitting&&Math.abs(vy)<.01)vy=4.6;
 if(k==='F3')stats=!stats;
});
window.addEventListener('keyup',e=>keys.delete(e.code));
window.addEventListener('blur',()=>{keys.clear();if(!mode)menu()});
document.addEventListener('visibilitychange',()=>{if(document.hidden){save();mix(0)}});
document.addEventListener('pointerlockchange',()=>{if(!document.pointerLockElement&&!mode)menu()});
let drag=null,lastX=0,lastY=0;
canvas.onpointerdown=e=>{if(mode)return;drag=e.pointerId;lastX=e.clientX;lastY=e.clientY;canvas.setPointerCapture(drag);if(e.pointerType==='mouse'&&!document.pointerLockElement)resume()};
canvas.onlostpointercapture=()=>drag=null;
document.addEventListener('pointermove',e=>{
 if(mode||(!document.pointerLockElement&&drag!==e.pointerId))return;
 const touch=e.pointerType==='touch',f=touch?.006:.00225; yaw-=(touch?e.clientX-lastX:e.movementX)*f; pitch=clamp(pitch-(touch?e.clientY-lastY:e.movementY)*f,-1.43,1.43); lastX=e.clientX;lastY=e.clientY
});
for(const b of document.querySelectorAll('[data-k]')){
 b.onpointerdown=e=>{b.setPointerCapture(e.pointerId);keys.add(b.dataset.k)};
 b.onlostpointercapture=()=>keys.delete(b.dataset.k)
}
function blocked(p,r){
 let [d,l]=nearest(p),half=r?(r.bike?.48:1):.31;
 if(d<2||d>length-2||l>76-half||l<(r?-10+half:d>=3104?-68:-21.5))return true;
 if(r&&Math.abs(l)<half+.35&&Math.abs((d+72)%144-72)>9)return true;
 if(l>15-half&&d%144>8&&d%144<136&&((l<37+half)||l>48-half))return true;
 return rides.some(o=>o!==r&&p.distanceToSquared(o.root.position)<(r?4:1.15))
}
function move(dt){
 const k=v=>Number(keys.has(v)),gas=k('KeyW')-k('KeyS'),side=k('KeyD')-k('KeyA');
 if(ride){
  const r=ride,v=r.velocity,grip=1-.37*rain,braking=gas*v<-.1||k('Space');
  r.steer+=(side-r.steer)*Math.min(1,dt*(side?5:9));
  const turn=-r.steer*v*(r.bike?.39:.235)/(1+v*v/(r.bike?32:52))*grip;
  r.yaw+=turn*dt;
  r.root.rotation.y=r.yaw;r.root.rotation.z+=((r.bike?Math.atan(v*turn/9.81)*.8:-v*turn*.004)-r.root.rotation.z)*Math.min(1,dt*6);
  const accel=braking?-clamp(v/dt,-10*grip,10*grip):gas&&r.on?gas*(r.bike?9.1:6.9)*grip*Math.max(0,1-Math.abs(v)/(gas>0?61:9)):-clamp(v/dt,-1.4,1.4);
  r.velocity+=(accel-.0018*v*Math.abs(v))*dt;
  const p=r.root.position.clone().addScaledVector(forward(r.yaw),r.velocity*dt);
  if(blocked(p,r))r.velocity*=-.1;else r.root.position.copy(p);
  r.speed=r.velocity*3.6;r.brake=!!braking
 }else if(!sitting){
  const dir=forward(yaw).multiplyScalar(gas).addScaledVector(forward(yaw-Math.PI/2),side).normalize();
  walk.lerp(dir.multiplyScalar(k('ShiftLeft')?6:k('ControlLeft')?1.4:3),Math.min(1,dt*11));
  const p=pos.clone().addScaledVector(walk,dt);if(!blocked(p,null))pos.copy(p);
  step+=walk.length()*dt*3;vy-=12*dt;pos.y+=vy*dt;let ground=s>3104?Math.min(0,.015*(x+22)):0;
  if(pos.y<ground){pos.y=ground;vy=0}
 }
}
function atmosphere(){
 const a=(clock-6.65)*Math.PI/12,h=Math.sin(a),d=clamp(h*2.7,0,1);
 night=clamp((.055-h)*6,0,1);
 const dir=new V(Math.cos(a),.18,night<.6?Math.max(.023,h):.32).normalize();
 const zen=new V(.22,.32,.51).lerp(new V(.16,.45,.76),d).lerp(new V(.012,.022,.062),night).lerp(new V(.22,.26,.31),rain*.72);
 const horizon=new V(1,.58,.33).lerp(new V(.82,.88,.93),d).lerp(new V(.12,.153,.26),night).lerp(new V(.45,.51,.55),rain*.8);
 const p=center(s),t=tangent(s),eye=cam.getWorldPosition(temp);
 sky.position.copy(eye);
 for(const [k,v] of Object.entries({eye:new V(eye.x,-eye.z,eye.y),coast:new T.Vector4(p.x,-p.z,-t.z,-t.x),sun:dir,night,rain,tm:time,beach:Number(s>=3104),zen,horizon}))uniforms[k].value=v;
 scene.fog.color.setRGB(...horizon.toArray(),T.SRGBColorSpace);scene.fog.density=.00185+rain*.004;
 sun.position.set(dir.x,dir.z,-dir.y);sun.intensity=(2.1-night*2)*(1-rain*.77);
 sun.color.setRGB(1,.62+.32*d,.39+.48*d);hemi.intensity=2.03-1.73*night;hemi.color.setRGB(1-.63*night,.91-.43*night,.89);
 rainMesh.visible=rain>.03;rainMesh.material.opacity=rain*.6;rainMesh.position.copy(eye);rainMesh.position.y+=3-(time*17)%6
}
let prev=performance.now();
function frame(ms){
 const raw=Math.max(.001,(ms-prev)/1000),dt=Math.min(.08,raw);prev=ms;time+=dt;fps+=.06*(1/raw-fps);
 if(!mode){trafficTime+=dt;for(let i=0;i<4;i++)move(dt/4)}
 ;[s,x]=nearest(ride?ride.root.position:pos);
 height+=((sitting?1.22:keys.has('ControlLeft')?1.03:1.67)-height)*Math.min(1,dt*10);
 if(!ride)cam.position.copy(pos).add(new V(0,height+Math.sin(step)*.019,0));
 cam.rotation.set(pitch,yaw,0,'YXZ');
 atmosphere();coast(s,night,rain,time);city(s,night,rain,trafficTime);
 let msg='';
 for(const r of rides){
  const active=r===ride,gear=r.speed<-.5?-1:Math.min(6,1+Math.floor(Math.abs(r.speed)/36)),rpm=r.on?Math.floor((r.bike?1450:850)+Math.abs(r.speed)*(r.bike?246:154)/Math.max(gear,1)):0;
  r.update({active,speed:r.speed,rpm,gear,steer:r.steer,night,rain,time,brake:r.brake,indicator:r.indicator,wipers:r.wipers,lights:r.lights||night>.45});
  if(active){mix(rpm);msg=r.on?Math.round(Math.abs(r.speed))+' km/h    ·    '+(gear<0?'R':'D'+gear)+'    ·    '+rpm+' rpm':'I  ·  Start engine'}
 }
 if(!ride){mix(0);msg=sitting?'E  ·  Stand':seat()?'E  ·  Sit facing the sea':nearby()?'F  ·  Enter vehicle':matchMedia('(pointer:coarse)').matches?'Swipe to look':'WASD  ·  Move     /     Tab  ·  Vehicles'}
 $('action').textContent=ride?'Exit':sitting?'Stand':seat()?'Sit':nearby()?'Enter':'Jump';
 $('action').onclick=()=>{if(!ride&&!sitting&&!seat()&&!nearby()&&vy===0)vy=4.6;else interact()};
 $('status').textContent=stamp()+'   ·   '+(s<450?'Nariman Point':s>3100?'Girgaon Chowpatty':'Marine Drive')+(stats?'   ·   '+Math.round(fps)+' FPS':'');
 $('hud').textContent=msg;
 if(ride?.reflect)ride.reflect(renderer);
 renderer.render(scene,cam);requestAnimationFrame(frame)
}
menu();frame(performance.now());$('loading').hidden=true;


