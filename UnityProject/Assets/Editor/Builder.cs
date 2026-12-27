using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

public static class Builder
{
    const string ScenePath = "Assets/Scenes/MarineDrive.unity";
    const string PipelinePath = "Assets/Settings/MarinePipeline.asset";
    const string RendererPath = "Assets/Settings/MarineRenderer.asset";
    const string SurfacePath = "Assets/Resources/Surface.mat";
    const string EmissionPath = "Assets/Resources/LightVariant.mat";

    // Enable UnityEngine.Input and the new input package together. The build
    // runs in a fresh Editor process because this setting requires a restart.
    static void ConfigureInput()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var mode = settings.FindProperty("activeInputHandler");
        if (mode == null) throw new InvalidOperationException("Missing activeInputHandler on PlayerSettings");
        mode.intValue = 2;
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings.targetObject);
        var input = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset")[0]);
        var axes = input.FindProperty("m_Axes");
        void Axis(string name, string positive, string negative, string altPositive, string altNegative, int mouse)
        {
            for (int i=0;i<axes.arraySize;i++)
                if (axes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue==name) return;
            int index=axes.arraySize;
            axes.arraySize=index+1;
            var ax=axes.GetArrayElementAtIndex(index);
            ax.FindPropertyRelative("m_Name").stringValue=name;
            ax.FindPropertyRelative("positiveButton").stringValue=positive;
            ax.FindPropertyRelative("negativeButton").stringValue=negative;
            ax.FindPropertyRelative("altPositiveButton").stringValue=altPositive;
            ax.FindPropertyRelative("altNegativeButton").stringValue=altNegative;
            ax.FindPropertyRelative("gravity").floatValue=mouse<0?3:0;
            ax.FindPropertyRelative("sensitivity").floatValue=mouse<0?3:.1f;
            ax.FindPropertyRelative("dead").floatValue=.001f;
            ax.FindPropertyRelative("invert").boolValue=false;
            ax.FindPropertyRelative("snap").boolValue=mouse<0;
            ax.FindPropertyRelative("type").intValue=mouse<0?0:1;
            ax.FindPropertyRelative("axis").intValue=Math.Max(mouse,0);
            ax.FindPropertyRelative("joyNum").intValue=0;
        }
        Axis("Horizontal","d","a","right","left",-1);
        Axis("Vertical","w","s","up","down",-1);
        Axis("Mouse X","","","","",0);
        Axis("Mouse Y","","","","",1);
        input.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(input.targetObject);
    }
    static void ConfigureGraphics()
    {
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (!renderer)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);
        }
        ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
        EditorUtility.SetDirty(renderer);
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (!pipeline)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline,PipelinePath);
        }
        pipeline.msaaSampleCount=2;
        pipeline.renderScale=.92f;
        pipeline.supportsHDR=true;
        pipeline.useSRPBatcher=true;
        pipeline.shadowDistance=68;
        pipeline.shadowCascadeCount=2;
        EditorUtility.SetDirty(pipeline);
        GraphicsSettings.defaultRenderPipeline=pipeline;
        QualitySettings.renderPipeline=pipeline;
        QualitySettings.streamingMipmapsActive=true;
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        if (!lit) throw new InvalidOperationException("URP Lit shader unavailable");
        var sea=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Sea.shader");
        if (!sea || ShaderUtil.ShaderHasError(sea)) throw new InvalidOperationException("Sea.shader failed import");
        if (!AssetDatabase.LoadAssetAtPath<Material>(SurfacePath))
            AssetDatabase.CreateAsset(new Material(lit){enableInstancing=true},SurfacePath);
        // Preserve the variant used at runtime for G.Glow streetlights.
        if (!AssetDatabase.LoadAssetAtPath<Material>(EmissionPath))
        {
            var emission=new Material(lit){enableInstancing=true};
            emission.EnableKeyword("_EMISSION");
            emission.SetColor("_EmissionColor", Color.white);
            AssetDatabase.CreateAsset(emission,EmissionPath);
        }
    }
    [MenuItem("Marine Drive/Prepare project")]
    public static void Setup()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string dir in new[]{"Scenes","Settings","Resources"})
            if (!AssetDatabase.IsValidFolder("Assets/"+dir)) AssetDatabase.CreateFolder("Assets",dir);
        PlayerSettings.productName="Marine Drive Mumbai";
        PlayerSettings.companyName="Marine Drive";
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        ConfigureInput();
        ConfigureGraphics();
        var scene = File.Exists(ScenePath) ?
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single) :
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if (!UnityEngine.Object.FindFirstObjectByType<World>())
            new GameObject("Marine Drive • Mumbai").AddComponent<World>();
        if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Unable to save scene");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("Marine Drive scene ready. Restart Unity before building.");
    }
    [MenuItem("Marine Drive/Build Windows")]
    public static void Windows()
    {
#if !ENABLE_LEGACY_INPUT_MANAGER
        throw new BuildFailedException("Run Builder.Setup and restart Unity to activate both input backends.");
#else
        var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Builds/UnityWindows/MarineDriveMumbai.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        if (!File.Exists(ScenePath) || !Resources.Load<Material>("Surface") || !Resources.Load<Shader>("Sea"))
            throw new BuildFailedException("Missing resources, run Builder.Setup first.");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{ScenePath}, locationPathName=output,
            target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
        });
        if (report.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("Unity build failed with "+report.summary.totalErrors+" errors");
        Debug.Log("Windows build succeeded at "+output);
#endif
    }
}
