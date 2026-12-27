using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// A continuous polar grid prevents seams between ocean LOD bands, plus optional
// selective planar reflections, shorebreak spray and spatial surf audio.
[DefaultExecutionOrder(90)]
public sealed class SeaSystem:MonoBehaviour {
    public static bool planarEnabled=false;
    Material surface;
    Mesh seaMesh;
    Texture2D detail;
    ParticleSystem splash;
    AudioSource wash;
    Camera reflCam;
    RenderTexture planarRT;
    float lastCrest=-30, lastStation=-200, shoreStation;
    Vector3 soundAnchor;
    Vector3 lastLocation=new Vector3(-10000,0,-10000);
    static readonly int Shore=Shader.PropertyToID("_Shore");
    static readonly int Edge=Shader.PropertyToID("_Edge");
    static readonly int Impact=Shader.PropertyToID("_Impact");
    static readonly int PlanarTex=Shader.PropertyToID("_PlanarTex");
    static readonly int HasPlanar=Shader.PropertyToID("_HasPlanar");

    public static Transform Create(Material ocean) {
        var go=new GameObject("Back Bay | Arabian Sea");
        go.layer=4; // Water layer so planar reflection camera can exclude it
        var wave=go.AddComponent<SeaSystem>();wave.surface=ocean;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=ocean;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        wave.seaMesh=MakeMesh();
        go.AddComponent<MeshFilter>().sharedMesh=wave.seaMesh;
        wave.detail=MakeNormals();ocean.SetTexture("_Chop",wave.detail);
        wave.SetupSpray();
        return go.transform;
    }

    static Mesh MakeMesh(){
        const int spokes=208,rings=126;
        var v=new Vector3[1+spokes*rings];var tris=new int[(rings*2-1)*spokes*3];
        int k=0;
        for(int i=0;i<rings;i++){
            float r=i<70?(i+1)*.31f:21.7f*Pow(1.082f,i-69);
            for(int j=0;j<spokes;j++){
                float theta=j*2*PI/spokes;
                int a=1+i*spokes+j,b=1+i*spokes+(j+1)%spokes;
                v[a]=new Vector3(r*Sin(theta),0,r*Cos(theta));
                tris[k++]=i==0?0:a-spokes;tris[k++]=a;tris[k++]=b;
                if(i>0){tris[k++]=a-spokes;tris[k++]=b;tris[k++]=b-spokes;}
            }
        }
        var mesh=new Mesh{name="Back Bay | exponential annuli",vertices=v,triangles=tris};
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(4200,4,4200));
        mesh.UploadMeshData(true);return mesh;
    }

    static Texture2D MakeNormals(){
        const int n=128;
        var data=new float[n*n];var rgb=new Color32[n*n];var rng=new System.Random(714);
        for(int i=0;i<data.Length;i++)data[i]=(float)rng.NextDouble();
        float H(int x,int y)=>data[(x&127)+n*(y&127)];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float a=H(x+1,y)-H(x-1,y),b=H(x,y+1)-H(x,y-1);
            rgb[x+y*n]=new Color32((byte)(127+127*a),(byte)(127+127*b),(byte)(255*H(x,y)),255);
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="Wind ripple normal and noise",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=2};
        tex.SetPixels32(rgb);tex.Apply(true,true);return tex;
    }

    void SetupPlanar(){
        if(planarRT)return;
        planarRT=new RenderTexture(384,216,16,RenderTextureFormat.DefaultHDR){name="SeaPlanarReflection",useMipMap=false};
        planarRT.Create();
        if(!reflCam){
            var go=new GameObject("Sea Planar Reflection Camera");
            go.transform.SetParent(transform,false);
            reflCam=go.AddComponent<Camera>();
            reflCam.enabled=false;
            reflCam.clearFlags=CameraClearFlags.Skybox;
            reflCam.cullingMask=~(1<<4);
            reflCam.farClipPlane=380f;
            reflCam.nearClipPlane=0.2f;
            RenderPipelineManager.beginCameraRendering+=OnBeginCam;
            RenderPipelineManager.endCameraRendering+=OnEndCam;
        }
        reflCam.targetTexture=planarRT;
        surface.SetTexture(PlanarTex,planarRT);
    }
    void ReleasePlanar(){
        if(planarRT){surface.SetFloat(HasPlanar,0f);planarRT.Release();Destroy(planarRT);planarRT=null;}
    }
    void OnBeginCam(ScriptableRenderContext ctx,Camera c){if(c==reflCam)GL.invertCulling=true;}
    void OnEndCam(ScriptableRenderContext ctx,Camera c){if(c==reflCam)GL.invertCulling=false;}

    void SetupSpray(){
        var go=new GameObject("Breaker | seawall wash");go.transform.parent=transform;
        splash=go.AddComponent<ParticleSystem>();splash.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=splash.main;main.maxParticles=150;main.loop=false;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.gravityModifier=1.25f;main.startLifetime=new ParticleSystem.MinMaxCurve(.26f,.87f);
        main.startSize=new ParticleSystem.MinMaxCurve(.016f,.061f);
        var em=splash.emission;em.enabled=false;var sh=splash.shape;sh.enabled=false;
        var rr=splash.GetComponent<ParticleSystemRenderer>();rr.sharedMaterial=G.M("D3DCDA");
        rr.shadowCastingMode=ShadowCastingMode.Off;
        var sound=new GameObject("Breaker | spatial impact");sound.transform.SetParent(transform);
        wash=sound.AddComponent<AudioSource>();wash.spatialBlend=1;wash.minDistance=6;wash.maxDistance=35;
        wash.playOnAwake=false;wash.dopplerLevel=0;
        const int rate=24000;
        float[] a=new float[rate*2];var rng=new System.Random(2201);
        float lo=0,hiss=0;
        for(int i=0;i<a.Length;i++){
            float t=i/(float)rate;float white=(float)rng.NextDouble()*2-1;
            lo+=.048f*(white-lo);hiss+=.4f*(white-hiss);
            float envelope=(1-Exp(-23*t))*Exp(-2.2f*t)*(1-.19f*Cos(23*t));
            a[i]=(.47f*hiss+lo*1.4f)*envelope;
        }
        wash.clip=AudioClip.Create("Arabian Sea shorebreak",a.Length,1,rate,false);wash.clip.SetData(a,0);
    }

    void LateUpdate(){
        if(!World.cam)return;
        Vector3 p=transform.position;
        if(wash.isPlaying)wash.transform.position=soundAnchor;
        if((p-lastLocation).sqrMagnitude>1.4f){
            float best=float.MaxValue;
            for(int i=0;i<=Coast.Length;i+=16){
                float d=(Coast.At(i)-p).sqrMagnitude;
                if(d<best){best=d;lastStation=i;}
            }
            var tangent=Coast.Rot(lastStation)*Vector3.forward;
            shoreStation=Clamp(lastStation+Vector3.Dot(p-Coast.At(lastStation),tangent),0,Coast.Length);
            lastLocation=p;
        }
        var line=Coast.At(shoreStation);var inland=Coast.Rot(shoreStation)*Vector3.right;
        float offshore= -Vector3.Dot(p-line,inland);
        float edge=Lerp(27f,76f,SmoothStep(0,1,InverseLerp(3096,3120,shoreStation)));
        surface.SetVector(Shore,new Vector4(line.x,line.z,inland.x,inland.z));
        surface.SetFloat(Edge,edge);

        if(!planarEnabled){if(planarRT)ReleasePlanar();surface.SetFloat(HasPlanar,0f);}
        else{if(!planarRT)SetupPlanar();}
        bool doPlanar=planarEnabled&&reflCam&&planarRT&&World.cam.transform.position.y>-0.6f;
        surface.SetFloat(HasPlanar,doPlanar?1f:0f);
        if(doPlanar&&(Time.frameCount%3==0)){
            var mc=World.cam;
            float waterY=-1f;
            var cp=mc.transform.position;
            reflCam.transform.SetPositionAndRotation(new Vector3(cp.x,2f*waterY-cp.y,cp.z),mc.transform.rotation);
            reflCam.fieldOfView=mc.fieldOfView;
            reflCam.aspect=mc.aspect;
            reflCam.backgroundColor=mc.backgroundColor;
            Matrix4x4 refl=Matrix4x4.identity;
            refl.m11=-1f;refl.m13=2f*waterY;
            reflCam.worldToCameraMatrix=mc.worldToCameraMatrix*refl;
            Vector3 cpos=reflCam.worldToCameraMatrix.MultiplyPoint(new Vector3(0,waterY,0));
            Vector3 cnormal=reflCam.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            Vector4 clipPlane=new Vector4(cnormal.x,cnormal.y,cnormal.z,-Vector3.Dot(cpos,cnormal));
            reflCam.projectionMatrix=mc.CalculateObliqueMatrix(clipPlane);
            reflCam.Render();
        }

        if(World.paused||offshore< -8||Abs(offshore-edge)>33)return;
        float wet=World.wet;
        float cycle=3.75f-wet;
        if(Time.time-lastCrest<cycle)return;
        lastCrest=Time.time;
        float s=Clamp(shoreStation+Random.Range(-8f,8f),0,Coast.Length);
        var v=Coast.At(s,-edge+1.7f);v.y=-.82f;
        surface.SetVector(Impact,new Vector4(v.x,v.z,lastCrest,1));
        soundAnchor=v;wash.transform.position=v;wash.pitch=Random.Range(.86f,1.09f);wash.volume=.54f+.18f*wet;wash.Play();
        if(edge>34)return;
        splash.transform.position=v;
        var along=Coast.Rot(s)*Vector3.forward;
        for(int i=0;i<48+40*wet;i++){
            var burst=new ParticleSystem.EmitParams {position=v+along*Random.Range(-2.1f,2.1f)+inland*Random.Range(-.7f,.7f),
              velocity=Vector3.up*Random.Range(2.7f,5.3f+wet*1.8f)+inland*Random.Range(.1f,2.2f)+along*Random.Range(-1.3f,1.3f)};
            splash.Emit(burst,1);
        }
    }
    void OnDestroy(){
        RenderPipelineManager.beginCameraRendering-=OnBeginCam;
        RenderPipelineManager.endCameraRendering-=OnEndCam;
        if(planarRT){planarRT.Release();Destroy(planarRT);}
        if(wash&&wash.clip)Destroy(wash.clip);
        if(detail)Destroy(detail);if(seaMesh)Destroy(seaMesh);
    }
}
