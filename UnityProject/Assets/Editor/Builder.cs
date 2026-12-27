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
    const string PipelineLowPath = "Assets/Resources/MarinePipelineLow.asset";
    const string PipelineMedPath = "Assets/Resources/MarinePipelineMed.asset";
    const string RendererPath = "Assets/Settings/MarineRenderer.asset";
    const string RendererLowPath = "Assets/Settings/MarineRendererLow.asset";
    const string VolumePath = "Assets/Resources/MarineVolumeProfile.asset";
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
        var ppData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        if (ppData) renderer.postProcessData = ppData;

        // Ensure Screen Space Ambient Occlusion renderer feature is attached once.
        ScreenSpaceAmbientOcclusion ssao = null;
        foreach (var feat in renderer.rendererFeatures)
            if (feat is ScreenSpaceAmbientOcclusion s) { ssao = s; break; }
        if (!ssao)
        {
            ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "ScreenSpaceAmbientOcclusion";
            AssetDatabase.AddObjectToAsset(ssao, renderer);
            var rso = new SerializedObject(renderer);
            var feats = rso.FindProperty("m_RendererFeatures");
            int idx = feats.arraySize;
            feats.arraySize = idx + 1;
            feats.GetArrayElementAtIndex(idx).objectReferenceValue = ssao;
            var fmap = rso.FindProperty("m_RendererFeatureMap");
            if (fmap != null)
            {
                fmap.arraySize = idx + 1;
                fmap.GetArrayElementAtIndex(idx).longValue = ssao.GetInstanceID();
            }
            rso.ApplyModifiedPropertiesWithoutUndo();
            renderer.SetDirty();
        }
        var ssaoSo = new SerializedObject(ssao);
        var st = ssaoSo.FindProperty("m_Settings");
        if (st != null)
        {
            st.FindPropertyRelative("AOMethod").intValue = 1; // InterleavedGradient (fast)
            st.FindPropertyRelative("Downsample").boolValue = true;
            st.FindPropertyRelative("AfterOpaque").boolValue = false;
            st.FindPropertyRelative("Source").intValue = 0; // Depth
            st.FindPropertyRelative("Intensity").floatValue = 0.65f;
            st.FindPropertyRelative("DirectLightingStrength").floatValue = 0.25f;
            st.FindPropertyRelative("Radius").floatValue = 0.35f;
            st.FindPropertyRelative("Samples").intValue = 2; // Low (4 samples)
            st.FindPropertyRelative("BlurQuality").intValue = 1; // Medium Gaussian
            st.FindPropertyRelative("Falloff").floatValue = 80f;
            ssaoSo.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(ssao);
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
        pipeline.shadowDistance=74;
        pipeline.shadowCascadeCount=2;
        pipeline.supportsCameraDepthTexture=true;
        var pso = new SerializedObject(pipeline);
        var softProp = pso.FindProperty("m_SoftShadowsSupported");
        if (softProp != null) softProp.boolValue = true;
        var softQual = pso.FindProperty("m_SoftShadowQuality");
        if (softQual != null) softQual.intValue = 1; // Medium
        pso.ApplyModifiedPropertiesWithoutUndo();

        // Create/update post-processing volume profile in Resources so runtime can load it directly.
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);
        }
        void EnsureOverride<T>(Action<T> init) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var comp))
            {
                comp = ScriptableObject.CreateInstance<T>();
                comp.name = typeof(T).Name;
                profile.components.Add(comp);
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            comp.active = true;
            init(comp);
            EditorUtility.SetDirty(comp);
        }
        EnsureOverride<Bloom>(b => {
            b.threshold.Override(1.18f);
            b.intensity.Override(0.35f);
            b.scatter.Override(0.58f);
            b.highQualityFiltering.Override(false);
        });
        EnsureOverride<Tonemapping>(t => {
            t.mode.Override(TonemappingMode.ACES);
        });
        EnsureOverride<ColorAdjustments>(c => {
            c.postExposure.Override(0.05f);
            c.contrast.Override(7f);
            c.saturation.Override(6f);
        });
        EditorUtility.SetDirty(profile);
        var volProp = pso.FindProperty("m_VolumeProfile");
        if (volProp != null) { volProp.objectReferenceValue = profile; pso.ApplyModifiedPropertiesWithoutUndo(); }

        EditorUtility.SetDirty(pipeline);

        // Conservative Low-tier URP renderer + pipeline (no SSAO, no depth prepass, 1024 hard shadows, MSAA off)
        var rendererLow = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererLowPath);
        if (!rendererLow)
        {
            rendererLow = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererLow, RendererLowPath);
        }
        ResourceReloader.ReloadAllNullIn(rendererLow, "Packages/com.unity.render-pipelines.universal");
        EditorUtility.SetDirty(rendererLow);

        var pipelineLow = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineLowPath);
        if (!pipelineLow)
        {
            pipelineLow = UniversalRenderPipelineAsset.Create(rendererLow);
            AssetDatabase.CreateAsset(pipelineLow, PipelineLowPath);
        }
        pipelineLow.msaaSampleCount = 1;
        pipelineLow.renderScale = 0.85f;
        pipelineLow.supportsHDR = false;
        pipelineLow.useSRPBatcher = true;
        pipelineLow.shadowDistance = 48;
        pipelineLow.shadowCascadeCount = 1;
        pipelineLow.supportsCameraDepthTexture = false;
        var pLowSo = new SerializedObject(pipelineLow);
        var lowShadowRes = pLowSo.FindProperty("m_MainLightShadowmapResolution");
        if (lowShadowRes != null) lowShadowRes.intValue = 1024;
        var lowSoft = pLowSo.FindProperty("m_SoftShadowsSupported");
        if (lowSoft != null) lowSoft.boolValue = false;
        pLowSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipelineLow);

        // Medium/High pipeline copy in Resources so runtime ApplyQuality(tier) can swap cleanly
        AssetDatabase.SaveAssets();
        if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineMedPath))
            AssetDatabase.DeleteAsset(PipelineMedPath);
        AssetDatabase.CopyAsset(PipelinePath, PipelineMedPath);
        var pipelineMed = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineMedPath);

        // Register both Low and Med/High pipelines in QualitySettings so Unity never strips SSAO shaders
        var qsObj = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
        var qso = new SerializedObject(qsObj);
        var qLevels = qso.FindProperty("m_QualitySettings");
        if (qLevels != null) {
            for (int i = 0; i < qLevels.arraySize; i++) {
                var rp = qLevels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline");
                if (rp != null) rp.objectReferenceValue = i <= 1 ? pipelineLow : pipelineMed;
            }
        }
        var curQ = qso.FindProperty("m_CurrentQuality");
        if (curQ != null) curQ.intValue = 1; // Low default
        qso.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(qsObj);

        // Default project graphics to conservative Low pipeline so startup never spikes GPU
        GraphicsSettings.defaultRenderPipeline = pipelineLow;
        QualitySettings.renderPipeline = pipelineLow;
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
        PlayerSettings.enableFrameTimingStats=true; PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        ConfigureInput();
        ConfigureGraphics();Surfaces.Prepare();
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
            target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development
        });
        if (report.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("Unity build failed with "+report.summary.totalErrors+" errors");
        Debug.Log("Windows build succeeded at "+output);
#endif
    }
}
