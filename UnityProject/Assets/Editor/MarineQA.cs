using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System;
[InitializeOnLoad]
public static class MarineQA{
 static string file=Path.GetFullPath("../Tests/editor-command.txt");
 static bool Enabled=>Array.IndexOf(Environment.GetCommandLineArgs(),"-marineQA")>=0;
 static double next;
 static MarineQA(){if(Enabled)EditorApplication.update+=Poll;}
 public static void Begin(){
  Surfaces.Prepare();EditorSceneManager.OpenScene("Assets/Scenes/MarineDrive.unity");
  var go=new GameObject("Marine_Verification");
  Selection.activeGameObject=go;
  if(GameObject.Find("Marine_Verification")!=go || !go.scene.IsValid())throw new Exception("Hierarchy verification failed");
  Debug.Log("VERIFIED hierarchy "+go.scene.name+" roots="+go.scene.rootCount+" id="+go.GetInstanceID());
  UnityEngine.Object.DestroyImmediate(go);
  Debug.Log("VERIFIED removed="+(GameObject.Find("Marine_Verification")==null));
  SessionState.SetBool("MarineQA",true);
  EditorApplication.EnterPlaymode();
 }
 static void Poll(){
  if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.5;
  if(!File.Exists(file)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  string cmd=File.ReadAllText(file).Trim();if(cmd=="")return;
  File.Delete(file); Debug.Log("QA COMMAND "+cmd);
  if(cmd=="stop")EditorApplication.ExitPlaymode();
  else if(cmd=="refresh")AssetDatabase.Refresh();
  else if(cmd=="play")Begin();
  else if(cmd=="build"){Builder.Windows();Debug.Log("BUILD COMPLETE");}
  else if(cmd=="exit")EditorApplication.Exit(0);
  else if(cmd=="setup")Builder.Setup();
 }
}

