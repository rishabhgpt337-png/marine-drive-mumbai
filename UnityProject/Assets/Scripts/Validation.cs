using UnityEngine;
using System.Collections;
using System.IO;
using System;
using System.Collections.Generic;
using Unity.Profiling;
public partial class World{
 bool testing;
 string qaDir;
 void StartValidation(){
  testing=Array.IndexOf(Environment.GetCommandLineArgs(),"-marineQA")>=0;
  if(!testing)return;
  Application.runInBackground=true;
  qaDir=Path.GetFullPath(Path.Combine(Application.dataPath,Application.isEditor?"../../Screenshots/Unity/Editor":"../../../Screenshots/Unity/Player"));
  Directory.CreateDirectory(qaDir);Debug.Log("QA PLAY "+qaDir);
  StartCoroutine(Check());
 }
 IEnumerator Snap(string title){
  for(int i=0;i<5;i++)yield return null;
  var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
  var before=RenderTexture.active;var prior=cam.targetTexture;
  cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
  var t=new Texture2D(1280,720,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();
  File.WriteAllBytes(Path.Combine(qaDir,title+".png"),t.EncodeToPNG());
  Destroy(t);cam.targetTexture=prior;RenderTexture.active=before; RenderTexture.ReleaseTemporary(rt);Debug.Log("CAPTURE "+title+" "+cam.transform.position);
 }
 void View(float s,float x,float h,float turn,float tilt){
  photo=true;saved=Coast.At(s,x)+Vector3.up*h;yaw=Coast.Rot(s).eulerAngles.y+turn;pitch=tilt;
 }
 IEnumerator Check(){
  yield return null;
  Menu(0);Spawn(60);yaw=-80;pitch=6;
  yield return Snap("01 Promenade");
  sit=true;station=60;walker.enabled=false;
  yield return Snap("02 Sunset");
  sit=false;hour=15.7f;
  View(65,-12,1.27f,136,7);yield return Snap("03 Coupe");
  View(55.6f,-4,1.23f,139,10);yield return Snap("04 Bike");
  photo=false; Mount(car);yield return Snap("05 Cockpit");
  Mount(bike);pitch=11;yield return Snap("06 Rider");
  Mount(null);View(118,-14,1.68f,42,-9);yield return Snap("07 Buildings");
  View(90,-7,1.1f,0,8);yield return Snap("08 Road");
  View(180,-21,1.5f,-80,14);yield return Snap("09 Ocean");
  hour=21;View(320,-15,1.65f,7,3);yield return Snap("10 Night");
  hour=12;wet=1;yield return new WaitForSeconds(.8f);yield return Snap("11 Rain");
  wet=0;hour=16.8f;photo=false;Mount(car);pitch=16;car.testMode=true;car.steerInput=.4f;
  for(int i=0;i<15;i++)yield return new WaitForFixedUpdate();
  yield return Snap("12 Hands");
  car.steerInput=0;car.testMode=false;
  Debug.Log("QA SHOTS COMPLETE");
  yield return Measure();
  if(Extended!=null)yield return Extended(this);
  Debug.Log("QA COMPLETE");
  #if UNITY_EDITOR
  UnityEditor.EditorApplication.ExitPlaymode();
  #else
  Application.Quit();
  #endif
 }
 public static Func<World,IEnumerator> Extended;
 IEnumerator SampleWindow(string label,int frames,System.Text.StringBuilder sb){
  var list=new List<float>();
  string[] names={"Draw Calls Count","SetPass Calls Count","Triangles Count","Total Used Memory","Texture Memory","GC Allocated In Frame","Main Thread","Physics.Simulate"};
  var rec=new ProfilerRecorder[names.Length];
  for(int i=0;i<names.Length;i++)rec[i]=ProfilerRecorder.StartNew(i<3?ProfilerCategory.Render:i<6?ProfilerCategory.Memory:i==6?ProfilerCategory.Internal:ProfilerCategory.Physics,names[i],frames);
  for(int i=0;i<12;i++)yield return null;
  var ft=new FrameTiming[1];double gpu=0,cpu=0;int gpuN=0,cpuN=0;
  float elapsed=0;for(int i=0;i<frames;i++){
   FrameTimingManager.CaptureFrameTimings();yield return null;
   if(FrameTimingManager.GetLatestTimings(1,ft)>0){if(ft[0].gpuFrameTime>0){gpu+=ft[0].gpuFrameTime;gpuN++;}if(ft[0].cpuFrameTime>0){cpu+=ft[0].cpuFrameTime;cpuN++;}}
   float d=Time.unscaledDeltaTime;list.Add(d);elapsed+=d;
  }
  list.Sort();
  sb.AppendLine($"Device {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}, {label}, {frames} frames");
  sb.AppendLine($"FPS {frames/elapsed:F2}, worst two frames FPS {2/(list[frames-2]+list[frames-1]):F2}, frame timing CPU ms {(cpuN==0?"unavailable":(cpu/cpuN).ToString("F2"))}, GPU ms {(gpuN==0?"unavailable":(gpu/gpuN).ToString("F2"))}");
  for(int i=0;i<names.Length;i++){
   var a=rec[i];if(!a.Valid||a.Count==0) sb.AppendLine(names[i]+" unavailable");else{double sum=0;for(int j=0;j<a.Count;j++)sum+=a.GetSample(j).Value;sb.AppendLine(names[i]+" "+(sum/a.Count).ToString("F2")+" "+a.UnitType);}
   if(a.Valid)a.Dispose();
  }
 }
 IEnumerator Measure(){
  var sb=new System.Text.StringBuilder();
  Mount(car);
  ApplyQuality(0);
  yield return SampleWindow("stationary cockpit (Low 720p 30fps cap)",90,sb);

  // Real driving benchmark down Marine Drive at 1280x720 (Low preset, 30 FPS cap)
  car.ResetTo(Coast.At(60,-8),Coast.Rot(60));
  car.testMode=true;car.throttleInput=.75f;car.steerInput=0;
  yield return SampleWindow("driving coastal boulevard (Low 720p 30fps cap)",120,sb);

  car.throttleInput=0;car.testMode=false;
  string report=sb.ToString();
  Debug.Log(report);File.WriteAllText(Path.Combine(qaDir,"performance.txt"),report);
 }
}
