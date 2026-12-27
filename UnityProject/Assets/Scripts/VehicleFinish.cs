using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
public class SynthVoice:MonoBehaviour {
 public volatile bool ready,active,bike;
 public volatile float rpm,load;
 public double sampleRate=48000;
 double phase;
 void OnAudioFilterRead(float[] data,int channels){
  if(!ready||World.paused){System.Array.Clear(data,0,data.Length);return;}
  float firingHz=Max(18f,(rpm/60f)*(bike?2f:3f));
  double step=firingHz/sampleRate;
  float gain=(active?.055f:.015f)*(.45f+load*.55f);
  for(int i=0;i<data.Length;i+=channels){
   phase+=step;if(phase>=1.0)phase-=1.0;
   float p=(float)phase;
   float wave=Sin(p*2*PI)*.55f+Sin(p*4*PI)*.28f+Sin(p*6*PI)*.14f;
   float sample=wave*gain;
   for(int c=0;c<channels;c++)data[i+c]+=sample;
  }
 }
}
public class VehicleFinish:MonoBehaviour {
 Ride ride; Transform model;
 Dictionary<string,Material> set=new();
 Material brake,head,amber; Light beam;
 TextMesh dash; Camera rear; RenderTexture feed;
 AudioSource low,high,skid,shock,synth;SynthVoice synthVoice;int lastGear;float pulse;
 public static void Apply(Ride ride,Transform model){
  var f=ride.gameObject.AddComponent<VehicleFinish>(); f.ride=ride;f.model=model;f.Setup();}
 Material Surface(string name){
  if(set.TryGetValue(name,out var m))return m;
  string s=name.ToLowerInvariant();int i=name.LastIndexOf('_');
  Color c=Color.gray;
  if(i>=0&&name.Length>=i+7)ColorUtility.TryParseHtmlString("#"+name.Substring(i+1,6),out c);
  bool glass=s.Contains("glass"),paint=s.Contains("paint"),metal=s.Contains("alloy")||s.Contains("chrome")||s.Contains("steel")||s.Contains("metal")||s.Contains("rim");
  bool mirror=s.Contains("mirror");
  var src=Resources.Load<Material>(glass?"Glazing":paint?"Enamel":mirror?"Dash":"Surface");
  m=new Material(src?src:Resources.Load<Material>("Surface")){name=name};
  if(glass)c.a=.135f;
  m.SetColor("_BaseColor",mirror?Color.white:c);
  if(!mirror){m.SetFloat("_Smoothness",glass?.96f:paint?.88f:metal?.72f:.29f);m.SetFloat("_Metallic",paint?.45f:metal?.84f:.04f);}
  if(s.Contains("headlight")||s.Contains("brake_")||s.Contains("taillight")||s.Contains("display")||s.Contains("amber")){
   m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*1.1f);
   if(s.Contains("headlight"))head=m;
   else if(s.Contains("amber"))amber=m;
   else if(!s.Contains("display"))brake=m;}
  if(mirror){m.SetTexture("_BaseMap",feed);m.SetTextureScale("_BaseMap",new Vector2(-1,1));m.SetTextureOffset("_BaseMap",Vector2.right);}
  return set[name]=m;
 }
 AudioSource Loop(string clip,GameObject host=null){
  var a=(host?host:gameObject).AddComponent<AudioSource>();a.clip=Resources.Load<AudioClip>("Audio/"+clip);a.volume=0;a.loop=true;
  a.spatialBlend=.68f;a.minDistance=2;a.maxDistance=55;if(a.clip)a.Play();return a;
 }
 void Setup(){
  bool bike=ride.bike;
  rear=G.Node(transform,new Vector3(0,bike?1.2f:1.14f,bike?-1.28f:-2.42f)).gameObject.AddComponent<Camera>();
  rear.enabled=false;rear.transform.localRotation=Quaternion.Euler(5,180,0);rear.fieldOfView=41;rear.farClipPlane=110;rear.nearClipPlane=.12f;
  feed=new RenderTexture(192,76,16);feed.Create();rear.targetTexture=feed;
  foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
   Material[] ms=r.sharedMaterials;for(int j=0;j<ms.Length;j++)if(ms[j])ms[j]=Surface(ms[j].name);r.sharedMaterials=ms;
  }
  Debug.Log("Imported "+ride.name+" eye "+ride.eye.localPosition+" "+string.Join(", ",set.Keys));
  if(ride.instruments){
   dash=G.Node(transform,transform.InverseTransformPoint(ride.instruments.position)+new Vector3(0,.007f,-.019f)).gameObject.AddComponent<TextMesh>();
   dash.transform.localRotation=Quaternion.Euler(bike?19:4,0,0);
   dash.anchor=TextAnchor.MiddleCenter;dash.alignment=TextAlignment.Center;dash.fontSize=58;dash.characterSize=bike?.0046f:.007f;dash.color=new Color(.73f,.94f,1);
  }
  beam=G.Node(transform,new Vector3(0,.8f,bike?1.02f:2.26f)).gameObject.AddComponent<Light>();beam.type=LightType.Spot;beam.transform.localRotation=Quaternion.Euler(8,0,0);beam.spotAngle=64;beam.innerSpotAngle=27;beam.range=48;beam.intensity=42;beam.color=new Color(.94f,.96f,1);
  low=Loop(bike?"bikelo":"gtlo");
  var hiHost=G.Node(transform,Vector3.zero).gameObject;hiHost.name="EngineHighAudio";
  high=Loop(bike?"bikehi":"gthi",hiHost);
  skid=Loop("road");shock=Loop("step2");shock.Stop();shock.loop=false;
  var lp=hiHost.AddComponent<AudioLowPassFilter>();lp.cutoffFrequency=bike?15000:6800;
  // Harmonic RPM synth layer on its own GameObject (Unity requires single AudioSource per OnAudioFilterRead GO).
  var synthHost=G.Node(transform,Vector3.zero).gameObject;synthHost.name="EngineSynthAudio";
  synthVoice=synthHost.AddComponent<SynthVoice>();
  synthVoice.sampleRate=Max(8000,AudioSettings.outputSampleRate);
  synthVoice.bike=bike;
  synth=synthHost.AddComponent<AudioSource>();synth.spatialBlend=.65f;synth.minDistance=2;synth.maxDistance=50;synth.loop=true;synth.volume=0;
  synth.clip=AudioClip.Create(ride.name+"_synth",4800,1,24000,false);
  float[] pad=new float[4800];for(int i=0;i<pad.Length;i++)pad[i]=0.001f;synth.clip.SetData(pad,0);synth.Play();
  synthVoice.ready=true;
 }
 void LateUpdate(){
  var r=ride;
  if(synthVoice){synthVoice.ready=r!=null&&r.running;synthVoice.active=r!=null&&r.active;synthVoice.rpm=r!=null?r.rpm:0f;synthVoice.load=r!=null?r.load:0f;}
  bool lit=r.running&&(r.lamps||World.night>.4f);beam.enabled=lit;
  if(head)head.SetColor("_EmissionColor",Color.white*(lit?2.4f:.17f));
  if(brake)brake.SetColor("_EmissionColor",Color.red*(r.braking?3.5f:lit?1.1f:.18f));
  if(amber)amber.SetColor("_EmissionColor",new Color(1f,.58f,.08f)*(r.blink!=0&&((int)(Time.time*3)%2==0)?2.8f:.15f));
  float mix=InverseLerp(r.bike?3800:2400,r.bike?8000:5600,r.rpm);
  float volume=r.running&&!World.paused?(r.active?.29f:.08f):0;
  low.pitch=Clamp(r.rpm/(r.bike?3100:2200),.48f,2.15f);high.pitch=Clamp(r.rpm/(r.bike?7700:5450),.6f,2);
  low.volume=volume*(1-mix);high.volume=volume*mix*(.65f+r.load);
  synth.volume=volume;
  skid.volume=World.paused?0:Clamp01(Abs(r.speed)/235+Abs(r.slip)*.35f)*.26f;
  if(r.active&&!World.paused&&(r.gear!=lastGear||r.suspensionImpact>2)&&Time.time>pulse){pulse=Time.time+.26f;shock.volume=.18f;shock.Play();}lastGear=r.gear;
  if(!r.active)return;
  if(dash&&Time.frameCount%3==0)dash.text=r.running?$"{Abs(r.speed):000}   {(r.gear<0?"R":r.gear.ToString())}":"";
  int mirrorSkip=World.qualityTier==0?10:World.qualityTier==1?5:3;
  if(Time.frameCount%mirrorSkip==0)rear.Render();
 }
 void OnDestroy(){if(feed){feed.Release();Destroy(feed);}if(synth&&synth.clip)Destroy(synth.clip);}
}
