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
 if(hex.ToUpper()=="45464A"){
 var tex=new Texture2D(256,256,TextureFormat.RGB24,true);
 var pixels=new Color[65536];var rand=new System.Random(74);
 for(int i=0;i<pixels.Length;i++)pixels[i]=Color.white*(.65f+.35f*(float)rand.NextDouble());
 tex.SetPixels(pixels);tex.Apply();m.mainTexture=tex;m.mainTextureScale=new Vector2(3,3);}
 return mats[id]=m;}
 public static Material Glow(string hex){
 var m=M(hex,.271f);lights[m]=m.color;m.EnableKeyword("_EMISSION");return m;}
 public static void Shine(float value){foreach(var a in lights)a.Key.SetColor("_EmissionColor",a.Value*(value*3));}
 public static Transform Node(Transform parent,Vector3 localPos){
 var t=new GameObject("Group").transform;t.SetParent(parent,false);t.localPosition=localPos;return t;}
 static Transform Part(Transform p,Vector3 v,Vector3 s,Material m,bool col,PrimitiveType type){
 var g=GameObject.CreatePrimitive(type);var t=g.transform;t.SetParent(p,false);t.localPosition=v;t.localScale=s;
 g.GetComponent<Renderer>().sharedMaterial=m;if(!col){var c=g.GetComponent<Collider>();c.enabled=false;Object.Destroy(c);}return t;}
 public static Transform Box(Transform parent,Vector3 localPos,Vector3 size,Material mat,bool collider=false)=>Part(parent,localPos,size,mat,collider,PrimitiveType.Cube);
 public static Transform Cyl(Transform parent,Vector3 localPos,Vector3 size,Material mat,bool collider=false)=>Part(parent,localPos,new Vector3(size.x,size.y*.5f,size.z),mat,collider,PrimitiveType.Cylinder);
 public static void Batch(Transform root){
 var groups=new Dictionary<Material,List<CombineInstance>>();
 foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
 var m=r.sharedMaterial;if(!m||r.sharedMaterials.Length!=1)continue;
 if(!groups.ContainsKey(m))groups[m]=new();
 var f=r.GetComponent<MeshFilter>();groups[m].Add(new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*r.localToWorldMatrix});
 r.enabled=false;if(r.transform!=root&&r.transform.childCount==0&&!(r.GetComponent<Collider>()?.enabled??false))Object.Destroy(r.gameObject);}
 foreach(var kv in groups){var n=Node(root,Vector3.zero).gameObject;var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(kv.Value.ToArray());n.AddComponent<MeshFilter>().sharedMesh=mesh;n.AddComponent<MeshRenderer>().sharedMaterial=kv.Key;}}
}
