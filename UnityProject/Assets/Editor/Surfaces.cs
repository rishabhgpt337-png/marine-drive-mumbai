using UnityEngine;
using UnityEditor;
using System.IO;
public class Surfaces:AssetPostprocessor {
 void OnPreprocessTexture(){
  if(!assetPath.Contains("/PBR/"))return;
  Configure((TextureImporter)assetImporter);
 }
 static void Configure(TextureImporter t){
  bool normal=t.assetPath.Contains("_nor_gl"),linear=!t.assetPath.Contains("Diffuse");
  if(normal)t.textureType=TextureImporterType.NormalMap;
  t.sRGBTexture=!linear;t.anisoLevel=8;t.mipmapEnabled=true;t.streamingMipmaps=true;t.maxTextureSize=1024;t.textureCompression=TextureImporterCompression.CompressedHQ;
 }
 [MenuItem("Marine Drive/Build surfaces")]
 public static void Prepare(){
  string root="Assets/Resources/PBR/";
  foreach(string name in new[]{"asphalt_02","asphalt_04","brushed_concrete","chipped_concrete","coast_sand_01","clay_plaster"}){
   Texture2D Load(string key){
    string path=root+name+key;
    var t=(TextureImporter)AssetImporter.GetAtPath(path);
    if(t==null)throw new FileNotFoundException(path);
    if(t.anisoLevel!=8||!t.streamingMipmaps){Configure(t);t.SaveAndReimport();}
    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
   }
   string dest=root+name+".mat";
   var m=AssetDatabase.LoadAssetAtPath<Material>(dest);
   if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,dest);}
   m.SetTexture("_BaseMap",Load("_Diffuse.jpg"));m.SetTexture("_BumpMap",Load("_nor_gl.jpg"));m.SetFloat("_BumpScale",.71f);
   var mask=Load("_Mask.png");m.SetTexture("_OcclusionMap",mask);m.SetTexture("_MetallicGlossMap",mask);
   foreach(var kw in new[]{"_NORMALMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP"})m.EnableKeyword(kw);
   m.SetFloat("_Smoothness",.7f);m.SetTextureScale("_BaseMap",new Vector2(.25f,.25f));m.enableInstancing=true;EditorUtility.SetDirty(m);
  }
  void Variant(string id,string shader,params string[] keys){
   string dest="Assets/Resources/"+id+".mat";
   if(AssetDatabase.LoadAssetAtPath<Material>(dest))return;
   var m=new Material(Shader.Find("Universal Render Pipeline/"+shader));
   foreach(string k in keys)m.EnableKeyword(k);
   if(id=="Glazing"){
    m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);
    m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;m.SetShaderPassEnabled("ShadowCaster",false);
   }
   if(id=="Enamel"){m.SetFloat("_ClearCoatMask",1);m.SetFloat("_ClearCoatSmoothness",.93f);}
   AssetDatabase.CreateAsset(m,dest);
  }
  Variant("Glazing","Lit","_SURFACE_TYPE_TRANSPARENT");
  Variant("Enamel","Complex Lit","_CLEARCOAT");
  Variant("Dash","Unlit");
  AssetDatabase.SaveAssets();
 }
}
