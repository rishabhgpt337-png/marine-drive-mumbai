using UnityEngine;
using System.Collections.Generic;
public static class G {
 static Dictionary<string,Material> mats=new();
 static Dictionary<Material,Color> lights=new();
 public static Material M(string hex,float smooth=.25f,float metal=0){
  string id=hex+":"+smooth+":"+metal;
  if(mats.TryGetValue(id,out var m))return m;
  ColorUtility.TryParseHtmlString("#"+hex.TrimStart('#'),out Color c);
  m=new Material(Resources.Load<Material>("Surface")){color=c,enableInstancing=true};
  m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
  string surface=hex switch{"45464A"=>"asphalt_02","535557"=>"asphalt_04","B6A995"=>"brushed_concrete","877F72"=>"chipped_concrete","807E77"=>"chipped_concrete","625F59"=>"chipped_concrete","494D4D"=>"chipped_concrete","C8AC7B"=>"coast_sand_01",_=>null};
  if(surface!=null){
   var source=Resources.Load<Material>("PBR/"+surface);
   if(source){Object.Destroy(m);m=new Material(source);m.enableInstancing=true;m.color=hex=="45464A"?Color.white:Color.Lerp(Color.white,c,.51f);}
  }
  return mats[id]=m;
 }
 public static Material Glow(string hex){
  var m=M(hex,.271f);lights[m]=m.color;m.EnableKeyword("_EMISSION");return m;
 }
 public static void Shine(float value){
  float w=Mathf.Clamp01(World.wet);
  var road=M("45464A");
  road.SetFloat("_Smoothness",Mathf.Lerp(.34f,.90f,w));
  road.SetFloat("_Metallic",Mathf.Lerp(0f,.14f,w));
  road.SetFloat("_BumpScale",Mathf.Lerp(.68f,.38f,w));
  road.color=Color.Lerp(Color.white,new Color(.46f,.52f,.62f),w);
  var flag=M("B6A995");
  flag.SetFloat("_Smoothness",Mathf.Lerp(.35f,.82f,w));
  flag.color=Color.Lerp(Color.Lerp(Color.white,new Color(.71f,.66f,.58f),.51f),new Color(.42f,.45f,.50f),w*.65f);
  foreach(var a in lights)a.Key.SetColor("_EmissionColor",a.Value*(value*3.8f));
 }
 public static Transform Node(Transform parent,Vector3 localPos){
  var t=new GameObject("Group").transform;t.SetParent(parent,false);t.localPosition=localPos;return t;
 }
 static Transform Part(Transform p,Vector3 v,Vector3 s,Material m,bool col,PrimitiveType type){
  var g=GameObject.CreatePrimitive(type);var t=g.transform;t.SetParent(p,false);t.localPosition=v;t.localScale=s;
  g.GetComponent<Renderer>().sharedMaterial=m;if(!col){var c=g.GetComponent<Collider>();c.enabled=false;Object.Destroy(c);}return t;
 }
 public static Transform Box(Transform parent,Vector3 localPos,Vector3 size,Material mat,bool collider=false)=>Part(parent,localPos,size,mat,collider,PrimitiveType.Cube);
 public static Transform Cyl(Transform parent,Vector3 localPos,Vector3 size,Material mat,bool collider=false)=>Part(parent,localPos,new Vector3(size.x,size.y*.5f,size.z),mat,collider,PrimitiveType.Cylinder);
 public static void Batch(Transform root){
  var groups=new Dictionary<Material,List<CombineInstance>>();
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   var m=r.sharedMaterial;if(!m||r.sharedMaterials.Length!=1)continue;
   if(!groups.ContainsKey(m))groups[m]=new();
   var f=r.GetComponent<MeshFilter>();groups[m].Add(new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*r.localToWorldMatrix});
   r.enabled=false;if(r.transform!=root&&r.transform.childCount==0&&!(r.GetComponent<Collider>()?.enabled??false))Object.Destroy(r.gameObject);
  }
  foreach(var kv in groups){var n=Node(root,Vector3.zero).gameObject;var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(kv.Value.ToArray());n.AddComponent<MeshFilter>().sharedMesh=mesh;n.AddComponent<MeshRenderer>().sharedMaterial=kv.Key;}
 }
}
