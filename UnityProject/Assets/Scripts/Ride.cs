using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Kestrel GT and Krait 1000. Original procedural geometry, metric local coordinates.
public sealed class Ride : MonoBehaviour
{
    public Transform eye;
    public bool active, bike, running = true, manual;
    public float speed, rpm;
    public int gear = 1;
    public float steeringSensitivity = 1;
    Rigidbody body;
    Transform frame, shell, steering, wrists, wiper;
    Transform[] axles, wheels;
    Vector3[] mounts;
    float steer, roll, throttle, brake, turn, v, slide, clutch, pitch, sweep;
    bool parking, lamps, wipe, lastActive;
    int blink;
    Material paint, rubber, alloy, trim, leather, panel, accent, red, white, rear, front, left, right;
    Light beam;
    AudioSource motor;
    readonly Transform[] digits = new Transform[21];
    readonly GameObject[] bars = new GameObject[15];
    readonly List<GameObject> gloves = new();
    static readonly int[] numbers = {63,6,91,79,102,109,125,7,127,111};
    static readonly float[] ratios = {3.6f,2.3f,1.65f,1.28f,1.07f,.88f};
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Transform Box(Transform p, Material m, float x,float y,float z,float w,float h,float d,float a=0,float b=0,float c=0)
    {
        var t=G.Box(p,V(x,y,z),V(w,h,d),m);
        t.localRotation=Quaternion.Euler(a,b,c);
        return t;
    }
    static Transform Rod(Transform p, Material m, Vector3 a,Vector3 b,float dia)
    {
        var t=G.Cyl(p,(a+b)*.5f,V(dia,(b-a).magnitude,dia),m);
        t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        return t;
    }

    // Smooth superelliptic sections. Section data = (z, centre height, radius x, radius y).
    static Transform Hull(Transform p,Material m,float x,float power,params (float z,float y,float w,float h)[] sections)
    {
        const int n=32;
        var verts=new List<Vector3>(); var faces=new List<int>();
        float Shape(float q)=>Sign(q)*Pow(Abs(q),power);
        for(int j=0;j<sections.Length;j++)
        {
            var s=sections[j];
            for(int i=0;i<n;i++)
            {
                float angle=i*2*PI/n;
                verts.Add(V(x+s.w*Shape(Cos(angle)),s.y+s.h*Shape(Sin(angle)),s.z));
                if(j>0)
                {
                    int a=n*(j-1)+i,b=n*(j-1)+(i+1)%n;
                    faces.AddRange(new[]{a,b,a+n,a+n,b,b+n});
                }
            }
        }
        int end=verts.Count-n;
        for(int i=1;i<n-1;i++)
            faces.AddRange(new[]{0,i+1,i,end,end+i,end+i+1});
        var obj=G.Node(p,Vector3.zero);
        var mesh=new Mesh{name="Coachwork"};
        mesh.SetVertices(verts);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
        return obj;
    }
    static Material LED(string hex)
    {
        Material mat=new Material(G.M(hex,.5f));
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor",mat.color*1.8f);
        return mat;
    }
    public static Ride Create(bool bike,Vector3 pos,Quaternion rot)
    {
        var root=new GameObject(bike?"Krait 1000":"Kestrel GT");
        root.transform.SetPositionAndRotation(pos,rot);
        Ride r=root.AddComponent<Ride>();
        r.bike=bike;
        r.Construct();
        return r;
    }
    void Construct()
    {
        frame=G.Node(transform,Vector3.zero);
        shell=G.Node(frame,Vector3.zero);
        eye=G.Node(frame,bike?V(0,1.34f,-.36f):V(.38f,1.126f,-.33f));
        paint=G.M(bike?"1DA882":"CF3426",.87f,.38f);
        rubber=G.M("17181B",.18f);
        trim=G.M("23262B",.36f,.23f);
        alloy=G.M("ABB1B5",.76f,.72f);
        panel=G.M("081019",.56f);
        leather=G.M("343339",.23f);
        accent=G.M("EAA34F",.52f,.38f);
        white=LED("DAF7FF");red=LED("FF3923");
        rear=LED("D3170B");front=LED("FDF3DE");
        left=LED("FF910D");right=LED("FF910D");
        beam=G.Node(frame,bike?V(0,.85f,1):V(0,.58f,2.25f)).gameObject.AddComponent<Light>();
        beam.type=LightType.Spot;beam.spotAngle=68;beam.innerSpotAngle=28;beam.range=52;beam.intensity=32;
        beam.color=new Color(1,.91f,.76f);
        beam.transform.localRotation=Quaternion.Euler(6,0,0);beam.enabled=false;
        if(bike)Bike();else Car();
        Wheels();
        Dash();
        var hit=gameObject.AddComponent<BoxCollider>();
        hit.center=bike?V(0,.63f,0):V(0,.51f,0);
        hit.size=bike?V(.58f,.87f,2.06f):V(1.87f,.75f,4.33f);
        if(!bike)
        {
            var cab=gameObject.AddComponent<BoxCollider>();
            cab.center=V(0,1,-.28f);cab.size=V(1.59f,.63f,1.77f);
        }
        body=gameObject.AddComponent<Rigidbody>();
        body.mass=bike?283:1450;
        body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        body.centerOfMass=V(0,.39f,0);
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        body.maxAngularVelocity=2;
        Engine();
    }

    void Car()
    {
        Hull(shell,paint,0,.48f,(-2.2f,.46f,.79f,.225f),(-2.07f,.48f,.929f,.289f),
            (-1.49f,.498f,.974f,.355f),(-.8f,.478f,.95f,.344f),(.43f,.46f,.912f,.326f),
            (1.31f,.438f,.957f,.298f),(1.97f,.366f,.903f,.23f),(2.19f,.332f,.77f,.165f));
        Hull(shell,trim,0,.45f,(-1.79f,.78f,.81f,.045f),(-.92f,.986f,.765f,.28f),(-.87f,1,.77f,.29f));
        Hull(shell,paint,0,.6f,(-1.28f,1.163f,.714f,.036f),(-.82f,1.312f,.744f,.057f),(-.36f,1.34f,.72f,.051f),(.24f,1.307f,.71f,.034f));
        Box(shell,rubber,0,.15f,.05f,1.74f,.083f,4.26f);
        Box(shell,panel,0,.321f,2.191f,1.33f,.19f,.035f);
        Box(shell,trim,0,.199f,2.145f,1.818f,.044f,.158f);
        for(int i=-7;i<=7;i++)Box(shell,trim,i*.078f,.319f,2.212f,.016f,.174f,.022f);
        Box(shell,panel,0,.551f,-2.206f,1.55f,.141f,.027f);
        Box(shell,rear,0,.59f,-2.226f,1.436f,.018f,.012f);
        Box(shell,white,0,.389f,-2.207f,.434f,.105f,.009f);
        Box(shell,trim,0,.826f,.554f,1.788f,.156f,.517f);
        Box(shell,leather,0,.828f,.406f,1.691f,.126f,.288f);
        Box(shell,alloy,0,.817f,.26f,1.656f,.009f,.012f);
        Box(shell,paint,0,.829f,.255f,1.656f,.007f,.012f);
        Box(shell,panel,0,.868f,.249f,.319f,.131f,.019f,9);
        for(int j=0;j<5;j++) Box(shell,j==0?red:trim,-.12f+j*.06f,.906f,.229f,.047f,.009f,.005f);
        for(int j=0;j<3;j++) Rod(shell,alloy,V(-.081f+j*.081f,.796f,.236f),V(-.081f+j*.081f,.796f,.215f),.046f);
        Box(shell,rubber,0,1.232f,.405f,.24f,.074f,.03f);
        Box(shell,alloy,0,1.232f,.389f,.224f,.062f,.004f);
        Rod(shell,trim,V(0,1.23f,.41f),V(0,1.31f,.23f),.023f);
        foreach(int s in new[]{-1,1})
        {
            Hull(shell,paint,.738f*s,.92f,(.45f,.633f,.144f,.093f),(1.24f,.593f,.216f,.222f),(1.68f,.545f,.194f,.214f),(2.078f,.509f,.129f,.081f));
            Box(shell,panel,s*.697f,.531f,2.078f,.281f,.095f,.067f,15,s*15);
            Box(shell,front,s*.697f,.55f,2.11f,.226f,.023f,.038f,15,s*15);
            Box(shell,s<0?left:right,s*.758f,.504f,2.103f,.124f,.018f,.024f,15,s*15);
            Box(shell,rear,s*.651f,.552f,-2.222f,.266f,.033f,.019f);
            Rod(shell,alloy,V(s*.574f,.242f,-2.269f),V(s*.574f,.242f,-2.04f),.113f);
            Rod(shell,rubber,V(s*.574f,.242f,-2.271f),V(s*.574f,.242f,-2.25f),.091f);
            Rod(shell,paint,V(s*.858f,.75f,.882f),V(s*.692f,1.31f,.193f),.098f);
            Rod(shell,trim,V(s*.817f,.77f,.867f),V(s*.672f,1.294f,.183f),.079f);
            Rod(shell,trim,V(s*.693f,1.294f,.19f),V(s*.72f,1.291f,-.86f),.066f);
            Rod(shell,paint,V(s*.729f,1.29f,-.786f),V(s*.891f,.725f,-.899f),.14f);
            Box(shell,trim,s*.854f,.76f,-.14f,.106f,.146f,1.735f);
            Box(shell,alloy,s*.805f,.79f,-.14f,.017f,.009f,1.63f);
            Box(shell,trim,s*.38f,.888f,-.689f,.49f,.56f,.146f,10);
            Box(shell,leather,s*.38f,1.155f,-.75f,.31f,.232f,.124f);
            Box(shell,alloy,s*.949f,.685f,-.536f,.031f,.03f,.16f);
            Rod(shell,trim,V(s*.853f,.793f,.566f),V(s*1.048f,.897f,.455f),.045f);
            Box(shell,paint,s*1.037f,.913f,.476f,.227f,.118f,.134f,0,-s*22);
            Box(shell,alloy,s*1.064f,.914f,.41f,.198f,.092f,.016f,0,-s*22);
            Box(shell,rubber,s*.56f,.815f,-1.708f,.035f,.235f,.105f);
        }
        Box(shell,trim,0,.931f,-1.782f,1.816f,.039f,.206f,6);
        var column=G.Node(frame,V(.38f,.781f,.172f));column.localRotation=Quaternion.Euler(18,0,0);
        steering=G.Node(column,Vector3.zero);
        for(int i=0;i<40;i++)
        {
            float a=i*PI/20,b=(i+1)*PI/20;
            Rod(steering,i==10||i==9?accent:rubber,V(.173f*Cos(a),.171f*Sin(a),0),V(.173f*Cos(b),.171f*Sin(b),0),.033f);
        }
        for(int i=-1;i<=1;i++)
        {
            var spoke=G.Node(steering,Vector3.zero);
            spoke.localRotation=Quaternion.Euler(0,0,i*83);
            Box(spoke,alloy,0,-.102f,0,.041f,.131f,.017f);
            Box(spoke,trim,0,-.097f,-.012f,.034f,.117f,.014f);
            if(i!=0)for(int j=0;j<3;j++)Box(spoke,leather,0,-.084f-.019f*j,-.023f,.026f,.014f,.007f);
        }
        Rod(steering,trim,V(0,0,-.036f),V(0,0,.036f),.138f);
        Rod(steering,alloy,V(0,0,-.038f),V(0,0,-.036f),.049f);
        Rod(steering,panel,V(0,0,-.039f),V(0,0,-.038f),.043f);
        Box(steering,accent,0,0,-.041f,.018f,.018f,.003f,0,0,45);
        wrists=G.Node(steering,Vector3.zero);
        Hands(.174f,.029f);
        wiper=G.Node(frame,V(.018f,.923f,.763f));
        wiper.localRotation=Quaternion.Euler(-46,0,0);
        Rod(wiper,rubber,V(0,0,0),V(.72f,0,0),.012f);
        Box(wiper,trim,.472f,0,0,.566f,.019f,.019f);
    }

    void Bike()
    {
        Hull(shell,trim,0,.62f,(-.72f,.71f,.134f,.047f),(-.49f,.607f,.132f,.088f),(-.16f,.482f,.185f,.267f),(.22f,.492f,.194f,.275f),(.379f,.55f,.134f,.198f));
        Hull(shell,paint,0,.64f,(-.241f,.789f,.089f,.05f),(-.099f,.844f,.178f,.135f),(.059f,.869f,.193f,.139f),(.198f,.862f,.182f,.133f),(.31f,.824f,.101f,.079f));
        Hull(shell,paint,0,.72f,(-1,.895f,.053f,.041f),(-.755f,.857f,.153f,.061f),(-.491f,.776f,.138f,.064f),(-.185f,.735f,.139f,.051f));
        Hull(shell,rubber,0,.52f,(-.793f,.907f,.097f,.029f),(-.648f,.877f,.135f,.042f),(-.489f,.81f,.148f,.038f),(-.234f,.77f,.12f,.028f),(-.17f,.798f,.106f,.032f));
        Hull(shell,paint,0,.89f,(.473f,.849f,.226f,.119f),(.598f,.865f,.253f,.176f),(.772f,.887f,.183f,.123f),(.936f,.897f,.091f,.024f));
        Hull(shell,panel,0,.82f,(.476f,1.01f,.179f,.071f),(.644f,.992f,.164f,.085f),(.871f,.926f,.089f,.033f));
        Rod(shell,alloy,V(0,.978f,.091f),V(0,1.016f,.091f),.128f);
        Rod(shell,trim,V(0,1.012f,.091f),V(0,1.019f,.091f),.099f);
        Box(shell,alloy,0,1.021f,.09f,.046f,.004f,.038f);
        steering=G.Node(frame,V(0,1.016f,.326f));
        Rod(steering,trim,V(-.22f,0,0),V(.22f,0,0),.042f);
        Rod(steering,alloy,V(0,0,0),V(0,.027f,0),.067f);
        Rod(steering,panel,V(0,.026f,0),V(0,.028f,0),.041f);
        wrists=G.Node(steering,Vector3.zero);
        foreach(int s in new[]{-1,1})
        {
            Hull(shell,paint,s*.17f,.6f,(-.29f,.282f,.034f,.053f),(-.128f,.387f,.041f,.187f),(.142f,.498f,.065f,.291f),(.326f,.571f,.058f,.279f),(.398f,.738f,.047f,.104f));
            Rod(shell,trim,V(.081f*s,.431f,-.096f),V(.081f*s,.318f,-.737f),.068f);
            Rod(shell,alloy,V(.092f*s,.387f,-.201f),V(.231f*s,.387f,-.201f),.028f);
            Rod(shell,alloy,V(.101f*s,.324f,.746f),V(.101f*s,.667f,.55f),.047f);
            Rod(shell,accent,V(.101f*s,.606f,.589f),V(.101f*s,1.009f,.341f),.052f);
            Rod(shell,trim,V(.141f*s,.981f,.666f),V(.366f*s,1.139f,.547f),.021f);
            Box(shell,trim,s*.374f,1.143f,.535f,.16f,.088f,.052f,-6,-s*18,-s*9);
            Box(shell,alloy,s*.383f,1.14f,.507f,.134f,.066f,.006f,-6,-s*18,-s*9);
            Box(shell,front,s*.112f,.897f,.849f,.139f,.036f,.086f,9,s*41,s*12);
            Box(shell,s<0?left:right,s*.382f,1.147f,.566f,.101f,.019f,.026f,0,-s*18);
            Rod(steering,rubber,V(s*.184f,0,0),V(s*.363f,0,0),.035f);
            Rod(steering,alloy,V(s*.348f,0,0),V(s*.363f,0,0),.04f);
            Rod(steering,alloy,V(s*.184f,0,.025f),V(s*.352f,-.007f,.061f),.012f);
            Box(steering,rubber,s*.178f,.014f,0,.049f,.076f,.066f);
            Box(steering,s>0?red:trim,s*.178f,.047f,-.025f,.028f,.019f,.03f,25);
            Rod(steering,alloy,V(s*.109f,-.018f,0),V(s*.109f,.031f,0),.058f);
            Rod(steering,accent,V(s*.109f,.03f,0),V(s*.109f,.035f,0),.04f);
            Rod(steering,trim,V(s*.109f,.034f,0),V(s*.109f,.038f,0),.017f);
        }
        Rod(shell,alloy,V(.166f,.287f,-.133f),V(.186f,.528f,-.847f),.115f);
        Rod(shell,rubber,V(.186f,.532f,-.858f),V(.186f,.497f,-.793f),.09f);
        Box(shell,rear,0,.901f,-1.005f,.113f,.031f,.016f);
        Hands(.264f,0);
    }
    void Hands(float width,float y)
    {
        gloves.Add(wrists.gameObject);wrists.gameObject.SetActive(false);
        foreach(int s in new[]{-1,1})
        {
            var hand=G.Node(wrists,V(width*s,y,0));
            if(!bike)hand.localRotation=Quaternion.Euler(0,0,-s*74);
            Box(hand,rubber,0,.015f,-.016f,.099f,.052f,.067f,19);
            Box(hand,leather,0,.033f,-.024f,.085f,.022f,.055f,19);
            Box(hand,accent,0,.035f,-.041f,.064f,.007f,.024f,19);
            for(int i=0;i<4;i++)
            {
                var x=(i-1.5f)*.022f;
                Rod(hand,leather,V(x,.038f,-.018f),V(x,.024f,.018f),.023f);
                Rod(hand,rubber,V(x,.024f,.018f),V(x,-.013f,.022f),.021f);
            }
            Rod(hand,trim,V(-s*.036f,0,-.029f),V(-s*.054f,-.018f,.012f),.026f);
            Rod(hand,rubber,V(0,.009f,-.044f),V(0,-.012f,-.125f),.084f);
            Rod(hand,leather,V(0,-.007f,-.091f),bike?V(.098f*s,-.179f,-.444f):V(.14f*s,.02f,-.317f),.104f);
        }
    }
    void Wheels()
    {
        int count=bike?2:4;
        axles=new Transform[count];wheels=new Transform[count];mounts=new Vector3[count];
        for(int i=0;i<count;i++)
        {
            float sign=(i%2==0?-1:1);
            var root=mounts[i]=V(bike?0:sign*.862f,.329f,(i<count/2?1:-1)*(bike?.733f:1.339f));
            var pivot=axles[i]=G.Node(frame,root);
            var w=wheels[i]=G.Node(pivot,Vector3.zero);
            float wid=bike?(i==0?.067f:.087f):.131f;
            Rod(w,rubber,V(-wid,0,0),V(wid,0,0),.658f);
            foreach(int face in new[]{-1,1})
            {
                if(!bike&&face!=sign)continue;
                float ax=wid*face;
                Rod(w,trim,V(ax*.96f,0,0),V(ax*1.04f,0,0),.511f);
                Rod(w,alloy,V(ax*1.03f,0,0),V(ax*1.067f,0,0),.464f);
                Rod(w,panel,V(ax*1.065f,0,0),V(ax*1.09f,0,0),.439f);
                Rod(w,trim,V(ax*1.085f,0,0),V(ax*1.11f,0,0),.331f);
                Rod(w,accent,V(ax*1.11f,0,0),V(ax*1.22f,0,0),.087f);
                Box(pivot,paint,ax*1.13f,0,-.143f,.015f,.122f,.056f);
                for(int k=0;k<10;k++)
                {
                    float a=k*36;
                    var spoke=G.Node(w,V(ax*1.152f,0,0));
                    spoke.localRotation=Quaternion.Euler(a,0,0);
                    Box(spoke,bike?trim:alloy,0,.124f,.012f,.015f,.192f,.022f,8);
                }
            }
            G.Batch(w);
        }
    }
    void Dash()
    {
        var dash=G.Node(frame,bike?V(0,1.067f,.486f):V(.38f,.919f,.346f));
        dash.localRotation=Quaternion.Euler(bike?28:15,0,0);
        float scale=bike?.64f:1;
        dash.localScale=Vector3.one*scale;
        Box(dash,trim,0,0,.016f,.325f,.142f,.079f);
        Box(dash,panel,0,0,-.026f,.303f,.119f,.008f);
        for(int i=0;i<15;i++)
            bars[i]=Box(dash,i>=12?red:white,(i-7)*.016f,.037f,-.032f,.012f,.005f+i*.0009f,.001f,0,0,-11).gameObject;
        for(int d=0;d<3;d++)
        {
            float x=(d-1)*.039f;
            for(int j=0;j<7;j++)
            {
                bool h=j==0||j==3||j==6;
                float px=h?0:j<=2?.015f:-.015f;
                float py=j==0?.028f:j==3?-.028f:j==6?0:j==1||j==5?.014f:-.014f;
                digits[d*7+j]=Box(dash,white,x+px,py-.012f,-.032f,h?.026f:.004f,h?.004f:.023f,.002f);
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            Box(dash,trim,s*.087f,-.012f,-.032f,.003f,.067f,.002f);
            for(int j=0;j<4;j++)Box(dash,j==0?red:trim,s*.116f,-.038f+j*.015f,-.032f,.027f,.005f,.002f);
        }
        G.Batch(shell);
    }

    void Engine()
    {
        motor=gameObject.AddComponent<AudioSource>();
        motor.spatialBlend=1;motor.maxDistance=62;motor.minDistance=2;
        motor.rolloffMode=AudioRolloffMode.Logarithmic;
        motor.loop=true;
        const int hz=24000;
        float[] pcm=new float[hz*2];
        for(int i=0;i<pcm.Length;i++)
        {
            float t=i/(float)hz, phase=2*PI*t*(bike?32:20)+.038f*Sin(3*PI*t);
            float fundamental=phase*(bike?2:3);
            pcm[i]=.48f*Sin(fundamental)+.19f*Sin(phase)+.14f*Sin(2*fundamental+.05f*Cos(7*PI*t))+
                   .09f*Sin(4*fundamental)+.06f*Sin(6*fundamental+Sin(phase))+.03f*Sin(9*fundamental);
        }
        motor.clip=AudioClip.Create(bike?"Inline four":"Flat six",pcm.Length,1,hz,false);
        motor.clip.SetData(pcm,0);
        motor.volume=0;motor.Play();
    }
    public void ResetTo(Vector3 pos,Quaternion rot)
    {
        body.position=pos;body.rotation=rot;
        body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;
        steer=roll=v=pitch=clutch=speed=0;gear=1;
        frame.localRotation=Quaternion.identity;
        body.WakeUp();
    }
    void Update()
    {
        if(World.paused){motor.volume=0;return;}
        if(lastActive!=active)
        {
            lastActive=active;
            foreach(var g in gloves)g.SetActive(active);
        }
        if(active)
        {
            if(Input.GetKeyDown(KeyCode.I))running=!running;
            if(Input.GetKeyDown(KeyCode.L))lamps=!lamps;
            if(Input.GetKeyDown(KeyCode.V))wipe=!wipe;
            if(Input.GetKeyDown(KeyCode.Q))blink=blink==-1?0:-1;
            if(Input.GetKeyDown(KeyCode.E))blink=blink==1?0:1;
            if(Input.GetKeyDown(KeyCode.N))manual=!manual;
            if(manual&&Input.GetKeyDown(KeyCode.LeftShift)){gear=Clamp(gear+1,1,6);clutch=.16f;}
            if(manual&&Input.GetKeyDown(KeyCode.LeftControl)){gear=Max(1,gear-1);clutch=.16f;}
        }
        bool lit=lamps||World.night>.32f;
        beam.enabled=active&&lit;
        bool on=Time.time%.85f<.42f;
        front.SetColor("_EmissionColor",front.color*(lit?3:.17f));
        rear.SetColor("_EmissionColor",rear.color*(brake>.1f?4:lit?1.4f:.1f));
        left.SetColor("_EmissionColor",left.color*(blink<0&&on?3:0));
        right.SetColor("_EmissionColor",right.color*(blink>0&&on?3:0));
        if(!bike)
        {
            if(wipe||World.wet>.65f||sweep>0) sweep+=Time.deltaTime*(5+World.wet*2);
            if(sweep>=2*PI)sweep=0;
            wiper.localRotation=Quaternion.Euler(-46,0,0)*Quaternion.Euler(0,0,54*(1-Cos(sweep)));
        }
        int n=RoundToInt(speed);
        for(int j=2;j>=0;j--)
        {
            int mask=running&&(n>0||j==2)?numbers[n%10]:0;n/=10;
            for(int k=0;k<7;k++)digits[j*7+k].gameObject.SetActive((mask&(1<<k))!=0);
        }
        for(int j=0;j<15;j++)bars[j].SetActive(j<rpm/(bike?950f:525f));
        float dt=Time.deltaTime;
        motor.pitch=Clamp(rpm/(bike?3620f:2400f),.39f,3);
        motor.volume=MoveTowards(motor.volume,running&&active?.235f+.22f*throttle:0,dt*2);
        for(int i=0;i<wheels.Length;i++)
        {
            wheels[i].Rotate(Vector3.right,dt*v*Rad2Deg/.329f);
            axles[i].localRotation=Quaternion.Euler(0,i<wheels.Length/2?turn:0,0);
        }
        steering.localRotation=bike?Quaternion.Euler(0,turn,0):Quaternion.Euler(0,0,-steer*66);
    }
    void FixedUpdate()
    {
        if(World.paused)return;
        float dt=Time.fixedDeltaTime;
        Vector3 velocity=body.linearVelocity;
        var f=transform.forward;var x=transform.right;
        v=Vector3.Dot(f,velocity);speed=Abs(v)*3.6f;
        bool forward=active&&Input.GetKey(KeyCode.W),back=active&&Input.GetKey(KeyCode.S);
        parking=!active||Input.GetKey(KeyCode.Space);
        brake=parking||back&&v>.38f||forward&&v<-.38f?1:0;
        if(back&&v<=.38f&&gear>0)gear=-1;
        if(forward&&v>=-.38f&&gear<0)gear=1;
        throttle=MoveTowards(throttle,running&&brake==0&&(forward||back)?1:0,dt*5);
        float target=active?(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0):0;
        steer=MoveTowards(steer,target,(target==0?4.7f:2.6f)*dt*steeringSensitivity);
        float limit=bike?13800:7700;
        float differential=bike?5.95f:3.69f;
        float ratio=(gear<0?3.37f:ratios[gear-1])*differential;
        float engineRPM=Abs(v)*ratio*60/(2*PI*.329f);
        rpm=MoveTowards(rpm,running?Clamp(engineRPM,(bike?1430:940)+throttle*720,limit):0,dt*limit*2.8f);
        clutch=Max(0,clutch-dt);
        if(!manual&&clutch<=0&&gear>0)
        {
            if(engineRPM>limit*.9f&&gear<6){gear++;clutch=.113f;}
            if(engineRPM<limit*.35f&&gear>1){gear--;clutch=.102f;}
        }
        float grip=(bike?1.10f:1.02f)*(1-.37f*World.wet);
        float length=bike?1.466f:2.678f;
        turn=steer*(bike?26:33)/(1+v*v*(bike?.027f:.019f));
        float yaw=Clamp(v*Tan(turn*Deg2Rad)/length,-1.26f,1.26f);
        float lateral=Clamp(v*yaw,-10*grip,10*grip);
        float torque=(bike?109:438)*(.72f+.28f*Sin(PI*Clamp01(rpm/limit)));
        float drive=clutch>0||engineRPM>limit||gear<0&&v<-9?0:throttle*torque*ratio*Sign(gear)/(.329f*body.mass);
        float decel=brake>0?(parking&&bike?5:10.7f):.18f+(running?.44f:0);
        float drag=-v*Abs(v)*(bike?.00097f:.00039f);
        float longitudinal=drive+drag-Clamp(v/dt,-decel,decel);
        int ground=0;
        for(int i=0;i<mounts.Length;i++)
        {
            var a=mounts[i];
            var origin=transform.TransformPoint(a);
            if(Physics.Raycast(origin,Vector3.down,out var hit,.48f,~0,QueryTriggerInteraction.Ignore))
            {
                ground++;
                float compress=.329f-hit.distance;
                float load=Max(0,9.81f+compress*284-28*body.GetPointVelocity(origin).y);
                body.AddForceAtPosition(Vector3.up*(body.mass*load/mounts.Length),origin);
                axles[i].localPosition=a+Vector3.up*Clamp(compress,-.11f,.092f);
            }
        }
        if(ground==0)return;
        float contact=ground/(float)mounts.Length;
        float side=Vector3.Dot(velocity,x);
        float cap=9.81f*grip*contact;
        float correction=-side*(parking&&!bike?3.2f:13.5f);
        slide=Abs(correction)/Max(cap,.01f);
        float sideForce=Clamp(correction,-cap,cap);
        float reserve=Sqrt(Max(0,cap*cap-.86f*sideForce*sideForce));
        float applied=Clamp(longitudinal,-reserve,reserve);
        body.AddForce(f*applied+x*sideForce,ForceMode.Acceleration);
        float targetYaw=Clamp(yaw,-cap/Max(1,Abs(v)),cap/Max(1,Abs(v)));
        body.AddTorque(Vector3.up*(targetYaw-body.angularVelocity.y)*(bike?8:10),ForceMode.Acceleration);
        float tilt=bike?-Atan(lateral/9.81f)*Rad2Deg:lateral*.29f;
        roll=Lerp(roll,tilt,dt*(bike?5:7));pitch=Lerp(pitch,-applied*(bike?.31f:.21f),dt*6);
        frame.localRotation=Quaternion.Euler(pitch,0,roll);
        if(bike)eye.localRotation=Quaternion.Euler(0,0,-roll*.54f);
    }
}

