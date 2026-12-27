using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public partial class World:MonoBehaviour{
 public static Camera cam;
 public static float wet,night;
 public static bool paused;
 public static int qualityTier;
 CharacterController walker; Ride car,bike,ride;
 float yaw,pitch,vy,hour=18.27f,sens=2.3f,step,lastStepSin,nextProbe;
 int quality=0; // 0=Low (safe default), 1=Medium, 2=High
 UniversalAdditionalCameraData uac;
 UniversalRenderPipelineAsset pipeLow,pipeMed;
 bool sit,stats,photo,hudHide; int panel=1;
 Light sun; Transform sea; Material ocean; ParticleSystem rain;
 Vector3 saved; float station=60;
 AudioSource horn,surf,rainSfx,breezeSfx,footSfx;
 AudioClip[] steps;
 ReflectionProbe probe;
 Volume postVol;
 string savePath;
 float lastEnvHour=-1,lastEnvWet=-1;

 [System.Serializable]
 class SaveData{
  public float station,hour,wet,fov,sens;
  public int quality,mode; // mode: 0=foot, 1=car, 2=bike
  public Vector3 walkPos,carPos,bikePos;
  public Quaternion carRot,bikeRot;
 }

 AudioSource LoadLoop(string clipName,bool spatial=false,float vol=0f){
  var host=spatial?new GameObject("Audio | "+clipName):gameObject;
  if(spatial)host.transform.SetParent(transform,false);
  var a=host.AddComponent<AudioSource>();
  var clip=Resources.Load<AudioClip>("Audio/"+clipName);
  if(!clip){
   int len=220500;
   clip=AudioClip.Create(clipName,len,1,22050,false);
   float[] data=new float[len];float v=0;var rng=new System.Random(9);
   for(int i=0;i<len;i++){float t=i/22050f;v=.91f*v+.09f*((float)rng.NextDouble()*2-1);
   data[i]=clipName=="horn"?.14f*(Sin(t*2513)+Sin(t*3180)):v*(.33f+.16f*Sin(t*1.885f));}
   clip.SetData(data,0);
  }
  a.clip=clip;a.loop=true;a.playOnAwake=false;a.volume=vol;
  a.spatialBlend=spatial?1f:0f;if(spatial){a.minDistance=8;a.maxDistance=90;}
  return a;
 }

 void Start(){
  Application.targetFrameRate=30;QualitySettings.vSyncCount=0;
  savePath=Path.Combine(Application.persistentDataPath,"marine_save.json");
  pipeLow=Resources.Load<UniversalRenderPipelineAsset>("MarinePipelineLow");
  pipeMed=Resources.Load<UniversalRenderPipelineAsset>("MarinePipelineMed");
  cam=G.Node(null,Vector3.zero).gameObject.AddComponent<Camera>();cam.tag="MainCamera";cam.gameObject.AddComponent<AudioListener>();cam.nearClipPlane=.035f;cam.farClipPlane=1450;cam.fieldOfView=62;
  cam.clearFlags=CameraClearFlags.Skybox;RenderSettings.skybox=new Material(Resources.Load<Shader>("MumbaiSky"));
  uac=cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
  uac.renderPostProcessing=false;
  uac.antialiasing=AntialiasingMode.None;

  var prof=Resources.Load<VolumeProfile>("MarineVolumeProfile");
  if(prof){
   var vg=new GameObject("Post Process Volume");
   postVol=vg.AddComponent<Volume>();postVol.isGlobal=true;postVol.priority=1;postVol.sharedProfile=prof;
   postVol.enabled=false;
  }

  sun=G.Node(null,Vector3.zero).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
  RenderSettings.defaultReflectionMode=DefaultReflectionMode.Skybox;

  var pg=new GameObject("Coastal Reflection Probe");
  probe=pg.AddComponent<ReflectionProbe>();
  probe.mode=ReflectionProbeMode.Realtime;
  probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
  probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
  probe.size=new Vector3(180,90,180);
  probe.resolution=64;
  probe.farClipPlane=320;
  probe.cullingMask=~(1<<4);
  probe.enabled=false;

  Coast.Build();Coast.Stream(Coast.At(60));gameObject.AddComponent<City>();
  ocean=new Material(Resources.Load<Shader>("Sea"));sea=SeaSystem.Create(ocean);
  rain=G.Node(cam.transform,new Vector3(0,6,3)).gameObject.AddComponent<ParticleSystem>();var main=rain.main;main.startLifetime=.65f;main.startSize=.025f;main.startSpeed=16;main.maxParticles=800;var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(15,1,15);
  var rr=rain.GetComponent<ParticleSystemRenderer>();rr.sharedMaterial=G.M("ABBCD5");rr.renderMode=ParticleSystemRenderMode.Stretch;rr.velocityScale=.01f;
  walker=G.Node(null,Vector3.zero).gameObject.AddComponent<CharacterController>();walker.radius=.3f;walker.stepOffset=.32f;
  car=Ride.Create(false,Coast.At(61,-8),Coast.Rot(61));bike=Ride.Create(true,Coast.At(53,-2),Coast.Rot(53));

  horn=LoadLoop("horn",false,.45f);
  surf=LoadLoop("surf",true,.65f);surf.Play();
  rainSfx=LoadLoop("rain",false,0f);rainSfx.Play();
  breezeSfx=LoadLoop("breeze",false,.18f);breezeSfx.Play();
  footSfx=gameObject.AddComponent<AudioSource>();footSfx.playOnAwake=false;footSfx.volume=.35f;
  steps=new[]{Resources.Load<AudioClip>("Audio/step0"),Resources.Load<AudioClip>("Audio/step1"),Resources.Load<AudioClip>("Audio/step2")};

  ApplyQuality(0);
  Resources.UnloadUnusedAssets();
  Spawn(60);yaw=-96;Menu(1);StartValidation();
 }

 void ApplyQuality(int tier){
  quality=qualityTier=Clamp(tier,0,2);
  Application.targetFrameRate=quality==0?30:quality==1?45:60;
  var targetPipe=quality==0?pipeLow:pipeMed;
  if(targetPipe){
   GraphicsSettings.defaultRenderPipeline=targetPipe;
   QualitySettings.renderPipeline=targetPipe;
  }
  var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  if(urp){
   urp.renderScale=quality==0?.85f:quality==1?.92f:1.0f;
   urp.msaaSampleCount=quality==0?1:quality==1?2:4;
   urp.shadowDistance=quality==0?48f:quality==1?74f:95f;
   urp.shadowCascadeCount=quality==0?1:quality==1?2:3;
  }
  SeaSystem.planarEnabled=quality>=1;
  if(uac)uac.renderPostProcessing=quality>=1;
  if(postVol)postVol.enabled=quality>=1;
  if(probe){
   probe.enabled=quality>=1;
   probe.resolution=quality==2?128:64;
   RenderSettings.defaultReflectionMode=quality>=1?DefaultReflectionMode.Custom:DefaultReflectionMode.Skybox;
   if(quality==0)RenderSettings.customReflectionTexture=null;
  }
  if(rain){var m=rain.main;m.maxParticles=quality==0?800:quality==1?1600:2500;}
 }

 void SaveProgress(){
  var d=new SaveData{
   station=Near(walker.transform.position),hour=hour,wet=wet,fov=cam.fieldOfView,sens=sens,quality=quality,
   mode=ride==car?1:ride==bike?2:0,
   walkPos=walker.transform.position,carPos=car.transform.position,bikePos=bike.transform.position,
   carRot=car.transform.rotation,bikeRot=bike.transform.rotation
  };
  File.WriteAllText(savePath,JsonUtility.ToJson(d,true));
 }

 bool LoadProgress(){
  if(!File.Exists(savePath))return false;
  var d=JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
  hour=d.hour;wet=d.wet;cam.fieldOfView=Clamp(d.fov,48,100);sens=Clamp(d.sens,.5f,6f);
  ApplyQuality(d.quality);
  car.ResetTo(d.carPos,d.carRot);bike.ResetTo(d.bikePos,d.bikeRot);
  Mount(null);walker.enabled=false;walker.transform.position=d.walkPos;walker.enabled=true;
  if(d.mode==1)Mount(car);else if(d.mode==2)Mount(bike);else Menu(0);
  return true;
 }

 void Spawn(float s){station=s;sit=false;walker.enabled=false;walker.transform.position=Coast.At(s,-16)+Vector3.up*.3f;walker.enabled=true;yaw=Coast.Rot(s).eulerAngles.y-67;pitch=3;}
 void Menu(int i){panel=i;paused=i!=0;Time.timeScale=paused?0:1;Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=paused;}
 void Mount(Ride r){
  if(ride){ride.active=false;cam.transform.SetParent(null,true);walker.transform.position=ride.transform.position-ride.transform.right*1.65f+Vector3.up*.45f;yaw=ride.transform.eulerAngles.y;walker.enabled=true;}
  ride=r;sit=false;pitch=(r && r.bike)?11:7;
  if(r){walker.enabled=false;ride.active=true;cam.transform.SetParent(r.eye,false);cam.transform.localPosition=Vector3.zero;yaw=0;}
  Menu(0);
 }
 bool Key(KeyCode k)=>Input.GetKeyDown(k);
 float Near(Vector3 p){float d=float.MaxValue,s=0;for(int i=0;i<=Coast.Length;i+=6){float x=(Coast.At(i)-p).sqrMagnitude;if(x<d){s=i;d=x;}}return s;}

 void Update(){
  if(testing)return;
  if(Key(KeyCode.Escape))Menu(paused?0:1);
  if(Key(KeyCode.T)||Key(KeyCode.Y))Menu(panel==2?0:2);
  if(Key(KeyCode.Tab))Menu(panel==3?0:3);
  if(Key(KeyCode.M))Menu(panel==4?0:4);
  if(Key(KeyCode.F3))stats=!stats;
  if(Key(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
  if(paused)return;
  float dt=Time.deltaTime;
  yaw+=Input.GetAxisRaw("Mouse X")*sens;pitch=Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sens,-85,85);
  if(Key(KeyCode.P)&&!ride){photo=!photo;hudHide=false;if(photo)saved=cam.transform.position;}
  if(photo&&Key(KeyCode.H))hudHide=!hudHide;
  if(photo){
   float scroll=Input.mouseScrollDelta.y;
   if(Abs(scroll)>.01f)cam.fieldOfView=Clamp(cam.fieldOfView-scroll*3f,24,100);
  }
  if(Key(KeyCode.F12)){
   string sdir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Screenshots/PhotoMode"));
   Directory.CreateDirectory(sdir);
   ScreenCapture.CaptureScreenshot(Path.Combine(sdir,"Marine-"+System.DateTime.Now.Ticks+".png"));
  }
  Vector3 dir=Vector3.ClampMagnitude(new Vector3(Input.GetAxis("Horizontal"),0,Input.GetAxis("Vertical")),1);
  if(photo){saved+=(cam.transform.rotation*dir+Vector3.up*((Input.GetKey(KeyCode.Space)?1:0)-(Input.GetKey(KeyCode.LeftControl)?1:0)))*dt*12;return;}
  if(Key(KeyCode.F)){
   if(ride){if(Abs(ride.speed)<6)Mount(null);}
   else {var p=walker.transform.position;float a=Vector3.Distance(p,car.transform.position),b=Vector3.Distance(p,bike.transform.position);if(Min(a,b)<4)Mount(a<b?car:bike);}
  }
  if(ride){
   if(Key(KeyCode.R)){station=Clamp(Near(ride.transform.position),8,Coast.Length-8);ride.ResetTo(Coast.At(station,ride.bike?-2:-8),Coast.Rot(station));}
   if(Input.GetKey(KeyCode.H)){if(!horn.isPlaying)horn.Play();}else horn.Stop();return;
  }
  horn.Stop();
  if(Key(KeyCode.R))Spawn(Clamp(Near(walker.transform.position),6,Coast.Length-6));
  if(Key(KeyCode.E)){
   if(sit)Spawn(station);
   else{station=Round(Near(walker.transform.position)/60)*60;if(Vector3.Distance(walker.transform.position,Coast.At(station,-19))<4){sit=true;walker.enabled=false;yaw=Coast.Rot(station).eulerAngles.y-118;pitch=2;}}
  }
  if(sit)return;
  float h=Input.GetKey(KeyCode.LeftControl)?1.15f:1.8f;walker.height=h;walker.center=Vector3.up*(h*.5f);
  if(walker.isGrounded)vy=Key(KeyCode.Space)?5:-2;
  vy-=14*dt;float speed=Input.GetKey(KeyCode.LeftShift)?6:h<1.4f?1.4f:3;
  float moveAmt=dir.magnitude;
  step+=moveAmt*dt*speed*3;
  float curSin=Sin(step);
  if(walker.isGrounded&&moveAmt>.15f&&lastStepSin>=0&&curSin<0&&steps!=null){
   var sc=steps[Random.Range(0,steps.Length)];
   if(sc){footSfx.pitch=Random.Range(.9f,1.12f);footSfx.PlayOneShot(sc,speed>4?.42f:.26f);}
  }
  lastStepSin=curSin;
  walker.Move((Quaternion.Euler(0,yaw,0)*dir*speed+Vector3.up*vy)*dt);
  if(walker.transform.position.y< -2)Spawn(Clamp(Near(walker.transform.position),6,Coast.Length-6));
 }

 void LateUpdate(){
  if(!ride)cam.transform.position=photo?saved:sit?Coast.At(station,-19.25f)+Vector3.up*1.22f:walker.transform.position+Vector3.up*(walker.height-.17f+.023f*Sin(step));
  cam.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
  var p=cam.transform.position;sea.position=new Vector3(p.x,-1,p.z);
  float alt=Sin((hour-6.6f)*PI/12);night=Clamp01((.07f-alt)*6);
  Color haze=Color.Lerp(Color.Lerp(new Color(1,.58f,.32f),new Color(.47f,.72f,.91f),Clamp01(alt*3)),new Color(.045f,.07f,.15f),night);
  cam.backgroundColor=RenderSettings.fogColor=Color.Lerp(haze,Color.gray,wet*.6f);
  RenderSettings.fogDensity=.0019f+wet*.004f;RenderSettings.ambientLight=Color.Lerp(new Color(.63f,.63f,.68f),new Color(.24f,.28f,.40f),night);
  sun.transform.rotation=Quaternion.Euler((hour-6.6f)*15,-90,0);sun.intensity=(1-night)*1.15f;sun.color=Color.Lerp(new Color(1,.65f,.39f),Color.white,Clamp01(alt*3));
  RenderSettings.skybox.SetColor("_Haze",cam.backgroundColor);RenderSettings.skybox.SetVector("_Sun",-sun.transform.forward);RenderSettings.skybox.SetFloat("_Night",night);RenderSettings.skybox.SetFloat("_Rain",wet);G.Shine(night);ocean.SetColor("_Sky",cam.backgroundColor);ocean.SetVector("_Sun",-sun.transform.forward);ocean.SetFloat("_Wet",wet);

  if(Time.frameCount%30==0)Coast.Stream(p);
  if(quality>=1&&probe&&probe.enabled&&(Time.unscaledTime>nextProbe||Abs(hour-lastEnvHour)>.2f||Abs(wet-lastEnvWet)>.1f)){
   probe.transform.position=new Vector3(p.x,1.5f,p.z);
   probe.RenderProbe();
   RenderSettings.customReflectionTexture=probe.realtimeTexture;
   nextProbe=Time.unscaledTime+2.0f;lastEnvHour=hour;lastEnvWet=wet;
  }

  var e=rain.emission;e.rateOverTime=wet*(quality==0?1200:2600);rain.transform.rotation=Quaternion.Euler(90,0,0);
  if(wet<=.01f&&rain.particleCount>0)rain.Clear();
  float ns=Near(p);
  surf.transform.position=Coast.At(ns,-23);
  surf.volume=(ride?.22f:.68f)*(1f+.25f*wet);
  rainSfx.volume=wet*(ride?.26f:.55f);
  breezeSfx.volume=ride?Clamp01(Abs(ride.speed)/140f)*.32f:.16f;
 }

 void OnGUI(){
  if(testing)return;
  GUI.skin.label.fontSize=16;GUI.skin.button.fontSize=17;
  if(!paused){
   if(!photo){
    string prompt="";
    if(ride){
     string gearLabel=ride.gear<0?"R":ride.gear.ToString();
     prompt=$"{Abs(ride.speed):0} km/h   G {gearLabel}   {ride.rpm:0} rpm   {(ride.manual?"MAN":"AUTO")}   {(ride.running?"":"I Start   ")}[L] Lamps  [V] Wipers  [F] Exit";
    }else if(sit){
     prompt="Seated on Marine Drive promenade   [E] Stand up";
    }else{
     var wp=walker.transform.position;
     float da=Vector3.Distance(wp,car.transform.position),db=Vector3.Distance(wp,bike.transform.position);
     float bs=Round(Near(wp)/60)*60;
     float dbench=bs>0?Vector3.Distance(wp,Coast.At(bs,-19)):99f;
     string hint=Min(da,db)<4?$"   [F] {(da<db?"Drive Kestrel GT":"Ride Krait 1000")}":dbench<4?"   [E] Sit on bench":"";
     prompt="F Vehicle   E Seat   Tab Garage   T Sky   M Map   P Photo   Esc Menu"+hint;
    }
    GUI.Label(new Rect(20,20,960,35),prompt);
   }else if(!hudHide){
    GUI.Label(new Rect(20,20,760,35),$"PHOTO MODE   FOV {cam.fieldOfView:0}   WASD/Space/Ctrl Move   Scroll Zoom   [H] Hide HUD   [F12] Capture   [P] Exit");
   }
   if(stats)GUI.Label(new Rect(20,60,340,32),$"{1/Time.smoothDeltaTime:0} FPS  ({(quality==0?"Low":quality==1?"Med":"High")})");
   return;
  }
  GUILayout.BeginArea(new Rect(38,36,410,Min(645,Screen.height-45)),GUI.skin.box);
  GUILayout.Label("   M A R I N E   D R I V E     /     MUMBAI");GUILayout.Space(12);
  bool B(string s)=>GUILayout.Button(s,GUILayout.Height(36));
  if(B("Free roam   /   Resume"))Menu(0);
  if(panel==1){
   if(B("Vehicle selection"))Menu(3);
   if(B("Time & weather"))Menu(2);
   if(B("Coastal map & travel"))Menu(4);
   if(B("Settings"))Menu(5);
   if(B("Save progress"))SaveProgress();
   if(File.Exists(savePath)&&B("Load saved progress"))LoadProgress();
   if(B("Exit"))Application.Quit();
  }
  else if(panel==2){
   GUILayout.Label($"Time    {(int)hour:00}:{(int)(hour%1*60):00}");hour=GUILayout.HorizontalSlider(hour,0,23.99f);
   GUILayout.Label("Monsoon");wet=GUILayout.HorizontalSlider(wet,0,1);
   if(B("Sunset (Golden Hour)"))hour=18.35f;
   if(B("Queen's Necklace (Night)"))hour=21f;
   if(B("Midday"))hour=12.5f;
  }
  else if(panel==3){photo=false;if(B("Kestrel GT (Sports Coupe)"))Mount(car);if(B("Krait 1000 (Superbike)"))Mount(bike);}
  else if(panel==4){
   GUILayout.Label("Queen's Necklace 3.84 km Coastline");
   Rect mapRect=GUILayoutUtility.GetRect(370,190);
   GUI.Box(mapRect,"");
   Vector2 MapPt(Vector3 wp){
    float u=InverseLerp(-750,580,wp.x),v=1f-InverseLerp(-80,3320,wp.z);
    return new Vector2(mapRect.x+20+u*(mapRect.width-40),mapRect.y+12+v*(mapRect.height-24));
   }
   for(int s=0;s<=Coast.Length;s+=64){
    var pt=MapPt(Coast.At(s,0));
    GUI.DrawTexture(new Rect(pt.x-2,pt.y-2,4,4),Texture2D.whiteTexture);
   }
   void Pin(Vector3 wp,Color c,string lbl){
    var pt=MapPt(wp);var old=GUI.color;GUI.color=c;
    GUI.DrawTexture(new Rect(pt.x-4,pt.y-4,8,8),Texture2D.whiteTexture);
    GUI.color=old;GUI.Label(new Rect(pt.x+6,pt.y-10,120,22),lbl);
   }
   Pin(car.transform.position,new Color(1,.3f,.2f),"GT");
   Pin(bike.transform.position,new Color(.2f,1,.5f),"Bike");
   Pin(walker.transform.position,Color.cyan,"You");
   string[] names={"Nariman Point (60 m)","Marine Lines (1980 m)","Taraporewala / Charni (2640 m)","Girgaon Chowpatty (3540 m)"};
   float[] sts={60,1980,2640,3540};
   for(int i=0;i<names.Length;i++)if(B(names[i])){Mount(null);photo=false;Spawn(sts[i]);}
  }
  else {
   GUILayout.Label($"FOV: {cam.fieldOfView:0}");cam.fieldOfView=GUILayout.HorizontalSlider(cam.fieldOfView,48,100);
   GUILayout.Label($"Sensitivity: {sens:F1}");sens=GUILayout.HorizontalSlider(sens,.5f,6);
   GUILayout.Label("Quality Preset: "+(quality==0?"Low (30 FPS Safe)":quality==1?"Medium":"High"));
   GUILayout.BeginHorizontal();
   if(GUILayout.Button("Low"))ApplyQuality(0);
   if(GUILayout.Button("Medium"))ApplyQuality(1);
   if(GUILayout.Button("High"))ApplyQuality(2);
   GUILayout.EndHorizontal();
   foreach(int h in new[]{720,900,1080})if(B(h+"p"))Screen.SetResolution(h*16/9,h,Screen.fullScreen);
  }
  GUILayout.Space(8);GUILayout.Label("© OpenStreetMap contributors\nopenstreetmap.org/copyright");GUILayout.EndArea();
 }
}
