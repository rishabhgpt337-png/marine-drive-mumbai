import * as T from './three.module.js';

// Coordinates in a block are metres inland, metres along the coast, and height.
// A small library of batched modules is shared by the whole stretch.
export function makeCity(scene, at, heading, length) {
  let seed = 1347;
  const rand = () => ((seed = Math.imul(1664525,seed)+1013904223>>>0)/4294967296);
  const pick = arr => arr[Math.floor(rand()*arr.length)];
  const paints = [0xe3c78c,0xe5b696,0xbccfc2,0xe9cca5,0xbebeb5,0xdecba8,0x9fbfba,0xe3ba7a,0xb1c1c4,0xe7c8af];
  const bands = [0x874336,0x834b33,0x466a69,0x275c60,0x94672d,0x75574b,0x556572];
  const glass = [0x425764,0x33424c,0x526977,0x2a3642,0x45545d,0x24313d];
  const white=0xf2e8ce, dark=0x282a2e, grey=0x7e8280, taxi=0x19191e;
  const lit=new T.MeshLambertMaterial({vertexColors:true});
  const glow=new T.MeshBasicMaterial({vertexColors:true});
  const headlamps=new T.MeshBasicMaterial({vertexColors:true});
  const signs=new T.TextureLoader().load(new URL('./shops.png',import.meta.url).href);
  signs.colorSpace=T.SRGBColorSpace;
  signs.anisotropy=4;
  const print=new T.MeshBasicMaterial({map:signs});
  const cube = new T.BoxGeometry(1,1,1), drum = new T.CylinderGeometry(.5,.5,1,12);
  const color = new T.Color();
  class Batch {
    constructor(){this.p=[];this.n=[];this.c=[];this.i=[];this.uv=[];}
    add(shape,col,x,d,z,w,l,h,axle=false){
      color.setHex(col);
      const v=shape.attributes.position,n=shape.attributes.normal,start=this.p.length/3;
      for(let j=0;j<v.count;j++){
        const u=v.getX(j),a=v.getY(j),b=v.getZ(j);
        this.p.push(x+(axle?a:u)*w,z+(axle?-u:a)*h,-d+b*l);
        this.n.push(axle?n.getY(j):n.getX(j),axle?-n.getX(j):n.getY(j),n.getZ(j));
        this.c.push(color.r,color.g,color.b);
      }
      for(const idx of shape.index.array)this.i.push(start+idx);
    }
    box(...args){this.add(cube,...args)}
    tube(...args){this.add(drum,...args)}
    // Billboard on the sea-facing shop front. All storefronts share one atlas.
    sign(slot,d){
      const base=this.p.length/3;
      const u=(slot%2)*.5, v=1-(Math.floor(slot/2)+1)/8;
      this.p.push(15.46,2.77,-d-5.45, 15.46,2.77,-d+5.45, 15.46,4.09,-d+5.45, 15.46,4.09,-d-5.45);
      this.uv.push(u+.002,v+.003,u+.498,v+.003,u+.498,v+.122,u+.002,v+.122);
      this.i.push(base,base+1,base+2,base,base+2,base+3);
    }
    mesh(material=lit){
      const g=new T.BufferGeometry();
      g.setAttribute('position',new T.Float32BufferAttribute(this.p,3));
      if(this.c.length)g.setAttribute('color',new T.Float32BufferAttribute(this.c,3));
      if(this.n.length)g.setAttribute('normal',new T.Float32BufferAttribute(this.n,3));
      if(this.uv.length)g.setAttribute('uv',new T.Float32BufferAttribute(this.uv,2));
      g.setIndex(this.i);
      g.computeBoundingSphere();
      return new T.Mesh(g,material);
    }
  }
  function block(k) {
    const b=new Batch(), fine=new Batch(), night=new Batch(), board=new Batch();
    const wall=paints[k], accent=pick(bands), trim=pick([white,0xe7decd,0xf6edda]);
    const floors=pick([4,5,5,6,6,7]),h=4.1+3.08*floors, round=k%3!==1;
    b.box(0xaca99e,27,0,.046,33.99,31.98,.092);
    b.box(0xc5c0b5,10.28,0,.094,.55,31.98,.188);
    b.box(0x756e63,76.5,0,.72,1.2,32.34,1.44);
    b.box(wall,27,0,h*.5,20,28,h);
    b.box(trim,27,0,h,20.88,28.88,.45);
    b.box(wall,24,2,h+1.7,5,6,3.4);
    b.box(trim,24,2,h+3.42,5.32,6.3,.25);
    for(const d of [-9,-5]){
      b.tube(dark,23,d,h+1.23,3.36,3.36,2.41);
      b.tube(grey,23,d,h+2.43,3.5,3.5,.17);
    }
    b.box(grey,23,1,h+5.1,.1,.1,4);
    b.box(trim,16.55,0,h*.5+.5,1.1,3.69,h+1);
    for(let i=-1;i<=1;i++)b.box(accent,15.9,.79*i,h*.5+1,.32,.36,h+2.4-1.5*Math.abs(i));
    for(let floor=0;floor<floors;floor++){
      const z=4.1+floor*3.08;
      b.box(trim,16.62,0,z,1.5,28.4,.27);
      b.box(accent,16.15,0,z-.16,.28,28.3,.11);
      for(const dir of [-1,1]){
        const d=10.69*dir;
        if(round){
          b.tube(trim,18.02,d,z,6.76,6.76,.31);
          b.tube(wall,18.02,d,z+.51,6.5,6.5,.83);
          b.tube(accent,18.02,d,z+.91,6.66,6.66,.17);
          fine.tube(trim,18.02,d,z+1.06,6.48,6.48,.1);
        }else{
          b.box(trim,16,d,z,2.3,6.51,.31);
          b.box(wall,15,d,z+.52,.24,6.51,.88);
          b.box(accent,15,d,z+.97,.3,6.51,.15);
        }
        for(let j=0;j<4;j++){
          const p=dir*(3.19+j*2.96);
          if(rand()<.31)night.box(pick([0xffe8c1,0xf6ca94,0xd6a660]),16.91,p,z+1.51,.2,2.19,1.91);
          else b.box(pick(glass),16.91,p,z+1.51,.2,2.19,1.91);
          fine.box(trim,16.76,p,z+1.51,.11,.088,1.94);
          fine.box(trim,16.64,p,z+2.54,.71,2.47,.16);
          if(j<2 && rand()<.38){
            fine.box(0xc7c5ba,16.56,p,z+.54,.71,.95,.71);
            fine.box(grey,16.19,p,z+.54,.05,.63,.45);
          }
        }
        for(let j=0;j<5;j++) b.box(pick(glass),19.1+j*3.85,14*dir,z+1.59,2.17,.21,1.81);
        fine.box(dark,15.92,dir*4.77,z+1.01,.072,5.86,.09);
        for(let j=0;j<9;j++)fine.box(grey,15.92,dir*(2+j*.69),z+.55,.06,.06,.95);
      }
    }
    for(const dir of [-1,1]){
      const d=dir*7.83;
      b.box(0x364853,16.76,d,1.56,.53,11.74,3.07);
      b.box(accent,16.1,d,3.43,.96,11.44,1.4);
      board.sign((k%8)*2+(dir<0?1:0),d);
      b.box(trim,16.06,d,2.66,2.28,11.8,.19);
      for(let j=0;j<7;j++)fine.box(dark,16.44,dir*(2.4+j*1.81),1.34,.26,.08,2.61);
      fine.box(grey,16.83,dir*13.84,h*.5,.23,.24,h);
      fine.box(0x868179,16.01,d,.22,1.51,11.7,.38);
      fine.box(0x908e8a,15.08,d,.13,.43,11.7,.22);
    }
    b.box(dark,15.83,0,1.6,.15,2.57,3.2);
    b.box(grey,15.56,0,.21,.79,3,.4);
    return [b.mesh(),fine.mesh(),night.mesh(glow),board.mesh(print)];
  }
  function tower(i){
    const b=new Batch(),lights=new Batch();
    const h=[35,46,53,61,71,78,94,110][i], wall=pick(paints), windows=pick(glass);
    b.box(wall,62,0,h*.5,25,26,h);
    for(let z=3.3;z<h;z+=3.3){
      b.box(windows,62,0,z,25.32,26.32,2.17);
      if(rand()<.72)lights.box(pick([0xffe3a3,0xcbd2d6,0xfff0cc]),49.16,(rand()-.5)*18,z,.12,2.3+rand()*4,1.95);
    }
    for(let k=-12;k<=12;k+=3)b.box(wall,49.24,k,h*.5,.45,.41,h);
    b.box(grey,62,0,h+2.5,12,12,5);
    b.box(dark,62,0,h+7.5,.36,.36,8);
    lights.box(0xff4e23,62,0,h+11.5,.77,.77,.66);
    return [b.mesh(),lights.mesh(glow)];
  }
  const modules=Array.from({length:10},(_,i)=>block(i));
  const towers=Array.from({length:8},(_,i)=>tower(i));
  const lots=[];
  const terrain=new Batch();
  for(let s=0;s<length;s+=4){
    const end=Math.min(s+4,length),offset=terrain.p.length/3;
    for(const [chain,x] of [[s,80],[s,86],[end,86],[end,80]]){
      const p=at(chain,x,0);
      terrain.p.push(p.x,p.y,p.z);
      terrain.n.push(0,1,0);
      terrain.c.push(.065,.067,.072);
    }
    terrain.i.push(offset,offset+1,offset+2,offset,offset+2,offset+3);
  }
  scene.add(terrain.mesh());
  function anchor(s){
    const tr=new T.Group();
    tr.position.copy(at(s,0,0)); tr.rotation.y=heading(s);
    scene.add(tr);return tr;
  }
  const road=new Batch();
  for(let x=14;x<76;x+=6)road.box(0xe7e3ce,x,0,.025,3,.12,.02);
  for(let d=-6;d<=6;d++)road.box(0xece9db,13,d,.044,3,.51,.02);
  road.box(grey,77,0,.42,1,17,.85);
  for(let d=-7;d<=7;d+=2)road.box(0xeab643,76.47,d,.59,.18,1,.31);
  const side=road.mesh();
  for(let i=0;i*144<length;i++){
    if(i)anchor(i*144).add(side.clone());
    for(let j=0;j<4;j++){
      const s=i*144+24+32*j;
      if(s+14>=length)break;
      const group=anchor(s),[base,near,lights,banner]=modules[(7*i+j*3)%10].map(p=>p.clone());
      const office=pick(s<770?towers.slice(4):towers.slice(0,5));
      group.add(base,near,lights,banner,office[0].clone(),office[1].clone());
      lots.push({s,group,near,banner,base,lights});
    }
  }

  // Low draw-cost street activity. Head and brake lamps use a separate shared
  // material so that they remain visible when the directional light fades.
  function vehicle(body,bus=false){
    const b=new Batch(), lamps=new Batch(), tr=new T.Group();
    const w=bus?2.35:1.77, l=bus?9:4.27;
    b.box(body,0,0,.73,w,l,.88);
    b.box(0x303239,0,0,.41,w+.05,l+.08,.18);
    if(bus){
      b.box(body,0,0,1.84,w,l,1.87);
      b.box(0x263645,0,0,2,w+.05,l+.05,1.17);
      b.box(0xddd6ba,0,0,2.83,w+.11,l+.05,.19);
      b.box(0xd39b37,0,0,1.23,w+.08,l+.07,.19);
      for(let j=0;j<9;j++)b.box(dark,0,-4.4+j*1.1,2,w+.09,.08,1.22);
      b.box(0x252620,0,4.53,2.66,1.45,.09,.23);
      b.box(0xf0a145,0,4.6,2.66,1.1,.07,.08);
    }else{
      b.box(0x283747,0,-.19,1.31,1.58,2.47,.63);
      const roof=body===taxi?0xf4ba35:body;
      b.box(roof,0,-.23,1.62,1.68,2.49,.19);
      b.box(dark,0,-.27,1.3,1.63,.14,.57);
      b.box(body,0,1.59,1.07,1.71,.81,.22);
      b.box(dark,0,l*.5,.79,.89,.09,.23);
      if(body===taxi)b.box(0xf3b83a,0,.1,1.79,.49,.22,.18);
    }
    for(const d of [-1,1]){
      for(const i of [-1,1]){
        b.tube(0x121316,d*w*.46,i*l*.32,.36,.24,.73,.73,true);
        b.tube(0xa7a6a3,d*w*.46,i*l*.32,.36,.26,.44,.44,true);
        b.tube(0x474645,d*w*.46,i*l*.32,.36,.27,.22,.22,true);
      }
      lamps.box(0xfff7df,d*w*.36,l*.5,.84,.39,.13,.23);
      lamps.box(0xff4224,d*w*.36,-l*.5,.87,.4,.13,.22);
      b.box(body,d*w*.54,l*.21,1.19,.28,.21,.16);
    }
    b.box(body===taxi||bus?0xe7b140:0xe6e2d5,0,-l*.5,.53,.46,.19,.16);
    b.tube(0x29292c,0,0,.033,w*1.15,l*1.06,.005);
    tr.add(b.mesh(),lamps.mesh(headlamps));
    return tr;
  }
  function person(){
    const tr=new T.Group(),body=new Batch(),arm=new Batch(),leg=new Batch();
    const skin=pick([0xa76442,0xa57759,0x72462f,0x8a5b3c]);
    const shirt=pick([0x772e2c,0x336777,0xc58d44,0x547890,0xe0c5ac,0xe0a0a1,0x2e4546,0x98818c,0xb49eab]);
    const pants=pick([0x354256,0x574845,0x373435,0x2c3c43]);
    body.box(shirt,0,0,1.15,.41,.24,.61);
    body.tube(skin,0,0,1.56,.25,.26,.33);
    body.tube(dark,0,-.03,1.69,.27,.28,.14);
    body.box(skin,0,.13,1.55,.06,.055,.07);
    body.tube(0x918675,0,0,.019,.64,.55,.005);
    if(rand()<.4){
      body.tube(shirt,0,.04,1.75,.3,.38,.045);
      body.tube(shirt,0,-.016,1.785,.25,.26,.082);
    }
    if(rand()<.4){
      body.box(pants,0,-.188,1.16,.34,.18,.49);
      for(const side of [-.15,.15])body.box(pants,side,.116,1.29,.045,.06,.35);
    }
    arm.box(shirt,0,0,-.115,.14,.21,.25);
    arm.box(skin,0,0,-.41,.105,.12,.38);
    leg.box(pants,0,0,-.394,.17,.2,.79);
    leg.box(dark,0,.048,-.81,.18,.31,.12);
    tr.add(body.mesh());
    const ar=arm.mesh(),le=leg.mesh();
    for(const side of [-1,1]){
      const a=ar.clone(),l=le.clone();
      a.position.set(side*.264,1.38,0);l.position.set(side*.108,.88,0);
      tr.add(a,l);
    }
    tr.scale.setScalar(.92+.15*rand());
    return tr;
  }
  const shelter=new Batch();
  for(const d of [-1.98,1.98]){
    for(const x of [11.26,12.76])shelter.tube(grey,x,d,1.43,.11,.11,2.7);
  }
  shelter.box(0xb63823,12,0,2.79,1.95,4.36,.19);
  shelter.box(0xebbd62,12,0,2.95,1.85,4.21,.12);
  shelter.box(0x465963,12.76,0,1.49,.12,3.92,1.9);
  shelter.box(0xb6b5b1,12.39,0,.61,.59,3.89,.13);
  const stop=shelter.mesh();
  for(let s=93;s<length;s+=288)anchor(s).add(stop.clone());

  const models=[taxi,taxi,0xaf3429,0xd8d7cd,0x36576a,0x99332a,0x919fa8].map((paint,i)=>vehicle(paint,i===2));
  const bodies=Array.from({length:10},person), actors=[];
  function spawn(template,d,x,v,ped){
    const tr=template.clone();
    tr.visible=false;
    scene.add(tr);
    actors.push({tr,d,x,v,ped});
  }
  // Constant speeds per lane preserve the initial minimum spacing.
  for(const dir of [-1,1]){
    for(let i=0;i<Math.floor(length/80);i++)
      spawn(pick(models),i*80+rand()*22,-4.95*dir,dir===1?12.6:-11.3,false);
  }
  for(let i=0;i<Math.floor(length/24);i++)
    spawn(pick(bodies),rand()*length,-16.93+rand()*3.73,(rand()<.5?-1:1)*(.89+.68*rand()),true);
  let previous=-1000;
  function update(s,night,rain,time){
    glow.color.setRGB(.075+night*1.23,.13+night*1.04,.24+night*.82);
    headlamps.color.setScalar(.66+night*1.12);
    print.color.setScalar(.94-.43*night-.12*rain);
    if(Math.abs(s-previous)>5){
      for(const lot of lots){
        const d=Math.abs(s-lot.s);
        lot.group.visible=d<820;
        lot.base.visible=lot.lights.visible=d<450;
        lot.near.visible=d<102;
        lot.banner.visible=d<145;
      }
      previous=s;
    }
    for(const a of actors){
      const d=((a.d+time*a.v)%length+length)%length;
      const tr=a.tr;
      tr.visible=Math.abs(s-d)<(a.ped?98:340);
      if(!tr.visible)continue;
      tr.position.copy(at(d,a.x,0));
      tr.rotation.y=heading(d)+(a.v<0?Math.PI:0);
      if(a.ped){
        const swing=Math.sin(d*4.15)*.398;
        tr.children[1].rotation.x=tr.children[4].rotation.x=swing;
        tr.children[2].rotation.x=tr.children[3].rotation.x=-swing;
      }
    }
  }
  update(60,0,0,0);
  return update;
}

